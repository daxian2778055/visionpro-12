using System;
using System.Collections.Generic;
using System.IO;

namespace WindowsFormsApplication1.Core.Storage
{
    /// <summary>
    /// ★第90轮 P1-3 / ★第91轮修正：存图目录内存索引（替换每张图的全目录枚举 + 逐文件取时间）。
    ///
    /// 背景：原存图热路径对目标目录做两次全量 IO：
    ///   1) 每次保存前 <c>DirectoryInfo.GetFileSystemInfos().Length</c> 数文件；
    ///   2) 达到上限后 <c>Directory.GetFileSystemEntries</c> + 逐文件 <c>GetLastWriteTime</c> 找最旧图。
    ///
    /// 设计：每个目录首次使用时惰性扫描一次（按最后写入时间升序入队 + 去重集合），
    /// 之后每写一张只在队尾追加，达到上限时从队头淘汰；每次访问读取一次目录修改时间（单次元数据读取），
    /// 外部程序往目录拷入/删除文件时会触发惰性重扫；保存异常或无限存图模式下标记失效，下次访问重扫。
    /// 所有公共方法对非法/超长路径均保证不抛异常（记录告警由调用方继续走 NoteSaveImageFailure）。
    /// 线程安全：目录级锁串行同一目录的操作；不同目录互不阻塞。
    /// </summary>
    public sealed class SaveDirectoryIndex
    {
        private sealed class DirState
        {
            public readonly object Sync = new object();
            public readonly Queue<string> Files = new Queue<string>();
            public readonly HashSet<string> Known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public bool Scanned;
            public bool NeedsRescan;
            /// <summary>上次扫描/本次软件读写后的目录修改时间（UTC），用于感知外部增删文件。</summary>
            public DateTime LastWriteTimeUtc;
        }

        private readonly Dictionary<string, DirState> _states =
            new Dictionary<string, DirState>(StringComparer.OrdinalIgnoreCase);
        private readonly object _mapLock = new object();

        /// <summary>规范化目录路径作为缓存键：转绝对路径并去掉末尾分隔符（盘根如 "C:\" 保留）。
        /// 非法/超长路径返回 false，绝不抛异常。</summary>
        private static bool TryNormalize(string directory, out string key)
        {
            key = null;
            if (string.IsNullOrEmpty(directory)) return false;
            try
            {
                string full = Path.GetFullPath(directory);
                while (full.Length > 3
                    && (full.EndsWith("\\", StringComparison.Ordinal) || full.EndsWith("/", StringComparison.Ordinal)))
                {
                    full = full.Substring(0, full.Length - 1);
                }
                key = full;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static DateTime GetDirectoryWriteTimeUtcSafe(string key)
        {
            try
            {
                return Directory.Exists(key) ? Directory.GetLastWriteTimeUtc(key) : DateTime.MinValue;
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private DirState GetState(string key)
        {
            lock (_mapLock)
            {
                DirState state;
                if (!_states.TryGetValue(key, out state))
                {
                    state = new DirState();
                    _states[key] = state;
                }
                return state;
            }
        }

        /// <summary>首次/失效后扫描目录一次：只收文件，按 LastWriteTime 升序排（最旧在队头）。</summary>
        private static void EnsureScannedLocked(DirState state, string key)
        {
            if (state.Scanned && !state.NeedsRescan) return;
            state.Files.Clear();
            state.Known.Clear();
            if (Directory.Exists(key))
            {
                string[] files = Directory.GetFiles(key);
                var list = new List<KeyValuePair<DateTime, string>>(files.Length);
                for (int i = 0; i < files.Length; i++)
                {
                    DateTime written;
                    try { written = File.GetLastWriteTime(files[i]); }
                    catch { written = DateTime.MinValue; }
                    list.Add(new KeyValuePair<DateTime, string>(written, files[i]));
                }
                // 最旧在前；同一时间戳的相对顺序不影响淘汰语义
                list.Sort((a, b) => a.Key.CompareTo(b.Key));
                for (int i = 0; i < list.Count; i++)
                {
                    if (state.Known.Add(list[i].Value)) state.Files.Enqueue(list[i].Value);
                }
            }
            state.Scanned = true;
            state.NeedsRescan = false;
            state.LastWriteTimeUtc = GetDirectoryWriteTimeUtcSafe(key);
        }

        /// <summary>
        /// 判断本次写入是否需要先删除最旧图：先跳过队列头部已被外部删除的幽灵条目，
        /// 再按剩余真实条目数判断是否达到上限；未达上限返回 null（不再误删仍在盘上的旧图）。
        /// 调用方负责删除返回的文件；删除失败时只记日志并调用 <see cref="Invalidate"/> 让索引下次重扫。
        /// </summary>
        public string PickEvictionVictim(string directory, int maxFileCount)
        {
            string key;
            if (!TryNormalize(directory, out key)) return null;
            DirState state = GetState(key);
            lock (state.Sync)
            {
                // 每次访问只读一次目录修改时间（廉价元数据）：外部拷贝/删除文件后触发重扫，
                // 避免索引计数偏小导致目录无限超过上限或只删软件新图。
                DateTime currentTime = GetDirectoryWriteTimeUtcSafe(key);
                if (state.Scanned && !state.NeedsRescan && currentTime != state.LastWriteTimeUtc)
                    state.NeedsRescan = true;
                try
                {
                    EnsureScannedLocked(state, key);
                }
                catch
                {
                    // 目录枚举异常（权限/IO）：保持未扫描状态，本次不淘汰，交给调用方写盘路径按失败处理。
                    state.Scanned = false;
                    state.NeedsRescan = true;
                    state.Files.Clear();
                    state.Known.Clear();
                    return null;
                }
                // 跳过队头已不存在的幽灵条目
                while (state.Files.Count > 0)
                {
                    string head = state.Files.Peek();
                    if (File.Exists(head)) break;
                    state.Files.Dequeue();
                    state.Known.Remove(head);
                }
                if (state.Files.Count < maxFileCount) return null;
                string victim = state.Files.Dequeue();
                state.Known.Remove(victim);
                return victim;
            }
        }

        /// <summary>
        /// 记录刚写入成功的文件：有限存图模式判重后追加到队尾；无限存图模式清空列表并标记失效，
        /// 避免文件名列表随无限存图无界增长（恢复上限淘汰时重扫一次即可拿回准确计数与顺序）。
        /// </summary>
        public void NotifyWritten(string directory, string fullPath, bool unlimited)
        {
            if (string.IsNullOrEmpty(fullPath)) return;
            string key;
            if (!TryNormalize(directory, out key)) return;
            DirState state = GetState(key);
            lock (state.Sync)
            {
                if (unlimited)
                {
                    state.Files.Clear();
                    state.Known.Clear();
                    state.Scanned = false;
                    state.NeedsRescan = true;
                    state.LastWriteTimeUtc = GetDirectoryWriteTimeUtcSafe(key);
                    return;
                }
                if (!state.Scanned || state.NeedsRescan)
                {
                    state.Files.Clear();
                    state.Known.Clear();
                    state.NeedsRescan = true;
                    return;
                }
                if (state.Known.Add(fullPath))
                    state.Files.Enqueue(fullPath);
                state.LastWriteTimeUtc = GetDirectoryWriteTimeUtcSafe(key);
            }
        }

        /// <summary>标记目录索引失效（写盘异常/删除失败/外部改动后），下次访问重新扫描。保证绝不抛异常。</summary>
        public void Invalidate(string directory)
        {
            try
            {
                string key;
                if (!TryNormalize(directory, out key)) return;
                DirState state = GetState(key);
                lock (state.Sync)
                {
                    state.Files.Clear();
                    state.Known.Clear();
                    state.Scanned = false;
                    state.NeedsRescan = true;
                }
            }
            catch { }
        }

        /// <summary>清空全部目录索引（跨日/重新初始化时调用）。</summary>
        public void Clear()
        {
            lock (_mapLock)
            {
                _states.Clear();
            }
        }
    }
}
