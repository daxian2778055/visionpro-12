using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace WindowsFormsApplication1
{
    public sealed class CameraTriggerRecord
    {
        public readonly KeyValuePair<string, string> Payload;
        public readonly CommTriggerSource Source;
        /// <summary>★ 2026-09-13：触发登记时刻(UTC)，用于「命令成功却不回帧」的超时监测。</summary>
        public readonly DateTime TriggeredAtUtc;
        /// <summary>★第86轮：触发登记时的单调高精度时间戳（Stopwatch.GetTimestamp），
        /// 用于计算“拍照触发→出结果”端到端耗时；不受系统校时跳变影响。</summary>
        public readonly long TriggeredAtTimestamp;
        /// <summary>★第91轮 P1：是否来自界面“手动触发”按钮（而非 PLC/协议通讯触发）。
        /// 停止态下手动软触发用于调机，只做画面显示，不进入生产统计/IO/PLC 输出。</summary>
        public readonly bool IsManual;
        public CameraTriggerRecord(KeyValuePair<string, string> payload, CommTriggerSource source, bool isManual = false)
        {
            Payload = payload;
            Source = source;
            IsManual = isManual;
            TriggeredAtUtc = DateTime.UtcNow;
            TriggeredAtTimestamp = Stopwatch.GetTimestamp();
        }
    }

    // Serialize command submission, but never hold the frame-consumer lock inside the SDK.
    // A synchronous/early callback can consume the record before the command returns.
    public sealed class PendingCameraTriggers
    {
        private readonly object _sendLock = new object();
        private readonly object _sync = new object();
        private readonly LinkedList<CameraTriggerRecord> _pending = new LinkedList<CameraTriggerRecord>();
        private readonly int _capacity;
        public PendingCameraTriggers(int capacity = 3) { _capacity = capacity; }
        public bool HasPending { get { lock (_sync) return _pending.Count > 0; } }

        /// <summary>★第91轮 P1 / ★第92轮 P2-4：队首在途记录是否为界面手动触发。
        /// 必须只看队首：Take() 永远弹队首，若遍历整条队列找任意手动记录放行，
        /// 混合队列时会把队首非手动记录错当手动帧消费、并令原手动帧记录错位。</summary>
        public bool HasPendingManual()
        {
            lock (_sync)
            {
                return _pending.First != null && _pending.First.Value.IsManual;
            }
        }

        /// <summary>★第72轮：在途记录数快照。供上层在触发被拒时区分“队满（相机未回帧）”与“命令失败”。</summary>
        public int Count { get { lock (_sync) return _pending.Count; } }

        /// <summary>★第72轮：队列容量（只读）。</summary>
        public int Capacity { get { return _capacity; } }

        /// <summary>★ 2026-09-13：队首（最早一笔在途触发）已等待的毫秒数；无在途记录返回 -1。
        /// FIFO 下队首对应最早那笔触发，其超时可判定"命令成功但一直不回帧"。</summary>
        public double OldestAgeMs()
        {
            lock (_sync)
            {
                if (_pending.First == null) return -1;
                return (DateTime.UtcNow - _pending.First.Value.TriggeredAtUtc).TotalMilliseconds;
            }
        }

        public int Execute(CameraTriggerRecord record, Func<int> send)
        {
            lock (_sendLock)
            {
                LinkedListNode<CameraTriggerRecord> node;
                lock (_sync)
                {
                    // Never evict a record whose frame is still in flight.
                    if (_pending.Count >= _capacity) return -1;
                    node = _pending.AddLast(record);
                }
                bool succeeded = false;
                try
                {
                    int result = send();
                    succeeded = result == 0;
                    return result;
                }
                finally
                {
                    if (!succeeded)
                        lock (_sync)
                            if (node.List != null) _pending.Remove(node);
                }
            }
        }

        public CameraTriggerRecord Take()
        {
            lock (_sync)
            {
                if (_pending.First == null) return null;
                var record = _pending.First.Value;
                _pending.RemoveFirst();
                return record;
            }
        }

        public void Clear()
        {
            lock (_sendLock)
                lock (_sync) _pending.Clear();
        }
    }
}
