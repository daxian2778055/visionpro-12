using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsFormsApplication1.Core.Storage;

namespace WindowsFormsApplication1.Tests
{
    /// <summary>
    /// ★第90轮 P1-3：SaveDirectoryIndex 测试——验证存图目录索引替代每张图全目录扫描后，
    /// 仍保持“未满直接追加、满则淘汰最旧（按最后写入时间）、外部删除自动跳过/失效重扫”的语义。
    /// </summary>
    [TestClass]
    public class SaveDirectoryIndexTests
    {
        private string _dir;

        [TestInitialize]
        public void Setup()
        {
            _dir = Path.Combine(Path.GetTempPath(), "SaveDirectoryIndexTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); } catch { }
        }

        private string WriteFile(string name, DateTime lastWrite)
        {
            string path = Path.Combine(_dir, name);
            File.WriteAllText(path, "x");
            File.SetLastWriteTime(path, lastWrite);
            return path;
        }

        [TestMethod]
        public void 首次访问_惰性扫描已有文件_满额返回最旧文件()
        {
            DateTime now = new DateTime(2026, 12, 28, 12, 0, 0);
            string oldest = WriteFile("a.bmp", now.AddMinutes(-10));
            WriteFile("b.bmp", now.AddMinutes(-5));
            WriteFile("c.bmp", now);

            var index = new SaveDirectoryIndex();
            string victim = index.PickEvictionVictim(_dir, 3);

            Assert.AreEqual(oldest, victim, "3 个文件达到上限 3，应先淘汰最后写入时间最早的文件");
        }

        [TestMethod]
        public void 未达上限_不淘汰_写入后追加到队尾_达上限淘汰最早写入()
        {
            var index = new SaveDirectoryIndex();
            string f1 = Path.Combine(_dir, "1.bmp");
            string f2 = Path.Combine(_dir, "2.bmp");
            string f3 = Path.Combine(_dir, "3.bmp");

            Assert.IsNull(index.PickEvictionVictim(_dir, 2), "空目录未达上限不应淘汰");
            File.WriteAllText(f1, "1");
            index.NotifyWritten(_dir, f1, false);

            Assert.IsNull(index.PickEvictionVictim(_dir, 2), "1 个文件未达上限 2 不应淘汰");
            File.WriteAllText(f2, "2");
            index.NotifyWritten(_dir, f2, false);

            string victim = index.PickEvictionVictim(_dir, 2);
            Assert.AreEqual(f1, victim, "达到上限 2 后应淘汰最先写入的 1.bmp");
            File.Delete(victim);
            File.WriteAllText(f3, "3");
            index.NotifyWritten(_dir, f3, false);

            victim = index.PickEvictionVictim(_dir, 2);
            Assert.AreEqual(f2, victim, "上一轮删除并追加后，队头应轮到 2.bmp");
        }

        [TestMethod]
        public void 外部删除文件_跳过幽灵后剩余未达上限_不误删现有旧图()
        {
            DateTime now = new DateTime(2026, 12, 28, 12, 0, 0);
            string oldest = WriteFile("a.bmp", now.AddMinutes(-10));
            string second = WriteFile("b.bmp", now.AddMinutes(-5));

            var index = new SaveDirectoryIndex();
            Assert.IsNull(index.PickEvictionVictim(_dir, 5));   // 首次扫描建立索引（2 个文件）

            File.Delete(oldest);                               // 外部删掉最旧条目

            // ★第91轮：跳过幽灵后实际只剩 1 个文件 < 上限 2，不应误删仍在盘上的 b.bmp
            Assert.IsNull(index.PickEvictionVictim(_dir, 2),
                "外部只删掉 a.bmp 后实际文件数为 1，未达上限 2，不得误淘汰 b.bmp");
            // 上限降到 1 时 b.bmp 才是应淘汰的最旧图
            Assert.AreEqual(second, index.PickEvictionVictim(_dir, 1));
        }

        [TestMethod]
        public void 外部新增文件_目录修改时间变化触发重扫_超过上限仍能淘汰()
        {
            var index = new SaveDirectoryIndex();
            Assert.IsNull(index.PickEvictionVictim(_dir, 5), "空目录首次扫描");

            System.Threading.Thread.Sleep(30);   // 拉开目录修改时间，避免文件系统时钟粒度相同
            string external = WriteFile("external.bmp", DateTime.Now);

            // 不调用 Invalidate：索引应通过目录 LastWriteTime 变化感知外部拷贝并重扫
            Assert.AreEqual(external, index.PickEvictionVictim(_dir, 1),
                "外部拷入文件后目录已超上限 1，应重扫并淘汰该外部旧图");
        }

        [TestMethod]
        public void 非法路径_Invalidate与查询均不抛异常()
        {
            var index = new SaveDirectoryIndex();
            index.Invalidate(null);
            index.Invalidate("");
            index.Invalidate("bad\0path\\with:illegal");
            Assert.IsNull(index.PickEvictionVictim("bad\0path\\with:illegal", 1));
            index.NotifyWritten("bad\0path", "bad\0path\\x.bmp", false);
        }

        [TestMethod]
        public void 无限存图模式写入_索引失效_下次有限模式重扫磁盘()
        {
            DateTime now = new DateTime(2026, 12, 28, 12, 0, 0);
            WriteFile("a.bmp", now.AddMinutes(-10));
            WriteFile("b.bmp", now.AddMinutes(-5));

            var index = new SaveDirectoryIndex();
            // 先建立有限模式基线（2 个文件）
            Assert.IsNull(index.PickEvictionVictim(_dir, 5));

            // 无限模式写入第 3 个文件：不维持文件名列表，只标记需重扫
            string c = WriteFile("c.bmp", now.AddMinutes(-1));
            index.NotifyWritten(_dir, c, true);

            // 恢复有限模式上限 5：重扫磁盘应看到 3 个文件，未达上限不淘汰
            Assert.IsNull(index.PickEvictionVictim(_dir, 5));
            // 上限 3 时应淘汰最旧的 a.bmp
            Assert.AreEqual(Path.Combine(_dir, "a.bmp"), index.PickEvictionVictim(_dir, 3));
        }

        [TestMethod]
        public void 失效后重扫磁盘_包含外部新增文件()
        {
            var index = new SaveDirectoryIndex();
            Assert.IsNull(index.PickEvictionVictim(_dir, 1), "空目录不应淘汰");

            string external = WriteFile("external.bmp", DateTime.Now);
            index.Invalidate(_dir);

            Assert.AreEqual(external, index.PickEvictionVictim(_dir, 1), "失效重扫后应看到外部新增文件并作为最旧淘汰");
        }
    }
}
