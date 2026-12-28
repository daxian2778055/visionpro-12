using System;
using System.Diagnostics;
using System.Threading;
using WindowsFormsApplication1.Core.Logging;

namespace WindowsFormsApplication1.Core.Threading
{
    /// <summary>
    /// ★第91轮：每路相机 OK/NG 双线“可重触发单稳态”IO 脉冲控制器。
    ///
    /// 语义（替代原每帧一条 Thread.Sleep 脉冲任务的有界队列）：
    ///   · 收到一次结果后对应输出线拉高并保持 holdMs；
    ///   · 保持期间再次收到同极性结果只重新计时，不重复写线、不拉低，高电平连续无真空期；
    ///   · 结果极性变化（OK↔NG）时先拉低旧线再拉高新线，保证 OK/NG 不会同时为高；
    ///   · 超过保持时间没有新结果则自动拉低；
    ///   · 停止/切型/退出调用 RequestReset 立即放弃保持并拉低两路（执行代次变化也会自动作废）；
    ///   · 独立后台线程串行执行线路写入，检测线程 Trigger 只更新状态后立即返回，不阻塞检测，
    ///     也不再受队列容量限制出现积压或丢脉冲。
    /// </summary>
    public sealed class RetriggerableIoPulse : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Thread _worker;
        private readonly string _name;
        private readonly Func<int> _epochProvider;
        private readonly Action<bool> _setOkLine;
        private readonly Action<bool> _setNgLine;
        private readonly Action<string> _logSink;
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        // 期望输出：null=无输出，true=OK 线高，false=NG 线高
        private bool? _desiredLine;
        private long _deadlineMs;
        private int _requestEpoch;
        // 实际已驱动到的输出线状态（仅后台线程在写入完成后更新）
        private bool? _physicalLine;
        private bool _busy;             // 后台线程正在执行线路写入
        private bool _resetRequested;   // 请求强制复位两路（含清输出标志）
        private bool _disposed;

        public RetriggerableIoPulse(string name, Func<int> epochProvider,
            Action<bool> setOkLine, Action<bool> setNgLine, Action<string> logSink = null)
        {
            _name = string.IsNullOrEmpty(name) ? "io" : name;
            _epochProvider = epochProvider;
            _setOkLine = setOkLine;
            _setNgLine = setNgLine;
            _logSink = logSink;
            _worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "IoPulse-" + _name
            };
            _worker.Start();
        }

        /// <summary>
        /// 触发/续期一次脉冲。okLine=true 为 OK 线，false 为 NG 线；holdMs 为保持时长。
        /// 若执行代次已不匹配或控制器已释放则忽略并返回 false。
        /// </summary>
        public bool Trigger(bool okLine, int holdMs, int executionEpoch)
        {
            if (holdMs < 1) holdMs = 1;
            lock (_sync)
            {
                if (_disposed) return false;
                if (_epochProvider != null && _epochProvider() != executionEpoch)
                {
                    // 代次已变：唤醒后台线程按代次清理旧输出，不接受本次过期触发
                    Monitor.PulseAll(_sync);
                    return false;
                }
                long now = _clock.ElapsedMilliseconds;
                _desiredLine = okLine;
                _requestEpoch = executionEpoch;
                _deadlineMs = now + holdMs;
                Monitor.PulseAll(_sync);
                return true;
            }
        }

        /// <summary>请求立即停止输出并把 OK/NG 两路复位到断态（非阻塞，由后台线程执行）。</summary>
        public void RequestReset()
        {
            lock (_sync)
            {
                _desiredLine = null;
                _deadlineMs = 0;
                _requestEpoch = -1;
                _resetRequested = true;
                Monitor.PulseAll(_sync);
            }
        }

        /// <summary>等待两路输出均回到断态且复位完成；超时返回 false。</summary>
        public bool WaitForOutputsOff(int timeoutMs)
        {
            lock (_sync)
            {
                if (timeoutMs <= 0) return !_busy && !_resetRequested && !_physicalLine.HasValue;
                long end = _clock.ElapsedMilliseconds + timeoutMs;
                while (!_disposed && (_busy || _resetRequested || _physicalLine.HasValue))
                {
                    long remaining = end - _clock.ElapsedMilliseconds;
                    if (remaining <= 0) return false;
                    Monitor.Wait(_sync, remaining > int.MaxValue ? int.MaxValue : (int)remaining);
                }
                return !_busy && !_resetRequested && !_physicalLine.HasValue;
            }
        }

        private void WorkerLoop()
        {
            try
            {
                while (true)
                {
                    bool resetAction = false;
                    bool? from = null;
                    bool? to = null;

                    lock (_sync)
                    {
                        while (true)
                        {
                            // 复位优先：无论控制器当前认为输出是什么状态，都强制写一次两路断态
                            if (_resetRequested)
                            {
                                _resetRequested = false;
                                _busy = true;
                                resetAction = true;
                                break;
                            }
                            if (_disposed)
                            {
                                if (_physicalLine.HasValue)
                                {
                                    from = _physicalLine;
                                    to = null;
                                    _busy = true;
                                    break;
                                }
                                return;
                            }

                            long now = _clock.ElapsedMilliseconds;
                            bool? want = _desiredLine;
                            if (want.HasValue)
                            {
                                if ((_epochProvider != null && _epochProvider() != _requestEpoch)
                                    || now >= _deadlineMs)
                                {
                                    want = null;
                                    _desiredLine = null;
                                }
                            }

                            if (want == _physicalLine)
                            {
                                if (!want.HasValue)
                                {
                                    Monitor.Wait(_sync);
                                    continue;
                                }
                                long remaining = _deadlineMs - now;
                                if (remaining < 1) remaining = 1;
                                // 最长等 500ms 复查一次代次，确保停止等原因推进代次后旧输出能尽快撤掉
                                Monitor.Wait(_sync, remaining > 500 ? 500 : (int)remaining);
                                continue;
                            }

                            from = _physicalLine;
                            to = want;
                            _busy = true;
                            break;
                        }
                    }

                    if (resetAction)
                    {
                        RunGuarded(_setOkLine, false, "拉低OK输出");
                        RunGuarded(_setNgLine, false, "拉低NG输出");
                        lock (_sync)
                        {
                            _physicalLine = null;
                            _busy = false;
                            Monitor.PulseAll(_sync);
                        }
                    }
                    else
                    {
                        ApplyTransition(from, to);
                        lock (_sync)
                        {
                            _physicalLine = to;
                            _busy = false;
                            Monitor.PulseAll(_sync);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("IO 脉冲后台线程异常退出: " + ex.Message);
            }
        }

        private void ApplyTransition(bool? from, bool? to)
        {
            // 先断旧线再通新线，保证 OK/NG 不同时为高
            if (from.HasValue)
            {
                if (from.Value) RunGuarded(_setOkLine, false, "拉低OK输出");
                else RunGuarded(_setNgLine, false, "拉低NG输出");
            }
            if (to.HasValue)
            {
                if (to.Value) RunGuarded(_setOkLine, true, "拉高OK输出");
                else RunGuarded(_setNgLine, true, "拉高NG输出");
            }
        }

        private void RunGuarded(Action<bool> action, bool high, string what)
        {
            if (action == null) return;
            try { action(high); }
            catch (Exception ex) { Log(what + "异常: " + ex.Message); }
        }

        private void Log(string message)
        {
            if (_logSink == null) return;
            try
            {
                RateLimitedLog.ThrottledMessage("io-pulse-" + _name, _logSink,
                    "[IoPulse-" + _name + "] " + message, 5000);
            }
            catch { }
        }

        /// <summary>释放：请求复位并等待后台线程退出（最多 2s）。幂等。</summary>
        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _disposed = true;
                _desiredLine = null;
                _deadlineMs = 0;
                _resetRequested = true;
                Monitor.PulseAll(_sync);
            }
            try { if (_worker.IsAlive) _worker.Join(2000); } catch { }
        }
    }
}
