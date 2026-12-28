using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsFormsApplication1.Core.Threading;

namespace WindowsFormsApplication1.Tests
{
    /// <summary>
    /// ★第91轮：可重触发单稳态 IO 脉冲控制器测试——验证保持期内同极性续期不拉低、
    /// 极性切换先断后通、超时自动拉低、复位立即断开、过期执行代次触发被忽略。
    /// </summary>
    [TestClass]
    public class RetriggerableIoPulseTests
    {
        private sealed class Recorder
        {
            public readonly List<string> Events = new List<string>();
            public readonly ManualResetEventSlim OkHigh = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim OkLow = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim NgHigh = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim NgLow = new ManualResetEventSlim(false);

            public void SetOk(bool high)
            {
                lock (Events) Events.Add(high ? "OK_HIGH" : "OK_LOW");
                if (high) OkHigh.Set(); else OkLow.Set();
            }

            public void SetNg(bool high)
            {
                lock (Events) Events.Add(high ? "NG_HIGH" : "NG_LOW");
                if (high) NgHigh.Set(); else NgLow.Set();
            }

            public string[] Snapshot()
            {
                lock (Events) return Events.ToArray();
            }
        }

        [TestMethod]
        public void Trigger_OneShot_AutoLowersAfterHold()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t1", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 120, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000), "应拉高 OK 输出");
                Assert.IsTrue(rec.OkLow.Wait(1500), "保持时间到应自动拉低");
                CollectionAssert.AreEqual(new[] { "OK_HIGH", "OK_LOW" }, rec.Snapshot());
            }
        }

        [TestMethod]
        public void Trigger_SameLineDuringHold_ExtendsWithoutLowGap()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t2", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 300, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000));
                Thread.Sleep(100);
                // 保持期内再次 OK：应只续期，不产生低电平，也不重复拉高
                Assert.IsTrue(pulse.Trigger(true, 300, epoch));
                Thread.Sleep(220); // 距首次触发 320ms（已超过首次 300ms 截止），但距二次触发仅 220ms
                CollectionAssert.AreEqual(new[] { "OK_HIGH" }, rec.Snapshot(), "续期期间不得拉低或重复写高");
                Assert.IsTrue(rec.OkLow.Wait(1500), "二次续期到期后应拉低");
                CollectionAssert.AreEqual(new[] { "OK_HIGH", "OK_LOW" }, rec.Snapshot());
            }
        }

        [TestMethod]
        public void Trigger_PolaritySwitch_LowersOldBeforeRaisingNew()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t3", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 5000, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000));
                Assert.IsTrue(pulse.Trigger(false, 120, epoch));
                Assert.IsTrue(rec.NgHigh.Wait(1000), "OK 保持期内收到 NG 应立即切换");
                Assert.IsTrue(rec.NgLow.Wait(1500), "NG 保持到期应拉低");
                var events = rec.Snapshot();
                Assert.AreEqual("OK_HIGH", events[0]);
                Assert.AreEqual("OK_LOW", events[1], "必须先拉低旧线");
                Assert.AreEqual("NG_HIGH", events[2], "再拉高新线，OK/NG 不得同时为高");
                Assert.AreEqual("NG_LOW", events[3]);
            }
        }

        [TestMethod]
        public void RequestReset_LowersImmediatelyEvenDuringLongHold()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t4", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 5000, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000));
                pulse.RequestReset();
                Assert.IsTrue(pulse.WaitForOutputsOff(1000), "复位应快速拉低输出线");
                var events = rec.Snapshot();
                Assert.AreEqual("OK_HIGH", events[0]);
                Assert.AreEqual("OK_LOW", events[1]);
                // 复位会强制写两路断态，确保输出标志和物理线都回到断态
                Assert.IsTrue(Array.IndexOf(events, "NG_LOW") >= 2);
                Assert.AreEqual(1, Array.FindAll(events, e => e == "OK_HIGH").Length);
            }
        }

        [TestMethod]
        public void Trigger_StaleEpoch_IsIgnored()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t5", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 120, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000));

                int newEpoch = 2;
                Volatile.Write(ref epoch, newEpoch);
                Assert.IsFalse(pulse.Trigger(true, 120, 1), "旧代次触发必须被拒绝");

                pulse.RequestReset();
                Assert.IsTrue(pulse.WaitForOutputsOff(1000));
                int before = rec.Snapshot().Length;
                Thread.Sleep(150);
                Assert.AreEqual(before, rec.Snapshot().Length, "复位后不得再出现脉冲输出");
            }
        }
    }
}
