using System;
using System.Collections.Concurrent;
using System.Threading;
using WindowsFormsApplication1.Core.Logging;

namespace WindowsFormsApplication1.Core.Threading
{
    /// <summary>
    /// 每路相机的有界任务队列（P2-1 热路径 Task.Run 收敛）。
    ///
    /// 背景：getrecord 检测主循环每帧对每路相机创建多个 Task.Run（IO 脉冲 / PLC 回写），
    /// 高帧率 + 12 路同时检测时线程池任务堆积、慢 PLC 拖慢整条线程池。
    ///
    /// 设计：每路一个常驻后台线程 + 有界 BlockingCollection（默认容量 4）。
    ///   · 同一路的任务按 FIFO 顺序执行（慢 PLC 只拖自己那路，不影响其他路）。
    ///   · 满时丢最旧（FIFO 语义保留；IO/PLC 脉冲可漏一帧，但<b>会记限流日志</b>便于现场排查）。
    ///   · <b>仅适合"可丢弃"的 IO 脉冲 / PLC 回写</b>；关键计数（合格/不合格统计）不可入队，
    ///     应在检测线程同步执行，否则会因队列满被丢导致漏计（见 Form1.getrecord）。
    /// </summary>
    public sealed class CameraWorkQueue : IDisposable
    {
        private readonly BlockingCollection<Action> _queue;
        private readonly Thread _worker;
        private readonly string _name;
        private readonly Action<string> _logSink;
        private readonly bool _criticalOnFull;
        private readonly string _taskKind;
        private long _droppedCount;
        private volatile bool _disposed;
        // ★D：入队失败标志与 _disposed 分离。只有 Dispose() 才置 _disposed；
        // 若 Enqueue 内部异常（理论罕见）只置 _enqueueFailed，避免绕过 Dispose 的 CompleteAdding/Join 导致 worker 线程不回收。
        private volatile bool _enqueueFailed;

        /// <summary>★第90轮 P1-2：队列满丢弃任务的累计计数（供诊断/测试，不再静默丢）。</summary>
        public long DroppedCount { get { return Interlocked.Read(ref _droppedCount); } }

        public CameraWorkQueue(string name, int capacity = 4, Action<string> logSink = null,
            bool criticalOnFull = false, string taskKind = "IO/PLC")
        {
            _name = name;
            _logSink = logSink;
            _criticalOnFull = criticalOnFull;
            _taskKind = string.IsNullOrEmpty(taskKind) ? "IO/PLC" : taskKind;
            _queue = new BlockingCollection<Action>(new ConcurrentQueue<Action>(), Math.Max(1, capacity));
            _worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "CamWork-" + name
            };
            _worker.Start();
        }

        /// <summary>入队。队列满时丢最旧再入队（不阻塞调用线程）；已释放则直接忽略（不抛异常）。
        /// ★第91轮：满员分支循环重试——原实现在 TryTake 失败（worker 恰好排空）或二次 TryAdd
        /// 被另一生产者抢走槽位时，本次任务既没入队也没计数/日志（静默丢失）。现保证每次真正
        /// TryTake 掉旧任务才计一次丢弃，并循环尝试入队；极端争用耗尽重试时同样明确计数告警。</summary>
        public void Enqueue(Action work)
        {
            if (work == null || _disposed || _enqueueFailed) return;
            try
            {
                for (int attempt = 0; attempt < 32; attempt++)
                {
                    if (_queue.TryAdd(work)) return;
                    Action oldest;
                    if (_queue.TryTake(out oldest, 0))
                    {
                        long dropped = Interlocked.Increment(ref _droppedCount);
                        // ★第90轮 P1-2：满员丢弃必须带累计计数与类别；结果队列/关键任务加【严重】标识便于现场检索。
                        string level = _criticalOnFull ? "【严重】" : "";
                        RateLimitedLog.ThrottledMessage("[CamWork-drop-" + _name + "] 队列满，丢最旧(含本次入队前 1 条)任务",
                            _logSink, level + "[CamWork-" + _name + "]" + _taskKind + "队列满，丢最旧任务（累计丢弃" + dropped + "条）", 5000);
                        continue;
                    }
                    // TryAdd 失败但 TryTake 无项可取：可能 worker 恰好排空，或被 CompleteAdding。
                    // 让出一次时间片后重试；若已停止入队，下一轮 TryAdd 会抛 InvalidOperationException 被捕获。
                    Thread.Yield();
                }
                // 极端高争用（32 次循环仍未入队）：明确计一次丢弃并告警，避免静默丢失。
                long droppedFinal = Interlocked.Increment(ref _droppedCount);
                string levelFinal = _criticalOnFull ? "【严重】" : "";
                RateLimitedLog.ThrottledMessage("[CamWork-dropfail-" + _name + "] 队列持续满/争用，任务未能入队",
                    _logSink, levelFinal + "[CamWork-" + _name + "]" + _taskKind + "队列持续满/争用，任务未能入队（累计丢弃" + droppedFinal + "条）", 5000);
            }
            catch (InvalidOperationException)
            {
                // ★fix②：CompleteAdding() 后 TryAdd 抛此异常；视为已释放。
                // ★D：仅置 _enqueueFailed（不复用 _disposed），保证 Dispose() 仍会 CompleteAdding+Join 回收 worker。
                _enqueueFailed = true;
            }
            catch
            {
                _enqueueFailed = true;
            }
        }

        private void WorkerLoop()
        {
            try
            {
                foreach (var work in _queue.GetConsumingEnumerable())
                {
                    try
                    {
                        work();
                    }
                    catch (Exception ex)
                    {
                        // 任务失败不留死角：限流日志（tag 含队列名=相机路号），5s 窗口内只报首条+累计，不刷屏。
                        RateLimitedLog.Throttled("[CamWork-" + _name + "] 任务失败", _logSink, ex, 5000);
                    }
                }
            }
            catch (Exception)
            {
                // GetConsumingEnumerable 在 CompleteAdding 后正常退出；忽略
            }
        }

        /// <summary>释放：停止入队、等 worker 排空（最多 2s）。幂等。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _enqueueFailed = true;   // 之后 Enqueue 一律忽略
            try { _queue.CompleteAdding(); } catch { }
            try { if (_worker.IsAlive) _worker.Join(2000); } catch { }
        }
    }
}
