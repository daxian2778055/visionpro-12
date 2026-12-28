using System;
using System.IO;
using System.Text;

namespace WindowsFormsApplication1
{
    /// <summary>
    /// ★第91轮/第92轮：PLC/协议链路（ModbusTCP / ModbusRTU / FINS）读写超时统一配置。
    /// 读取 code.ini 的 [Comm] ReceiveTimeOutMs，默认 2000ms，合法范围 500~30000ms；
    /// 兼容行尾 ; / # 注释。配置在启动时读取一次，修改后需重启软件生效。
    /// </summary>
    internal static class CommLinkTimeoutConfig
    {
        internal const int DefaultReceiveTimeOutMs = 2000;
        internal const int MinReceiveTimeOutMs = 500;
        internal const int MaxReceiveTimeOutMs = 30000;

        private static readonly int _receiveTimeOutMs = LoadReceiveTimeOutMs();

        public static int ReceiveTimeOutMs
        {
            get { return _receiveTimeOutMs; }
        }

        private static int LoadReceiveTimeOutMs()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "code.ini");
                if (!File.Exists(path)) return DefaultReceiveTimeOutMs;
                return ParseReceiveTimeOutMs(File.ReadAllLines(path, Encoding.Default));
            }
            catch
            {
                return DefaultReceiveTimeOutMs;
            }
        }

        /// <summary>从 code.ini 行集合解析 [Comm] ReceiveTimeOutMs；非法/缺省回退默认 2000。
        /// 支持值后带 ; 或 # 行尾注释，例如 "ReceiveTimeOutMs=3000 ; 慢速网关"。</summary>
        internal static int ParseReceiveTimeOutMs(string[] lines)
        {
            if (lines == null) return DefaultReceiveTimeOutMs;
            bool inComm = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                if (raw == null) continue;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                if (line[0] == '[')
                {
                    int end = line.IndexOf(']');
                    string section = end > 1 ? line.Substring(1, end - 1).Trim() : "";
                    inComm = string.Equals(section, "Comm", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inComm) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                if (!string.Equals(key, "ReceiveTimeOutMs", StringComparison.OrdinalIgnoreCase)) continue;
                string val = line.Substring(eq + 1);
                int comment = val.IndexOfAny(new[] { ';', '#' });
                if (comment >= 0) val = val.Substring(0, comment);
                int parsed;
                if (int.TryParse(val.Trim(), out parsed))
                {
                    if (parsed < MinReceiveTimeOutMs) parsed = MinReceiveTimeOutMs;
                    else if (parsed > MaxReceiveTimeOutMs) parsed = MaxReceiveTimeOutMs;
                    return parsed;
                }
                // ★第93轮 P3：首个重复键非法时继续查找后续键，全部非法/缺省才回退默认
                continue;
            }
            return DefaultReceiveTimeOutMs;
        }

        /// <summary>★第92轮 P2-5：若 code.ini 尚无 [Comm] 段，则在文件末尾追加带注释的配置模板
        /// （配置项默认以 ; 注释，不改变现有默认行为），让现场知道可配置该项；已有 [Comm] 段时不改动。</summary>
        internal static void EnsureIniTemplate()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "code.ini");
                if (!File.Exists(path)) return;
                string text = File.ReadAllText(path, Encoding.Default);
                if (text.IndexOf("[Comm]", StringComparison.OrdinalIgnoreCase) >= 0) return;
                string nl = Environment.NewLine;
                string template = nl + nl
                    + "[Comm]" + nl
                    + "; PLC/协议链路读写超时（毫秒，范围 500~30000，默认 2000；修改后需重启软件生效）" + nl
                    + "; 经 Modbus 网关桥接低速 RTU 从站时可调 3000~5000；支持行尾 ; 或 # 注释" + nl
                    + ";ReceiveTimeOutMs=2000" + nl;
                File.AppendAllText(path, template, Encoding.Default);
            }
            catch
            {
                // 配置模板仅辅助说明，写入失败不得影响软件启动
            }
        }
    }
}
