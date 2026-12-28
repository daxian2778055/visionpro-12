using System;
using System.Diagnostics;
using System.Threading;
using WindowsFormsApplication1.Core.Logging;

namespace WindowsFormsApplication1.Core.Threading
{
    /// <summary>
    /// ★第91轮/第92轮：每路相机 OK/NG 双线“可重触发单稳态”IO 脉冲控制器。
    ///
    /// 语义：
    ///   · 收到一次结果后对应输出线拉高并保持 holdMs；
    ///   · 保持期间再次收到同极性结果只重新计时，不重复写线、不拉低，高电平连续无真空期；
    ///   · 结果极性变化（OK↔NG）时先拉低旧线再拉高新线，保证 OK/NG 不会同时为高；
    ///   · 超过保持时间没有新结果则自动拉低；
    ///   · 预延时（IOyanshi）由控制器内部可中断等待实现，期间收到复位/切型/退出/新极性立即取消，
    ///     不会出现停止后“先拉高一下再拉低”的毛刺；
    ///   · 写线回调返回 bool 表示物理写是否成功：写失败不记账为已到位、允许保持期内退避重试；
    ///   · 停止/切型/退出调用 RequestReset 立即放弃保持并强制拉低两路；执行代次变化也会自动作废；
    ///   · 独立后台线程串行执行线路写入，检测线程 Trigger 只更新状态后立即返回，不阻塞检测。
    /// </summary>
    public sealed class RetriggerableIoPulse : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Thread _worker;
        private readonly string _name;
        private readonly Func<int> _epochProvider;
        private readonly Func<bool, bool> _setOkLine;   // 参数 high，返回物理写是否成功
        private readonly Func<bool, bool> _setNgLine;
        private readonly Action<string> _logSink;
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        // 期望输出：null=无输出，true=OK 线高，false=NG 线高
        private bool? _desiredLine;
        private int _holdMs;
        private int _desiredPreDelayMs;
        private long _deadlineMs;
        private int _requestEpoch;

        // 已知实际处于高电平的线（仅物理写成功后更新；写低失败时保留，绝不“假复位成功”）
        private bool? _physicalLine;
        // 等待预延时后拉高的目标线（物理当前为断态时使用）
        private bool? _pendingRaiseTarget;
        private long _raiseNotBeforeMs;
        private long _nextAttemptMs;    // 写失败后的重试退避截止时刻
        private long _retryDelayMs;     // ★第93轮 P2-1：空闲失败重试的指数退避（200→400→…→5000ms）
        private bool _busy;             // 后台线程正在执行线路写入
        private bool _resetRequested;   // 请求强制复位两路（含清输出标志）
        private bool _disposed;
        private bool _disposeLowerAttempted;

        public RetriggerableIoPulse(string name, Func<int> epochProvider,
            Func<bool, bool> setOkLine, Func<bool, bool> setNgLine, Action<string> logSink = null)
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
        /// 触发/续期一次脉冲。okLine=true 为 OK 线，false 为 NG 线；holdMs 为保持时长；
        /// preDelayMs 为仅首次拉高前执行的预延时（同极性续期不重复执行）。
        /// 若执行代次已不匹配或控制器已释放则忽略并返回 false。
        /// </summary>
        public bool Trigger(bool okLine, int holdMs, int preDelayMs, int executionEpoch)
        {
            if (holdMs < 1) holdMs = 1;
            if (preDelayMs < 0) preDelayMs = 0;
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
                bool sameLine = _desiredLine.HasValue && _desiredLine.Value == okLine;
                _holdMs = holdMs;
                _desiredPreDelayMs = preDelayMs;
                _desiredLine = okLine;
                _requestEpoch = executionEpoch;
                _deadlineMs = now + holdMs;
                _retryDelayMs = 0;
                if (!sameLine)
                {
                    // 新极性/首次：作废旧线的预延时目标，重新按本次预延时走
                    _pendingRaiseTarget = null;
                    _raiseNotBeforeMs = 0;
                    _nextAttemptMs = 0;
                }
                else
                {
                    // 同极性续期：不重复预延时；若仍停在预延时阶段，保证已安排拉高的脉冲至少保持完整 holdMs；
                    // 若上次写高失败，允许立即重试一次
                    if (_pendingRaiseTarget.HasValue && _pendingRaiseTarget.Value == okLine)
                        _deadlineMs = Math.Max(_deadlineMs, _raiseNotBeforeMs + holdMs);
                    _nextAttemptMs = 0;
                }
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
                _pendingRaiseTarget = null;
                _raiseNotBeforeMs = 0;
                _nextAttemptMs = 0;
                _retryDelayMs = 0;
                _resetRequested = true;
                Monitor.PulseAll(_sync);
            }
        }

        /// <summary>等待两路输出均回到断态且复位完成（物理写确认成功）；超时返回 false。</summary>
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
                    const int actionNone = 0, actionResetBoth = 1, actionLower = 2, actionRaise = 3;
                    int action = actionNone;
                    bool? from = null;
                    bool? target = null;

                    lock (_sync)
                    {
                        while (true)
                        {
                            // 复位优先：无论控制器当前认为输出是什么状态，都强制写一次两路断态
                            if (_resetRequested)
                            {
                                _resetRequested = false;
                                _busy = true;
                                action = actionResetBoth;
                                break;
                            }
                            if (_disposed)
                            {
                                // 释放前最多再尝试一次拉低物理高线，失败也不得无退避死循环
                                if (_physicalLine.HasValue && !_disposeLowerAttempted)
                                {
                                    _disposeLowerAttempted = true;
                                    from = _physicalLine;
                                    _busy = true;
                                    action = actionLower;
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
                                    _pendingRaiseTarget = null;
                                    _raiseNotBeforeMs = 0;
                                }
                            }

                            if (!want.HasValue)
                            {
                                if (_physicalLine.HasValue)
                                {
                                    // 无期望输出但物理线还高（自然到期或代次失效）：拉低；失败按退避重试
                                    if (now < _nextAttemptMs)
                                    {
                                        WaitForSignal(_nextAttemptMs, now);
                                        continue;
                                    }
                                    from = _physicalLine;
                                    _busy = true;
                                    action = actionLower;
                                    break;
                                }
                                Monitor.Wait(_sync);
                                continue;
                            }

                            if (_physicalLine == want)
                            {
                                // 同极性目标已处于高电平：只等保持截止（Trigger/Reset 会唤醒重算）
                                _pendingRaiseTarget = null;
                                _raiseNotBeforeMs = 0;
                                if (now < _deadlineMs)
                                {
                                    WaitForSignal(_deadlineMs, now);
                                    continue;
                                }
                                continue;
                            }

                            if (_physicalLine.HasValue)
                            {
                                // 旧线仍高且目标不同（或目标尚需切换）：先拉低旧线，绝不与新高电平并存
                                if (now < _nextAttemptMs)
                                {
                                    WaitForSignal(_nextAttemptMs, now);
                                    continue;
                                }
                                from = _physicalLine;
                                _busy = true;
                                action = actionLower;
                                break;
                            }

                            // 物理为断态，准备拉高目标线：首次先走预延时（IOyanshi），失败后按退避重试
                            if (!_pendingRaiseTarget.HasValue || _pendingRaiseTarget.Value != want)
                            {
                                _pendingRaiseTarget = want;
                                _raiseNotBeforeMs = now + Math.Max(0, _desiredPreDelayMs);
                                _nextAttemptMs = 0;
                                // 预延迟期间保持计时不扣掉预延时，保证实际高电平至少持续完整 holdMs
                                _deadlineMs = Math.Max(_deadlineMs, _raiseNotBeforeMs + _holdMs);
                            }
                            long readyAt = Math.Max(_raiseNotBeforeMs, _nextAttemptMs);
                            if (now < readyAt)
                            {
                                WaitForSignal(readyAt, now);
                                continue;
                            }
                            target = want;
                            _busy = true;
                            action = actionRaise;
                            break;
                        }
                    }

                    if (action == actionResetBoth)
                    {
                        bool okLow = InvokeLine(_setOkLine, false, "拉低OK输出");
                        bool ngLow = InvokeLine(_setNgLine, false, "拉低NG输出");
                        lock (_sync)
                        {
                            bool wasOkHigh = _physicalLine == true;
                            bool wasNgHigh = _physicalLine == false;
                            bool stillHigh = (wasOkHigh && !okLow) || (wasNgHigh && !ngLow);
                            if (!stillHigh) _physicalLine = null;
                            _pendingRaiseTarget = null;
                            _raiseNotBeforeMs = 0;
                            long now = _clock.ElapsedMilliseconds;
                            if (stillHigh)
                            {
                                ScheduleFailureBackoffLocked(now, !_desiredLine.HasValue);
                                Log("复位拉低输出线失败（物理输出仍可能为高），将重试");
                            }
                            else
                            {
                                _nextAttemptMs = 0;
                                _retryDelayMs = 0;
                                // ★第93轮 P3：复位耗时可能吃掉新代次首个脉冲的保持窗口，若复位期间已有新 Trigger，则补足 holdMs
                                if (_desiredLine.HasValue
                                    && (_epochProvider == null || _epochProvider() == _requestEpoch))
                                    _deadlineMs = Math.Max(_deadlineMs, now + _holdMs);
                            }
                            _busy = false;
                            Monitor.PulseAll(_sync);
                            if (_disposed) return;
                        }
                    }
                    else if (action == actionLower)
                    {
                        bool success = from.HasValue
                            && InvokeLine(from.Value ? _setOkLine : _setNgLine, false,
                                from.Value ? "拉低OK输出" : "拉低NG输出");
                        lock (_sync)
                        {
                            if (success)
                            {
                                _physicalLine = null;
                                _pendingRaiseTarget = null;
                                _raiseNotBeforeMs = 0;
                                _nextAttemptMs = 0;
                                _retryDelayMs = 0;
                            }
                            else
                            {
                                // 保留 _physicalLine=旧高线（不假记账），退避后重试：
                                // 空闲（无期望脉冲）时用指数退避避免相机长期离线 200ms 持续空转；活跃切换仍 200ms 重试
                                ScheduleFailureBackoffLocked(_clock.ElapsedMilliseconds, !_desiredLine.HasValue);
                                Log((from.HasValue && from.Value ? "拉低OK输出" : "拉低NG输出")
                                    + "失败，稍后重试");
                            }
                            _busy = false;
                            Monitor.PulseAll(_sync);
                            if (_disposed && success) { /* 下一轮 disposed 分支会安全退出 */ }
                        }
                    }
                    else if (action == actionRaise)
                    {
                        bool success = target.HasValue
                            && InvokeLine(target.Value ? _setOkLine : _setNgLine, true,
                                target.Value ? "拉高OK输出" : "拉高NG输出");
                        lock (_sync)
                        {
                            long now = _clock.ElapsedMilliseconds;
                            if (success)
                            {
                                _physicalLine = target;
                                if (_desiredLine == target)
                                {
                                    _pendingRaiseTarget = null;
                                    _raiseNotBeforeMs = 0;
                                    _deadlineMs = Math.Max(_deadlineMs, now + _holdMs);
                                }
                                _nextAttemptMs = 0;
                                _retryDelayMs = 0;
                            }
                            else
                            {
                                // 写高失败：不记为已到位（不上绿、后续同极性续期/退避可重试写高）
                                _physicalLine = null;
                                _nextAttemptMs = now + 200;
                                Log((target.HasValue && target.Value ? "拉高OK输出" : "拉高NG输出")
                                    + "失败，不记为已输出，将在保持期内重试");
                            }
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

        private void WaitForSignal(long untilMs, long now)
        {
            long wait = untilMs - now;
            if (wait < 1) wait = 1;
            Monitor.Wait(_sync, wait > 500 ? 500 : (int)wait);
        }

        /// <summary>★第93轮 P2-1：写失败退避。idle=true 时空闲重试按 200→400→…→5000ms 指数退避，
        /// 避免相机长期不在线/已关闭时控制器每 200ms 无意义空转；活跃切换保持 200ms 快速重试。</summary>
        private void ScheduleFailureBackoffLocked(long now, bool idle)
        {
            if (idle)
            {
                if (_retryDelayMs < 200) _retryDelayMs = 200;
                _nextAttemptMs = now + _retryDelayMs;
                _retryDelayMs = Math.Min(5000, _retryDelayMs * 2);
            }
            else
            {
                _nextAttemptMs = now + 200;
            }
        }

        private bool InvokeLine(Func<bool, bool> action, bool high, string what)
        {
            if (action == null) return false;
            try { return action(high); }
            catch (Exception ex)
            {
                Log(what + "异常: " + ex.Message);
                return false;
            }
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
                _pendingRaiseTarget = null;
                _raiseNotBeforeMs = 0;
                _resetRequested = true;
                Monitor.PulseAll(_sync);
            }
            try { if (_worker.IsAlive) _worker.Join(2000); } catch { }
        }
    }
}
