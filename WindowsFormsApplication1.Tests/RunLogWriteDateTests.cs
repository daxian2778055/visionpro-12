using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsFormsApplication1.Core.Logging;

namespace WindowsFormsApplication1.Tests
{
    /// <summary>
    /// RunLog.WriteDate / WriteDate1 / CreateCsvPath 端到端行为。
    /// 覆盖 ★功能⑥（编码不符不删行）、功能⑧（新一天整表原子追加无空行）、
    /// ★复盘P1-2（编码不符新一天走字节级追加，历史字节不动）、P2-4（5 秒限流日志）、
    /// 性能#3（序号单槽缓存命中/失效回退）、第26轮#20（方案切换追加表头分界）。
    ///
    /// ★第60轮：统计根目录改由 RunLog.Root 决定（现场默认仍 E:\，生产代码不再写死）。
    /// 本类 Setup 把 Root 指向系统临时目录下的 GUID 子目录 —— 有无 E 盘都能真跑
    /// （CI 托管 runner 不再 Inconclusive），且绝不触碰现场真实统计文件。
    /// 每个用例用 GUID 隔离子目录，Cleanup 整目录删除。
    /// </summary>
    [TestClass]
    public class RunLogWriteDateTests
    {
        private string _p22;
        private string _monthCsv;
        private string _prodRoot;
        private string _dayRoot;
        private string _tempRoot;
        private RunLog _log;
        private CapturingLogger _cap;

        /// <summary>进程内日志捕获器：替换 LogManager.Default，断言限流/表头日志。</summary>
        private sealed class CapturingLogger : ILogger
        {
            public readonly List<string> Messages = new List<string>();

            public void Write(string message)
            {
                lock (Messages) Messages.Add(message ?? "");
            }

            public void Write(string category, string message)
            {
                Write(category + ":" + message);
            }

            public void WriteCritical(string message) { Write(message); }
            public bool Flush(TimeSpan timeout) { return true; }
            public void Shutdown(TimeSpan timeout) { }
            public int DroppedCount { get { return 0; } }

            public int CountOf(string fragment)
            {
                lock (Messages)
                {
                    int n = 0;
                    foreach (string m in Messages)
                        if (m.Contains(fragment)) n++;
                    return n;
                }
            }
        }

        private static string Today() { return DateTime.Now.ToString("m"); }

        /// <summary>一个必定不等于今天的"其它月份"，用于构造跨天/跨月行。</summary>
        private static string OtherMonth() { return Today() == "1月" ? "2月" : "1月"; }

        [TestInitialize]
        public void Setup()
        {
            // ★第60轮：统计根指到系统临时目录 —— 不依赖 E 盘（CI 也能真跑），不碰现场真实目录
            _tempRoot = Path.Combine(Path.GetTempPath(), "vp12t_" + Guid.NewGuid().ToString("N"));
            RunLog.Root = _tempRoot;

            _p22 = "vp12t_" + Guid.NewGuid().ToString("N");
            string year = DateTime.Now.Year.ToString();
            string month = DateTime.Now.ToString("Y");   // 与生产代码同口径："2026年9月"
            string day = DateTime.Now.ToString("m");     // 与生产代码同口径："9月"

            _prodRoot = Path.Combine(_tempRoot, "生产统计", _p22);
            _dayRoot = Path.Combine(_tempRoot, "每日统计", _p22);
            _monthCsv = Path.Combine(_prodRoot, year, month + ".csv");
            string dayCsv = Path.Combine(_dayRoot, year, month, day + ".csv");
            Directory.CreateDirectory(Path.GetDirectoryName(_monthCsv));
            Directory.CreateDirectory(Path.GetDirectoryName(dayCsv));
            DayCsv = dayCsv;

            _cap = new CapturingLogger();
            LogManager.Initialize(_cap);
            _log = new RunLog();
        }

        private string DayCsv { get; set; }

        [TestCleanup]
        public void Cleanup()
        {
            try { LogManager.Initialize(null); } catch { }   // 恢复默认（惰性）日志器
            try { RunLog.Root = PathLayout.DefaultStatisticsRoot; } catch { }   // 恢复默认统计根，防污染后续用例
            try { if (Directory.Exists(_tempRoot)) Directory.Delete(_tempRoot, true); } catch { }
        }

        // ---------- 功能⑧：新一天首条 → 整表原子追加，无空行 ----------

        [TestMethod]
        public void 功能8_新一天首条_整行原子追加且无空行()
        {
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                OtherMonth() + ",100,60,40,AA,0.6"
            }, Encoding.Default);

            _log.WriteDate(1, 1, _p22);

            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            Assert.AreEqual(3, lines.Length, "只追加一行，不得插入空行（修复前恒拼 \\r\\n 前缀会多出空行）");
            Assert.AreEqual(OtherMonth() + ",100,60,40,AA,0.6", lines[1], "历史行必须原样保留");

            string[] f = lines[2].Split(',');
            Assert.AreEqual(Today(), f[0]);
            Assert.AreEqual("2", f[1], "总量 = okss + ng1");
            Assert.AreEqual("1", f[2]);
            Assert.AreEqual("1", f[3]);
            Assert.AreEqual("mode", f[4], "首条记录型号字段以 mode 起拼");
        }

        // ---------- 功能⑥：编码不符 → 当日累计行原样保留（修复前会写成空串=删行丢数） ----------

        [TestMethod]
        public void 功能6_编码不符时当日累计行原样保留不删行()
        {
            string junk = new string('?', 21);   // 单行 >20 个 '?' → 判定编码不符
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                junk + ",0,0,0,0,0",
                Today() + ",10,6,4,AA,0.6"
            }, Encoding.Default);

            _log.WriteDate(1, 1, _p22);

            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            Assert.AreEqual(3, lines.Length, "编码不符时不改写文件");
            Assert.AreEqual(Today() + ",10,6,4,AA,0.6", lines[2],
                "★功能⑥：当日累计行必须原样保留（修复前被写成 string.Empty = 删行丢数振荡）");
        }

        // ---------- 复盘P2-4：跳过路径必须留痕，且 5 秒限流不刷屏 ----------

        [TestMethod]
        public void P24_编码不符跳过_5秒窗口内只记一条限流日志()
        {
            string junk = new string('?', 21);
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                junk + ",0,0,0,0,0",
                Today() + ",10,6,4,AA,0.6"
            }, Encoding.Default);

            _log.WriteDate(1, 1, _p22);
            _log.WriteDate(1, 1, _p22);
            _log.WriteDate(1, 1, _p22);

            Assert.AreEqual(1, _cap.CountOf("编码不符"),
                "★P2-4：同窗口多次跳过只允许一条限流日志（同时验证限流初值 0 修复后首跳必触发）");

            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            Assert.AreEqual(Today() + ",10,6,4,AA,0.6", lines[2]);
        }

        // ---------- 复盘P1-2：编码不符 + 新一天 → 字节级追加，历史字节不动 ----------

        [TestMethod]
        public void P12_编码不符新一天_字节级追加且历史字节不动()
        {
            string junk = new string('?', 21);
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                junk + ",0,0,0,0,0",
                OtherMonth() + ",88,50,38,BB,0.5"
            }, Encoding.Default);
            byte[] before = File.ReadAllBytes(_monthCsv);

            _log.WriteDate(1, 1, _p22);

            byte[] after = File.ReadAllBytes(_monthCsv);
            Assert.IsTrue(after.Length > before.Length, "应追加今日新行");

            byte[] head = new byte[before.Length];
            Array.Copy(after, head, before.Length);
            CollectionAssert.AreEqual(before, head,
                "★复盘P1-2：历史字节必须逐字节不变（有损解码结果绝不允许整表重写固化）");

            string tail = Encoding.Default.GetString(after, before.Length, after.Length - before.Length);
            Assert.IsFalse(tail.StartsWith("\r\n"), "追加不得再插入空行（功能⑧收尾口径）");
            StringAssert.StartsWith(tail, Today() + ",2,1,1,mode,", "新行应为今日行");
        }

        // ---------- 编码判定缓存：外部改写文件后必须失效重算，不得拿旧判定覆盖历史数据 ----------

        [TestMethod]
        public void 编码缓存_外部改成编码不符后_下次写入必须重新判定并跳过()
        {
            // 第一次：正常文件 → 写入成功并缓存 mismatch=false
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                Today() + ",10,6,4,AA,0.6"
            }, Encoding.Default);
            _log.WriteDate(1, 0, _p22);

            // 外部（其它进程/人工）把文件改成含 >20 个 '?' 的编码不符行 → 长度/mtime 变化
            string junk = new string('?', 21);
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                junk + ",0,0,0,0,0",
                Today() + ",10,6,4,AA,0.6"
            }, Encoding.Default);

            // 第二次：缓存必须失效、重新算出 mismatch=true → 本次不改写当日累计行
            _log.WriteDate(1, 0, _p22);

            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            Assert.AreEqual(3, lines.Length);
            Assert.AreEqual(Today() + ",10,6,4,AA,0.6", lines[2],
                "★外部改写后编码缓存必须失效重算，否则会用旧判定整表重写、把有损解码固化进历史行");
        }

        // ---------- 月文件读缓存（借鉴正泰版 R13）：命中累加正确、外部改写后失效 ----------

        [TestMethod]
        public void 月文件读缓存_连续写入正确累加_外部改写后必须失效重读()
        {
            File.WriteAllLines(_monthCsv, new[] { "日期,总量,OK,NG,型号,合格率" }, Encoding.Default);

            // 两次写入：第二次应命中读缓存、在缓存副本上累加，而不是用陈旧内容
            _log.WriteDate(1, 0, _p22);
            _log.WriteDate(0, 1, _p22);
            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            string[] f = lines[lines.Length - 1].Split(',');
            Assert.AreEqual("2", f[1], "总量 = 2");
            Assert.AreEqual("1", f[2], "OK = 1");
            Assert.AreEqual("1", f[3], "NG = 1");
            Assert.IsTrue(File.Exists(_monthCsv + ".bak"), "原子替换应留 .bak 备份");

            // 外部把当日累计改成 100/60/40 → 缓存的 (长度,mtime) 失配，必须重读而非从 1/1 继续
            File.WriteAllLines(_monthCsv, new[]
            {
                "日期,总量,OK,NG,型号,合格率",
                Today() + ",100,60,40,AA,0.6"
            }, Encoding.Default);
            _log.WriteDate(1, 0, _p22);

            lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            f = lines[lines.Length - 1].Split(',');
            Assert.AreEqual("61", f[2], "读缓存必须在外部改写后失效：OK 应从 60 变 61，而不是从缓存的 1 变 2");
            Assert.AreEqual("40", f[3], "NG 应保持外部的 40");
        }

        // ---------- 功能⑧上限语义：≥35 非空行且非今日 → 滚掉最旧数据行 + 写入当日首条 ----------

        [TestMethod]
        public void 功能8_超过35行且非今日_滚掉最旧行并写入当日首条()
        {
            var rows = new List<string>();
            rows.Add("日期,总量,OK,NG,型号,合格率");
            for (int i = 0; i < 33; i++)
                rows.Add((i + 1) + "日,10,5,5,X,0.5");
            rows.Add(OtherMonth() + ",88,50,38,BB,0.5");   // 非空行合计 35 → 不再满足 <35
            File.WriteAllLines(_monthCsv, rows, Encoding.Default);

            _log.WriteDate(1, 1, _p22);

            string[] lines = File.ReadAllLines(_monthCsv, Encoding.Default);
            Assert.AreEqual(35, lines.Length, "行数不变（整体原子重写、滚动淘汰）");
            // ★修复（全代码复审）：原实现把末行清空、当日首条从未写入（每日首个 OK/NG 永久丢失）。
            //   现应为"滚掉最旧一条数据行 + 末尾写入今日首条"。
            StringAssert.StartsWith(lines[lines.Length - 1], Today() + ",2,1,1,mode,",
                "≥35 非空行且非今日 → 当日首条必须写入，不得丢弃");
            StringAssert.StartsWith(lines[1], "2日,", "最旧一条数据行被滚动淘汰");
        }

        // ---------- 性能#3：序号单槽缓存命中连续，外部追加后正确失效回退全量 ----------

        [TestMethod]
        public void 性能3_WriteDate1序号连续_外部追加后回退全量重算()
        {
            File.WriteAllLines(DayCsv, new[] { "序号,日期,检测结果" }, Encoding.Default);

            _log.WriteDate1("AAA", _p22, 1);
            _log.WriteDate1("BBB", _p22, 0);

            string[] lines = File.ReadAllLines(DayCsv, Encoding.Default);
            Assert.AreEqual(3, lines.Length);
            StringAssert.StartsWith(lines[1], "1,", "首条从 1 起（表头视为 0）");
            StringAssert.EndsWith(lines[1], ",OK");
            StringAssert.StartsWith(lines[2], "2,", "第二条命中缓存 → 序号连续");
            StringAssert.EndsWith(lines[2], ",NG");

            // 外部（其它进程/人工）追加一行 → (路径,长度,mtime) 三元组失配 → 必须回退全量读
            File.AppendAllText(DayCsv, "55,2026-01-01T00:00:00,EXT,OK" + Environment.NewLine, Encoding.Default);
            _log.WriteDate1("CCC", _p22, 1);

            lines = File.ReadAllLines(DayCsv, Encoding.Default);
            Assert.AreEqual(5, lines.Length);
            StringAssert.StartsWith(lines[4], "56,",
                "★性能#3：外部追加后缓存必须失效，序号接外部的 55 → 56（而不是继续 3）");
        }

        // ---------- 第26轮#20：方案切换后追加新表头作分界 ----------

        [TestMethod]
        public void 方案切换_CreateCsvPath追加新表头作分界并记日志()
        {
            _log.CreateCsvPath(_p22, "方案A");
            Assert.IsTrue(File.Exists(DayCsv), "首次调用应创建当日明细文件");
            string[] l1 = File.ReadAllLines(DayCsv, Encoding.Default);
            Assert.AreEqual("序号,日期,方案A结果", l1[0]);

            _log.CreateCsvPath(_p22, "方案B");

            string[] l2 = File.ReadAllLines(DayCsv, Encoding.Default);
            Assert.AreEqual(3, l2.Length, "应为：旧表头 + 空行 + 新表头");
            Assert.AreEqual("", l2[1]);
            Assert.AreEqual("序号,日期,方案B结果", l2[2], "新表头落在文件末尾作分界");
            Assert.AreEqual(1, _cap.CountOf("列头与当前方案不一致"), "表头分界必须留痕");
        }
    }
}
