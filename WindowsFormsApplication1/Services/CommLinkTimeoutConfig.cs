using System;
using System.IO;

namespace WindowsFormsApplication1
{
    /// <summary>
    /// ★第91轮：PLC/协议链路读写超时配置（code.ini [Comm] ReceiveTimeOutMs，默认 2000ms）。
    /// 现场 PLC 经 Modbus 网关桥接低速 RTU 从站时响应可能超过 2 秒，可在此调到 3000~5000ms，
    /// 无需改代码重编译。非法/缺失值回退默认；失败绝不影响建链。
    /// </summary>
    internal static class CommLinkTimeoutConfig
    {
        private const int DefaultReceiveTimeOutMs = 2000;

        public static readonly int ReceiveTimeOutMs = LoadReceiveTimeOutMs();

        private static int LoadReceiveTimeOutMs()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "code.ini");
                if (!File.Exists(path)) return DefaultReceiveTimeOutMs;
                string section = "";
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    if (!string.Equals(section, "Comm", StringComparison.OrdinalIgnoreCase)) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    if (!string.Equals(key, "ReceiveTimeOutMs", StringComparison.OrdinalIgnoreCase)) continue;
                    int v;
                    if (int.TryParse(line.Substring(eq + 1).Trim(), out v) && v >= 500 && v <= 30000)
                        return v;
                }
            }
            catch { }
            return DefaultReceiveTimeOutMs;
        }
    }
}
