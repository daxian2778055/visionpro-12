using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsFormsApplication1.Core.Threading;

namespace WindowsFormsApplication1.Tests
{
    /// <summary>
    /// ★第91轮/第92轮：可重触发单稳态 IO 脉冲控制器测试——验证保持期内同极性续期不拉低、
    /// 极性切换先断后通、超时自动拉低、复位立即断开、过期执行代次触发被忽略、
    /// 预延时可被复位取消、写高/写低失败不假记账并重试。
    /// </summary>
    [TestClass]
    public class RetriggerableIoPulseTests
    {
        private sealed class Recorder
        {
            public readonly List<string> Events = new List<string>();
            public readonly ManualResetEventSlim OkHigh = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim OkHighSucceeded = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim OkLow = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim NgHigh = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim NgHighSucceeded = new ManualResetEventSlim(false);
            public readonly ManualResetEventSlim NgLow = new ManualResetEventSlim(false);
            public volatile bool OkHighReturns = true;
            public volatile bool OkLowReturns = true;
            public volatile bool NgHighReturns = true;
            public volatile bool NgLowReturns = true;

            public bool SetOk(bool high)
            {
                lock (Events) Events.Add(high ? "OK_HIGH" : "OK_LOW");
                if (high)
                {
                    OkHigh.Set();
                    if (OkHighReturns) OkHighSucceeded.Set();
                    return OkHighReturns;
                }
                OkLow.Set();
                return OkLowReturns;
            }

            public bool SetNg(bool high)
            {
                lock (Events) Events.Add(high ? "NG_HIGH" : "NG_LOW");
                if (high)
                {
                    NgHigh.Set();
                    if (NgHighReturns) NgHighSucceeded.Set();
                    return NgHighReturns;
                }
                NgLow.Set();
                return NgLowReturns;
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
                Assert.IsTrue(pulse.Trigger(true, 120, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000), "应拉高 OK 输出");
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
                Assert.IsTrue(pulse.Trigger(true, 300, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));
                Thread.Sleep(100);
                // 保持期内再次 OK：应只续期，不产生低电平，也不重复拉高
                Assert.IsTrue(pulse.Trigger(true, 300, 0, epoch));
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
                Assert.IsTrue(pulse.Trigger(true, 5000, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));
                Assert.IsTrue(pulse.Trigger(false, 120, 0, epoch));
                Assert.IsTrue(rec.NgHighSucceeded.Wait(1000), "OK 保持期内收到 NG 应立即切换");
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
                Assert.IsTrue(pulse.Trigger(true, 5000, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));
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
                Assert.IsTrue(pulse.Trigger(true, 120, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));

                int newEpoch = 2;
                Volatile.Write(ref epoch, newEpoch);
                Assert.IsFalse(pulse.Trigger(true, 120, 0, 1), "旧代次触发必须被拒绝");

                pulse.RequestReset();
                Assert.IsTrue(pulse.WaitForOutputsOff(1000));
                int before = rec.Snapshot().Length;
                Thread.Sleep(150);
                Assert.AreEqual(before, rec.Snapshot().Length, "复位后不得再出现脉冲输出");
            }
        }

        [TestMethod]
        public void PreDelay_CancelledByReset_NoHighGlitch()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t6", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 500, 400, epoch));
                Thread.Sleep(100);
                Assert.IsFalse(rec.OkHigh.Wait(0), "预延时期间不应提前拉高");

                pulse.RequestReset();
                Assert.IsTrue(pulse.WaitForOutputsOff(1000), "复位应立即取消预延时并保持断态");
                Thread.Sleep(450);
                Assert.IsFalse(rec.OkHigh.Wait(0), "复位后不得再出现预延时拉高毛刺");
            }
        }

        [TestMethod]
        public void HighWriteFailure_RetriesOnNextTrigger()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t7", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                rec.OkHighReturns = false;
                Assert.IsTrue(pulse.Trigger(true, 1000, 0, epoch));
                Assert.IsTrue(rec.OkHigh.Wait(1000), "应尝试写高");
                Assert.IsFalse(rec.OkHighSucceeded.Wait(120), "写高失败不得记为已输出");

                rec.OkHighReturns = true;
                Assert.IsTrue(pulse.Trigger(true, 1000, 0, epoch), "同极性续期应允许重试写高");
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000), "恢复后下次续期应重试成功拉高");

                pulse.RequestReset();
                Assert.IsTrue(pulse.WaitForOutputsOff(1500));
            }
        }

        [TestMethod]
        public void ResetLowerFailure_ReportsTimeoutAndRetries()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t8", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 5000, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));

                rec.OkLowReturns = false;
                pulse.RequestReset();
                Assert.IsFalse(pulse.WaitForOutputsOff(300), "物理写低失败不得假报复位成功");

                rec.OkLowReturns = true;
                Assert.IsTrue(pulse.WaitForOutputsOff(1500), "恢复后后台退避重试应最终拉低成功");
            }
        }

        [TestMethod]
        public void SwitchPolarity_LowerFailure_BlocksNewHighUntilLowerSucceeds()
        {
            var rec = new Recorder();
            int epoch = 1;
            using (var pulse = new RetriggerableIoPulse("t9", () => Volatile.Read(ref epoch), rec.SetOk, rec.SetNg))
            {
                Assert.IsTrue(pulse.Trigger(true, 5000, 0, epoch));
                Assert.IsTrue(rec.OkHighSucceeded.Wait(1000));

                rec.OkLowReturns = false;
                Assert.IsTrue(pulse.Trigger(false, 500, 0, epoch));
                Thread.Sleep(150);
                Assert.IsFalse(rec.NgHigh.Wait(0), "旧 OK 线未拉低前不得拉高 NG 线");

                rec.OkLowReturns = true;
                Assert.IsTrue(rec.NgHighSucceeded.Wait(1500), "旧线拉低成功后应拉高新线");
                Assert.IsTrue(rec.OkLow.Wait(0));
            }
        }
    }
}
