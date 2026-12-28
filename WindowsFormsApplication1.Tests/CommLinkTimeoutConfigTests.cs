using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowsFormsApplication1;

namespace WindowsFormsApplication1.Tests
{
    /// <summary>★第92轮 P2-5：PLC/协议链路超时配置解析（行尾注释、边界夹取、默认回退）。</summary>
    [TestClass]
    public class CommLinkTimeoutConfigTests
    {
        [TestMethod]
        public void Parse_支持值与行尾注释()
        {
            var lines = new[]
            {
                "[camera1]",
                "triggermode=通讯触发",
                "[Comm]",
                "ReceiveTimeOutMs=3500 ; 网关桥接低速RTU",
                ""
            };
            Assert.AreEqual(3500, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(lines));

            var lines2 = new[]
            {
                "[comm]",
                "receivetimeoutms = 4200 # 行尾注释"
            };
            Assert.AreEqual(4200, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(lines2));
        }

        [TestMethod]
        public void Parse_越界夹取到合法范围_非法或缺省回退默认()
        {
            Assert.AreEqual(500, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(new[] { "[Comm]", "ReceiveTimeOutMs=100" }));
            Assert.AreEqual(30000, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(new[] { "[Comm]", "ReceiveTimeOutMs=99999" }));
            Assert.AreEqual(2000, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(new[] { "[Comm]", "ReceiveTimeOutMs=abc" }));
            Assert.AreEqual(2000, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(new[] { "[camera1]", "ReceiveTimeOutMs=3500" }));
            Assert.AreEqual(2000, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(null));
        }

        [TestMethod]
        public void Parse_先命中首个合法键值()
        {
            var lines = new[]
            {
                "[Comm]",
                "ReceiveTimeOutMs=3000 ; 生效值",
                "ReceiveTimeOutMs=5000"
            };
            Assert.AreEqual(3000, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(lines));
        }

        [TestMethod]
        public void Parse_首个重复键非法_继续查找后续合法键()
        {
            var lines = new[]
            {
                "[Comm]",
                "ReceiveTimeOutMs=abc",
                "ReceiveTimeOutMs=3600 ; 后续合法值"
            };
            Assert.AreEqual(3600, CommLinkTimeoutConfig.ParseReceiveTimeOutMs(lines));
        }
    }
}
