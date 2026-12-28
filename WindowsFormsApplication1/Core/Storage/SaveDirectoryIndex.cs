using System;
using System.Collections.Generic;
using System.IO;

namespace WindowsFormsApplication1.Core.Storage
{
    /// <summary>
    /// ★第90轮 P1-3：存图目录内存索引（替换每张图的全目录枚举 + 逐文件取时间）。
    ///
    /// 背景：原存图热路径对目标目录做两次全量 IO——
    ///   1) 每次保存前 <c>DirectoryInfo.GetFileSystemInfos().Length</c> 数文件；
    ///   2) 达到上限后 <c>Directory.GetFileSystemEntries</c> + 逐文件 <c>GetLastWriteTime</c> 找最旧图。
    /// 目录内文件越多耗时越长（线性增长），高帧率连续存图时磁盘 IO 与 CPU 都被拖高。
    ///
    /// 设计：每个目录首次使用时惰性扫描一次（按最后写入时间升序入队），之后每写一张只在队尾追加，
    /// 达到上限时从队头取最旧文件淘汰；外部删除的文件用 <see cref="File.Exists"/> 跳过，
    /// 保存异常或无限存图模式下标记失效，下次访问重扫一次，保证计数与磁盘最终一致。
    /// 线程安全：目录级锁串行同一目录的操作；不同目录互不阻塞。
    /// 纯 BCL 实现（无 Cognex 依赖），可被单元测试直接覆盖。
    /// </summary>
    public sealed class SaveDirectoryIndex
    {
        private sealed class DirState
        {
            public readonly object Sync = new object();
            public readonly Queue<string> Files = new Queue<string>();
            public bool Scanned;
            public bool NeedsRescan;
        }

        private readonly Dictionary<string, DirState> _states =
            new Dictionary<string, DirState>(StringComparer.OrdinalIgnoreCase);
        private readonly object _mapLock = new object();

        /// <summary>规范化目录路径作为缓存键：转绝对路径并去掉末尾分隔符（盘根如 "C:\" 保留）。</summary>
        private static string Normalize(string directory)
        {
            string full = Path.GetFullPath(directory);
            while (full.Length > 3
                && (full.EndsWith("\\", StringComparison.Ordinal) || full.EndsWith("/", StringComparison.Ordinal)))
            {
                full = full.Substring(0, full.Length - 1);
            }
            return full;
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
                for (int i = 0; i < list.Count; i++) state.Files.Enqueue(list[i].Value);
            }
            state.Scanned = true;
            state.NeedsRescan = false;
        }

        /// <summary>
        /// 判断本次写入是否需要先删除最旧图：目录内文件数已达上限（或超过）时返回最旧文件路径，
        /// 否则返回 null。已被外部删除的条目会被跳过并顺手清出队列。
        /// 调用方负责删除返回的文件；删除失败需调用 <see cref="Invalidate"/> 让索引下次重扫。
        /// </summary>
        public string PickEvictionVictim(string directory, int maxFileCount)
        {
            if (string.IsNullOrEmpty(directory)) return null;
            string key = Normalize(directory);
            DirState state = GetState(key);
            lock (state.Sync)
            {
                EnsureScannedLocked(state, key);
                if (state.Files.Count < maxFileCount) return null;
                while (state.Files.Count > 0)
                {
                    string candidate = state.Files.Dequeue();
                    if (File.Exists(candidate)) return candidate;
                }
                return null;
            }
        }

        /// <summary>
        /// 记录刚写入成功的文件：有限存图模式追加到队尾；无限存图模式清空列表并标记失效，
        /// 避免文件名列表随无限存图无界增长（恢复上限淘汰时重扫一次即可拿回准确计数与顺序）。
        /// </summary>
        public void NotifyWritten(string directory, string fullPath, bool unlimited)
        {
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(fullPath)) return;
            string key = Normalize(directory);
            DirState state = GetState(key);
            lock (state.Sync)
            {
                if (unlimited)
                {
                    state.Files.Clear();
                    state.Scanned = false;
                    state.NeedsRescan = true;
                    return;
                }
                if (!state.Scanned || state.NeedsRescan)
                {
                    state.Files.Clear();
                    state.NeedsRescan = true;
                    return;
                }
                state.Files.Enqueue(fullPath);
            }
        }

        /// <summary>标记目录索引失效（写盘异常/删除失败/外部改动后），下次访问重新扫描。</summary>
        public void Invalidate(string directory)
        {
            if (string.IsNullOrEmpty(directory)) return;
            string key = Normalize(directory);
            DirState state = GetState(key);
            lock (state.Sync)
            {
                state.Files.Clear();
                state.Scanned = false;
                state.NeedsRescan = true;
            }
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
