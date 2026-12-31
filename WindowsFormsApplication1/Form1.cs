using Cognex.VisionPro;
using Cognex.VisionPro.ImageFile;
using Cognex.VisionPro.QuickBuild;
using Cognex.VisionPro.ToolBlock;
using Cognex.VisionPro.ToolGroup;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cognex.VisionPro.PMAlign;
using demo;
using System.Security.Cryptography;
using QRCodeUtil;
using MvCamCtrl.NET;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using Cognex.VisionPro.Blob;
using Cognex.VisionPro.CalibFix;
using System.Globalization;
using WindowsFormsApplication1.Core.Camera;
using WindowsFormsApplication1.Core.Infrastructure;
using WindowsFormsApplication1.Core.Threading;

namespace WindowsFormsApplication1
{
    public delegate void initialize_form();
    public delegate void dispaly_record(ICogRecord record_dispaly);
    public partial class Form1 : Form
    {
        
        private enum ManagerState { Loading, Loaded, Failed }
        private ManagerState managerState = ManagerState.Loading;
        Form9[] f9 = new Form9[12];
        public int cuntu;
        public string shuchuqufan = "Accept";
        public int tongji;
        public decimal zhangshu;
        private double feng;
        public bool zhuanpanEn = false;
        private static readonly object Lock = new object();
        private int datajilu = 0;
        private int gongjujilu = 0;
        string wenjianjia = "";
        public UInt32 m_nBufSizeForSaveImage = 0;
        public UInt32 m_nBufSizeForSaveImage2 = 0;
        public UInt32 m_nBufSizeForSaveImage3 = 0;
        public UInt32 m_nBufSizeForSaveImage4 = 0;
        public UInt32 m_nBufSizeForSaveImage5 = 0;
        public UInt32 m_nBufSizeForSaveImage6 = 0;
        public UInt32 m_nBufSizeForSaveImage7 = 0;
        public UInt32 m_nBufSizeForSaveImage8 = 0;
        public UInt32 m_nBufSizeForSaveImage9 = 0;
        public UInt32 m_nBufSizeForSaveImage10 = 0;
        public UInt32 m_nBufSizeForSaveImage11 = 0;
        public UInt32 m_nBufSizeForSaveImage12 = 0;
        public IntPtr m_pBufForSaveImage = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage2 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage3 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage4 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage5 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage6 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage7 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage8 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage9 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage10 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage11 = IntPtr.Zero;         // 用于保存图像的缓存
        public IntPtr m_pBufForSaveImage12 = IntPtr.Zero;         // 用于保存图像的缓存
        MyCamera.cbOutputExdelegate cbImage;
        // ★P0 修复：SDK 异常回调委托必须由字段长期持有。
        //   原实现以方法组直传（MV_CC_RegisterExceptionCallBack_NET(ExceptionCallBack, …)），
        //   每次隐式 new 一个委托且注册后无任何托管引用 → 可被 GC 回收，原生回调 thunk 失效；
        //   恰在掉线/带宽不足触发异常回调时进入已释放地址（AccessViolation 随机崩溃、极难复现）。
        MyCamera.cbExceptiondelegate cbException;
        MyCamera.MV_CC_DEVICE_INFO_LIST m_pDeviceList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
        MyCamera.MV_CC_DEVICE_INFO[] m_pDeviceInfo = new MyCamera.MV_CC_DEVICE_INFO[12];
        // ★第26轮建议1：m_pDeviceInfo 按 deviceArrayIndex（枚举序号）写入，而 GetLostFrame 按相机槽位读
        //   ——槽位稀疏/乱序时取到别的设备的传输层类型，判定走错分支、丢帧恒 0。此数组严格按槽位记。
        private readonly UInt32[] m_slotTLayerType = new UInt32[12];
        private readonly CameraController _cameraCtrl = AppHost.Services.Resolve<CameraController>();
        [System.Runtime.ExceptionServices.HandleProcessCorruptedStateExceptions]
        [DllImport("kernel32.dll", EntryPoint = "CopyMemory", SetLastError = false)]
        public static extern void CopyMemory(IntPtr dest, IntPtr src, uint count);
        // ★线程安全：这些标志由 UI 线程/重连 Task/检测队列 worker 写，触发线程与看门狗线程读。
        //   原为普通 bool，跨线程可能读到旧值（误判“未采集”漏触发，或误判“已采集”对已拆句柄发触发）。
        volatile bool m_bGrabbing1 = false;
        volatile bool m_bGrabbing2 = false;
        volatile bool m_bGrabbing3 = false;
        volatile bool m_bGrabbing4 = false;
        volatile bool m_bGrabbing5 = false;
        volatile bool m_bGrabbing6 = false;
        volatile bool m_bGrabbing7 = false;
        volatile bool m_bGrabbing8 = false;
        volatile bool m_bGrabbing9 = false;
        volatile bool m_bGrabbing10 = false;
        volatile bool m_bGrabbing11 = false;
        volatile bool m_bGrabbing12 = false;
        int m_nCanOpenDeviceNum;        // ch:设备使用数量 | en:Used Device Number
        int m_nDevNum;        // ch:在线设备数量 | en:Online Device Number
        MyCamera.MV_FRAME_OUT_INFO_EX[] m_stFrameInfo = new MyCamera.MV_FRAME_OUT_INFO_EX[12];
        public UInt32[] m_nSaveImageBufSize = new UInt32[12] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public string[] camera_name = new string[12] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12" };
        public IntPtr[] m_pSaveImageBuf = new IntPtr[12] { IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero };
        // ★第26轮#22：每路像素转换缓冲的专用锁。随字段初始化一次填满并 readonly——
        //   锁对象终身稳定（原实现靠启动流程循环填充，理论上存在"未填即 lock(null)"与整体重赋值的风险）。
        private readonly object[] m_BufForSaveImageLock = CreateBufLocks();
        // ★修复（全代码复审）：每路"设备正在拆除/重建"标志（0=正常，1=拆除中）。
        //   重连/清槽路径会 Destroy 句柄，而 SDK 回调线程可能仍在该路做像素转换；
        //   置位后回调入口与"转换段（持 m_BufForSaveImageLock）内"各复查一次：
        //   前者拦住新回调，后者拦住已在等锁的回调，避免用已销毁句柄。（built-in）
        private readonly int[] _slotClosing = new int[12];
        // ★第89轮 P0-3：人工停采标志（1=操作员手动停止/全局停止，看门狗与重连不得自动重新开流）。
        //   由 StopGrabFor/全局停止置 1；由 StartGrabFor/PrepareCameraGrab 成功开流时清 0。
        private readonly int[] _manualGrabStopped = new int[12];
        // ★第90轮 P1-2：执行代次（切型/换流程/停止/关相机递增）。所有跨帧异步任务入队时携带该代次，
        //   执行第一步比对不一致直接丢弃，彻底消除切型/停线后旧方案结果/IO/存图/自动曝光任务落地。
        private int _executionEpoch;
        private void AdvanceExecutionEpoch()
        {
            Interlocked.Increment(ref _executionEpoch);
            // ★第92轮 P2-2：所有推进代次的入口（停止/启动/切型/换流程/关相机）统一立即撤销在途 IO 输出，
            //   不再等控制器后台线程最长 500ms 才复查代次；RequestReset 非阻塞，仅唤醒对应控制器线程撤线。
            var pulses = _cameraIoPulses;
            if (pulses != null)
            {
                int n = Math.Min(pulses.Length, 12);
                for (int i = 0; i < n; i++)
                {
                    var p = pulses[i];
                    if (p != null) p.RequestReset();
                }
            }
            // ★第96轮：Output1（tempout2）独立控制 IO输出2 后，每路有 OK/NG 两个独立控制器，代次推进需一并撤线
            var pulsesNg = _cameraIoPulseNg;
            if (pulsesNg != null)
            {
                int nNg = Math.Min(pulsesNg.Length, 12);
                for (int i = 0; i < nNg; i++)
                {
                    var p = pulsesNg[i];
                    if (p != null) p.RequestReset();
                }
            }
            // 旧运行的自动曝光实际值不再代表当前方案，交由新运行重新记录
            for (int i = 0; i < _autoExposureUs.Length; i++)
                Interlocked.Exchange(ref _autoExposureUs[i], 0);
        }
        // ★修复（全代码复审）：退出清理幂等标志（FormClosed 与 Dispose 可能各调一次）。
        private int _cleanupDone = 0;
        // ★修复（回归复审）：本次 bnClose 是否有 Close/Destroy 返回异常。原实现只记日志仍把槽位置空，
        //   切方案按"槽位非空"判断看不到这类失败而继续卸载方案；由 bnClose 置位、切方案检查并回滚。
        private volatile bool _cameraCloseHadFailure;
        private static object[] CreateBufLocks()
        {
            var a = new object[12];
            for (int i = 0; i < 12; i++) a[i] = new object();
            return a;
        }
        // 以下死字段已删除（全工程仅声明、无任何读写；相机对象由 CameraController 统一持有）：
        //   private MyCamera mycamera, mycamera1..mycamera12;
        MyCamera.MV_CC_DEVICE_INFO[] device1 = new MyCamera.MV_CC_DEVICE_INFO[12];
        int[] m_nFrames = new int[12];      // ch:帧数 | en:Frame Number
        // ch:用于从驱动获取图像的缓存 | en:Buffer for getting image from driver
        UInt32[] m_nBufSizeForDriver = new uint[12];
        // ★第26轮#23：原 m_BufForDriver1..12（每路 Marshal.AllocHGlobal(PayloadSize)）已删除——
        //   取帧走 SDK 回调 / GetImageBuffer 路径，这 12 个指针分配后全仓从未被读用，
        //   12 路 × 5~25MB 纯占非托管内存，还要配套 FreeDriverBuffer。m_nBufSizeForDriver 有读取方，保留。
        // 以下死字段已删除（全工程仅声明、零使用）：private static Object BufForDriverLock1..12;
        bool[] m_bSaveImg = new bool[12];    // ch:保存图片标志位 | en:Save Image Flag Bit
        IntPtr[] m_hDisplayHandle = new IntPtr[12];
        private readonly LoggingService _logger = AppHost.Services.Resolve<LoggingService>();
        // ★第91轮：IO 输出改为每路“可重触发单稳态”脉冲控制器（同极性保持期内续期不拉低，
        //   极性变化先断后通，停止/切型/退出立即复位），不再走容量 4、满丢最旧、每帧 Sleep 的 IO 队列。
        //   volatile：惰性初始化发布后保证其它线程立即可见完整数组。
        private volatile RetriggerableIoPulse[] _cameraIoPulses;
        // ★第96轮：IO输出2（NG/Line2）独立控制器；Output 控制输出1，Output1 控制输出2，两路互不排斥可同时输出
        private volatile RetriggerableIoPulse[] _cameraIoPulseNg;
        // ★F9 修复（2026-09-20）：结果回写专用队列——原实现把"结果回写"与"可丢弃的 IO 脉冲/TCP串口输出"
        //   混投同一个容量 4 队列；节拍较快时 PLC 结果回写被丢弃。
        //   独立队列容量 128（★第90轮扩容；任务仅通信写、耗时短；满员仍丢最旧并打【严重】累计告警，见 CameraWorkQueue）。
        private volatile CameraWorkQueue[] _cameraResultWork;
        private static readonly object _camWorkLock = new object();
        // ★P2-2：丢帧数缓存 + 后台采样。GetLostFrame 的 P/Invoke（MV_CC_GetAllMatchInfo_NET + AllocHGlobal）
        // 原先在 UI 线程（SafeBeginInvoke 回调）每圈 12 次执行 → 界面卡顿。改为 UI_monitor 后台线程每 3 圈
        // （~105ms）采一次写 _lostFrameCache；UI 线程只读缓存字符串赋 label，不再每圈 12 次 P/Invoke。
        private readonly string[] _lostFrameCache = new[] { "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0", "0" };
        private int _lostFrameSampleCounter;
        /// <summary>★P2-1：惰性初始化 12 路相机输出设施（lock 双重检查，多线程首调安全）。</summary>
        private void EnsureCameraOutWork()
        {
            if (_cameraIoPulses != null) return;
            lock (_camWorkLock)
            {
                if (_cameraIoPulses != null) return;
                // ★ 竞态修复：先在局部数组里填满元素，再一次性发布给 volatile 字段。
                //   原实现先发布空数组、后逐个填元素——并发首帧可能在元素仍为 null 时读到数组，
                //   该帧输出/统计/存图整体丢失。
                var arrPulse = new RetriggerableIoPulse[12];
                var arrPulseNg = new RetriggerableIoPulse[12];
                var arrRes = new CameraWorkQueue[12];   // ★F9：结果回写专用（★第90轮扩容至 128；满员丢最旧并打【严重】累计告警）
                for (int i = 0; i < 12; i++)
                {
                    int io = i + 1;
                    Func<int> epochProvider = () => _ioTestMode ? -1 : System.Threading.Volatile.Read(ref _executionEpoch);
                    // ★第96轮：IO输出1/IO输出2 各自独立控制器——Output 驱动输出1，Output1 驱动输出2，两路可同时高电平
                    arrPulse[i] = new RetriggerableIoPulse(
                        "cam" + io + "-out1",
                        epochProvider,
                        high => WriteProductionIoLine(io, true, high),
                        _ => true,   // 输出1控制器不操作 Line2
                        m => _logger.WriteLog(m));
                    arrPulseNg[i] = new RetriggerableIoPulse(
                        "cam" + io + "-out2",
                        epochProvider,
                        _ => true,   // 输出2控制器不操作 Line1
                        high => WriteProductionIoLine(io, false, high),
                        m => _logger.WriteLog(m));
                    // ★fix③：注入日志落点（写 LoggingService），任务失败经 CameraWorkQueue.WorkerLoop 用 RateLimitedLog 限流记录，不再空 catch 吞
                    // ★第90轮 P1-2：结果队列扩容到 128 且满员打【严重】告警并累计计数
                    arrRes[i] = new CameraWorkQueue("res" + io, 128, m => _logger.WriteLog(m), true, "结果回写");
                }
                // ★N8：先发布结果队列、再发布哨兵 _cameraIoPulses——锁外快判（EnsureCameraOutWork 首行）只看
                //   _cameraIoPulses，原顺序下并发线程可能在其已非空、_cameraResultWork 仍为 null 时直接 return → 首帧 NRE。
                // ★第96轮：_cameraIoPulseNg 必须在哨兵 _cameraIoPulses 之前发布，保证其它线程看到哨兵时两数组均已就绪。
                _cameraResultWork = arrRes;
                _cameraIoPulseNg = arrPulseNg;
                _cameraIoPulses = arrPulse;
            }
        }

        /// <summary>★第92轮：单稳态 IO 控制器专用物理写线通道（返回真实成败，不走旧委托回调）。
        /// 成功才更新输出标志与状态灯（高=绿/低=红）；写失败返回 false，由控制器保持未知/重试，
        /// 绝不出现“物理线没写成功但界面亮绿灯、控制器记已到位”的假象。</summary>
        private bool WriteProductionIoLine(int io, bool isOk, bool high)
        {
            if (io < 1 || io > 12) return false;
            int camIndex = io - 1;
            if (_disposingFlag) return false;
            var jobs = _jobs;
            if (jobs == null || jobs.Myjobs == null || camIndex >= jobs.Myjobs.Length) return false;
            var job = jobs.Myjobs[camIndex];
            if (job == null) return false;
            var cameras = _cameraCtrl.Cameras;
            if (cameras == null || camIndex >= cameras.Length || cameras[camIndex] == null) return false;
            if (camIndex > 0 && (manager1 == null || manager1.JobCount <= camIndex)) return false;
            bool ok;
            lock (GetIoLineLock(io))
            {
                ok = SetCameraLineOutput(camIndex, isOk ? 1u : 2u, high,
                    isOk ? ("IO输出" + io) : ("IO输出" + io + "-NG"));
            }
            if (ok)
            {
                // 与旧 SetOk/SetNg 同锁序更新成对标志，但静默写字段避免再次触发旧委托（旧委托内含 IOyanshi 睡眠）
                lock (isOk ? job.locker_ok : job.locker_ng)
                {
                    if (isOk)
                    {
                        job.outputok2 = high ? 1 : -1;
                        job.SetOkFlagSilent(high ? 1 : 0);
                    }
                    else
                    {
                        job.outputng2 = high ? 1 : -1;
                        job.SetNgFlagSilent(high ? 1 : 0);
                    }
                }
                UpdateIoPulseLamp(io, isOk, high);
            }
            return ok;
        }

        /// <summary>★第92轮：按相机路号取原有 IO 输出线锁，保证新旧写线路径互斥。</summary>
        private object GetIoLineLock(int io)
        {
            switch (io)
            {
                case 1: return locker1;
                case 2: return locker2;
                case 3: return locker3;
                case 4: return locker4;
                case 5: return locker5;
                case 6: return locker6;
                case 7: return locker7;
                case 8: return locker8;
                case 9: return locker9;
                case 10: return locker10;
                case 11: return locker11;
                default: return locker12;
            }
        }

        /// <summary>★第92轮：单稳态 IO 成功写线后更新对应状态灯（UI 线程异步执行；高=绿/低=红）。</summary>
        private void UpdateIoPulseLamp(int io, bool isOk, bool high)
        {
            Color color = high ? Color.Green : Color.Red;
            SafeBeginInvoke(() =>
            {
                Button btn = GetIoPulseLampButton(io, isOk);
                if (btn != null) btn.BackColor = color;
            });
        }

        private Button GetIoPulseLampButton(int io, bool isOk)
        {
            if (isOk)
            {
                switch (io)
                {
                    case 1: return button55;
                    case 2: return button59;
                    case 3: return button61;
                    case 4: return button63;
                    case 5: return button68;
                    case 6: return button71;
                    case 7: return button73;
                    case 8: return button75;
                    case 9: return button87;
                    case 10: return button94;
                    case 11: return button101;
                    case 12: return button108;
                }
            }
            else
            {
                switch (io)
                {
                    case 1: return button56;
                    case 2: return button58;
                    case 3: return button60;
                    case 4: return button62;
                    case 5: return button64;
                    case 6: return button69;
                    case 7: return button72;
                    case 8: return button74;
                    case 9: return button86;
                    case 10: return button93;
                    case 11: return button100;
                    case 12: return button107;
                }
            }
            return null;
        }
        public double jiankongshijian;
        public string zhen = "";
        public bool Cun = false;
        public bool NG = false;
        private bool dahua = false;
        private volatile bool _disposingFlag = false;
        private volatile bool _isFormClosing = false;  // ★ 防止关闭对话框重复弹出
        private volatile bool _switchingScheme = false;  // ★ 方案切换进行中：丢弃回调帧，避免旧帧打到新block
        // ★第92轮 P2-5：timer17 IO 测试勾选期间禁止检测侧生产 IO 触发，避免测试与控制器双头写线导致状态错乱。
        private volatile bool _ioTestMode = false;
        private readonly InspectionLifecycle _inspectionLifecycle = new InspectionLifecycle();

        // ★ 2026-09-13：触发回帧超时恢复。
        //   PendingCameraTriggers 满员后不驱逐在途记录（保证「记录-图像」配对），
        //   若相机「命令返回成功却一直不回帧」且未触发设备级重连，pending 会占满并持续拒绝新触发。
        //   这里做超时监测：超时则 停采 → 清 pending → 重建取流，让配对整条链路归零。
        // ★第90轮 P2：阈值改 code.ini 可配（[Watchdog] TriggerTimeoutMs，默认 3000）；
        // ★第91轮：基础值 + 当前最长曝光联动下限在判定时动态计算（见 EffectiveTriggerFrameTimeoutMs）。
        private int _triggerFrameTimeoutMs = 3000;
        // ★第92轮 P2-5：自动曝光任务实际下发给相机的曝光值（微秒），界面文本不变时看门狗也能跟随；
        //   执行代次推进（停止/切型/换流程）时清零。
        private readonly long[] _autoExposureUs = new long[12];

        /// <summary>★第91轮/第92轮：计算动态曝光下限（微秒→毫秒+2000ms 余量）。
        /// 支持带小数的曝光文本，并同时参考自动曝光实际下发值（界面文本不变时也能跟随）。</summary>
        private int ComputeExposureFloorMs()
        {
            long maxExposureUs = 0;
            var snap = _exposureTextSnapshot;
            if (snap != null)
            {
                for (int i = 0; i < snap.Length && i < 12; i++)
                {
                    string s = snap[i];
                    if (string.IsNullOrEmpty(s)) continue;
                    string trim = s.Trim();
                    if (trim.Length == 0) continue;
                    double d;
                    if (!double.TryParse(trim, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out d)
                        && !double.TryParse(trim, out d))
                        continue;
                    if (d <= 0) continue;
                    long v = (long)Math.Ceiling(d);
                    if (v > maxExposureUs) maxExposureUs = v;
                }
            }
            for (int i = 0; i < _autoExposureUs.Length && i < 12; i++)
            {
                long v = Interlocked.Read(ref _autoExposureUs[i]);
                if (v > maxExposureUs) maxExposureUs = v;
            }
            return (int)Math.Min(300000L, maxExposureUs / 1000L + 2000L);
        }

        private int EffectiveTriggerFrameTimeoutMs
        {
            get { return Math.Max(_triggerFrameTimeoutMs, ComputeExposureFloorMs()); }
        }

        private int EffectiveContFrameStallTimeoutMs
        {
            get { return Math.Max(_contFrameStallTimeoutMs, ComputeExposureFloorMs() + 3000); }
        }
        private readonly int[] _triggerRecovering = new int[12];
        // ★ 2026-09-13：采集恢复未完成标志。独立于 pending 与设备在线状态：
        //   清 pending 后若重建取流失败，pending 已空、设备仍在线，原逻辑不会再重试；
        //   保留此标志即可每轮重试重建，直到成功。
        private readonly int[] _grabRecoveryPending = new int[12];
        private readonly object[] _inspectLocks = new object[12];
        private readonly AutoResetEvent[] _inspectSignal = new AutoResetEvent[12];
        private readonly Thread[] _inspectThreads = new Thread[12];
        private readonly int[] _saveFlying = new int[12];   // ★ 性能优先：每相机存图任务"单飞"标志（0/1，忙则丢弃本帧存图，允许漏存）
        // ★第90轮 P1-3：存图单飞忙丢不再静默——每路累计计数 + 10 秒限流日志（明确丢的是 OK/NG 图）。
        private readonly long[] _saveBusyDropCount = new long[12];
        private readonly int[] _saveBusyDropLastLogTick = new int[12];
        private readonly int[] _renderBusy = new int[12];   // ★ 性能优先：每相机渲染请求"单飞"标志（0/1，UI 未消化完则丢弃中间帧，允许漏显示）
        // ★ 显示降载（2026-09-19）：全局渲染速率门控。UI 线程光栅化天然串行，缺的是总量上限——
        //   12 路各自单飞叠加仍可能把 UI 打满。限制两次渲染启动的最小间隔（code.ini 可调），
        //   间隔内到达的请求走各自丢帧路径。
        // ★第54轮：上限不变，**分配方式**从"全局单一刻度先到先赢 + 被拒 40 次放行一次"改成
        //   按需求解的 max-min 分摊。旧口径两处硬伤：判据用全局共享的"上次启动时刻"⇒ 先到先赢锁相，
        //   与赢家同相的路每帧都被拒；逃生阀按**次数**不按时间 ⇒ 低频路要等满 40 个自己的帧才轮一次。
        //   模拟实测：12 路 3fps（总需求 36/s、上限 62.5/s，预算根本没用完）旧法 11 路显示率 0%。
        //   均分也不合理（现场反馈）：快慢版本来不同，均分把快路压到 17% 而慢路用不完份额；
        //   按需求解后同场景快路 51%、慢路 100%、总量 62.4/s 仍在上限内。详见 RenderBudget.cs 头部。
        // ★低风险加固：该值由 UI 线程写（DisplaySettings）、检测线程每帧读（TryClaimRenderBudget），
        //   加 volatile 保证配置改动对渲染裁决立即可见；C# 不允许 volatile 字段作 out 参数，
        //   故下方 TryParse 改用局部变量解析后再赋值。
        private volatile int _renderMinIntervalMs = 16;
        private readonly RenderBudget _renderBudget = new RenderBudget();
        // ★第56轮：显示降频的阈值/权重参数（窗体侧留一份生效副本，配置窗回填与日志都用它；
        //   调度器内部也有一份不可变引用，两者由 ApplyDisplayThrottle 同一次赋值保持一致）。
        private DisplayThrottleSettings _displayThrottle = DisplayThrottleSettings.Legacy;
        // ★第56轮 P0：先量再改。本轮的"阈值以下不降频"要靠**实测帧率**判，
        //   "允许超封顶保感官"要不要开要靠**单次渲染真实成本**判——这两个数字此前只有离线模拟值。
        //   三个表分别量：VisionPro record 渲染、原图快路径渲染、以及分摊裁决自身
        //   （最后一个直接回答"限频会不会反过来加重负荷"）。
        private readonly RenderCostMeter _recordRenderCost = new RenderCostMeter(1000);
        private readonly RenderCostMeter _rawRenderCost = new RenderCostMeter(1000);
        private readonly RenderCostMeter _claimCost = new RenderCostMeter(1000);
        // ★第74轮：原图快速路径改为“每相机可选 + 运行时切换 + code.ini 持久化”。
        //   配置键：[Display] RawCamera1..12=0/1；旧键 RawImageMode 仅作为这些键缺失时的初始默认值。
        //   实际是否走原图还要看 IsRawDisplayActive（ROI 编辑期间临时回到 VisionPro 显示）。
        private readonly PictureBox[] _rawBox = new PictureBox[12];
        // ch:第80轮：每个相机单元格内的唯一图像视口，承载 CogRecordDisplay 与原图 PictureBox。
        //   外层 TableLayoutPanel 只管理这个 Panel，避免同格多个控件被 TLP 实际重排到按钮列。
        private readonly Panel[] _rawViewport = new Panel[12];
        // ★ 交互优先（2026-09-19）：检测到鼠标/键盘活动时临时放宽渲染限速，
        //   操作员看屏时画面跟手；无人交互时按 RenderMinIntervalMs 正常节流省 CPU。
        //   初值回拨 1 秒，避免启动瞬间被误判为"正在交互"。
        private volatile int _lastUserTick = Environment.TickCount - 1000;
        // ★第57轮：这一格不再开放给现场，恒由全局最小间隔派生（一半、地板 8ms），见 AutoInteractiveIntervalMs。
        //   初值必须与 _renderMinIntervalMs=16 配套：留 0 就是"交互时不限速"，第56轮 P4 实测那是性能反转点
        //   （12 路 30fps 一动鼠标瞬时 360 次/秒 = 封顶的 5.8 倍）；留 20 则"放宽"条件恒假＝纯摆设（F6）。
        private volatile int _renderInteractiveIntervalMs = DisplayThrottleSettings.AutoInteractiveIntervalMs(16);
        // ★第58轮③：这些键已从配置窗和 ini 读取里退出（前三项由代码派生，后两项对应的分支已删除），
        //   但旧 ini 里可能还留着。读侧不再解析它们，只在启动时点名提示，免得现场改了数字
        //   却查不出为什么不生效。新增废弃键往这里加一行即可，不要往读取段里塞兼容分支。
        private static readonly string[] DeprecatedRenderKeys =
        {
            "RenderInteractiveIntervalMs", "RenderHighBandHz", "RenderHighMaxCutPercent",
            "RenderMidMaxCutPercent", "RenderFloorMode", "RenderHardCeilingMs",
        };
        private UserActivityFilter _userActivityFilter;
        private volatile bool _inspectStop;
        private Cognex.VisionPro.CogRecordDisplay[] _cogDisplay;
        private ListBox[] _recentListBox;
        private ListBox[] _recentListBox2;
        private CheckBox[] _recentCheckBox;
        private CheckBox[] _recentCheckBox2;
        private Action<string, int>[] _recentSetbox;
        private Action<string, int>[] _recentSetbox2;
        private CheckBox[] _statCheckBox;
        private DataGridView[] _statDgv;
        private Dictionary<string, int>[] _statD;
        private string _layoutMode = "Grid";
        public Form1()
        {

            InitializeComponent();
            //  this.skinEngine1 = new Sunisoft.IrisSkin.SkinEngine(((System.ComponentModel.Component)(this)));
            // this.skinEngine1.SkinFile = Application.StartupPath + "//Skins//GlassGreen.ssk";
            // skinEngine1.DisableTag = 9999;      //设置不需要被渲染的控件Tag值为9999
            // ★ S3 分阶段守卫：Debug 保留 WinForms 跨线程校验（后台线程误改 UI 会立即抛异常暴露 bug），
            //   Release 维持原有"关闭校验"行为（不改变已部署产线的运行表现）。
            //   待 12 路检测线程改 UI 的调用点全部套 BeginInvoke 收口后，可移除 #if 让 Release 也开启校验。
#if DEBUG
            System.Windows.Forms.Control.CheckForIllegalCrossThreadCalls = true;
#else
            System.Windows.Forms.Control.CheckForIllegalCrossThreadCalls = false;
#endif
            // 初始化相机作业数组，便于按索引访问（现由 JobService 持有，已在组合根构建）
            tbExposure = new TextBox[] { tbExposure1, tbExposure2, tbExposure3, tbExposure4, tbExposure5, tbExposure6, tbExposure7, tbExposure8, tbExposure9, tbExposure10, tbExposure11, tbExposure12 };
            // ★第90轮 P1-5：检测线程不再跨线程读 tbExposure[].Text / numericUpDown3.Value。
            //   曝光文本框变化时在 UI 线程同步字符串快照；转盘夹具号用字段快照 + 异步写回控件。
            for (int _ei = 0; _ei < 12; _ei++)
            {
                int _eIdx = _ei;
                _exposureTextSnapshot[_eIdx] = tbExposure[_eIdx] != null ? (tbExposure[_eIdx].Text ?? "") : "";
                if (tbExposure[_eIdx] != null)
                {
                    tbExposure[_eIdx].TextChanged += (s, a) =>
                    {
                        try { _exposureTextSnapshot[_eIdx] = tbExposure[_eIdx].Text ?? ""; } catch { }
                    };
                }
            }
            _zhuanpanJiajuValue = decimal.ToInt32(numericUpDown3.Value);
            // 相机渲染控件按索引访问，用于收口渲染界面块（_cogDisplay[0] 对应相机1）
            _cogDisplay = new Cognex.VisionPro.CogRecordDisplay[] { cogRecordDisplay1, cogRecordDisplay2, cogRecordDisplay3, cogRecordDisplay4, cogRecordDisplay5, cogRecordDisplay6, cogRecordDisplay7, cogRecordDisplay8, cogRecordDisplay9, cogRecordDisplay10, cogRecordDisplay11, cogRecordDisplay12 };
            // 最近5次记录：相机 -> 控件映射（非顺序，故建映射表；相机9-12 另有第二组列表）
            _recentListBox = new ListBox[] { listBox1, listBox3, listBox7, listBox6, listBox14, listBox15, listBox18, listBox17, listBox19, listBox20, listBox21, listBox22 };
            _recentListBox2 = new ListBox[] { listBox16, listBox23, listBox24, listBox25 };
            _recentCheckBox = new CheckBox[] { checkBox7, checkBox6, checkBox14, checkBox12, checkBox35, checkBox41, checkBox55, checkBox53, checkBox72, checkBox78, checkBox84, checkBox90 };
            _recentCheckBox2 = new CheckBox[] { checkBox47, checkBox96, checkBox97, checkBox98 };
            _recentSetbox = new Action<string, int>[] { setbox5, setbox6, setbox7, setbox8, setbox10, setbox11, setbox12, setbox13, setbox14, setbox15, setbox16, setbox17 };
            _recentSetbox2 = new Action<string, int>[] { setbox18, setbox19, setbox20, setbox21 };
            // 界面表格统计：相机 -> 控件映射（checkBox 非顺序；dataGridView/d 为 1:1）
            _statCheckBox = new CheckBox[] { checkBox11, checkBox8, checkBox56, checkBox57, checkBox58, checkBox59, checkBox60, checkBox61, checkBox73, checkBox79, checkBox85, checkBox91 };
            _statDgv = new DataGridView[] { dataGridView1, dataGridView2, dataGridView3, dataGridView4, dataGridView5, dataGridView6, dataGridView7, dataGridView8, dataGridView9, dataGridView10, dataGridView11, dataGridView12 };
            _statD = new Dictionary<string, int>[] { d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11, d12 };
            _jobs.TriggerSoftwareCallback = SendSoftwareTrigger;
            // ★第89轮 P0-2：通讯触发总门（切型/暂停/未运行一律不收），注入 JobService。
            _jobs.CommTriggerGateClosed = () => _switchingScheme || _inspectionLifecycle.IsPaused || !_jobs.yunxing;
            _config.ReadINIFile(AppDomain.CurrentDomain.BaseDirectory + "//code.ini");
            // ★第92轮 P2-5：首次启动给 code.ini 追加 [Comm] 超时配置注释模板（已存在段则不修改）
            CommLinkTimeoutConfig.EnsureIniTemplate();
            // ★第90轮 P2 / ★第91轮：看门狗阈值配置只存基础值；与当前最长曝光的联动下限在每次判定时
            //   动态计算（EffectiveTriggerFrameTimeoutMs / EffectiveContFrameStallTimeoutMs），
            //   运行中修改曝光文本框即刻生效，无需重启。
            {
                string rawTriggerTimeout = _config.ReadString("Watchdog", "TriggerTimeoutMs", "3000");
                int parsedTriggerTimeout;
                if (int.TryParse(rawTriggerTimeout, out parsedTriggerTimeout)
                    && parsedTriggerTimeout >= 500 && parsedTriggerTimeout <= 120000)
                {
                    _triggerFrameTimeoutMs = parsedTriggerTimeout;
                }
                else
                {
                    _triggerFrameTimeoutMs = 3000;
                    if (rawTriggerTimeout != "3000")
                        _logger.WriteLog("Watchdog TriggerTimeoutMs=\"" + rawTriggerTimeout + "\" 非法（须 500~120000 整数），已回退默认 3000ms");
                }
                string rawContStall = _config.ReadString("Watchdog", "ContStallTimeoutMs", "15000");
                int parsedContStall;
                if (int.TryParse(rawContStall, out parsedContStall)
                    && parsedContStall >= 1000 && parsedContStall <= 300000)
                {
                    _contFrameStallTimeoutMs = parsedContStall;
                }
                else
                {
                    _contFrameStallTimeoutMs = 15000;
                    if (rawContStall != "15000")
                        _logger.WriteLog("Watchdog ContStallTimeoutMs=\"" + rawContStall + "\" 非法（须 1000~300000 整数），已回退默认 15000ms");
                }
            }
            string savedLayout = _config.ReadString("Display", "LayoutMode", "Grid");
            _layoutMode = (savedLayout == "Row") ? "Row" : "Grid";
            // ★ 显示降载配置（2026-09-19）：全局渲染最小间隔（ms，0=不限速）与原图快速路径开关。
            //   弱机现场可把间隔调大（如 33）或开 RawImageMode=1；配置坏值回退默认。
            int parsedRenderInterval;
            if (!int.TryParse(_config.ReadString("Display", "RenderMinIntervalMs", "16"), out parsedRenderInterval)
                || parsedRenderInterval < 0 || parsedRenderInterval > 1000)
                _renderMinIntervalMs = 16;
            else
                _renderMinIntervalMs = parsedRenderInterval;
            // ★可配置 GC 阀阈值：code.ini [GcValve] BytesLimitMB，缺省 4096(4GB)、合法区间 256~65536(256MB~64GB)；
            //   4K 相机/大内存机器按需调，换分辨率不必改代码。坏值回退默认并记日志。
            string gcLimitRaw = _config.ReadString("GcValve", "BytesLimitMB", "4096");
            int parsedGcLimitMb;
            if (!int.TryParse(gcLimitRaw, out parsedGcLimitMb)
                || parsedGcLimitMb < 256 || parsedGcLimitMb > 65536)
            {
                _gcValveBytesLimit = 4096L * 1024 * 1024;
                // ★第65轮 P3-2：坏值回退默认时点名（键缺省走 "4096" 正常解析、不记日志），
                //   与显示降频/根目录"兜底必须点名"同口径，现场改错能查。
                _logger.WriteLog("GcValve BytesLimitMB=\"" + gcLimitRaw + "\" 非法（须 256~65536 整数），已回退默认 4096MB");
            }
            else
            {
                _gcValveBytesLimit = (long)parsedGcLimitMb * 1024 * 1024;
            }
            // ★第74轮：每相机原图模式；旧 [Display] RawImageMode 仅作未配置 RawCameraN 时的默认值。
            LoadCameraDisplayModes();
            // ★第85轮：每相机结果图记录索引（默认0，越界/非法回退0）；先读配置再建控件，避免初始化事件误写盘。
            LoadResultRecordIndexes();
            InitializeResultRecordIndexControls();
            // 交互期间隔：★第57轮起不再开放给现场，由全局最小间隔派生（一半、地板 8ms）。
            //   它的生效条件本来就是"严格小于全局间隔"（见 TryClaimRenderBudget）——填得比全局大就是个死框，
            //   一个只在特定大小关系下才起作用的量不该占现场一格。历史两次踩坑都在这条上：
            //   默认 20 时条件恒假＝纯摆设（F6）；改成 0＝一动鼠标整段绕开封顶，12 路 30fps 瞬时 360 次/秒
            //   ＝封顶的 5.8 倍（第56轮 P4 实测的性能反转点）。带地板的派生同时避开这两个坑。
            _renderInteractiveIntervalMs =
                DisplayThrottleSettings.AutoInteractiveIntervalMs(_renderMinIntervalMs);
            // ★第56轮：阈值 + 权重（现场提的两条建议，按"能和封顶共存"的方式落地，详见 RenderBudget.cs 头部）。
            //   一律 TryParse：解析不出来的按越界交 Normalize 回默认；Normalize 会回报被修的项数并写日志，
            //   让"我改了没生效"当场可见。默认 RenderWeight=0（=不启用新口径的主动降幅部分），
            //   RenderProtectHz=10（阈值以下一帧不丢）。★默认不是免费的：封顶是零和的，保护带先从
            //   封顶扣一份额度，剩下的才分摊——离线模拟实测（5 路 8fps + 7 路 30fps 饱和场景）：
            //   8fps 的路 48 帧显示 48 帧，30fps 的路每人 31 帧→21 帧；第54轮同一场景把 8fps 压到 32 帧
            //   （水位 5.2fps）。只有当各路都在阈值以上（保护带为空）时分摊结果才与第54轮一致。
            //   ★第57轮按用户"参数越少越好"的要求再收一刀：RenderHighBandHz / RenderMidMaxCutPercent 两键
            //   不再读取——高频带分界固定 50Hz、中带降幅恒等于最大降幅的一半，都是被决定死的派生值，
            //   不是独立自由度（现场 ini 里若手工加这两行也不会生效）。同批删掉的还有早期草案的
            //   RenderFloorMode / RenderHardCeilingMs：主动降幅只减不加，"下限放不下封顶"那个取舍分支走不到。
            int protectHz, weight, maxCut;
            if (!int.TryParse(_config.ReadString("Display", "RenderProtectHz", "10"), out protectHz)) protectHz = -1;
            if (!int.TryParse(_config.ReadString("Display", "RenderWeight", "0"), out weight)) weight = -1;
            if (!int.TryParse(_config.ReadString("Display", "RenderMaxCutPercent", "50"), out maxCut)) maxCut = -1;
            DisplayThrottleSettings throttleSettings;
            int throttleFixed = DisplayThrottleSettings.Normalize(protectHz, weight, maxCut, out throttleSettings);
            ApplyDisplayThrottle(throttleSettings, false);
            if (throttleFixed > 0)
                _logger.WriteLog("显示降频参数有 " + throttleFixed + " 项越界/不可解析，已回默认："
                    + "阈值=" + throttleSettings.ProtectHz + "Hz 权重=" + throttleSettings.Weight
                    + " 最大降幅=" + throttleSettings.MaxCutPercent + "%（中带降幅自动取一半 "
                    + throttleSettings.MidMaxCutPercent + "%，高频带分界固定 " + throttleSettings.HighBandHz
                    + "Hz，交互期间隔自动 " + _renderInteractiveIntervalMs + "ms）");
            // ★第58轮③：废弃键从"静默忽略"改成"点名忽略"。本机 bin 里的 ini 从来没有过这些键，
            //   但客户机上若存着第56轮写进去的旧键，现在会被直接忽略——现场手改一行数字、软件照旧、
            //   还查不出原因，这跟静默忽略数据问题是同一类。所以这里只扫一眼、记一行日志，
            //   不补任何兼容读取：这些值现在由代码派生，读回来反而制造第二个真相源。
            StringBuilder legacyKeys = null;
            for (int lk = 0; lk < DeprecatedRenderKeys.Length; lk++)
            {
                if (!_config.KeyExists("Display", DeprecatedRenderKeys[lk])) continue;
                if (legacyKeys == null) legacyKeys = new StringBuilder();
                else legacyKeys.Append('、');
                legacyKeys.Append(DeprecatedRenderKeys[lk]);
            }
            if (legacyKeys != null)
                _logger.WriteLog("检测到已废弃的显示降频键，已忽略（值现由代码派生或该分支已删除）："
                    + legacyKeys + "｜当前生效：阈值=" + throttleSettings.ProtectHz
                    + "Hz 权重=" + throttleSettings.Weight + " 最大降幅=" + throttleSettings.MaxCutPercent
                    + "% 最小间隔=" + _renderMinIntervalMs + "ms");
            comboBoxLayoutMode.SelectedIndexChanged -= comboBoxLayoutMode_SelectedIndexChanged;
            comboBoxLayoutMode.Items.Clear();
            comboBoxLayoutMode.Items.AddRange(new object[] { "方格布局", "行布局" });
            comboBoxLayoutMode.SelectedItem = (_layoutMode == "Row") ? "行布局" : "方格布局";
            comboBoxLayoutMode.SelectedIndexChanged += comboBoxLayoutMode_SelectedIndexChanged;
            // ★ 修复【启动即崩】：相机枚举放在构造函数且无保护时，SDK DLL 缺失/驱动异常会直接中止启动。
            //   枚举失败仅记录日志并跳过，软件仍可进入界面（相机相关功能不可用，但可排查修复后再开）。
            try
            {
                DeviceListAcq();
            }
            catch (Exception exCamEnum)
            {
                try { _logger.WriteLog("相机枚举失败（已跳过，不影响启动）: " + exCamEnum.Message); } catch { }
            }
            cbImage = new MyCamera.cbOutputExdelegate(ImageCallBack);
            // ★P0：异常回调委托同样只创建一次并常驻（后续不再重建，避免已注册的旧委托失去引用被 GC）
            cbException = new MyCamera.cbExceptiondelegate(ExceptionCallBack);
            for (int i = 0; i < 12; ++i)
            {
                m_nBufSizeForDriver[i] = 0;
            }
            for (int i = 0; i < 12; ++i)
            {
                m_nFrames[i] = 0;
            }
            for (int i = 0; i < 12; ++i)
            {
                _inspectLocks[i] = new object();
                _inspectSignal[i] = new AutoResetEvent(false);
            }
            StartInspectWorkers();
            Thread jindu = new Thread(new ThreadStart(InitializeJobManager));
            jindu.IsBackground = true;
            frm3 = new Form3(this);//把Form1当参数传过去,在Form2中就可以使用Form1的变量和控件了

            f1 = new SubSet();

            frm5 = new Form5();
            jindu.Start();
            LoadUiThemeFromIni();
            CreateTabNav();
            ApplyModernUiTheme();
        }
        protected override Point ScrollToControl(Control activeControl)
        {
            return this.AutoScrollPosition;
        }

        private TextBox[] tbExposure;
        public int qqqq;
        // ★第26轮#18/#19：动态"方案历史"菜单项统一打此 Tag，清理时按 Tag 精确删除。
        //   取代原 item_sum 下标方案（该字段仅在启动装载段成功执行时赋值，条件又恒 false 从不裁剪）。
        private const string SchemeHistoryMenuTag = "scheme_history";
        CogJobManager manager1;
        CogToolGroup group_1;
        CogToolBlock block_1;
        CogToolGroup group_2;
        CogToolBlock block_2;
        CogToolGroup group_3;
        CogToolBlock block_3;
        CogToolGroup group_4;
        CogToolBlock block_4;
        CogToolGroup group_5;
        CogToolBlock block_5;
        CogToolGroup group_6;
        CogToolBlock block_6;
        CogToolGroup group_7;
        CogToolBlock block_7;
        CogToolGroup group_8;
        CogToolBlock block_8;
        CogToolGroup group_9;
        CogToolBlock block_9;
        CogToolGroup group_10;
        CogToolBlock block_10;
        CogToolGroup group_11;
        CogToolBlock block_11;
        CogToolGroup group_12;
        public CogToolBlock block_12;
        public CogToolBlock block_14;
        public CogToolBlock block_21;
        public CogToolBlock block_22;
        public CogToolBlock block_23;
        public CogToolBlock block_24;
        public CogToolBlock block_15;
        public CogToolBlock block_16;
        public CogToolBlock block_17;
        public CogToolBlock block_18;
        public CogToolBlock block_25;
        public CogToolBlock block_26;
        public CogToolBlock block_27;
        public CogToolBlock block_28;
        CogJobIndependent myIndependentJob;
        CogJobIndependent myIndependentJob2;
        CogJobIndependent myIndependentJob3;
        CogJobIndependent myIndependentJob4;
        CogJobIndependent myIndependentJob5;
        CogJobIndependent myIndependentJob6;
        CogJobIndependent myIndependentJob7;
        CogJobIndependent myIndependentJob8;
        CogJobIndependent myIndependentJob9;
        CogJobIndependent myIndependentJob10;
        CogJobIndependent myIndependentJob11;
        CogJobIndependent myIndependentJob12;
        private string _path1;
        /// <summary>
        /// 当前生效的方案路径。★2026-12-08：改为属性并在每次赋值时同步到
        /// <see cref="CommTriggerHelper.CurrentSchemePath"/>，供各协议轮询判断
        /// “PLC 请求的方案 == 当前方案”时直接回写返回值（不重复切换）。
        /// </summary>
        string path_1
        {
            get { return _path1; }
            set
            {
                _path1 = value;
                CommTriggerHelper.CurrentSchemePath = value;
            }
        }
        Stopwatch timewatch2;
        Stopwatch timewatch1;
        /// <summary>运行启动完成后才允许通讯/软触发拍照，避免开软件瞬间误触发（已收口到 JobService.CommTriggerArmed）。</summary>
        private string daoqi = "";
        private bool daoqi_popup_shown = false; // 防止重复弹窗
        int start1;
        private readonly StatisticsService _statistics = AppHost.Services.Resolve<StatisticsService>();
        private readonly JobService _jobs = AppHost.Services.Resolve<JobService>();
        Frm2 Frm2 = new Frm2();
        TimeSpan ti;
        int time;
        DirectoryInfo info1ok;
        DirectoryInfo info1ng;
        DirectoryInfo info2ok;
        DirectoryInfo info2ng;
        DirectoryInfo info3ok;
        DirectoryInfo info3ng;
        DirectoryInfo info4ok;
        DirectoryInfo info4ng;
        DirectoryInfo info3ok1;
        DirectoryInfo info4ok1;
        DirectoryInfo info1ok1;
        DirectoryInfo info2ok1;
        DirectoryInfo info5ok;
        DirectoryInfo info5ng;
        DirectoryInfo info6ok;
        DirectoryInfo info6ng;
        DirectoryInfo info7ok;
        DirectoryInfo info7ng;
        DirectoryInfo info8ok;
        DirectoryInfo info8ng;
        DirectoryInfo info9ok;
        DirectoryInfo info10ok;
        DirectoryInfo info11ok;
        DirectoryInfo info12ok;
        DirectoryInfo info9ng;
        DirectoryInfo info10ng;
        DirectoryInfo info11ng;
        DirectoryInfo info12ng;
        DirectoryInfo info9ok1;
        DirectoryInfo info10ok1;
        DirectoryInfo info11ok1;
        DirectoryInfo info12ok1;
        DirectoryInfo info5ok1;
        DirectoryInfo info6ok1;
        DirectoryInfo info7ok1;
        DirectoryInfo info8ok1;
        int timecount;
        Dictionary<string, int> d1 = new Dictionary<string, int>();
        Dictionary<string, int> d2 = new Dictionary<string, int>();
        Dictionary<string, int> d3 = new Dictionary<string, int>();
        Dictionary<string, int> d4 = new Dictionary<string, int>();
        Dictionary<string, int> d5 = new Dictionary<string, int>();
        Dictionary<string, int> d6 = new Dictionary<string, int>();
        Dictionary<string, int> d7 = new Dictionary<string, int>();
        Dictionary<string, int> d8 = new Dictionary<string, int>();
        Dictionary<string, int> d9 = new Dictionary<string, int>();
        Dictionary<string, int> d10 = new Dictionary<string, int>();
        Dictionary<string, int> d11 = new Dictionary<string, int>();
        Dictionary<string, int> d12 = new Dictionary<string, int>();
        List<FileInfo> ls1 = new List<FileInfo>();
        List<FileInfo> ls2 = new List<FileInfo>();
        string day1;
        string day2;

        private FlowLayoutPanel flowTabNav;
        private const int TabNavScrollBarGap = 16;
        private const int TabNavExtraLift = 4;
        private Button[] tabNavButtons;
        private TabPage[] tabNavPages;
        private Color[] _tabNavCameraBaseColors;
        private Label[] monitorTotalTimeLabels;
        private readonly ConfigService _config = AppHost.Services.Resolve<ConfigService>();
        private ClassIni duini = new ClassIni();
        #region 初始化
        /// <summary>
        /// 更新欢迎界面进度
        /// </summary>
        private void UpdateSplashProgress(int value, string status)
        {
            try
            {
                if (Frm2 != null)
                {
                    if (value >= 0 && value <= 100)
                    {
                        Frm2._progressValue = value;
                    }
                    Frm2._statusText = status ?? "";
                }
            }
            catch { }
        }

        /// <summary>★第61轮P2-4：根目录配置的来源标注。"没配"与"配了但识别不了、已回退"必须分开写——
        /// 前者是正常态，后者是现场最容易误判的（以为换了盘，其实一个字都没生效）。</summary>
        private static string RootSourceNote(string key, string raw, bool usedFallback, string fallbackDesc)
        {
            // ★修复：展示前先剥离 NUL——ini 值被写进不可见字符时，原样内插会把 NUL 带进日志文件。
            string shown = (raw ?? "").Replace("\0", "");
            if (string.IsNullOrEmpty(raw)) return "（" + key + " 未配置，" + fallbackDesc + "）";
            if (usedFallback) return "（★" + key + "=\"" + shown + "\" 去空白/成对引号后无内容，已回退" + fallbackDesc + "）";
            return "（按 " + key + "=\"" + shown + "\"）";
        }

        /// <summary>★第63轮 D-2：根目录可达性标注——"配了个盘但那个盘不在"要在启动就看得见，
        /// 而不是等第一张图存失败、再从"存图失败(累计 N 张)"的 30 秒限流提示反推半天。
        /// 本方法在 <see cref="InitializeJobManager"/> 的<b>后台线程</b>里跑（网络盘探测再慢也不卡界面）；
        /// 任何异常一律降级成"未确认"，绝不影响启动。
        /// 措辞边界：Directory.Exists 对"盘不在/目录未建/无权限"都返回假，所以只说"访问不到"，
        /// 不替现场断定是硬件故障。</summary>
        private static string RootReachNote(string root)
        {
            try
            {
                if (string.IsNullOrEmpty(root)) return "";
                string drive = Path.GetPathRoot(root);
                if (Directory.Exists(root)) return "（可达）";
                return "（★当前访问不到——盘 " + (string.IsNullOrEmpty(drive) ? root : drive)
                    + " 不在、目录未建或无权限，存图/统计会失败）";
            }
            catch (Exception ex) { return "（可达性未确认：" + ex.GetType().Name + "）"; }
        }

        private void InitializeJobManager()
        {
            try
            {
                try
                {
                    feng = 0;
                    cuntu = 0;
                    // ★第87轮：tongji 由界面启动读配置统一赋值（默认0），此处不再写0，避免后台初始化线程与配置加载竞态覆盖“连续显示”模式
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].ok1 = 0; _jobs.Myjobs[_i].roi = false; }
                    // ★复审修复：作业初始化同样会清掉 roi，相机1 的 ROI 菜单临时屏蔽槽位必须一起复位，
                    //   否则 RawCamera1=1 会被残留的 _activeRoiEditSlot=0 永久挡住。
                    if (_activeRoiEditSlot != -1) SetRoiMenuEditSlot(-1);
                    // 方案/作业初始化后，旧 record 不得在“切回结果”时重新挂到新 block 的画面上。
                    ClearLastResultRecords();
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].biaotou = "";
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].ng1 = 0;
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].IOyanshi = 0;
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].timewatch = new Stopwatch();
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].en = 0; _jobs.Myjobs[_i].address = ""; }
                    _jobs.myjob1.dlg = new FolderBrowserDialog();
                    _jobs.myjob2.dlg = new FolderBrowserDialog();
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].cuntu = true; _jobs.Myjobs[_i].xuanran = true; }
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].myTable = new DataTable();
                    // ★功能修复⑤（第41轮）：myTable1 = 未勾"表格"时的可手工编辑统计表（绑定后 ReadOnly=false），
                    //   原表 0 列 0 行 → 绑上去就是空网格，手工录入功能整个是死的。补齐与 myTable 同款两列。
                    _jobs.myjob1.myTable1 = new DataTable();
                    _jobs.myjob1.myTable1.Columns.Add("种类", typeof(String));
                    _jobs.myjob1.myTable1.Columns.Add("数量", typeof(String));
                    _jobs.myjob2.myTable1 = new DataTable();
                    _jobs.myjob2.myTable1.Columns.Add("种类", typeof(String));
                    _jobs.myjob2.myTable1.Columns.Add("数量", typeof(String));
                    int[] _changdu = { 0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110 };
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].danwu_cishu = 0; _jobs.Myjobs[_i].time = 0; _jobs.Myjobs[_i].changdu = _changdu[_i]; _jobs.Myjobs[_i].state = ""; _jobs.Myjobs[_i].triggerMode = ""; _jobs.Myjobs[_i].triggerZifu = ""; _jobs.Myjobs[_i].jieshouZifu = "null"; _jobs.Myjobs[_i].commTriggerPending = false; _jobs.Myjobs[_i].commTriggerPendingCount = 0; }
                    _jobs.myjob1.danwu_time = "";
                    _jobs.myjob2.danwu_time = "";
                    _jobs.myjob3.danwu_time = "";
                    _jobs.myjob4.danwu_time = "";
                    _jobs.myjob1.myhandle += new delegateHanndler(IO1OK);
                    _jobs.myjob1.myhandle1 += new delegateHanndler(IO1NG);
                    _jobs.myjob2.myhandle += new delegateHanndler(IO2OK);
                    _jobs.myjob2.myhandle1 += new delegateHanndler(IO2NG);
                    _jobs.myjob3.myhandle += new delegateHanndler(IO3OK);
                    _jobs.myjob3.myhandle1 += new delegateHanndler(IO3NG);
                    _jobs.myjob4.myhandle += new delegateHanndler(IO4OK);
                    _jobs.myjob4.myhandle1 += new delegateHanndler(IO4NG);
                    _jobs.myjob5.myhandle += new delegateHanndler(IO5OK);
                    _jobs.myjob5.myhandle1 += new delegateHanndler(IO5NG);
                    _jobs.myjob6.myhandle += new delegateHanndler(IO6OK);
                    _jobs.myjob6.myhandle1 += new delegateHanndler(IO6NG);
                    _jobs.myjob7.myhandle += new delegateHanndler(IO7OK);
                    _jobs.myjob7.myhandle1 += new delegateHanndler(IO7NG);
                    _jobs.myjob8.myhandle += new delegateHanndler(IO8OK);
                    _jobs.myjob8.myhandle1 += new delegateHanndler(IO8NG);
                    _jobs.myjob9.myhandle += new delegateHanndler(IO9OK);
                    _jobs.myjob9.myhandle1 += new delegateHanndler(IO9NG);
                    _jobs.myjob10.myhandle += new delegateHanndler(IO10OK);
                    _jobs.myjob10.myhandle1 += new delegateHanndler(IO10NG);
                    _jobs.myjob11.myhandle += new delegateHanndler(IO11OK);
                    _jobs.myjob11.myhandle1 += new delegateHanndler(IO11NG);
                    _jobs.myjob12.myhandle += new delegateHanndler(IO12OK);
                    _jobs.myjob12.myhandle1 += new delegateHanndler(IO12NG);
                    for (int _i = 0; _i < 12; _i++) _jobs.Myjobs[_i].Color = false;
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].tishi = false; _jobs.Myjobs[_i].modbustemp = false; _jobs.Myjobs[_i].dengluEn = false; }
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].runtime = 0; _jobs.Myjobs[_i].latencyMs = 0; _jobs.Myjobs[_i].runcishu = 0; _jobs.Myjobs[_i].index = -1; _jobs.Myjobs[_i].xianshi = 0; }
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].shijianEn = false; _jobs.Myjobs[_i].tcp = false; _jobs.Myjobs[_i].serial = false; }
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].newrecod = null; _jobs.Myjobs[_i].timespace = 100; }
                    int[] _master = { 0, 6, 12, 18, 24, 30, 36, 42, 48, 54, 60, 66 };
                    for (int _i = 0; _i < 12; _i++) { _jobs.Myjobs[_i].master = _master[_i]; _jobs.Myjobs[_i].trrigersum = 0; _jobs.Myjobs[_i].trriger = 0; }
                    jiankongshijian = 1000;
                    // ★第60轮：存图/统计根目录改为 ini 可配（camera/pathhead_root / statistics_root）
                    //   默认 E:\ 与改动前逐字一致；statistics_root 不设时跟随 pathhead_root。
                    // ★第61轮P2-4：这两键是"只读键"（软件不写回、配置窗没有格），所以生效值必须启动
                    //   点名一次——现场把盘符配错时，日志要能直接回答"现在按哪个根在存"，
                    //   否则只能从"图去哪了"反推（与废弃显示降频键点名同口径）。
                    string imgRootRaw = _config.ReadString("camera", "pathhead_root", "");
                    bool imgUsedFallback;
                    string imgRoot = PathLayout.NormalizeRoot(imgRootRaw, PathLayout.DefaultImageRoot, out imgUsedFallback);
                    string statRootRaw = _config.ReadString("camera", "statistics_root", "");
                    bool statUsedFallback;
                    string statRoot = PathLayout.NormalizeRoot(statRootRaw, imgRoot, out statUsedFallback);
                    RunLog.Root = statRoot;
                    _logger.WriteLog("存图/统计根目录｜存图=" + imgRoot
                        + RootSourceNote("pathhead_root", imgRootRaw, imgUsedFallback, "默认 " + PathLayout.DefaultImageRoot)
                        + RootReachNote(imgRoot)
                        + "｜统计=" + statRoot
                        + RootSourceNote("statistics_root", statRootRaw, statUsedFallback, "跟随存图根")
                        + (statRoot == imgRoot ? "" : RootReachNote(statRoot))
                        + "｜两键可在配置窗「存图/统计根目录」修改（双击选目录），改后需重启生效");
                    _jobs.myjob1.pathhead_ok = imgRoot + "fu1ok\\";
                    _jobs.myjob2.pathhead_ok = imgRoot + "fu2ok\\";
                    _jobs.myjob3.pathhead_ok = imgRoot + "fu3ok\\";
                    _jobs.myjob4.pathhead_ok = imgRoot + "fu4ok\\";
                    _jobs.myjob1.pathhead_ng = imgRoot + "fu1ng\\";
                    _jobs.myjob2.pathhead_ng = imgRoot + "fu2ng\\";
                    _jobs.myjob3.pathhead_ng = imgRoot + "fu3ng\\";
                    _jobs.myjob4.pathhead_ng = imgRoot + "fu4ng\\";
                    _jobs.myjob5.pathhead_ok = imgRoot + "fu5ok\\";
                    _jobs.myjob6.pathhead_ok = imgRoot + "fu6ok\\";
                    _jobs.myjob7.pathhead_ok = imgRoot + "fu7ok\\";
                    _jobs.myjob8.pathhead_ok = imgRoot + "fu8ok\\";
                    _jobs.myjob5.pathhead_ng = imgRoot + "fu5ng\\";
                    _jobs.myjob6.pathhead_ng = imgRoot + "fu6ng\\";
                    _jobs.myjob7.pathhead_ng = imgRoot + "fu7ng\\";
                    _jobs.myjob8.pathhead_ng = imgRoot + "fu8ng\\";
                    _jobs.myjob9.pathhead_ok = imgRoot + "fu9ok\\";
                    _jobs.myjob10.pathhead_ok = imgRoot + "fu10ok\\";
                    _jobs.myjob11.pathhead_ok = imgRoot + "fu11ok\\";
                    _jobs.myjob12.pathhead_ok = imgRoot + "fu12ok\\";
                    _jobs.myjob9.pathhead_ng = imgRoot + "fu9ng\\";
                    _jobs.myjob10.pathhead_ng = imgRoot + "fu10ng\\";
                    _jobs.myjob11.pathhead_ng = imgRoot + "fu11ng\\";
                    _jobs.myjob12.pathhead_ng = imgRoot + "fu12ng\\";
                    day1 = DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);   // ★ 存图子目录按日期命名（原为星期名，每周复用导致误删/堆叠）
                    _jobs.myjob1.fileng = new FileInfo(_jobs.myjob1.pathhead_ng + day1 + "\\");
                    _jobs.myjob2.fileng = new FileInfo(_jobs.myjob2.pathhead_ng + day1 + "\\");
                    _jobs.myjob1.fileok = new FileInfo(_jobs.myjob1.pathhead_ok + day1 + "\\");
                    _jobs.myjob2.fileok = new FileInfo(_jobs.myjob2.pathhead_ok + day1 + "\\");
                    _jobs.myjob3.fileng = new FileInfo(_jobs.myjob3.pathhead_ng + day1 + "\\");
                    _jobs.myjob3.fileok = new FileInfo(_jobs.myjob3.pathhead_ok + day1 + "\\");
                    _jobs.myjob4.fileng = new FileInfo(_jobs.myjob4.pathhead_ng + day1 + "\\");
                    _jobs.myjob4.fileok = new FileInfo(_jobs.myjob4.pathhead_ok + day1 + "\\");
                    _jobs.myjob5.fileng = new FileInfo(_jobs.myjob5.pathhead_ng + day1 + "\\");
                    _jobs.myjob6.fileng = new FileInfo(_jobs.myjob6.pathhead_ng + day1 + "\\");
                    _jobs.myjob5.fileok = new FileInfo(_jobs.myjob5.pathhead_ok + day1 + "\\");
                    _jobs.myjob6.fileok = new FileInfo(_jobs.myjob6.pathhead_ok + day1 + "\\");
                    _jobs.myjob7.fileng = new FileInfo(_jobs.myjob7.pathhead_ng + day1 + "\\");
                    _jobs.myjob7.fileok = new FileInfo(_jobs.myjob7.pathhead_ok + day1 + "\\");
                    _jobs.myjob8.fileng = new FileInfo(_jobs.myjob8.pathhead_ng + day1 + "\\");
                    _jobs.myjob8.fileok = new FileInfo(_jobs.myjob8.pathhead_ok + day1 + "\\");
                    _jobs.myjob9.fileng = new FileInfo(_jobs.myjob9.pathhead_ng + day1 + "\\");
                    _jobs.myjob9.fileok = new FileInfo(_jobs.myjob9.pathhead_ok + day1 + "\\");
                    _jobs.myjob10.fileng = new FileInfo(_jobs.myjob10.pathhead_ng + day1 + "\\");
                    _jobs.myjob10.fileok = new FileInfo(_jobs.myjob10.pathhead_ok + day1 + "\\");
                    _jobs.myjob11.fileng = new FileInfo(_jobs.myjob11.pathhead_ng + day1 + "\\");
                    _jobs.myjob11.fileok = new FileInfo(_jobs.myjob11.pathhead_ok + day1 + "\\");
                    _jobs.myjob12.fileng = new FileInfo(_jobs.myjob12.pathhead_ng + day1 + "\\");
                    _jobs.myjob12.fileok = new FileInfo(_jobs.myjob12.pathhead_ok + day1 + "\\");
                    timecount = 0;
                    info1ok = new DirectoryInfo(_jobs.myjob1.pathhead_ok + day1 + "\\");
                    info1ng = new DirectoryInfo(_jobs.myjob1.pathhead_ng + day1 + "\\");
                    info1ok1 = new DirectoryInfo(_jobs.myjob1.pathhead_ok);
                    info2ok1 = new DirectoryInfo(_jobs.myjob2.pathhead_ok);
                    info3ok1 = new DirectoryInfo(_jobs.myjob3.pathhead_ok);
                    info4ok1 = new DirectoryInfo(_jobs.myjob4.pathhead_ok);
                    info5ok1 = new DirectoryInfo(_jobs.myjob5.pathhead_ok);
                    info6ok1 = new DirectoryInfo(_jobs.myjob6.pathhead_ok);
                    info7ok1 = new DirectoryInfo(_jobs.myjob7.pathhead_ok);
                    info8ok1 = new DirectoryInfo(_jobs.myjob8.pathhead_ok);
                    info9ok1 = new DirectoryInfo(_jobs.myjob9.pathhead_ok);
                    info10ok1 = new DirectoryInfo(_jobs.myjob10.pathhead_ok);
                    info11ok1 = new DirectoryInfo(_jobs.myjob11.pathhead_ok);
                    info12ok1 = new DirectoryInfo(_jobs.myjob12.pathhead_ok);
                    // ★第82轮：删除原 8 路"按目录 CreationTime 判断是否清理当日 NG 目录"的启动逻辑。
                    //   该目录名就是今天(yyyyMMdd)，若目录是从备份复制或时钟异常时创建，CreationTime
                    //   与今天不一致就会把当日 NG 图全部删除；历史图片保留统一由 CleanupOldDayFolders
                    //   按目录名日期 + keepDays 清理，启动期不再做任何 NG 文件删除。
                    info2ok = new DirectoryInfo(_jobs.myjob2.pathhead_ok + day1 + "\\");
                    info2ng = new DirectoryInfo(_jobs.myjob2.pathhead_ng + day1 + "\\");
                    info3ok = new DirectoryInfo(_jobs.myjob3.pathhead_ok + day1 + "\\");
                    info3ng = new DirectoryInfo(_jobs.myjob3.pathhead_ng + day1 + "\\");
                    info4ok = new DirectoryInfo(_jobs.myjob4.pathhead_ok + day1 + "\\");
                    info4ng = new DirectoryInfo(_jobs.myjob4.pathhead_ng + day1 + "\\");
                    info5ok = new DirectoryInfo(_jobs.myjob5.pathhead_ok + day1 + "\\");
                    info5ng = new DirectoryInfo(_jobs.myjob5.pathhead_ng + day1 + "\\");
                    info6ok = new DirectoryInfo(_jobs.myjob6.pathhead_ok + day1 + "\\");
                    info6ng = new DirectoryInfo(_jobs.myjob6.pathhead_ng + day1 + "\\");
                    info7ok = new DirectoryInfo(_jobs.myjob7.pathhead_ok + day1 + "\\");
                    info7ng = new DirectoryInfo(_jobs.myjob7.pathhead_ng + day1 + "\\");
                    info8ok = new DirectoryInfo(_jobs.myjob8.pathhead_ok + day1 + "\\");
                    info8ng = new DirectoryInfo(_jobs.myjob8.pathhead_ng + day1 + "\\");
                    info9ok = new DirectoryInfo(_jobs.myjob9.pathhead_ok + day1 + "\\");
                    info9ng = new DirectoryInfo(_jobs.myjob9.pathhead_ng + day1 + "\\");
                    info10ok = new DirectoryInfo(_jobs.myjob10.pathhead_ok + day1 + "\\");
                    info10ng = new DirectoryInfo(_jobs.myjob10.pathhead_ng + day1 + "\\");
                    info11ok = new DirectoryInfo(_jobs.myjob11.pathhead_ok + day1 + "\\");
                    info11ng = new DirectoryInfo(_jobs.myjob11.pathhead_ng + day1 + "\\");
                    info12ok = new DirectoryInfo(_jobs.myjob12.pathhead_ok + day1 + "\\");
                    info12ng = new DirectoryInfo(_jobs.myjob12.pathhead_ng + day1 + "\\");
                    try
                    {
                        _jobs.myjob1.number = info1ok.GetFileSystemInfos().Length;
                        _jobs.myjob1.numberng = info1ng.GetFileSystemInfos().Length;
                        _jobs.myjob2.number = info2ok.GetFileSystemInfos().Length;
                        _jobs.myjob2.numberng = info2ng.GetFileSystemInfos().Length;
                        _jobs.myjob3.number = info3ok.GetFileSystemInfos().Length;
                        _jobs.myjob3.numberng = info3ng.GetFileSystemInfos().Length;
                        _jobs.myjob4.number = info4ok.GetFileSystemInfos().Length;
                        _jobs.myjob4.numberng = info4ng.GetFileSystemInfos().Length;
                        _jobs.myjob5.number = info5ok.GetFileSystemInfos().Length;
                        _jobs.myjob5.numberng = info5ng.GetFileSystemInfos().Length;
                        _jobs.myjob6.number = info6ok.GetFileSystemInfos().Length;
                        _jobs.myjob6.numberng = info6ng.GetFileSystemInfos().Length;
                        _jobs.myjob7.number = info7ok.GetFileSystemInfos().Length;
                        _jobs.myjob7.numberng = info7ng.GetFileSystemInfos().Length;
                        _jobs.myjob8.number = info8ok.GetFileSystemInfos().Length;
                        _jobs.myjob8.numberng = info8ng.GetFileSystemInfos().Length;
                        _jobs.myjob9.number = info9ok.GetFileSystemInfos().Length;
                        _jobs.myjob10.number = info10ok.GetFileSystemInfos().Length;
                        _jobs.myjob11.number = info11ok.GetFileSystemInfos().Length;
                        _jobs.myjob12.number = info12ok.GetFileSystemInfos().Length;
                        _jobs.myjob9.numberng = info9ng.GetFileSystemInfos().Length;
                        _jobs.myjob10.numberng = info10ng.GetFileSystemInfos().Length;
                        _jobs.myjob11.numberng = info11ng.GetFileSystemInfos().Length;
                        _jobs.myjob12.numberng = info12ng.GetFileSystemInfos().Length;

                    }
                    catch { }
                }
                catch (Exception ex)
                { _logger.WriteLog(ex.Message + "tu"); };

                time = 6;
                ti = new TimeSpan(time);

                _jobs.myjob1.out_end = 0;
                _jobs.myjob2.out_end = 0;
                _jobs.myjob3.out_end = 0;
                _jobs.myjob4.out_end = 0;
                _jobs.myjob5.out_end = 0;
                _jobs.myjob6.out_end = 0;
                _jobs.myjob7.out_end = 0;
                _jobs.myjob8.out_end = 0;
                _jobs.myjob9.out_end = 0;
                _jobs.myjob10.out_end = 0;
                _jobs.myjob11.out_end = 0;
                _jobs.myjob12.out_end = 0;
                _jobs.myjob1.path_number = "1";
                _jobs.myjob2.path_number = "2";
                _jobs.myjob3.path_number = "3";
                _jobs.myjob4.path_number = "4";
                _jobs.myjob5.path_number = "5";
                _jobs.myjob6.path_number = "6";
                _jobs.myjob7.path_number = "7";
                _jobs.myjob8.path_number = "8";
                _jobs.myjob9.path_number = "9";
                _jobs.myjob10.path_number = "10";
                _jobs.myjob11.path_number = "11";
                _jobs.myjob12.path_number = "12";
                start1 = 0;
                _jobs.myjob1.yun = 0;
                _jobs.myjob2.yun = 0;
                _jobs.myjob3.yun = 0;
                _jobs.myjob4.yun = 0;
                _jobs.myjob5.yun = 0;
                _jobs.myjob6.yun = 0;
                _jobs.myjob7.yun = 0;
                _jobs.myjob8.yun = 0;
                _jobs.myjob9.yun = 0;
                _jobs.myjob10.yun = 0;
                _jobs.myjob11.yun = 0;
                _jobs.myjob12.yun = 0;
                _jobs.yunxing = false;

                UpdateSplashProgress(5, "正在读取方案...");
                // ★ 方案加载是耗时大头：加载期间进度条缓慢爬升（5%→14%），避免进度条长时间停住
                System.Threading.CancellationTokenSource splashCts = new System.Threading.CancellationTokenSource();
                System.Threading.Tasks.Task splashTask = System.Threading.Tasks.Task.Run(() =>
                {
                    int v = 5;
                    while (!splashCts.IsCancellationRequested && v < 14)
                    {
                        System.Threading.Thread.Sleep(250);
                        v++;
                        UpdateSplashProgress(v, "正在加载方案...");
                    }
                });

                string pppp = AppDomain.CurrentDomain.BaseDirectory + "di.vpp";
                path_1 = _config.ReadString("path", "path_1", pppp).Replace("\0", "");
                // string ph = "QuickBuild1附件6.vpp";
                //path_1 = AppDomain.CurrentDomain.BaseDirectory + "di.vpp";
                _statistics.CreateDirectoryCsvPath(_jobs.myjob1.path_number);
                if (File.Exists(path_1))
                {
                    try
                    {
                        manager1 = (CogJobManager)CogSerializer.LoadObjectFromFile(path_1);
                _jobs.JobManager = manager1;
                        managerState = ManagerState.Loaded;
                        UpdateSplashProgress(15, "方案加载完成，正在初始化作业...");
                    }
                    catch (Exception ex)
                    {
                        // ★F4 修复（2026-09-20）：原实现把提示文字拼进 path_1（"xxx.vpp方案已损坏"）——
                        //   path_1 随后会写进 Menu.ini 历史（菜单留下可点必败的坏项）、显示到界面，
                        //   并污染后续 Path.GetDirectoryName 等用途。现 path_1 保持纯净，提示走日志与界面。
                        managerState = ManagerState.Failed;
                        _logger.WriteLog(ex.ToString() + "方案加载失败!");
                    }
                    finally
                    {
                        splashCts.Cancel();   // 停止爬升动画
                    }
                }
                else
                {
                    managerState = ManagerState.Failed;
                    _logger.WriteLog("方案文件不存在: " + path_1);
                }
                UpdateSplashProgress(18, "正在读取配置...");
                // ★ 修复（2026-09-06）：yanshi 非数字时 int.Parse 会抛异常，被下方大 catch 吞掉，
                //   导致 12 路作业绑定整段跳过、软件“假运行”（相机取流但永不判定）。改用 TryParse，失败时回退默认 5。
                int _yanshiMs;
                if (!int.TryParse(_config.ReadString("camera", "yanshi", "5"), out _yanshiMs))
                    _yanshiMs = 5;
                // ★G5-①修复：配置为负值时 Sleep 抛 ArgumentOutOfRangeException 被外层 catch("111") 吞掉
                //   → 其后 12 路作业绑定整段跳过（假运行）；故下限 0 必须保留。
                // ★2026-11-23 修复"界面设 80000ms 实际只等 2000ms"：上限原为 2000，与界面
                //   numericUpDown1.Maximum=120000 严重不匹配——现场为等设备重上电把延时设很大，
                //   却被这里静默钳到 2 秒，GigE 相机尚未就绪就开始枚举/开相机 → 启动报错 + 触发重连竞态。
                //   上限改为与界面一致的 120000（后台线程 Sleep，不冻结 UI），让设置真正生效；
                //   仍保留上限防手滑填超大值把启动线程睡死。
                _yanshiMs = Math.Max(0, Math.Min(120000, _yanshiMs));
                if (_yanshiMs > 2000)
                    _logger.WriteLog("启动延时等待相机就绪 " + _yanshiMs + "ms（配置 yanshi，超过旧钳位 2000ms 的新上限已生效）");
                Thread.Sleep(_yanshiMs);
                StreamReader sr = null;
                // ★N6：菜单项增删属 UI 操作，整段收口到 UI 线程——原实现后台线程裸操作 DropDownItems（Debug 抛跨线程异常/Release 竞态；F1 围栏未覆盖此段）
                // ★加固（2026-09-20）：本线程在构造函数里启动（jindu.Start()），此刻窗体句柄可能尚未创建
                //   （Application.Run 在 ctor 之后）——裸 Invoke 会抛句柄未创建并被外层 catch("111") 吞掉，
                //   连带其后的 12 路作业绑定整段跳过（偶发：方案加载快 + UI 构造慢的机器才撞）。故：句柄未创建则
                //   跳过菜单清理（锦上添花），且整段就近 try，失败只记日志、绝不上抛。
                if (!this.IsHandleCreated)
                    _logger.WriteLog("菜单历史清理跳过（窗体句柄未创建，不影响作业绑定）");
                else
                try
                {
                this.Invoke(new Action(() =>
                {
                    // ★第26轮#18/#19：原实现用字段 item_sum 记下"静态项个数"，再靠
                    //   `if (i > item_sum) ... RemoveAt(item_sum)` 裁剪动态历史项——但 item_sum 就是
                    //   本行取到的当前 Count，条件恒 false，这段裁剪从未生效；而 DropDownOpening
                    //   复用同一个 item_sum，本段一旦被跳过（句柄未创建）item_sum 恒 0，
                    //   那边就退化成 RemoveAt(0) 反复删除，把静态菜单项一项项删光。
                    //   现改为给动态历史项打 Tag，清理时按 Tag 精确删除，彻底摆脱下标。
                    try
                    {
                        sr = new StreamReader(Path.GetDirectoryName(path_1) + "\\Menu.ini");
                        int i = this.设置ToolStripMenuItem.DropDownItems.Count;
                        while (sr.Peek() >= 0)
                        {
                            string line = sr.ReadLine();
                            if (string.IsNullOrEmpty(line)) continue;
                            ToolStripMenuItem history = new ToolStripMenuItem(line);
                            history.Tag = SchemeHistoryMenuTag;   // ★第26轮#18/#19：标记为动态历史项
                            this.设置ToolStripMenuItem.DropDownItems.Insert(i, history);
                            i++;
                            history.Click += new EventHandler(menuitem_Click);
                        }
                        sr.Dispose();
                    }
                    catch
                    {
                        try { if (sr != null) sr.Dispose(); } catch { }
                    }
                    sr = null;
                }));
                }
                catch (Exception exMenu)
                {
                    _logger.WriteLog("菜单历史清理跳过（" + exMenu.Message + "），不影响作业绑定");
                }
                try
                {
                    sr = new StreamReader(Path.GetDirectoryName(path_1) + "\\Menu.ini");
                    int i = 0;
                    while (sr.Peek() >= 0)
                    {
                        i++;
                        sr.ReadLine();
                    }
                    sr.Dispose();
                    sr.Close();
                    if (i > 5)
                    {
                        FileStream stream = null;
                        try
                        {
                            stream = File.Open(Path.GetDirectoryName(path_1) + "\\Menu.ini", FileMode.OpenOrCreate, FileAccess.Write);
                            stream.Seek(0, SeekOrigin.Begin);
                            stream.SetLength(0);
                            stream.Flush();
                            stream.Close();
                        }
                        catch
                        {
                            stream.Flush();
                            stream.Close();
                        }
                    }
                }
                catch
                {
                    try
                    {
                        sr.Dispose();
                        sr.Close();
                    }
                    catch { }

                };
                // ★F1 修复（2026-09-20）：本段原为裸代码（无就近 try）——一旦抛异常（方案目录只读/无写权限、
                //   DropDownItems 为空时 [Count-1] 越界等），异常会被外层 catch(1148) 吞掉并【跳过
                //   999-1140 的 12 路作业绑定】→ block 全空（Form6 空白/Form9 崩溃/运行结果缺组），
                //   与 95b73da 修的是同一类病。现单独包 try 只记日志，绝不让它阻断后续绑定。
                try
                {
                    if (this.设置ToolStripMenuItem.DropDownItems[this.设置ToolStripMenuItem.DropDownItems.Count - 1].Text != path_1)
                    {
                        StreamWriter s = new StreamWriter(Path.GetDirectoryName(path_1) + "\\Menu.ini", true);
                        s.WriteLine(path_1);
                        s.Flush();
                        s.Close();
                    }
                }
                catch (Exception exMenu)
                {
                    _logger.WriteLog("Menu.ini 历史记录写入失败（已忽略，不影响后续作业绑定）: " + exMenu.Message);
                }
                // ★修复（2026-09-20 · 启动初始化被打断的根因）：
                //   本方法由独立后台线程启动（Form1.cs:297 new Thread(InitializeJobManager)），
                //   且 Debug 构建显式开启 Control.CheckForIllegalCrossThreadCalls=true（Form1.cs:227 S3 守卫）——
                //   后台线程直接设置界面控件 label75/label173 会抛"线程间操作无效"（日志中 ...111），
                //   该异常被下方外层 catch(1148) 吞掉后会【跳过 999-1140 的 12 路作业绑定】，
                //   最终 initialize_FormSet 里 myjobN.job 全为 null → block 全空：
                //   表现为 Form6 空白 / Form9 枚举崩溃 / 运行结果缺组 / 画面无流程数据。
                //   改为线程安全投递（SafeBeginInvoke 内部已 try/catch，句柄销毁时静默）。
                string _p1ForUi = path_1;
                try
                {
                    SafeBeginInvoke(new Action(() =>
                    {
                        try
                        {
                            label75.Text = _p1ForUi.Split('\\').Last();
                            label173.Text = _p1ForUi;
                            // ★F4：加载失败时在界面提示（不改动 path_1 本身，保持路径纯净可写回历史）
                            if (managerState == ManagerState.Failed)
                                label75.Text = label75.Text + "（方案已损坏或不存在）";
                        }
                        catch { }
                    }));
                }
                catch { }
                try
                {
                    wenjianjia = Path.GetDirectoryName(path_1);
                    _logger.WriteLog("方案文件夹:" + wenjianjia);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog(ex.Message);
                }
                try
                {
                    UpdateSplashProgress(19, "正在加载VisionPro作业...");
                    if (manager1.JobCount > 0)
                    {
                        manager1.UserQueueFlush();
                        manager1.FailureQueueFlush();
                        try
                        {
                            _jobs.myjob1.job = manager1.Job(0);
                            myIndependentJob = _jobs.myjob1.job.OwnedIndependent;
                            _jobs.myjob1.job.ImageQueueFlush();
                            _jobs.myjob1.Cogbmp = new CogImageFileBMP();
                            myIndependentJob.RealTimeQueueFlush();
                        }
                        catch (Exception ex1) { _logger.WriteLog("相机1 作业绑定失败: " + ex1.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(20, "正在加载作业 (1/12)...");

                        // path_1 = @".\test.vpp";

                    }
                    frm3.jobsum = manager1.JobCount;
                    if (manager1.JobCount > 1)
                    {


                        try
                        {
                            _jobs.myjob2.job = manager1.Job(1);
                            myIndependentJob2 = _jobs.myjob2.job.OwnedIndependent;
                            _jobs.myjob2.job.ImageQueueFlush();
                            _jobs.myjob2.Cogbmp = new CogImageFileBMP();
                            myIndependentJob2.RealTimeQueueFlush();
                        }
                        catch (Exception ex2) { _logger.WriteLog("相机2 作业绑定失败: " + ex2.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(21, "正在加载作业 (2/12)...");

                    }
                    if (manager1.JobCount > 2)
                    {

                        try
                        {
                            _jobs.myjob3.job = manager1.Job(2);
                            myIndependentJob3 = _jobs.myjob3.job.OwnedIndependent;
                            _jobs.myjob3.job.ImageQueueFlush();
                            _jobs.myjob3.Cogbmp = new CogImageFileBMP();
                            myIndependentJob3.RealTimeQueueFlush();
                        }
                        catch (Exception ex3) { _logger.WriteLog("相机3 作业绑定失败: " + ex3.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(22, "正在加载作业 (3/12)...");

                    }

                    if (manager1.JobCount > 3)
                    {
                        try
                        {
                            _jobs.myjob4.job = manager1.Job(3);

                            myIndependentJob4 = _jobs.myjob4.job.OwnedIndependent;
                            _jobs.myjob4.job.ImageQueueFlush();
                            _jobs.myjob4.Cogbmp = new CogImageFileBMP();
                            myIndependentJob4.RealTimeQueueFlush();
                        }
                        catch (Exception ex4) { _logger.WriteLog("相机4 作业绑定失败: " + ex4.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(23, "正在加载作业 (4/12)...");

                    }
                    if (manager1.JobCount > 4)
                    {
                        try
                        {
                            _jobs.myjob5.job = manager1.Job(4);

                            myIndependentJob5 = _jobs.myjob5.job.OwnedIndependent;
                            _jobs.myjob5.job.ImageQueueFlush();
                            _jobs.myjob5.Cogbmp = new CogImageFileBMP();
                            myIndependentJob5.RealTimeQueueFlush();
                        }
                        catch (Exception ex5) { _logger.WriteLog("相机5 作业绑定失败: " + ex5.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(24, "正在加载作业 (5/12)...");

                    }
                    if (manager1.JobCount > 5)
                    {
                        try
                        {
                            _jobs.myjob6.job = manager1.Job(5);

                            myIndependentJob6 = _jobs.myjob6.job.OwnedIndependent;
                            _jobs.myjob6.job.ImageQueueFlush();
                            _jobs.myjob6.Cogbmp = new CogImageFileBMP();
                            myIndependentJob6.RealTimeQueueFlush();
                        }
                        catch (Exception ex6) { _logger.WriteLog("相机6 作业绑定失败: " + ex6.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(25, "正在加载作业 (6/12)...");

                    }
                    if (manager1.JobCount > 6)
                    {
                        try
                        {
                            _jobs.myjob7.job = manager1.Job(6);

                            myIndependentJob7 = _jobs.myjob7.job.OwnedIndependent;
                            _jobs.myjob7.job.ImageQueueFlush();
                            _jobs.myjob7.Cogbmp = new CogImageFileBMP();
                            myIndependentJob7.RealTimeQueueFlush();
                        }
                        catch (Exception ex7) { _logger.WriteLog("相机7 作业绑定失败: " + ex7.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(26, "正在加载作业 (7/12)...");

                    }
                    if (manager1.JobCount > 7)
                    {
                        try
                        {
                            _jobs.myjob8.job = manager1.Job(7);

                            myIndependentJob8 = _jobs.myjob8.job.OwnedIndependent;
                            _jobs.myjob8.job.ImageQueueFlush();
                            _jobs.myjob8.Cogbmp = new CogImageFileBMP();
                            myIndependentJob8.RealTimeQueueFlush();
                        }
                        catch (Exception ex8) { _logger.WriteLog("相机8 作业绑定失败: " + ex8.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(27, "正在加载作业 (8/12)...");

                    }
                    if (manager1.JobCount > 8)
                    {
                        try
                        {
                            _jobs.myjob9.job = manager1.Job(8);

                            myIndependentJob9 = _jobs.myjob9.job.OwnedIndependent;
                            _jobs.myjob9.job.ImageQueueFlush();
                            _jobs.myjob9.Cogbmp = new CogImageFileBMP();
                            myIndependentJob9.RealTimeQueueFlush();
                        }
                        catch (Exception ex9) { _logger.WriteLog("相机9 作业绑定失败: " + ex9.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(28, "正在加载作业 (9/12)...");

                    }
                    if (manager1.JobCount > 9)
                    {
                        try
                        {
                            _jobs.myjob10.job = manager1.Job(9);

                            myIndependentJob10 = _jobs.myjob10.job.OwnedIndependent;
                            _jobs.myjob10.job.ImageQueueFlush();
                            _jobs.myjob10.Cogbmp = new CogImageFileBMP();
                            myIndependentJob10.RealTimeQueueFlush();
                        }
                        catch (Exception ex10) { _logger.WriteLog("相机10 作业绑定失败: " + ex10.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(29, "正在加载作业 (10/12)...");

                    }
                    if (manager1.JobCount > 10)
                    {
                        try
                        {
                            _jobs.myjob11.job = manager1.Job(10);

                            myIndependentJob11 = _jobs.myjob11.job.OwnedIndependent;
                            _jobs.myjob11.job.ImageQueueFlush();
                            _jobs.myjob11.Cogbmp = new CogImageFileBMP();
                            myIndependentJob11.RealTimeQueueFlush();
                        }
                        catch (Exception ex11) { _logger.WriteLog("相机11 作业绑定失败: " + ex11.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(30, "正在加载作业 (11/12)...");

                    }
                    if (manager1.JobCount > 11)
                    {
                        try
                        {
                            _jobs.myjob12.job = manager1.Job(11);

                            myIndependentJob12 = _jobs.myjob12.job.OwnedIndependent;
                            _jobs.myjob12.job.ImageQueueFlush();
                            _jobs.myjob12.Cogbmp = new CogImageFileBMP();
                            myIndependentJob12.RealTimeQueueFlush();
                        }
                        catch (Exception ex12) { _logger.WriteLog("相机12 作业绑定失败: " + ex12.Message); }   // ★N6：逐路独立 try，单路失败不再带走后续各路
                        UpdateSplashProgress(31, "正在加载作业 (12/12)...");

                    }
                }
                catch (Exception exBind)
                {
                    // ★F5 修复（2026-09-20）：原实现只记"无流程"——无法知道是哪一路/什么异常导致
                    //   12 路作业绑定中断（其后各路被整段跳过，且现场看不出）。补异常详情便于定位。
                    _logger.WriteLog("启动作业绑定中断（其后各相机路未绑定）: " + exBind.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.ToString() + "111");
                // ★G5-⑤修复：Loaded/Failed 赋值之前抛异常（读配置/建目录/枚举阶段）时 managerState
                //   永久停在 Loading → WaitForManagerLoaded 只会空转超时。异常出口兜底收敛为 Failed。
                if (managerState == ManagerState.Loading) managerState = ManagerState.Failed;
            };
            UpdateSplashProgress(35, "正在初始化UI配置...");
            // ★ 安全网：无论方案是否加载成功，都投递 initialize_FormSet，同时设置超时兜底
            // ★G5-②修复：本方法在后台线程、可能跑在 Application.Run 建句柄之前，而 SafeBeginInvoke
            //   对"句柄未创建"是静默丢弃 → initialize_FormSet 永不被执行，只能等 10 秒超时兜底。
            //   先有界等待句柄创建（最多 5s）再投递，投递失败/丢弃记日志。
            for (int wh = 0; wh < 50 && !this.IsHandleCreated && !_disposingFlag; wh++) Thread.Sleep(100);
            initialize_form initialize_form1 = new initialize_form(initialize_FormSet);
            if (this.IsHandleCreated && !_disposingFlag && !this.IsDisposed)
            {
                try { this.BeginInvoke(initialize_form1); }
                catch (Exception exDel) { _logger.WriteLog("initialize_FormSet 投递失败(转由超时兜底): " + exDel.Message); }
            }
            else
            {
                _logger.WriteLog("initialize_FormSet 未投递(句柄未创建或已释放)，转由 10s 超时兜底解除阻塞");
            }
            try
            {
                int waitMs = 0;
                while (qiehuanzhong == 1 && waitMs < 10000)
                {
                    Thread.Sleep(100);
                    waitMs += 100;
                }
                // ★ 兜底：如果 UI 线程 10 秒内没处理 initialize_FormSet，直接解除阻塞
                if (qiehuanzhong == 1)
                {
                    _logger.WriteLog("initialize_FormSet 超时未执行，兜底解除阻塞");
                    Frm2.start = 1;
                    qiehuanzhong = 0;
                }
                UpdateSplashProgress(40, "正在配置相机触发...");
                // ★G5-③修复：trriger_set 内部有裸控件/SDK 访问，一旦抛异常原实现把后面的
                //   UI_monitor 启动与 bnClose 置可用一并跳过（Debug 版几乎必抛）→ 界面统计永久冻结。
                //   拆开独立 try：触发配置失败只记日志，UI_monitor 必须起。
                try { trriger_set(); }
                catch (Exception exTrig) { _logger.WriteLog("启动 trriger_set 失败(UI_monitor 继续启动): " + exTrig.Message); }
                Thread.Sleep(50);
                EnsureUiMonitorRunning();
                // comboBox8_SelectedIndexChanged(null, null);
                // ★修复（2026-09-20）：同 988——本方法在后台线程且 Debug 开启跨线程校验，
                //   直接设置控件属性会抛"线程间操作无效"，抛出后将跳过本 try 剩余步骤（打开相机等）。改线程安全投递。
                try { SafeBeginInvoke(new Action(() => { try { bnClose.Enabled = true; } catch { } })); } catch { }
                UpdateSplashProgress(45, "正在打开相机...");
            }

            catch (Exception ex)
            {
                _logger.WriteLog(ex.ToString() + "222");
            };
            // ★F5 修复（2026-09-20）：启动侧补"方案绑定诊断"日志（与切型侧同款）——
            //   原启动侧无绑定诊断，出现"Form6 空白/Form9 崩溃/运行结果缺组"时无法从日志判断
            //   是 JobCount 不足还是某路 block 绑定失败。此处位于方法末（initialize_FormSet 已执行完
            //   或已超时兜底），无条件记录一次。
            try
            {
                int _diagJc0 = (manager1 != null) ? manager1.JobCount : -1;
                string _diagBind0 = "";
                for (int _bi0 = 0; _bi0 < 12; _bi0++)
                {
                    bool _okBind0 = _bi0 < _diagJc0 && _jobs.Myjobs[_bi0] != null
                        && _jobs.Myjobs[_bi0].job != null && _jobs.Myjobs[_bi0].block != null;
                    _diagBind0 += "相机" + (_bi0 + 1) + "=" + (_okBind0 ? "OK" : "null") + (_bi0 == 11 ? "" : " ");
                }
                _logger.WriteLog("启动方案绑定诊断: JobCount=" + _diagJc0 + " | block: " + _diagBind0);
            }
            catch { }
        }
        private void initialize_FormSet()
        {
            // ★ 无方案文件时跳过所有依赖 manager1 的初始化，让用户进配置窗加载方案
            if (manager1 == null || managerState == ManagerState.Failed)
            {
                this.WindowState = FormWindowState.Maximized;
                label133.Text = "未加载到方案文件，请在【配置窗】中加载方案后重新打开相机";
                _logger.WriteLog("方案未加载成功，跳过流程初始化，等待用户手动加载方案");
                // 必须解除阻塞：qiehuanzhong=0 解除后台线程等待，Frm2.start=1 关闭启动画面
                Frm2.start = 1;
                qiehuanzhong = 0;
                return;
            }
            string pppp = "";
            try
            {
                try
                {
                    UpdateSplashProgress(50, "正在初始化产品流程1...");
                    pppp = _config.ReadString("camera1", "fen", pppp).Replace("\0", "");
                    if (pppp.Contains("vpp"))
                    {
                        try
                        {
                            _jobs.myjob1.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\1\\" + pppp);
                            comboBox7.Text = pppp;
                        }
                        catch (Exception ex)
                        {
                            group_1 = _jobs.myjob1.job.VisionTool as CogToolGroup;
                            block_1 = group_1.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob1.block = block_1.Tools["CogToolBlock1"] as CogToolBlock;
                            _logger.WriteLog("分流程" + ex.Message);
                        }
                    }

                    else
                    {
                        group_1 = _jobs.myjob1.job.VisionTool as CogToolGroup;
                        block_1 = group_1.Tools["CogToolBlock1"] as CogToolBlock;
                        _jobs.myjob1.block = block_1.Tools["CogToolBlock1"] as CogToolBlock;
                    }
                    try
                    {
                        string aatemp = _jobs.myjob1.block.Outputs["tishi"].Value.ToString();
                        _jobs.myjob1.tishi = true;
                    }
                    catch
                    {
                        _jobs.myjob1.tishi = false;
                    }
                    if ((_jobs.myjob1.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                        _jobs.myjob1.Color = false;
                    else
                    {
                        _jobs.myjob1.Color = true;
                    }
                    _jobs.myjob1.output3 = "空";
                    for (int i = 0; i < _jobs.myjob1.block.Outputs.Count; i++)
                    {
                        if (_jobs.myjob1.block.Outputs[i].Name.Contains("ji"))
                        {
                            _jobs.myjob1.biaotou += _jobs.myjob1.block.Outputs[i].Name + ",";
                        }
                        if (_jobs.myjob1.block.Outputs[i].Name.Contains("buchang"))
                        {
                            _jobs.myjob1.zidongbaoguang = true;
                        }
                        if (_jobs.myjob1.block.Outputs[i].Name.Contains("Output3"))
                        {
                            _jobs.myjob1.output3 = "有";
                        }
                    }
                    _statistics.CreateDirectoryCsvPath(_jobs.myjob1.path_number);
                    //if(_jobs.myjob1.biaotou.Contains(","))
                    _statistics.CreateCsvPath(_jobs.myjob1.path_number, _jobs.myjob1.biaotou);
                }
                catch
                {
                    _logger.WriteLog("流程1初始化失败");
                }
                UpdateSplashProgress(55, "正在初始化产品流程2-8...");
                //td1 = new Thread(new ThreadStart(getrecord_1));
                //td1.Start();
                timewatch2 = new Stopwatch();
                timewatch1 = new Stopwatch();
                listBox2.Items.Add("产品类型:相机1");
                listBox2.Items.Add("检测数:");
                listBox2.Items.Add("OK数:");
                listBox2.Items.Add("NG数:");
                listBox2.Items.Add("合格率:");
                listBox2.Items.Add("~~~~~~~~~");
                listBox1.Items.Add("record");
                listBox1.Items.Add("record");
                listBox1.Items.Add("record");
                listBox1.Items.Add("record");
                listBox1.Items.Add("record");
                listBox3.Items.Add("record");
                listBox3.Items.Add("record");
                listBox3.Items.Add("record");
                listBox3.Items.Add("record");
                listBox3.Items.Add("record");
                listBox7.Items.Add("record");
                listBox7.Items.Add("record");
                listBox7.Items.Add("record");
                listBox7.Items.Add("record");
                listBox7.Items.Add("record");
                listBox6.Items.Add("record");
                listBox6.Items.Add("record");
                listBox6.Items.Add("record");
                listBox6.Items.Add("record");
                listBox6.Items.Add("record");
                listBox14.Items.Add("record");
                listBox14.Items.Add("record");
                listBox14.Items.Add("record");
                listBox14.Items.Add("record");
                listBox14.Items.Add("record");
                listBox15.Items.Add("record");
                listBox15.Items.Add("record");
                listBox15.Items.Add("record");
                listBox15.Items.Add("record");
                listBox15.Items.Add("record");
                listBox18.Items.Add("record");
                listBox18.Items.Add("record");
                listBox18.Items.Add("record");
                listBox18.Items.Add("record");
                listBox18.Items.Add("record");
                listBox17.Items.Add("record");
                listBox17.Items.Add("record");
                listBox17.Items.Add("record");
                listBox17.Items.Add("record");
                listBox17.Items.Add("record");
                listBox16.Items.Add("record");
                listBox16.Items.Add("record");
                listBox16.Items.Add("record");
                listBox16.Items.Add("record");
                listBox16.Items.Add("record");
                listBox23.Items.Add("record");
                listBox23.Items.Add("record");
                listBox23.Items.Add("record");
                listBox23.Items.Add("record");
                listBox23.Items.Add("record");
                listBox24.Items.Add("record");
                listBox24.Items.Add("record");
                listBox24.Items.Add("record");
                listBox24.Items.Add("record");
                listBox24.Items.Add("record");
                listBox25.Items.Add("record");
                listBox25.Items.Add("record");
                listBox25.Items.Add("record");
                listBox25.Items.Add("record");
                listBox25.Items.Add("record");
                dataGridView1.ReadOnly = true;
                dataGridView1.AllowUserToAddRows = false;
                // dataGridView1.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
                try
                {
                    if (manager1.JobCount > 1)
                    {
                        listBox2.Items.Add("产品类型:相机2");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera2", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob2.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\2\\" + pppp);
                                comboBox9.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_2 = _jobs.myjob2.job.VisionTool as CogToolGroup;
                                block_2 = group_2.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob2.block = block_2.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_2 = _jobs.myjob2.job.VisionTool as CogToolGroup;
                            block_2 = group_2.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob2.block = block_2.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob2.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob2.Color = false;
                        else
                            _jobs.myjob2.Color = true;
                        //  _jobs.myjob2.CogFifo = block_2.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                        //td2 = new Thread(new ThreadStart(getrecord_2));
                        // td2.Start();
                        dataGridView2.ReadOnly = true;
                        dataGridView2.AllowUserToAddRows = false;
                        //  dataGridView2.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
                        try
                        {
                            string aatemp = _jobs.myjob2.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob2.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob2.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob2.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob2.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob2.biaotou += _jobs.myjob2.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob2.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob2.zidongbaoguang = true;
                            }
                            if (_jobs.myjob2.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob2.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob2.path_number);
                        //if (_jobs.myjob2.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob2.path_number, _jobs.myjob2.biaotou);
                    }
                    if (manager1.JobCount > 2)
                    {
                        listBox2.Items.Add("产品类型:相机3");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera3", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob3.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\3\\" + pppp);
                                comboBox10.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_3 = _jobs.myjob3.job.VisionTool as CogToolGroup;
                                block_3 = group_3.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob3.block = block_3.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_3 = _jobs.myjob3.job.VisionTool as CogToolGroup;
                            block_3 = group_3.Tools["CogToolBlock1"] as CogToolBlock;
                            //  _jobs.myjob3.CogFifo = block_3.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob3.block = block_3.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob3.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob3.Color = false;
                        else
                            _jobs.myjob3.Color = true;
                        //td3 = new Thread(new ThreadStart(getrecord_3));
                        // td3.Start();
                        try
                        {
                            string aatemp = _jobs.myjob3.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob3.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob3.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob3.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob3.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob3.biaotou += _jobs.myjob3.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob3.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob3.zidongbaoguang = true;
                            }
                            if (_jobs.myjob3.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob3.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob3.path_number);
                        //if (_jobs.myjob3.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob3.path_number, _jobs.myjob3.biaotou);
                    }
                    if (manager1.JobCount > 3)
                    {
                        listBox2.Items.Add("产品类型:相机4");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera4", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob4.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\4\\" + pppp);
                                comboBox11.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_4 = _jobs.myjob4.job.VisionTool as CogToolGroup;
                                block_4 = group_4.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob4.block = block_4.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_4 = _jobs.myjob4.job.VisionTool as CogToolGroup;
                            block_4 = group_4.Tools["CogToolBlock1"] as CogToolBlock;

                            // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob4.block = block_4.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob4.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob4.Color = false;
                        else
                            _jobs.myjob4.Color = true;
                        // td4 = new Thread(new ThreadStart(getrecord_4));
                        // td4.Start();
                        try
                        {
                            string aatemp = _jobs.myjob4.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob4.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob4.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob4.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob4.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob4.biaotou += _jobs.myjob4.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob4.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob4.zidongbaoguang = true;
                            }
                            if (_jobs.myjob4.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob4.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob4.path_number);
                        // if (_jobs.myjob4.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob4.path_number, _jobs.myjob4.biaotou);
                    }
                    if (manager1.JobCount > 4)
                    {
                        listBox2.Items.Add("产品类型:相机5");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera5", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob5.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\5\\" + pppp);
                                comboBox12.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_5 = _jobs.myjob5.job.VisionTool as CogToolGroup;
                                block_5 = group_5.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob5.block = block_5.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }

                        }
                        else
                        {
                            group_5 = _jobs.myjob5.job.VisionTool as CogToolGroup;
                            block_5 = group_5.Tools["CogToolBlock1"] as CogToolBlock;

                            // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob5.block = block_5.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob5.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob5.Color = false;
                        else
                            _jobs.myjob5.Color = true;
                        // td5 = new Thread(new ThreadStart(getrecord_5));
                        //  td5.Start();
                        try
                        {
                            string aatemp = _jobs.myjob5.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob5.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob5.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob5.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob5.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob5.biaotou += _jobs.myjob5.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob5.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob5.zidongbaoguang = true;
                            }
                            if (_jobs.myjob5.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob5.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob5.path_number);
                        //   if (_jobs.myjob5.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob5.path_number, _jobs.myjob5.biaotou);
                    }
                    if (manager1.JobCount > 5)
                    {
                        listBox2.Items.Add("产品类型:相机6");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera6", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob6.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\6\\" + pppp);
                                comboBox13.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_6 = _jobs.myjob6.job.VisionTool as CogToolGroup;
                                block_6 = group_6.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob6.block = block_6.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_6 = _jobs.myjob6.job.VisionTool as CogToolGroup;
                            block_6 = group_6.Tools["CogToolBlock1"] as CogToolBlock;

                            // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob6.block = block_6.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob6.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob6.Color = false;
                        else
                            _jobs.myjob6.Color = true;
                        // td6 = new Thread(new ThreadStart(getrecord_6));
                        // td6.Start();
                        try
                        {
                            string aatemp = _jobs.myjob6.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob6.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob6.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob6.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob6.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob6.biaotou += _jobs.myjob6.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob6.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob6.zidongbaoguang = true;
                            }
                            if (_jobs.myjob6.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob6.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob6.path_number);
                        // if (_jobs.myjob6.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob6.path_number, _jobs.myjob6.biaotou);
                    }
                    if (manager1.JobCount > 6)
                    {
                        listBox2.Items.Add("产品类型:相机7");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera7", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob7.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\7\\" + pppp);
                                comboBox14.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_7 = _jobs.myjob7.job.VisionTool as CogToolGroup;
                                block_7 = group_7.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob7.block = block_7.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_7 = _jobs.myjob7.job.VisionTool as CogToolGroup;
                            block_7 = group_7.Tools["CogToolBlock1"] as CogToolBlock;

                            // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob7.block = block_7.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob7.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob7.Color = false;
                        else
                            _jobs.myjob7.Color = true;
                        //  td7 = new Thread(new ThreadStart(getrecord_7));
                        //  td7.Start();
                        try
                        {
                            string aatemp = _jobs.myjob7.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob7.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob7.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob7.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob7.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob7.biaotou += _jobs.myjob7.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob7.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob7.zidongbaoguang = true;
                            }
                            if (_jobs.myjob7.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob7.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob7.path_number);
                        //  if (_jobs.myjob7.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob7.path_number, _jobs.myjob7.biaotou);
                    }
                    if (manager1.JobCount > 7)
                    {
                        listBox2.Items.Add("产品类型:相机8");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera8", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob8.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\8\\" + pppp);
                                comboBox15.Text = pppp;
                            }
                            catch (Exception ex)
                            {
                                group_8 = _jobs.myjob8.job.VisionTool as CogToolGroup;
                                block_8 = group_8.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob8.block = block_8.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_8 = _jobs.myjob8.job.VisionTool as CogToolGroup;
                            block_8 = group_8.Tools["CogToolBlock1"] as CogToolBlock;

                            // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                            _jobs.myjob8.block = block_8.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob8.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob8.Color = false;
                        else
                            _jobs.myjob8.Color = true;
                        // td8 = new Thread(new ThreadStart(getrecord_8));
                        // td8.Start();
                        try
                        {
                            string aatemp = _jobs.myjob8.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob8.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob8.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob8.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob8.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob8.biaotou += _jobs.myjob8.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob8.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob8.zidongbaoguang = true;
                            }
                            if (_jobs.myjob8.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob8.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob8.path_number);
                        // if (_jobs.myjob8.biaotou.Contains(","))
                        _statistics.CreateCsvPath(_jobs.myjob8.path_number, _jobs.myjob8.biaotou);
                    }
                    if (manager1.JobCount > 8)
                    {
                        listBox2.Items.Add("产品类型:相机9");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera9", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob9.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\9\\" + pppp);
                            }
                            catch (Exception ex)
                            {
                                group_9 = _jobs.myjob9.job.VisionTool as CogToolGroup;
                                block_9 = group_9.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob9.block = block_9.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_9 = _jobs.myjob9.job.VisionTool as CogToolGroup;
                            block_9 = group_9.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob9.block = block_9.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob9.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob9.Color = false;
                        else
                            _jobs.myjob9.Color = true;
                        try
                        {
                            string aatemp = _jobs.myjob9.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob9.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob9.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob9.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob9.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob9.biaotou += _jobs.myjob9.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob9.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob9.zidongbaoguang = true;
                            }
                            if (_jobs.myjob9.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob9.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob9.path_number);
                        _statistics.CreateCsvPath(_jobs.myjob9.path_number, _jobs.myjob9.biaotou);
                    }
                    if (manager1.JobCount > 9)
                    {
                        listBox2.Items.Add("产品类型:相机10");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera10", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob10.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\10\\" + pppp);
                            }
                            catch (Exception ex)
                            {
                                group_10 = _jobs.myjob10.job.VisionTool as CogToolGroup;
                                block_10 = group_10.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob10.block = block_10.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_10 = _jobs.myjob10.job.VisionTool as CogToolGroup;
                            block_10 = group_10.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob10.block = block_10.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob10.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob10.Color = false;
                        else
                            _jobs.myjob10.Color = true;
                        try
                        {
                            string aatemp = _jobs.myjob10.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob10.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob10.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob10.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob10.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob10.biaotou += _jobs.myjob10.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob10.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob10.zidongbaoguang = true;
                            }
                            if (_jobs.myjob10.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob10.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob10.path_number);
                        _statistics.CreateCsvPath(_jobs.myjob10.path_number, _jobs.myjob10.biaotou);
                    }
                    if (manager1.JobCount > 10)
                    {
                        listBox2.Items.Add("产品类型:相机11");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera11", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob11.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\11\\" + pppp);
                            }
                            catch (Exception ex)
                            {
                                group_11 = _jobs.myjob11.job.VisionTool as CogToolGroup;
                                block_11 = group_11.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob11.block = block_11.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_11 = _jobs.myjob11.job.VisionTool as CogToolGroup;
                            block_11 = group_11.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob11.block = block_11.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob11.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob11.Color = false;
                        else
                            _jobs.myjob11.Color = true;
                        try
                        {
                            string aatemp = _jobs.myjob11.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob11.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob11.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob11.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob11.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob11.biaotou += _jobs.myjob11.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob11.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob11.zidongbaoguang = true;
                            }
                            if (_jobs.myjob11.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob11.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob11.path_number);
                        _statistics.CreateCsvPath(_jobs.myjob11.path_number, _jobs.myjob11.biaotou);
                    }
                    if (manager1.JobCount > 11)
                    {
                        listBox2.Items.Add("产品类型:相机12");
                        listBox2.Items.Add("检测数:");
                        listBox2.Items.Add("OK数:");
                        listBox2.Items.Add("NG数:");
                        listBox2.Items.Add("合格率:");
                        listBox2.Items.Add("~~~~~~~~~");
                        pppp = "";
                        pppp = _config.ReadString("camera12", "fen", pppp).Replace("\0", "");
                        if (pppp.Contains("vpp"))
                        {
                            try
                            {
                                _jobs.myjob12.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\12\\" + pppp);
                            }
                            catch (Exception ex)
                            {
                                group_12 = _jobs.myjob12.job.VisionTool as CogToolGroup;
                                block_12 = group_12.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob12.block = block_12.Tools["CogToolBlock1"] as CogToolBlock;
                                _logger.WriteLog("分流程" + ex.Message);
                            }
                        }
                        else
                        {
                            group_12 = _jobs.myjob12.job.VisionTool as CogToolGroup;
                            block_12 = group_12.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob12.block = block_12.Tools["CogToolBlock1"] as CogToolBlock;
                        }
                        if ((_jobs.myjob12.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                            _jobs.myjob12.Color = false;
                        else
                            _jobs.myjob12.Color = true;
                        try
                        {
                            string aatemp = _jobs.myjob12.block.Outputs["tishi"].Value.ToString();
                            _jobs.myjob12.tishi = true;
                        }
                        catch
                        {
                            _jobs.myjob12.tishi = false;
                        }
                        for (int i = 0; i < _jobs.myjob12.block.Outputs.Count; i++)
                        {
                            if (_jobs.myjob12.block.Outputs[i].Name.Contains("ji"))
                            {
                                _jobs.myjob12.biaotou += _jobs.myjob12.block.Outputs[i].Name + ",";
                            }
                            if (_jobs.myjob12.block.Outputs[i].Name.Contains("buchang"))
                            {
                                _jobs.myjob12.zidongbaoguang = true;
                            }
                            if (_jobs.myjob12.block.Outputs[i].Name.Contains("Output3"))
                            {
                                _jobs.myjob12.output3 = "有";
                            }
                        }
                        _statistics.CreateDirectoryCsvPath(_jobs.myjob12.path_number);
                        _statistics.CreateCsvPath(_jobs.myjob12.path_number, _jobs.myjob12.biaotou);
                    }
                }
                catch
                {
                    _logger.WriteLog("无流程2");
                }
                decimal devalue;
                // ★R7（第25轮）：ini 手改越界值(0/超大)或解析失败(devalue=0)原先直接赋给 Value，
                //   越界抛 ArgumentOutOfRangeException 落在启动巨型 try 里 = 后续初始化(12路绑定/开相机)被静默整体跳过。
                //   统一就近钳位（UI 与派生变量同取钳后值）。
                decimal.TryParse(_config.ReadString("camera", "yanshi", "5"), out devalue);
                devalue = ClampToNud(numericUpDown1, devalue);
                numericUpDown1.Value = devalue;

                // ★P0 修复（第41轮）camera_name 手改 ini 读取口径：name1-8 = ClampToNud 后 Math.Truncate
                //   取整（原小数直存 camera_name[]，与 NUD 实际显示/回写口径不齐）；name9-12 =
                //   ReadIniDecimalIntegral（缺键回退默认值、越界钳 1~255 并告警，原裸 TryParse 缺键即 0）。
                decimal.TryParse(_config.ReadString("camera", "name1", "1"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown9, devalue));
                camera_name[0] = devalue.ToString();
                numericUpDown9.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name2", "2"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown10, devalue));
                camera_name[1] = devalue.ToString();
                numericUpDown10.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name3", "3"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown11, devalue));
                camera_name[2] = devalue.ToString();
                numericUpDown11.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name4", "4"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown12, devalue));
                camera_name[3] = devalue.ToString();
                numericUpDown12.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name5", "5"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown13, devalue));
                camera_name[4] = devalue.ToString();
                numericUpDown13.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name6", "6"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown14, devalue));
                camera_name[5] = devalue.ToString();
                numericUpDown14.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name7", "7"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown15, devalue));
                camera_name[6] = devalue.ToString();
                numericUpDown15.Value = devalue;

                decimal.TryParse(_config.ReadString("camera", "name8", "8"), out devalue);
                devalue = Math.Truncate(ClampToNud(numericUpDown16, devalue));
                camera_name[7] = devalue.ToString();
                numericUpDown16.Value = devalue;

                devalue = CommGridHelper.ReadIniDecimalIntegral(_config.ReadString("camera", "name9", "9"), 9, 1, 255, "camera/name9", _logger.WriteLog);
                camera_name[8] = devalue.ToString();

                devalue = CommGridHelper.ReadIniDecimalIntegral(_config.ReadString("camera", "name10", "10"), 10, 1, 255, "camera/name10", _logger.WriteLog);
                camera_name[9] = devalue.ToString();

                devalue = CommGridHelper.ReadIniDecimalIntegral(_config.ReadString("camera", "name11", "11"), 11, 1, 255, "camera/name11", _logger.WriteLog);
                camera_name[10] = devalue.ToString();

                devalue = CommGridHelper.ReadIniDecimalIntegral(_config.ReadString("camera", "name12", "12"), 12, 1, 255, "camera/name12", _logger.WriteLog);
                camera_name[11] = devalue.ToString();


                UpdateSplashProgress(90, "正在读取相机参数...");
                Thread.Sleep(10);
                Frm2.start = 1;
                this.WindowState = FormWindowState.Maximized;
                checkedListBox1.Enabled = false;
                //CogFrameGrabberGigEs mf2 = new CogFrameGrabberGigEs();//获取已连接相机列表
                //if (mf2.Count == 0)
                //    MessageBox.Show("没有连接到相机！");
                Thread zhenlv = new Thread(new ThreadStart(zhenlv_1));
                zhenlv.IsBackground = true;
                zhenlv.Start();
                // ★ 2026-09-06 ④：授权过期时禁止自动打开相机（2037 门控）
                if (!_authExpired)
                {
                    // ★第32轮 A1：自动路径只看 _authExpired，界面"加密中"只挡手动按钮——此处把
                    //   "未确认授权却照常自动开相机"这一 fail-open 事实写进日志，便于现场追溯。
                    if (_authNotVerifiedFailOpen)
                        _logger.WriteLog("启动流程: 授权未确认通过（数据读不到/时间可疑），按 fail-open 设计仍自动开相机");
                    bnOpen_Click(null, null);
                }
                else
                    _logger.WriteLog("启动流程: 授权未通过，跳过自动开相机");
                display();
                try
                {
                    button1_Click(null, null);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("启动运行失败:" + ex.Message);
                }
                textBox19.Text = _config.ReadString("zhendongpan", "path", "").Replace("\0", "");
                if (_config.ReadString("camera", "cuntu", "存图限制").Replace("\0", "") == "存图限制")
                {
                    comboBox21.SelectedIndex = 0;
                    cuntu = 0;
                }
                else
                {
                    comboBox21.SelectedIndex = 1;
                    cuntu = 1;
                }
                // ★第53轮 P0-1：默认值原先写的是"统计限制"——ini 里没有 camera/tongji 键的机器
                //   （从没在设置页保存过）统计显示默认就是**关**，界面「检测数/OK数/NG数/合格率」
                //   四行永远停在没有数字的种子文本，现场只能读成"相机拍照次数漏了"。默认改开启。
                //   同时兼容历史错写：老版本保存段把统计项按"存图限制/存图释放"落盘（字串口径 bug）。
                string tongjiRaw = _config.ReadString("camera", "tongji", "统计释放").Replace("\0", "");
                // ★第87轮：tongji 取值 0=统计限制 1=统计释放 2=连续显示（连续运行相机也实时显示四行统计）
                bool tongjiOff = tongjiRaw == "统计限制" || tongjiRaw == "存图限制";
                int tongjiMode = tongjiOff ? 0 : (tongjiRaw == "连续显示" ? 2 : 1);
                comboBox22.SelectedIndex = tongjiMode;
                tongji = tongjiMode;
                ApplyStatisticsPanelLayout();   // ★第84轮：启动按已保存的统计开关决定右侧栏显隐（统计限制时图像区占满右侧）
                _statOffNoted = false;   // 关闭态也要补一次"(统计关闭)"说明
                // Replace("\0", "")
                if (_config.ReadString("camera", "qufan", "IO未反转").Replace("\0", "") == "IO未反转")
                {
                    shuchuqufan = "Accept";
                }
                else
                {
                    button31.Text = "IO已反转";
                    shuchuqufan = "Reject";
                }
                // this.dataGridView1.DataSource = _jobs.myjob1.myTable;//将List的数据绑定到DataGridView中
                // this.dataGridView2.DataSource = _jobs.myjob2.myTable;//将List的数据绑定到DataGridView中
                if (_config.ReadString("camera1", "biaoge", "false") == "true")
                {

                    checkBox11.CheckState = CheckState.Checked;
                }
                else
                {
                    dataGridView1.ReadOnly = false;
                    dataGridView1.DataSource = _jobs.myjob1.myTable1;
                    checkBox11.CheckState = CheckState.Unchecked;
                }
                if (_config.ReadString("camera2", "biaoge", "false") == "true")
                    checkBox8.CheckState = CheckState.Checked;
                else
                {
                    dataGridView2.ReadOnly = false;
                    checkBox8.CheckState = CheckState.Unchecked;
                    dataGridView2.DataSource = _jobs.myjob2.myTable1;
                }

                if (_config.ReadString("camera3", "biaoge", "false") == "true")
                    checkBox56.CheckState = CheckState.Checked;
                else
                    checkBox56.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera4", "biaoge", "false") == "true")
                    checkBox57.CheckState = CheckState.Checked;
                else
                    checkBox57.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera5", "biaoge", "false") == "true")
                    checkBox58.CheckState = CheckState.Checked;
                else
                    checkBox58.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera6", "biaoge", "false") == "true")
                    checkBox59.CheckState = CheckState.Checked;
                else
                    checkBox59.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera7", "biaoge", "false") == "true")
                    checkBox60.CheckState = CheckState.Checked;
                else
                    checkBox60.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera8", "biaoge", "false") == "true")
                    checkBox61.CheckState = CheckState.Checked;
                else
                    checkBox61.CheckState = CheckState.Unchecked;

                if (_config.ReadString("camera1", "shijianEn", "false") == "true")
                    checkBox3.CheckState = CheckState.Checked;
                else
                    checkBox3.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera2", "shijianEn", "false") == "true")
                    checkBox13.CheckState = CheckState.Checked;
                else
                    checkBox13.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera3", "shijianEn", "false") == "true")
                    checkBox18.CheckState = CheckState.Checked;
                else
                    checkBox18.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera4", "shijianEn", "false") == "true")
                    checkBox22.CheckState = CheckState.Checked;
                else
                    checkBox22.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera5", "shijianEn", "false") == "true")
                    checkBox36.CheckState = CheckState.Checked;
                else
                    checkBox36.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera6", "shijianEn", "false") == "true")
                    checkBox42.CheckState = CheckState.Checked;
                else
                    checkBox42.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera7", "shijianEn", "false") == "true")
                    checkBox48.CheckState = CheckState.Checked;
                else
                    checkBox48.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera8", "shijianEn", "false") == "true")
                    checkBox54.CheckState = CheckState.Checked;
                else
                    checkBox54.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera", "NG", "false") == "true")
                    checkBox71.CheckState = CheckState.Checked;
                else
                    checkBox71.CheckState = CheckState.Unchecked;

                // ★第90轮 P2：checkBox7 是相机1的“最近5次记录”勾选框，误读 [camera] NG 导致重启后状态错乱；
                //   与 checkBox6/14/... 对齐改读 camera1/chatu。
                if (_config.ReadString("camera1", "chatu", "false") == "true")
                    checkBox7.CheckState = CheckState.Checked;
                else
                    checkBox7.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera2", "chatu", "false") == "true")
                    checkBox6.CheckState = CheckState.Checked;
                else
                    checkBox6.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera3", "chatu", "false") == "true")
                    checkBox14.CheckState = CheckState.Checked;
                else
                    checkBox14.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera4", "chatu", "false") == "true")
                    checkBox12.CheckState = CheckState.Checked;
                else
                    checkBox12.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera5", "chatu", "false") == "true")
                    checkBox35.CheckState = CheckState.Checked;
                else
                    checkBox35.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera6", "chatu", "false") == "true")
                    checkBox41.CheckState = CheckState.Checked;
                else
                    checkBox41.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera7", "chatu", "false") == "true")
                    checkBox55.CheckState = CheckState.Checked;
                else
                    checkBox55.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera8", "chatu", "false") == "true")
                    checkBox53.CheckState = CheckState.Checked;
                else
                    checkBox53.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera9", "chatu", "false") == "true")
                    checkBox73.CheckState = CheckState.Checked;
                else
                    checkBox73.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera10", "chatu", "false") == "true")
                    checkBox79.CheckState = CheckState.Checked;
                else
                    checkBox79.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera11", "chatu", "false") == "true")
                    checkBox85.CheckState = CheckState.Checked;
                else
                    checkBox85.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera12", "chatu", "false") == "true")
                    checkBox91.CheckState = CheckState.Checked;
                else
                    checkBox91.CheckState = CheckState.Unchecked;
                tbExposure1.Text = _config.ReadString("camera1", "exposure", "1000");
                tbGain1.Text = _config.ReadString("camera1", "gain", "1");
                tbFrameRate1.Text = _config.ReadString("camera1", "rate", "500");
                if (_config.ReadString("camera1", "triggeren", "true") == "true")
                    checkBox5.CheckState = CheckState.Checked;
                else
                    checkBox5.CheckState = CheckState.Unchecked;


                if (_config.ReadString("camera1", "1", "false") == "true")
                    checkBox1.CheckState = CheckState.Checked;
                else
                    checkBox1.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera1", "2", "false") == "true")
                    checkBox2.CheckState = CheckState.Checked;
                else
                    checkBox2.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera", "datajilu", "false") == "true")
                    checkBox25.CheckState = CheckState.Checked;
                else
                {
                    checkBox25.CheckState = CheckState.Unchecked;
                    checkBox25_CheckedChanged(null, null);
                }
                //if (_config.ReadString("camera", "gongjujilu", "false") == "true")
                //    checkBox70.CheckState = CheckState.Checked;
                //else
                //{
                //    checkBox70.CheckState = CheckState.Unchecked;
                //    checkBox70_CheckedChanged(null, null);
                //}
                // ★输出时间（触发拍照/通讯触发共用）：控件已改 NumericUpDown，读回即应用到各路（无非法值可校验）。
                try
                {
                    int outT;
                    if (int.TryParse(_config.ReadString("camera1", "outtime", "100"), out outT) && outT >= 1
                        && nudOutTime != null && !nudOutTime.IsDisposed)
                    {
                        if (outT > nudOutTime.Maximum) outT = (int)nudOutTime.Maximum;
                        nudOutTime.Value = outT;
                    }
                }
                catch { }
                // ★连续运行模式的 IO 输出总时长（配置窗可编辑）：读回 ini 并应用到各路；
                //   控件为 NumericUpDown，赋值即触发 ValueChanged → 写回 12 路 timespaceContinuous。
                try
                {
                    int contOut;
                    if (int.TryParse(_config.ReadString("camera1", "outtime_cont", "100"), out contOut) && contOut >= 1
                        && nudContOut != null && !nudContOut.IsDisposed)
                    {
                        if (contOut > nudContOut.Maximum) contOut = (int)nudContOut.Maximum;
                        nudContOut.Value = contOut;
                    }
                }
                catch { }
                if (_config.ReadString("camera1", "serial", "true") == "true")
                    checkBox27.CheckState = CheckState.Checked;
                else
                    checkBox27.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera2", "serial", "true") == "true")
                    checkBox28.CheckState = CheckState.Checked;
                else
                    checkBox28.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera3", "serial", "true") == "true")
                    checkBox29.CheckState = CheckState.Checked;
                else
                    checkBox29.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera4", "serial", "true") == "true")
                    checkBox30.CheckState = CheckState.Checked;
                else
                    checkBox30.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera5", "serial", "true") == "true")
                    checkBox31.CheckState = CheckState.Checked;
                else
                    checkBox31.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera6", "serial", "true") == "true")
                    checkBox37.CheckState = CheckState.Checked;
                else
                    checkBox37.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera7", "serial", "true") == "true")
                    checkBox43.CheckState = CheckState.Checked;
                else
                    checkBox43.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera8", "serial", "true") == "true")
                    checkBox49.CheckState = CheckState.Checked;
                else
                    checkBox49.CheckState = CheckState.Unchecked;
                tbExposure2.Text = _config.ReadString("camera2", "exposure", "1000");
                tbGain2.Text = _config.ReadString("camera2", "gain", "1");
                tbFrameRate2.Text = _config.ReadString("camera2", "rate", "500");
                if (_config.ReadString("camera2", "triggeren", "true") == "true")
                    checkBox9.CheckState = CheckState.Checked;
                else
                    checkBox9.CheckState = CheckState.Unchecked;


                tbExposure3.Text = _config.ReadString("camera3", "exposure", "1000");
                tbGain3.Text = _config.ReadString("camera3", "gain", "1");
                tbFrameRate3.Text = _config.ReadString("camera3", "rate", "500");
                if (_config.ReadString("camera3", "triggeren", "true") == "true")
                    checkBox15.CheckState = CheckState.Checked;
                else
                    checkBox15.CheckState = CheckState.Unchecked;

                tbExposure4.Text = _config.ReadString("camera4", "exposure", "1000");
                tbGain4.Text = _config.ReadString("camera4", "gain", "1");
                tbFrameRate4.Text = _config.ReadString("camera4", "rate", "500");
                if (_config.ReadString("camera4", "triggeren", "true") == "true")
                    checkBox19.CheckState = CheckState.Checked;
                else
                    checkBox19.CheckState = CheckState.Unchecked;


                tbExposure5.Text = _config.ReadString("camera5", "exposure", "1000");
                tbGain5.Text = _config.ReadString("camera5", "gain", "1");
                tbFrameRate5.Text = _config.ReadString("camera5", "rate", "500");
                if (_config.ReadString("camera5", "triggeren", "true") == "true")
                    checkBox33.CheckState = CheckState.Checked;
                else
                    checkBox33.CheckState = CheckState.Unchecked;


                tbExposure6.Text = _config.ReadString("camera6", "exposure", "1000");
                tbGain6.Text = _config.ReadString("camera6", "gain", "1");
                tbFrameRate6.Text = _config.ReadString("camera6", "rate", "500");
                if (_config.ReadString("camera6", "triggeren", "true") == "true")
                    checkBox39.CheckState = CheckState.Checked;
                else
                    checkBox39.CheckState = CheckState.Unchecked;



                tbExposure7.Text = _config.ReadString("camera7", "exposure", "1000");
                tbGain7.Text = _config.ReadString("camera7", "gain", "1");
                tbFrameRate7.Text = _config.ReadString("camera7", "rate", "500");
                if (_config.ReadString("camera7", "triggeren", "true") == "true")
                    checkBox45.CheckState = CheckState.Checked;
                else
                    checkBox45.CheckState = CheckState.Unchecked;


                tbExposure8.Text = _config.ReadString("camera8", "exposure", "1000");
                tbGain8.Text = _config.ReadString("camera8", "gain", "1");
                tbFrameRate8.Text = _config.ReadString("camera8", "rate", "500");
                if (_config.ReadString("camera8", "triggeren", "true") == "true")
                    checkBox51.CheckState = CheckState.Checked;
                else
                    checkBox51.CheckState = CheckState.Unchecked;

                if (_config.ReadString("camera9", "biaoge", "false") == "true")
                    checkBox73.CheckState = CheckState.Checked;
                else
                    checkBox73.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera10", "biaoge", "false") == "true")
                    checkBox79.CheckState = CheckState.Checked;
                else
                    checkBox79.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera11", "biaoge", "false") == "true")
                    checkBox85.CheckState = CheckState.Checked;
                else
                    checkBox85.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera12", "biaoge", "false") == "true")
                    checkBox91.CheckState = CheckState.Checked;
                else
                    checkBox91.CheckState = CheckState.Unchecked;

                if (_config.ReadString("camera9", "jiankong", "true") == "true")
                    checkBox47.CheckState = CheckState.Checked;
                else
                    checkBox47.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera10", "jiankong", "true") == "true")
                    checkBox96.CheckState = CheckState.Checked;
                else
                    checkBox96.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera11", "jiankong", "true") == "true")
                    checkBox97.CheckState = CheckState.Checked;
                else
                    checkBox97.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera12", "jiankong", "true") == "true")
                    checkBox98.CheckState = CheckState.Checked;
                else
                    checkBox98.CheckState = CheckState.Unchecked;

                if (_config.ReadString("camera9", "shijianEn", "false") == "true")
                    checkBox77.CheckState = CheckState.Checked;
                else
                    checkBox77.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera10", "shijianEn", "false") == "true")
                    checkBox83.CheckState = CheckState.Checked;
                else
                    checkBox83.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera11", "shijianEn", "false") == "true")
                    checkBox89.CheckState = CheckState.Checked;
                else
                    checkBox89.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera12", "shijianEn", "false") == "true")
                    checkBox95.CheckState = CheckState.Checked;
                else
                    checkBox95.CheckState = CheckState.Unchecked;

                if (_config.ReadString("camera9", "serial", "true") == "true")
                    checkBox74.CheckState = CheckState.Checked;
                else
                    checkBox74.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera10", "serial", "true") == "true")
                    checkBox80.CheckState = CheckState.Checked;
                else
                    checkBox80.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera11", "serial", "true") == "true")
                    checkBox86.CheckState = CheckState.Checked;
                else
                    checkBox86.CheckState = CheckState.Unchecked;
                if (_config.ReadString("camera12", "serial", "true") == "true")
                    checkBox92.CheckState = CheckState.Checked;
                else
                    checkBox92.CheckState = CheckState.Unchecked;

                tbExposure9.Text = _config.ReadString("camera9", "exposure", "1000");
                tbGain9.Text = _config.ReadString("camera9", "gain", "1");
                tbFrameRate9.Text = _config.ReadString("camera9", "rate", "500");
                if (_config.ReadString("camera9", "triggeren", "true") == "true")
                    checkBox75.CheckState = CheckState.Checked;
                else
                    checkBox75.CheckState = CheckState.Unchecked;

                tbExposure10.Text = _config.ReadString("camera10", "exposure", "1000");
                tbGain10.Text = _config.ReadString("camera10", "gain", "1");
                tbFrameRate10.Text = _config.ReadString("camera10", "rate", "500");
                if (_config.ReadString("camera10", "triggeren", "true") == "true")
                    checkBox81.CheckState = CheckState.Checked;
                else
                    checkBox81.CheckState = CheckState.Unchecked;

                tbExposure11.Text = _config.ReadString("camera11", "exposure", "1000");
                tbGain11.Text = _config.ReadString("camera11", "gain", "1");
                tbFrameRate11.Text = _config.ReadString("camera11", "rate", "500");
                if (_config.ReadString("camera11", "triggeren", "true") == "true")
                    checkBox87.CheckState = CheckState.Checked;
                else
                    checkBox87.CheckState = CheckState.Unchecked;

                tbExposure12.Text = _config.ReadString("camera12", "exposure", "1000");
                tbGain12.Text = _config.ReadString("camera12", "gain", "1");
                tbFrameRate12.Text = _config.ReadString("camera12", "rate", "500");
                if (_config.ReadString("camera12", "triggeren", "true") == "true")
                    checkBox93.CheckState = CheckState.Checked;
                else
                    checkBox93.CheckState = CheckState.Unchecked;

                decimal.TryParse(_config.ReadString("time", "feng", "100"), out devalue);
                devalue = ClampToNud(numericUpDown22, devalue); // ★R7：同上钳位
                numericUpDown22.Value = devalue;
                feng = double.Parse(devalue.ToString());

                decimal.TryParse(_config.ReadString("time", "IOyanshi", "0"), out devalue);
                devalue = ClampToNud(numericUpDown5, devalue); // ★R7：同上钳位
                numericUpDown5.Value = devalue;

                decimal.TryParse(_config.ReadString("cuntu", "zhangshu", "200"), out devalue);
                devalue = ClampToNud(numericUpDown4, devalue); // ★R7：同上钳位
                zhangshu = devalue;
                numericUpDown4.Value = devalue;



                //this.FormBorderStyle = FormBorderStyle.FixedSingle;
                decimal.TryParse(_config.ReadString("time", "NG", "1000"), out devalue);
                devalue = ClampToNud(numericUpDown2, devalue); // ★R7：同上钳位
                jiankongshijian = (double)devalue;
                numericUpDown2.Value = devalue;


                // ★功能修复④（第41轮）：错误统计建表原只覆盖相机1-8 → 相机9-12 的 myTable 永无列，
                //   UpdateJobErrorTable 往无列表加行必抛、被下方空 catch 吞，且 dataGridView9-12 无 DataSource。
                for (int _i = 0; _i < 12; _i++)
                {
                    _jobs.Myjobs[_i].myTable.Clear();
                    DataRow dr = _jobs.Myjobs[_i].myTable.NewRow();
                    _jobs.Myjobs[_i].myTable.Rows.Add(dr);
                    _jobs.Myjobs[_i].myTable.Columns.Add("种类", typeof(String));
                    _jobs.Myjobs[_i].myTable.Columns.Add("数量", typeof(String));
                }
                // this.dataGridView1.DataSource = _jobs.myjob1.myTable;//将List的数据绑定到DataGridView中
                // this.dataGridView2.DataSource = _jobs.myjob2.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView3.DataSource = _jobs.myjob3.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView4.DataSource = _jobs.myjob4.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView5.DataSource = _jobs.myjob5.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView6.DataSource = _jobs.myjob6.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView7.DataSource = _jobs.myjob7.myTable;//将List的数据绑定到DataGridView中
                this.dataGridView8.DataSource = _jobs.myjob8.myTable;//将List的数据绑定到DataGridView中
                // ★功能修复④：相机9-12 绑定错误统计表（与上方建表循环扩到12配套）。
                this.dataGridView9.DataSource = _jobs.myjob9.myTable;
                this.dataGridView10.DataSource = _jobs.myjob10.myTable;
                this.dataGridView11.DataSource = _jobs.myjob11.myTable;
                this.dataGridView12.DataSource = _jobs.myjob12.myTable;
                baoguang_set();
                bnSetParam_Click(null, null);
                bnGetParam_Click(null, null);// ch:获取参数 | en:Get parameters
                bnStartGrab1.Enabled = false;
                bnStopGrab1.Enabled = true;
                try
                {
                    if (manager1.JobCount > 1)
                    {
                        bnStartGrab2.Enabled = false;
                        bnStopGrab2.Enabled = true;
                        bnSetParam2_Click(null, null);
                        bnGetParam2_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 2)
                    {
                        bnStartGrab3.Enabled = false;
                        bnStopGrab3.Enabled = true;
                        bnSetParam3_Click(null, null);
                        bnGetParam3_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 3)
                    {
                        bnStartGrab4.Enabled = false;
                        bnStopGrab4.Enabled = true;
                        bnSetParam4_Click(null, null);
                        bnGetParam4_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 4)
                    {
                        bnStartGrab5.Enabled = false;
                        bnStopGrab5.Enabled = true;
                        bnSetParam5_Click(null, null);
                        bnGetParam5_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 5)
                    {
                        bnStartGrab6.Enabled = false;
                        bnStopGrab6.Enabled = true;
                        bnSetParam6_Click(null, null);
                        bnGetParam6_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 6)
                    {
                        bnStartGrab7.Enabled = false;
                        bnStopGrab7.Enabled = true;
                        bnSetParam7_Click(null, null);
                        bnGetParam7_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 7)
                    {
                        bnStartGrab8.Enabled = false;
                        bnStopGrab8.Enabled = true;
                        bnSetParam8_Click(null, null);
                        bnGetParam8_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 8)
                    {
                        bnStartGrab9.Enabled = false;
                        bnStopGrab9.Enabled = true;
                        bnSetParam9_Click(null, null);
                        bnGetParam9_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 9)
                    {
                        bnStartGrab10.Enabled = false;
                        bnStopGrab10.Enabled = true;
                        bnSetParam10_Click(null, null);
                        bnGetParam10_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 10)
                    {
                        bnStartGrab11.Enabled = false;
                        bnStopGrab11.Enabled = true;
                        bnSetParam11_Click(null, null);
                        bnGetParam11_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                    if (manager1.JobCount > 11)
                    {
                        bnStartGrab12.Enabled = false;
                        bnStopGrab12.Enabled = true;
                        bnSetParam12_Click(null, null);
                        bnGetParam12_Click(null, null);// ch:获取参数 | en:Get parameters
                    }
                }
                catch
                {
                    _logger.WriteLog("无流程3");
                }

                // ★第33轮：裸 int.Parse——手改 [canshu]geshu 成非数字即在本巨型 try 内抛，被 catch 成
                //   "半初始化 + Frm2.start=1"（与本轮三协议 ini 读回段同型）。改安全读取 + 上限钳位。
                // ★第33轮复审②：原写法 int geshu = (int)ReadIniDecimal(...) 的强转是受检转换，
                //   手改 geshu=3000000000 解析得值但强转抛 OverflowException，钳位在其后拦不住；改 ReadIniInt（0..200）。
                int geshu = CommGridHelper.ReadIniInt(_config.ReadString("canshu", "geshu", "0"), 0, 0, 200, "canshu/geshu(方案下拉个数)", _logger.WriteLog);
                if (geshu > 0)
                {
                    for (int i = 0; i < geshu; i++)
                    {
                        comboBox38.Items.Add(_config.ReadString("canshu", (i + 1).ToString(), " "));
                    }
                    comboBox38.Text = _config.ReadString("canshu", "xuanze", " ");
                }
                qiehuanzhong = 0;
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.Message + "000");
                // Frm2.start = 1;
                Thread.Sleep(100);
                //if(ex.Message.Contains("未能找到文件"))
                //textBoxSolutionPath.Text = "无方案!!!!";
                Frm2.start = 1;
                qiehuanzhong = 0;


            };
        }
        Dictionary<string, string> dict1 = new Dictionary<string, string>();
        #endregion
        #region 删除存图
        // ★ 2026-09-11：存图保留天数（默认7），可在配置窗"存图限制"旁的可编辑控件设置，写回 ini [存图] baocun_tianshu。
        private int _saveImageKeepDays = 7;

        private System.Threading.Timer _saveImageCleanupTimer;   // ★第32轮 W1：定时器必须被字段钉住

        private void delete12()
        {
            // 使用Timer替代while+Sleep，避免永久阻塞线程池
            // ★第32轮 W1：原实现把 Timer 放在局部变量里，方法一返回就再无引用——.NET 不保证
            //   未被引用的 Timer 对象存活，GC 回收后回调永久停（表现为存图目录只增不减，
            //   且毫无报错）。现由字段持有，并防止重复调用叠加多个周期任务。
            if (_saveImageCleanupTimer != null) return;
            _saveImageCleanupTimer = new System.Threading.Timer((state) =>
            {
                try
                {
                    // ★ 存图子目录已按 yyyyMMdd 命名，按"目录名日期早于今天-N 天"清理，OK/NG 两侧 12 路统一处理。
                    int keepDays = _saveImageKeepDays;
                    for (int i = 0; i < 12; i++)
                    {
                        var m = _jobs.Myjobs[i];
                        if (m == null) continue;
                        CleanupOldDayFolders(m.pathhead_ok, keepDays);
                        CleanupOldDayFolders(m.pathhead_ng, keepDays);
                    }
                }
                catch (Exception ex)
                {
                    _logger.WriteLog(ex.Message + "删除存图");
                }
            }, null, 100000, 100000);
        }

        /// <summary>清理指定存图根目录下、目录名日期早于"今天-keepDays天"的子目录。</summary>
        private void CleanupOldDayFolders(string basePath, int keepDays)
        {
            if (string.IsNullOrEmpty(basePath) || !Directory.Exists(basePath)) return;
            try
            {
                DateTime today = DateTime.Today;
                foreach (string dir in Directory.GetDirectories(basePath))
                {
                    string name = Path.GetFileName(dir);
                    DateTime dirDate;
                    // 只处理 yyyyMMdd 日期目录，其它名字（非日期）不删，避免误删用户自建目录
                    if (DateTime.TryParseExact(name, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out dirDate))
                    {
                        if ((today - dirDate.Date).TotalDays > keepDays)
                        {
                            try { Directory.Delete(dir, true); }
                            catch (Exception ex) { _logger.WriteLog("删除旧存图失败: " + dir + " " + ex.Message); }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("清理存图目录异常: " + basePath + " " + ex.Message);
            }
        }
        #endregion
        #region 帧率检测
        private decimal? _cachedNumericUpDown6Value;
        private void zhenlv_1()
        {
            while (!_disposingFlag)
            {
                // ★第26轮建议11：本线程原先裸跑——间隔参数填 0 时 Sleep(0*1000-5)=Sleep(-5) 直接抛，
                //   异常沿线程体上抛让线程静默死亡，帧率显示从此永久冻结（只能重启）。整轮加守护 + 周期钳位。
                decimal sleepSeconds = _cachedNumericUpDown6Value ?? 1;   // 使用缓存值避免在后台线程直接读 UI 控件
                int cycleSec = decimal.ToInt32(sleepSeconds);
                if (cycleSec < 1) cycleSec = 1;                           // 兼作分母，0 会算出 Infinity
                int cycleMs = cycleSec * 1000 - 5;
                if (cycleMs < 1) cycleMs = 1;
                try
                {
                    int forword = _jobs.myjob1.sum;
                    Thread.Sleep(cycleMs);
                    if (_disposingFlag) break;
                    int now = _jobs.myjob1.sum;
                    zhen = ((now - forword) * 1.00F / cycleSec).ToString();
                }
                catch
                {
                    try { Thread.Sleep(1000); } catch { }   // 意外时退避，绝不让本线程退出，也不热自旋
                }
            }

        }
        #endregion
        private void jinduqiao()
        {
            // start1 = 0;

            Frm2.Show();
            Frm2.start = 0;
            while (!_disposingFlag)
                start1 = Frm2.end;

        }
        #region 创建设备列表
        private void DeviceListAcq()
        {
            // ch:创建设备列表 | en:Create Device List
            // ★第90轮 P2：移除 UI 线程全量 GC.Collect()——启动/点“查找设备”时一次 Gen2 全暂停会造成明显卡顿，
            //   设备枚举不依赖托管堆回收。
            cbDeviceList.Items.Clear();
            m_pDeviceList.nDeviceNum = 0;
            int nRet = MyCamera.MV_CC_EnumDevices_NET(MyCamera.MV_GIGE_DEVICE | MyCamera.MV_USB_DEVICE, ref m_pDeviceList);
            if (0 != nRet)
            {
                // ★2026-11-24：构造函数阶段(句柄未创建)枚举失败若弹 MessageBox，会卡在启动流程里、
                //   用户看到"软件起不来"。此时只记日志；手动点"查找设备"时句柄已创建，仍正常弹窗提示。
                string msg = "Enumerate devices fail! (0x" + HkRet(nRet) + ")";
                if (!IsHandleCreated || IsDisposed || _disposingFlag)
                    _logger.WriteLog("启动时设备枚举失败（已跳过，不影响软件启动）: " + msg);
                else
                    ShowErrorMsg("Enumerate devices fail!", nRet);
                return;
            }
            m_nDevNum = (int)m_pDeviceList.nDeviceNum;
            tbDevNum.Text = m_nDevNum.ToString("d");
            tbUseNum.Text = m_nDevNum.ToString("d");
            // ch:在窗体列表中显示设备名 | en:Display device name in the form list
            for (int i = 0; i < m_pDeviceList.nDeviceNum; i++)
            {
                MyCamera.MV_CC_DEVICE_INFO device = (MyCamera.MV_CC_DEVICE_INFO)Marshal.PtrToStructure(m_pDeviceList.pDeviceInfo[i], typeof(MyCamera.MV_CC_DEVICE_INFO));
                if (device.nTLayerType == MyCamera.MV_GIGE_DEVICE)
                {

                    MyCamera.MV_GIGE_DEVICE_INFO gigeInfo = (MyCamera.MV_GIGE_DEVICE_INFO)MyCamera.ByteToStruct(device.SpecialInfo.stGigEInfo, typeof(MyCamera.MV_GIGE_DEVICE_INFO));

                    if (gigeInfo.chUserDefinedName != "")
                    {
                        cbDeviceList.Items.Add("GEV: " + gigeInfo.chUserDefinedName + " (" + gigeInfo.chSerialNumber + ")");
                    }
                    else
                    {
                        cbDeviceList.Items.Add("GEV: " + gigeInfo.chManufacturerName + " " + gigeInfo.chModelName + " (" + gigeInfo.chSerialNumber + ")");
                    }
                }
                else if (device.nTLayerType == MyCamera.MV_USB_DEVICE)
                {
                    MyCamera.MV_USB3_DEVICE_INFO usbInfo = (MyCamera.MV_USB3_DEVICE_INFO)MyCamera.ByteToStruct(device.SpecialInfo.stUsb3VInfo, typeof(MyCamera.MV_USB3_DEVICE_INFO));
                    if (usbInfo.chUserDefinedName != "")
                    {
                        cbDeviceList.Items.Add("U3V: " + usbInfo.chUserDefinedName + " (" + usbInfo.chSerialNumber + ")");
                    }
                    else
                    {
                        cbDeviceList.Items.Add("U3V: " + usbInfo.chManufacturerName + " " + usbInfo.chModelName + " (" + usbInfo.chSerialNumber + ")");
                    }
                }
            }

            // ch:选择第一项 | en:Select the first item
            if (m_pDeviceList.nDeviceNum != 0)
            {
                cbDeviceList.SelectedIndex = 0;
            }


        }
        #endregion

        #region 启动流程与运行主控
        protected void getCode()
        {
            this.Invoke(new Action(() =>
            {
                pictureBox1.Image = QRCodeHelper.GetQRCodeBmp(identifier("Win32_DiskDrive", "Signature") + "M" + identifier("Win32_DiskDrive", "TotalHeads"));
            }));
        }
        #region 授权判定的时间基准加固（判定式不变，只防"没过期被误判成过期"）

        /// <summary>一次授权判定的输入快照：test.ini 三值 + 本次"今天" + 按原判定式算出的结果。</summary>
        private sealed class AuthSnapshot
        {
            public int V1;            // test.ini [1]/2 到期日（OA 天数）
            public int V2;            // test.ini [1]/3 起始日
            public int V3;            // test.ini [1]/4 上次运行日
            public int Now;           // 本次取到的"今天"（OA 天数）
            public bool Pass;         // v1>now && v2<=now && v3<=now —— 与历史判定式完全一致
            public bool ClockUnreliable;
            public bool DataMissing;  // 三个值一个都没读到（文件被占用/尚未就绪），不等于过期
        }

        // ★第82轮：授权文件路径统一收口（原三处硬编码 C:\Program Files\test.ini）。
        //   默认值不变，兼容既有客户机；需要换位置时在 code.ini 增加 [auth] test_ini_path=完整路径
        //   （相对路径按程序目录解析）。读取与写入必须走同一路径，避免授权状态分裂。
        private string _authIniPath;

        private string AuthIniPath()
        {
            string p = _authIniPath;
            if (!string.IsNullOrEmpty(p)) return p;
            string configured = "";
            try { configured = _config.ReadString("auth", "test_ini_path", ""); } catch { }
            configured = (configured ?? "").Replace("\0", "").Trim().Trim('"');
            if (configured.Length > 0 && !Path.IsPathRooted(configured))
                configured = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configured);
            p = configured.Length > 0 ? configured : @"C:\Program Files\test.ini";
            _authIniPath = p;
            return p;
        }

        /// <summary>
        /// 读一次 test.ini 并按原判定式算一次。★判定式未作任何放宽：v1&gt;now &amp;&amp; v2&lt;=now &amp;&amp; v3&lt;=now。
        /// 本方法只负责"取数 + 计算"，不写文件、不碰界面。
        /// </summary>
        private AuthSnapshot ReadAuthSnapshot()
        {
            var r = new AuthSnapshot();
            string authIniPath = AuthIniPath();
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    duini.ReadINIFile(authIniPath);
                    break;
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("授权快照: 读test.ini失败(第" + (attempt + 1) + "次): " + ex.Message);
                    if (attempt < 2)
                    {
                        try
                        {
                            string dir = Path.GetDirectoryName(authIniPath);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        }
                        catch { }
                        Thread.Sleep(100);
                    }
                }
            }
            string s1 = duini.ReadString("1", "2", "");
            string s2 = duini.ReadString("1", "3", "");
            string s3 = duini.ReadString("1", "4", "");
            r.DataMissing = (s1.Length == 0 && s2.Length == 0 && s3.Length == 0);
            int.TryParse(s1, out r.V1);
            int.TryParse(s2, out r.V2);
            int.TryParse(s3, out r.V3);
            r.Now = (int)DateTime.Now.ToOADate();
            r.Pass = (r.V1 > r.Now && r.V2 <= r.Now && r.V3 <= r.Now);
            r.ClockUnreliable = AuthClockLooksUnreliable(r.V1, r.V2, r.V3, r.Now);
            return r;
        }

        /// <summary>
        /// 判"未通过"时区分两种情形：真到期，还是系统时间不可信。
        /// 现场表现"每天开机第一次报到期、重开就正常"来自后者——夜间断电/CMOS 电池弱使 BIOS 时钟跑偏，
        /// 开机初期 W32Time 还没联网校时，此刻的 now 不是真正的今天。
        /// 只认这两种可疑：① 年份不在 2015~2037（掉电回到出厂年份等）；② 到期日仍在未来，却被
        /// "起始日未到"或"上次运行日在未来"挡住（时钟偏慢→v2&gt;now；时钟被回拨/上次写进了未来日期→v3&gt;now）。
        /// 真到期（v1&lt;=now）一律返回 false，不给任何宽限，避免把这里变成绕过口。
        /// </summary>
        /// <summary>
        /// 系统日期是否落在可信年份窗口（2015~2037）。夜间断电/CMOS 电池弱会让 BIOS 时钟掉回出厂年份，
        /// 或被带到未来年份——凡此种种，此刻的"今天"不是真正的今天，不能拿去做授权判定，更不能写回 test.ini。
        /// ★第30轮：从 AuthClockLooksUnreliable 抽出，供手动解码写入路径复用；异常计数值按不可信处理，
        ///   不再让 FromOADate 的 ArgumentOutOfRangeException 抛穿到启动流程。
        /// </summary>
        private static bool AuthSystemDateLooksSane(int nowOa)
        {
            int year;
            try { year = DateTime.FromOADate(nowOa).Year; }
            catch { return false; }
            return year >= 2015 && year <= 2037;
        }

        private static bool AuthClockLooksUnreliable(int v1, int v2, int v3, int now)
        {
            if (!AuthSystemDateLooksSane(now)) return true;
            if (v1 <= now) return false;                 // 真到期不给宽限，避免变成绕过口
            return v3 > now || v2 > now;
        }

        /// <summary>
        /// 上次运行日回写值。原实现无条件把 now 写回 [1]/4：开机时若系统时间被 BIOS 带到未来，
        /// 就会把未来日期钉进 test.ini，之后时钟纠正回来则恒有 v3&gt;now → 天天判"未通过"，
        /// 且回写被 v3&lt;=now 门控住，自己永远好不了（只能改文件）。
        /// 现改为：时钟可疑或数据没读到就不写；正常时每次最多前进 1 天，最坏只多锁一天、下次启动自愈。
        /// 返回 null 表示本次不回写。
        /// </summary>
        private static string AuthNextLastRunDay(AuthSnapshot a)
        {
            if (a.DataMissing || a.ClockUnreliable) return null;
            if (a.V3 <= 0 || a.V3 > a.Now) return null;
            return Math.Min(a.Now, a.V3 + 1).ToString();
        }

        /// <summary>
        /// 判"未通过"且属于"时间可疑/数据未读到"时，等几秒再判一次（最多 3 次，累计 6 秒）。
        /// 校时通常在这个窗口里完成，于是启动阶段就能拿到正确的今天，不必把界面打成"加密中"。
        /// 真到期不会进这个循环（AuthClockLooksUnreliable 对 v1&lt;=now 直接返回 false）。
        /// logTag 用于区分"启动解码"/"监控解码"两条调用路径。
        /// </summary>
        private AuthSnapshot RejudgeUntilClockSettles(string logTag)
        {
            var a = ReadAuthSnapshot();
            if (a.Pass || !(a.ClockUnreliable || a.DataMissing)) return a;
            int[] waits = { 1000, 2000, 3000 };
            for (int i = 0; i < waits.Length; i++)
            {
                _logger.WriteLog(logTag + ": 判为未通过但时间可疑(" + AuthDescribe(a)
                    + (a.DataMissing ? " 授权数据未读到" : "")
                    + ")，" + waits[i] / 1000 + "秒后重判");
                Thread.Sleep(waits[i]);
                a = ReadAuthSnapshot();
                if (a.Pass) { _logger.WriteLog(logTag + ": 重判通过，按正常授权处理"); return a; }
                if (!(a.ClockUnreliable || a.DataMissing)) return a;
            }
            return a;
        }

        private volatile bool _authEncryptedUiShown;
        private int _authSettleRetryRunning = 0;
        private int _authRestoreRetryRunning = 0;
        private int _lastDaoqiTick = 0;   // daoqi_jiankong 入口去抖用（Environment.TickCount，0=未跑过）

        /// <summary>OA 天数 → 日期文本（日志专用）。</summary>
        private static string AuthDateText(int oaDay)
        {
            if (oaDay <= 0) return "未记录";
            try { return DateTime.FromOADate(oaDay).ToString("yyyy-MM-dd"); }
            catch { return "无效"; }
        }

        /// <summary>
        /// ★第29轮：授权日志统一口径——只写"解码出来的到期日期 / 还剩多少天 / 系统日期 / 上次运行日"，
        ///   不再把 test.ini 里的原始计数值（47267、46268 这类 OA 天数）写进日志：客户拿到日志即可
        ///   反推到期日与起始日的编码规则。
        /// ★第31轮 S2：去掉"解码天数"（= 到期日 - 起始日，起始日在解码时写入 [1]/3）——有了到期日和这个
        ///   差值就能减回起始日，等于把解码日暴露出去，与上面的脱敏口径相悖。授权规模不再进日志。
        /// </summary>
        private static string AuthDescribe(AuthSnapshot a)
        {
            string left;
            if (a.V1 <= 0) left = "剩余=未知";
            else if (a.V1 > a.Now) left = "剩余" + (a.V1 - a.Now) + "天";
            else left = "已过期" + (a.Now - a.V1) + "天";
            return "到期日期=" + AuthDateText(a.V1) + " " + left
                + " 系统日期=" + AuthDateText(a.Now) + " 上次运行日=" + AuthDateText(a.V3);
        }

        /// <summary>
        /// 启动阶段 6 秒窗口内仍未校时时的后台自愈：每 30 秒按原判定式重判一次，最多 10 次（约 5 分钟）。
        /// 判为通过即就地清除 _authExpired 门控并恢复界面，操作工不必再重开软件。
        /// 只做"按原判定式重判"，不放宽任何条件；到期日已过的真过期会在第一次就退出循环。
        /// ★第30轮：不再绕道 daoqi_jiankong（该入口已加去抖，绕过去会被静默吞掉），直接走恢复。
        /// </summary>
        private void StartAuthClockSettleRetry()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _authSettleRetryRunning, 1, 0) != 0) return;
            Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Thread.Sleep(30000);
                        if (IsDisposed) return;
                        var a = ReadAuthSnapshot();
                        if (a.Pass)
                        {
                            _logger.WriteLog("授权自愈: 第" + (i + 1) + "次重判通过，恢复界面");
                            _authExpired = false;   // 与 dayz==1 同口径（Pass ⇒ 未过期）
                            _authNotVerifiedFailOpen = false;   // ★第32轮 A1：已确认通过，撤销 fail-open 标记
                            if (_authEncryptedUiShown) RestoreUiAfterAuthPass();
                            return;
                        }
                        if (!(a.ClockUnreliable || a.DataMissing))
                        {
                            _logger.WriteLog("授权自愈: 重判为真未通过(" + AuthDescribe(a) + ")，停止自愈");
                            return;
                        }
                        _logger.WriteLog("授权自愈: 第" + (i + 1) + "次重判仍时间可疑(系统日期=" + AuthDateText(a.Now) + ")，继续等待校时");
                    }
                }
                catch (Exception ex)
                {
                    try { _logger.WriteLog("授权自愈异常: " + ex.Message); } catch { }
                }
                finally { System.Threading.Interlocked.Exchange(ref _authSettleRetryRunning, 0); }
            });
        }

        /// <summary>把界面从"加密中"恢复回未加密态（与 Form1_Load 判为通过时的界面动作同口径）。</summary>
        private void RestoreUiAfterAuthPass()
        {
            try
            {
                this.Invoke(new Action(() =>
                {
                    try
                    {
                        // 操作工若正停在"解密"输入框上，不抢他的界面
                        if (textBox4 != null && (textBox4.Focused || button5.Focused))
                        {
                            _logger.WriteLog("授权自愈: 操作员正在输入解密码，本次不自动恢复界面，转入重试");
                            StartAuthRestoreRetry();
                            return;
                        }
                        for (int i = 0; i < 12; i++) checkedListBox1.SetItemChecked(i, true);
                        button1.Enabled = true;
                        button2.Enabled = true;
                        label12.Text = "";
                        button5.Visible = false;
                        label172.Visible = false;
                        textBox7.Visible = false;
                        textBox4.Visible = false;
                        pictureBox1.Visible = false;
                        tableLayoutPanel1.Visible = true;
                        _authEncryptedUiShown = false;
                    }
                    catch (Exception exInner) { _logger.WriteLog("授权自愈: 恢复界面异常: " + exInner.Message); }
                }));
            }
            catch (Exception exUi) { _logger.WriteLog("授权自愈: 恢复界面失败(窗体可能正在关闭): " + exUi.Message); }
        }

        /// <summary>
        /// ★第30轮：恢复动作被"操作员正在输入解密码"跳过后，界面会一直停在"加密中"而授权其实已通过
        /// （相机稳定时再无别的路径触发恢复）。此处每 30 秒重试一次、最多 10 次；
        /// 每轮都重新按原判定式判定，只有 Pass 才恢复——绝不拿上一轮的旧结论直接动界面。
        /// </summary>
        private void StartAuthRestoreRetry()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _authRestoreRetryRunning, 1, 0) != 0) return;
            Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Thread.Sleep(30000);
                        if (IsDisposed) return;
                        if (!_authEncryptedUiShown) return;   // 已由其它路径恢复
                        var a = ReadAuthSnapshot();
                        if (!a.Pass)
                        {
                            if (!(a.ClockUnreliable || a.DataMissing))
                            {
                                _logger.WriteLog("授权恢复重试: 重判为真未通过(" + AuthDescribe(a) + ")，停止重试");
                                return;
                            }
                            continue;   // 仍属时间可疑/数据未读到，等下一轮
                        }
                        _logger.WriteLog("授权恢复重试: 第" + (i + 1) + "次重判通过，重试恢复界面");
                        _authExpired = false;
                        _authNotVerifiedFailOpen = false;   // ★第32轮 A1：已确认通过，撤销 fail-open 标记
                        RestoreUiAfterAuthPass();
                        if (!_authEncryptedUiShown) return;
                    }
                    _logger.WriteLog("授权恢复重试: 已达最大次数，界面仍为加密中，请操作员离开解密输入框后重开或等待跨零点监控");
                }
                catch (Exception ex)
                {
                    try { _logger.WriteLog("授权恢复重试异常: " + ex.Message); } catch { }
                }
                finally { System.Threading.Interlocked.Exchange(ref _authRestoreRetryRunning, 0); }
            });
        }

        #endregion

        private void Form1_Load(object sender, EventArgs e)
        {
            // ★ 交互优先（2026-09-19）：挂只读消息过滤器，记录最后鼠标/键盘活动时间，
            //   供 TryClaimRenderBudget 在有人操作时临时放宽渲染限速；恒返回 false 不吞消息。
            _userActivityFilter = new UserActivityFilter(this);
            Application.AddMessageFilter(_userActivityFilter);

            // ★第51.6轮：挂"手动诊断"菜单入口。只加菜单项、失败也不影响启动（下面单独兜底）。
            try { InstallManualDiagnosisEntry(); }
            catch (Exception exMenu) { _logger.WriteLog("手动诊断菜单挂载失败: " + exMenu.Message); }

            // ★第53轮：挂"帧计数归因（只读）"入口（问题2 现场判读用）。同样失败不影响启动。
            try { InstallFrameAccountingEntry(); }
            catch (Exception exAcct) { _logger.WriteLog("帧计数归因菜单挂载失败: " + exAcct.Message); }

            int dayt = 0;
            int dayz = 0;
            int authV1 = 0;   // ★ 2026-09-07：授权到期日期（用于统一计算 _authExpired，见下方）
            string zhongjian = "22";

            // ★ 读取加密码，带重试（★第29轮：与 test.ini 同口径重试到 3 次。读空会让下方整个判定块
            //   被跳过、dayz 保持 0，界面直接显示"加密中"+二维码——冷启动时 code.ini 被杀软/索引
            //   短暂占用就可能读空，原实现只重试 1 次(200ms)不够。）
            string code = _config.ReadString("code1", "code2", "");
            for (int codeAttempt = 0; codeAttempt < 2 && code == ""; codeAttempt++)
            {
                Thread.Sleep(100 * (codeAttempt + 1));
                code = _config.ReadString("code1", "code2", "");
            }
            if (code == "")
                _logger.WriteLog("启动解码: 未读到加密码，配置文件可能损坏");

            // ★第29轮：test.ini 三值与"今天"统一由一次快照取（原实现 daoqi/dayt/解锁判断各读一次
            //   DateTime.Now，校时或跨零点正好落在中间就会自相矛盾）；判为未通过且属于"时间可疑/
            //   数据未读到"时，等 1s/2s/3s 重判，避免开机初期系统时间尚未联网校准就误报到期。
            //   判定式本身未作任何改动。
            var auth = RejudgeUntilClockSettles("启动解码");
            textBox7.Text = duini.ReadString("1", "1", "");
            _logger.WriteLog("启动解码: 授权信息 " + AuthDescribe(auth));

            // ★ 过期警告检查：与解锁判定共用同一个 now 快照
            // ★第29轮：时间可疑或授权数据没到时不弹"剩余0天"——时钟被 BIOS 带到未来时 c1-today 会变负，
            //   原来会据此弹"软件剩余时间0天，请联系厂家"，属于同一类误报。
            try
            {
                if (auth.V1 > 0 && (auth.V1 - auth.Now) <= 1 && !auth.ClockUnreliable && !auth.DataMissing)
                {
                    daoqi = "软件剩余时间" + Math.Max(0, auth.V1 - auth.Now) + "天，请联系厂家!";
                    _logger.WriteLog("启动解码: 过期警告触发, 剩余" + Math.Max(0, auth.V1 - auth.Now) + "天");
                }
                else
                    daoqi = "";
            }
            catch (Exception ex)
            {
                _logger.WriteLog("过期警告检查异常: " + ex.Message);
            }

            // ★ 解码核心逻辑
            if (code != "" && code.Length >= 7)
            {
                try
                {
                    // 安全提取到期日期偏移量
                    int offset = 0;
                    string last2 = code.Substring(code.Length - 2);
                    if (int.TryParse(last2, out offset) && offset >= 0 && offset + 5 <= code.Length)
                    {
                        string dateStr = code.Substring(offset, 5);
                        int parsedDate = 0;
                        if (int.TryParse(dateStr, out parsedDate))
                        {
                            dayt = parsedDate - auth.Now;   // ★第29轮：用同一次快照，不再另读 DateTime.Now
                        }
                        else
                        {
                            _logger.WriteLog("启动解码: 加密码日期段格式异常，无法解析");
                            // 重试一次
                            code = _config.ReadString("code1", "code2", "");
                            if (code != "" && code.Length >= 7)
                            {
                                last2 = code.Substring(code.Length - 2);
                                if (int.TryParse(last2, out offset) && offset >= 0 && offset + 5 <= code.Length)
                                {
                                    int.TryParse(code.Substring(offset, 5), out parsedDate);
                                    dayt = parsedDate - auth.Now;   // ★第29轮：用同一次快照，不再另读 DateTime.Now
                                }
                            }
                        }
                    }
                    else
                    {
                        _logger.WriteLog("启动解码: 加密码格式异常（偏移量无效）");
                        // 重试一次
                        code = _config.ReadString("code1", "code2", "");
                        if (code != "" && code.Length >= 7)
                        {
                            last2 = code.Substring(code.Length - 2);
                            if (int.TryParse(last2, out offset) && offset >= 0 && offset + 5 <= code.Length)
                            {
                                int parsedDate2 = 0;
                                int.TryParse(code.Substring(offset, 5), out parsedDate2);
                                dayt = parsedDate2 - auth.Now;   // ★第29轮：同一次快照
                            }
                        }
                    }

                    if (dayt >= 0 && code.Length >= 7)
                    {
                        int off = 0;
                        if (int.TryParse(code.Substring(code.Length - 2), out off) && off >= 0 && off + 5 <= code.Length)
                            zhongjian = code.Substring(off, 5);
                    }
                    else
                        zhongjian = auth.Now.ToString();   // ★第29轮：同一次快照（zhongjian 仅喂给 day2，day2 从不参与比较）

                    // ★ 解锁判断：判定式与历史完全一致（v1>now && v2<=now && v3<=now），
                    //   取值改自上面同一次快照，未作任何放宽。
                    authV1 = auth.V1;
                    if (auth.Pass)
                    {
                        dayz = 1;
                        // ★第29轮：授权数据已由上面"授权信息"那行记录，此处只写结论，避免同一份快照刷两遍
                        _logger.WriteLog("启动解码: 授权通过");
                    }
                    else
                    {
                        dayz = 0;
                        _logger.WriteLog("启动解码: 授权未通过"
                            + (auth.ClockUnreliable ? " [系统时间可疑]" : "")
                            + (auth.DataMissing ? " [test.ini授权数据未读到]" : ""));
                    }

                    // ★ 更新运行日期，确保下次启动仍能正常判断
                    // ★第29轮：改为 AuthNextLastRunDay —— 时间可疑或数据没到时不回写，正常时每次最多
                    //   前进 1 天。原实现无条件写 now，开机时钟被带到未来时会把未来日期钉进 test.ini，
                    //   之后时钟纠正就恒有 v3>now → 天天判"未通过"，且回写被 v3<=now 门控再也好不了。
                    string nextRunDay = AuthNextLastRunDay(auth);
                    if (nextRunDay != null)
                    {
                        try
                        {
                            duini.WriteString("1", "4", nextRunDay);
                            if (nextRunDay != auth.Now.ToString())
                            {
                                int writtenDay = 0;
                                int.TryParse(nextRunDay, out writtenDay);
                                _logger.WriteLog("启动解码: 系统日期(" + AuthDateText(auth.Now) + ")比上次运行日("
                                    + AuthDateText(auth.V3) + ")前进 " + (auth.Now - auth.V3)
                                    + " 天，上次运行日限步回写为 " + AuthDateText(writtenDay));
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog("启动解码: 更新运行日期失败: " + ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("启动解码异常: " + ex.Message);
                }
            }
            else if (code != "" && code.Length < 7)
            {
                _logger.WriteLog("启动解码: 加密码格式异常，无法解码");
            }
            // ★ 2026-09-07：统一计算授权门控。
            //   必须限定「确实读到有效到期日期 authV1>0」才算过期 —— 否则 test.ini 读取失败或字段为空时
            //   v1=0 会被误判成过期，进而阻止自动开相机（改动前无论授权结果如何都会自动开）。
            // ★第32轮 A1 更正（原注释把"界面显示加密中并禁用按钮"当作兜底依据，不成立）：
            //   dayz==0 的界面流程只挡操作员手动点按钮，挡不住启动期的自动路径（自动开相机与自动运行
            //   只看 _authExpired）。因此这是**有意 fail-open**：授权数据读不到/时间可疑时宁可让设备照常
            //   生产，也不允许把没到期的客户误锁机（第29轮的确立口径）。代价是"删掉/损坏 test.ini"
            //   同样会得到 _authExpired=false，即本门控不构成防拷贝手段，只防"到期后继续用"。
            _authExpired = (authV1 > 0 && dayz == 0);
            _authNotVerifiedFailOpen = (dayz == 0 && !_authExpired);
            if (_authExpired)
                _logger.WriteLog("启动解码: 授权门控生效，将跳过自动开相机");
            // ★第29轮：启动阶段 6 秒重判窗口仍没等到联网校时（或 test.ini 当时读不到）时，
            //   交给后台自愈每 30 秒按原判定式重判，校时完成后自动恢复界面，操作工不必重开软件。
            //   真到期（v1<=now）不会进这里，自愈循环第一次也会因"非可疑"直接退出。
            if (dayz == 0 && (auth.ClockUnreliable || auth.DataMissing))
            {
                _logger.WriteLog("启动解码: 本次未通过按[时间可疑/数据未读到]处理，启动后台自愈重判（判定式未放宽，通过才恢复）");
                StartAuthClockSettleRetry();
            }
            try
            {
                day2 = GetCPUSerialnumber(zhongjian);
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.Message + ":对比");
            };
            if (dayz == 0)
            {
                checkedListBox1.SetItemChecked(0, false);
                checkedListBox1.SetItemChecked(1, false);
                checkedListBox1.SetItemChecked(2, false);
                checkedListBox1.SetItemChecked(3, false);
                checkedListBox1.SetItemChecked(4, false);
                checkedListBox1.SetItemChecked(5, false);
                checkedListBox1.SetItemChecked(6, false);
                checkedListBox1.SetItemChecked(7, false);
                checkedListBox1.SetItemChecked(8, false);
                checkedListBox1.SetItemChecked(9, false);
                checkedListBox1.SetItemChecked(10, false);
                checkedListBox1.SetItemChecked(11, false);
                button2.Enabled = false;
                button1.Enabled = false;
                label12.Text = "加密中";
                button5.Visible = true;
                label172.Visible = true;
                textBox7.Visible = true;
                textBox4.Visible = true;
                pictureBox1.Visible = true;
                tableLayoutPanel1.Visible = false;
                getCode();
                _authEncryptedUiShown = true;   // ★第29轮：记住加密界面是本次判定挂上去的，校时后可安全恢复
            }
            else
            {
                _authEncryptedUiShown = false;
                checkedListBox1.SetItemChecked(0, true);
                checkedListBox1.SetItemChecked(1, true);
                checkedListBox1.SetItemChecked(2, true);
                checkedListBox1.SetItemChecked(3, true);
                checkedListBox1.SetItemChecked(4, true);
                checkedListBox1.SetItemChecked(5, true);
                checkedListBox1.SetItemChecked(6, true);
                checkedListBox1.SetItemChecked(7, true);
                checkedListBox1.SetItemChecked(8, true);
                checkedListBox1.SetItemChecked(9, true);
                checkedListBox1.SetItemChecked(10, true);
                checkedListBox1.SetItemChecked(11, true);
                button2.Enabled = true;
                button1.Enabled = true;
                Frm2.Show();
                Frm2.start = 0;
            }
            this.DesktopLocation = new Point(150, 150);

            label8.BringToFront();
            f1.getData += new SubSet.GetSeletionData(DataChangef1);
            f1.getData2 += new SubSet.GetSeletionData2(DataChangef2);
            f1.Show();
            f1.Visible = false;
            // —— 各协议“连接 1”启动加载（首次 Show 触发 Load：启动通道 / 自动连接），随后静默隐藏 ——
            // 连接 1 已收归“连接设备”管理器（Form1 旧入口全部改为打开管理器定位连接 1）：
            // 加载完成后立即 TopLevel=false 定型为“子窗体 + 隐藏”态。此后管理器嵌入连接 1 只是
            // 挂 Parent + Show，不再发生运行期 TopLevel 翻转（顶级→子级）引起的句柄重建；
            // 唯一一次降级成本被吸收在程序启动阶段。该 TopLevel=false 在进程内保持，不可再改回顶级。
            frm3.getData += new Form3.GetSeletionData(DataChange);
            frm3.Show();
            frm3.Visible = false;
            frm3.TopLevel = false;             // 无协议连接 1（Form3 主窗单例）
            _comm.Omron.getData += new FormOmron.GetSeletionData(DataChange_fins);
            _comm.Omron.Show();
            _comm.Omron.Visible = false;
            _comm.Omron.TopLevel = false;      // FINS 连接 1
            _comm.Modbustcp.getData += new FormModbus.GetSeletionData(DataChange_modbustcp);
            _comm.Modbustcp.Show();
            _comm.Modbustcp.Visible = false;
            _comm.Modbustcp.TopLevel = false;  // Modbus-TCP 连接 1
            _comm.ModbusRtu.getData += new FormModbusRtu.GetSeletionData(DataChange_modbusrtu);
            _comm.ModbusRtu.Show();
            _comm.ModbusRtu.Visible = false;
            _comm.ModbusRtu.TopLevel = false;  // Modbus-RTU 连接 1
            // 三菱 FX 编程口：预留项未接入管理器，仍由“三菱Fx编程口”菜单以顶级窗开合
            _comm.Melsec.Show();
            _comm.Melsec.Visible = false;
            frm5.Show();
            frm5.Visible = false;

            // 在监控画面动态添加总耗时标签
            CreateMonitorTimeLabels();

            // 初始化帧率间隔缓存（供后台线程安全读取）
            _cachedNumericUpDown6Value = numericUpDown6.Value;
            numericUpDown6.ValueChanged += (s_, e_) => _cachedNumericUpDown6Value = numericUpDown6.Value;

            // —— 启动前相机关卡复查（三个协议的连接 1）——
            // 兜底"误改 test.ini"导致的同协议相机归属冲突：启动阶段即写日志并明示，避免触发/反馈回写互相覆盖。
            try
            {
                if (_comm != null && _comm.Omron != null && _comm.Omron.ConfigIni != null)
                {
                    var startupIni = _comm.Omron.ConfigIni;
                    var conn1Conflicts = new System.Collections.Generic.List<string>();
                    string fc = CommCameraGuard.CheckStartupFins(startupIni, 1);
                    if (fc != null) conn1Conflicts.Add("FINS 连接 1：\r\n" + fc);
                    string mc = CommCameraGuard.CheckStartupModbusTcp(startupIni, 1);
                    if (mc != null) conn1Conflicts.Add("Modbus-TCP 连接 1：\r\n" + mc);
                    string rc = CommCameraGuard.CheckStartupModbusRtu(startupIni, 1);
                    if (rc != null) conn1Conflicts.Add("Modbus-RTU 连接 1：\r\n" + rc);
                    if (conn1Conflicts.Count > 0)
                    {
                        foreach (var m in conn1Conflicts)
                        {
                            try { _logger.WriteLog("启动复查-相机归属冲突: " + m.Replace("\r\n", " | ")); } catch { }
                        }
                        System.Windows.Forms.MessageBox.Show(
                            "检测到「相机归属冲突」，以下协议连接 1 配置被同协议其它连接占用，连接 1 已阻止自动启动。\r\n"
                            + "为避免触发/反馈回写互相覆盖，请在占用相机的连接里清空冲突项并保存，再重启软件使配置生效。\r\n\r\n"
                            + string.Join("\r\n\r\n", conn1Conflicts),
                            "相机归属冲突 - 连接已阻止启动",
                            System.Windows.Forms.MessageBoxButtons.OK,
                            System.Windows.Forms.MessageBoxIcon.Warning);
                    }
                }
            }
            catch { }

            // ★ 2026-09-11：读取存图保留天数（配置窗可编辑，写回 [存图] baocun_tianshu；默认7）
            try
            {
                int keep;
                if (int.TryParse(_config.ReadString("存图", "baocun_tianshu", "7"), out keep) && keep >= 1)
                {
                    _saveImageKeepDays = keep;
                    if (numericUpDown_saveDays != null && !numericUpDown_saveDays.IsDisposed)
                        numericUpDown_saveDays.Value = keep;
                }
            }
            catch { }

            // ★存图/统计根目录（单一设置）：把当前生效值回显到配置窗文本框；
            //   实际生效值在 InitializeJobManager（后台线程）一次性读取，故改后需重启才生效。
            try
            {
                string rootShow = PathLayout.NormalizeRoot(_config.ReadString("camera", "pathhead_root", ""), PathLayout.DefaultImageRoot);
                _rootDirPersisted = rootShow;   // ★记下当前生效根：文本框值没变就不重复写 ini（防失焦覆盖统计根）
                if (tbRootDir != null && !tbRootDir.IsDisposed)
                    tbRootDir.Text = rootShow;
            }
            catch { }

            // ★ 2026-09-11：启动自动清理任务，删除超过 7 天的存图目录（原 delete12 从未被调用，导致目录只增不减占满磁盘）
            //   info*ok1 已在 InitializeJobManager 中赋值，safe 挂在此处；Timer 首跑延时 100 秒，避开启动期 IO 高峰。
            try { delete12(); }
            catch (Exception ex) { _logger.WriteLog("启动删除存图任务失败: " + ex.Message); }
        }

        /// <summary>
        /// 动态创建总耗时标签（叠加在监控画面每个相机 groupBox 标题栏，位于耗时右侧）
        /// </summary>
        private void CreateMonitorTimeLabels()
        {
            monitorTotalTimeLabels = new Label[12];
            // 监控画面对应的 groupBox (按相机1~12顺序)
            GroupBox[] boxes = new GroupBox[]
            {
                groupBox5,  groupBox1,  groupBox8,  groupBox7,
                groupBox18, groupBox19, groupBox22, groupBox21,
                groupBox20, groupBox27, groupBox28, groupBox29
            };
            for (int i = 0; i < 12; i++)
            {
                var lb = new Label();
                lb.AutoSize = true;
                // 放在 runtime 标签(54,0)右侧，预留足够空间
                lb.Location = new System.Drawing.Point(115, 0);
                lb.Margin = new Padding(2, 0, 2, 0);
                lb.Name = "lblTotalTime" + (i + 1);
                lb.Size = new System.Drawing.Size(53, 12);
                lb.Text = "总:0ms";
                lb.ForeColor = Color.Blue;
                boxes[i].Controls.Add(lb);
                monitorTotalTimeLabels[i] = lb;
            }
        }

        SubSet f1;
        private static string GetCPUSerialnumber(string ttt)
        {
            string cpuSerialnumber = string.Empty;
            using (MD5 md5Hash = MD5.Create())
            {
                byte[] data = md5Hash.ComputeHash(Encoding.UTF8.GetBytes(identifier("Win32_DiskDrive", "Signature") + "M" + identifier("Win32_DiskDrive", "TotalHeads")));
                byte[] data1 = new byte[] { 0x16, 0xa2, 0xa8 };
                // byte[] data2 = md5Hash.ComputeHash(Encoding.UTF8.GetBytes(strID));
                byte[] data2 = md5Hash.ComputeHash(Encoding.UTF8.GetBytes("123"));
                StringBuilder sBuilder = new StringBuilder();
                for (int i = 0; i < data.Length; i++)
                {

                    sBuilder.Append(data[i].ToString("x2"));
                }
                sBuilder.Append(ttt);
                for (int i = 0; i < data2.Length; i++)
                {
                    sBuilder.Append(data2[i].ToString("x2"));
                }
                sBuilder.Append(data.Length * 2);
                string id = sBuilder.ToString();
                cpuSerialnumber = id;
            }
            return cpuSerialnumber;
        }
        /// <summary>
        /// 获取硬件标识符
        /// </summary>
        /// <param name="wmiClass"></param>
        /// <param name="wmiProperty"></param>
        /// <returns></returns>
        private static string identifier(string wmiClass, string wmiProperty)
        {
            string result = "";
            try
            {
                System.Management.ManagementClass mc =
             new System.Management.ManagementClass(wmiClass);
                System.Management.ManagementObjectCollection moc = mc.GetInstances();
                foreach (System.Management.ManagementObject mo in moc)
                {
                    //Only get the first one
                    if (result == "")
                    {
                        try
                        {
                            result = mo[wmiProperty]?.ToString();
                            break;
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + ":获取");
            };
            return result;
        }
        private static readonly object _locker_open = new object();
        // ★M12：运行按钮启动流程哨兵——连点/重入时直接忽略，防两次启动流程排队重复执行
        private static int _startFlowRunning = 0;
        // ★第91轮 P1：启动流程进行中收到停止请求置 1；每路开流前、PrepareCameraGrab 锁内与收尾布防前检查并中止。
        private static int _cancelRunStart = 0;
        private static readonly object _close = new object();
        // ★ 相机SDK对象串行化锁：保护 _cameraCtrl.Cameras[i] 的 Create/Open/Stop/Close/Destroy 操作
        // 原则：锁内绝不 Invoke、绝不弹 MessageBox（避免与UI线程互等死锁）
        private readonly object _cameraLock = new object();
        // ★B7：相机 SDK 异常回调置位的"待重连"标志（元素一律用 Volatile 读写；SDK 线程回调只置位、不碰句柄/控件）
        private readonly int[] _cameraSdkFault = new int[12];
        // ★B7：连续运行回帧看门狗采样（上次帧计数 / 计数变化时刻 TickCount；0=未初始化，首次只建基线不判定）
        private readonly int[] _contFrameLast = new int[12];
        private readonly int[] _contFrameLastMs = new int[12];
        private readonly byte[] _contFrameBaselineSet = new byte[12];
        // ★B7：连续运行模式"无新帧"判定阈值（毫秒，默认 15 秒）。
        // ★第90轮 P2：改 code.ini [Watchdog] ContStallTimeoutMs 可配，并按最长曝光联动下限。
        private int _contFrameStallTimeoutMs = 15000;
        /// <summary>
        /// 运行/启动检测主流程（防重入，启动前全量复位 IO 输出）
        /// </summary>
        /// <summary>★第89轮 P0-1：启动运行前判断该路是否需要真正启动取流。
        /// 不能只看 myjob.yun（关相机后 yun 残留为 1 会跳过 PrepareCameraGrab，界面假报启动成功）；
        /// 必须结合相机真实采集状态 IsCameraGrabbing。</summary>
        private bool ShouldPrepareGrabOnRun(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            // ★第91轮 P1：启动被取消后，后续所有槽位一律不再开流，杜绝“前几路停、后几路开”的半开半停。
            if (System.Threading.Volatile.Read(ref _cancelRunStart) != 0) return false;
            try
            {
                if (_jobs == null || _jobs.Myjobs == null || slot >= _jobs.Myjobs.Length) return false;
                return _jobs.Myjobs[slot].yun == 0 || !IsCameraGrabbing(slot);
            }
            catch { return true; }
        }

        /// <summary>★第89轮 P0-1：任意一路 yun 仍置位则视为运行态。</summary>
        private bool AnyJobYunSet()
        {
            try
            {
                if (_jobs == null || _jobs.Myjobs == null) return false;
                int n = Math.Min(12, _jobs.Myjobs.Length);
                for (int i = 0; i < n; i++)
                    if (_jobs.Myjobs[i] != null && _jobs.Myjobs[i].yun != 0) return true;
            }
            catch { }
            return false;
        }

        /// <summary>★第89轮 P0-1：bnClose 正常拆除按“停止运行”收口，清掉运行标志与在途触发/帧队列，
        /// 避免关相机后再点运行时因 yun 残留跳过开流，导致“启动运行成功但一台相机都没开流”。</summary>
        private void ResetRunStateForCameraClose()
        {
            // ★第90轮 P1-2：关相机/停止运行推进执行代次，在途结果/IO/存图/自动曝光任务全部作废
            AdvanceExecutionEpoch();
            try { _jobs.yunxing = false; } catch { }
            try
            {
                if (_jobs != null && _jobs.Myjobs != null)
                {
                    int n = Math.Min(12, _jobs.Myjobs.Length);
                    for (int i = 0; i < n; i++)
                    {
                        if (_jobs.Myjobs[i] == null) continue;
                        _jobs.Myjobs[i].yun = 0;
                        _jobs.Myjobs[i].trriger = 0;
                        // ★第91轮 P0：关相机属于全局停止，不置 _manualGrabStopped——否则该标志会污染后续
                        //   运行中的自动重连开流（全局停止已由 yunxing=false + yun=0 拦截看门狗）。
                        System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 0);
                    }
                }
            }
            catch { }
            try { DisarmCommTrigger(); } catch { }
            try { DrainPendingFrames(); } catch { }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // ★ 无方案时不允许运行
            if (manager1 == null)
            {
                _logger.WriteLog("方案未加载，无法运行");
                this.Invoke(new Action(() => { label133.Text = "未加载方案，请先在配置窗加载方案"; }));
                return;
            }
            // ★第91轮 P0：运行中重复点“运行”直接忽略——否则下面的停采意图清零会把运行中
            //   某路的单路人工停采标志误清掉（该路会在无提示下被恢复开流）。
            if (_jobs != null && _jobs.yunxing)
            {
                _logger.WriteLog("运行请求被忽略：系统已在运行中");
                return;
            }
            // ★第92轮 P2-5：进入生产运行前强制结束 timer17 IO 测试模式（解除勾选会同步复位两路输出/控制器状态），
            //   避免测试输出与生产单稳态输出双头写同一条物理线。
            if (checkBox69.CheckState == CheckState.Checked)
            {
                try { checkBox69.CheckState = CheckState.Unchecked; } catch { }
            }
            // ★M12：启动流程哨兵——上一次启动流程未结束时忽略本次点击（防连点排队重复启动）
            if (Interlocked.CompareExchange(ref _startFlowRunning, 1, 0) != 0)
            {
                _logger.WriteLog("运行请求被忽略：上一次启动流程仍在进行");
                return;
            }
            // ★第91轮 P0：人工点了“运行”即取消所有单路停采意图；并清掉上次残留在途取消标志。
            Interlocked.Exchange(ref _cancelRunStart, 0);
            for (int _mi = 0; _mi < 12; _mi++)
                System.Threading.Volatile.Write(ref _manualGrabStopped[_mi], 0);
            // ★ 在 UI 线程预缓存 checkedListBox 状态，避免后台线程直接访问 UI 控件
            // ★修复（回归分析 #2）：Arm 链（Task.Run 内）会读 12 路软触发勾选，先在 UI 线程发布快照。
            RefreshSoftTriggerSnapshot();
            Task.Run(() =>
            {
                try
                {
                // ★★第43轮 lock/Invoke 审计不变式（两条同时成立才有"无死锁"结论，违反任意一条即复活死锁）：
                //  1) _locker_open/_close 全仓仅此一处加锁，且只在后台线程持锁——UI 线程永远不取这两把锁；
                //  2) 锁体内 this.Invoke 的委托内禁止 .Wait()/.Result/.Join()/WaitOne 等任何同步等待，
                //     禁止在委托内再取其他共享锁或弹不泵消息的窗体——否则形成"后台持锁等 UI、UI 等后台"的环。
                lock (_locker_open)
                {
                    DisarmCommTrigger();
                    // 启动前全量复位 IO 输出标志（原只复位 _jobs.myjob1，job2~12 残留输出状态无法恢复）
                    ResetMyJobOutputs(true);
                    this.Invoke(new Action(() =>
                    {
                        label133.Text = "预备清除流程窗体";
                    }));
                    try
                    {
                        this.Invoke(new Action(() =>
                        {
                            listBox4.Items.Clear();
                            listBox5.Items.Clear();
                            listBox8.Items.Clear();
                            listBox9.Items.Clear();
                            listBox10.Items.Clear();
                            listBox11.Items.Clear();
                            listBox12.Items.Clear();
                            listBox13.Items.Clear();
                            // ★第33轮复审①：原先此处紧跟 _jobs.myjob1.dlg.Dispose()——每次点【运行】都释放
                            //   一个启动期创建、之后反复 ShowDialog 复用的常驻对话框（半截地雷：.NET 4.6 的
                            //   FolderBrowserDialog.Dispose 恰好不释放状态才没出事）。已移出运行路径，
                            //   收口到 SafeCleanupBeforeDispose 的退出路径。
                        }));

                        Task.Run(() =>
                        {
                            lock (_close)
                            {
                                this.Invoke(new Action(() =>
                                {
                                    // ★第28轮③：与切方案收尾合并为同一辅助方法。原实现 frm6[i].Close() 无 try 包裹，
                                    //   一路抛异常就中断整个 Invoke（后面的 f9 关闭与统计列表清理都跑不到），
                                    //   且 f9 无条件置 null 会把 Close 失败、仍然存活的窗口引用丢掉=孤儿窗口继续
                                    //   钉着已废弃的 CogToolBlock。现改为逐个兜住、只有确认释放才丢引用。
                                    CloseStaleAuxWindows("重运行收尾:");
                                }));
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        this.Invoke(new Action(() =>
                        {
                            label133.Text = ex.Message;
                        }));
                    }

                    try

                    {
                        if (manager1.JobCount > 0)

                        {
                            this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button1.BackColor = UiSuccess;
                            button1.Text = "运行中";
                            button11.BackColor = Color.FromArgb(72, 82, 98);
                            // ★第91轮 P1：启动流程期间禁用“停止运行”，避免点停止后又继续逐路开流；
                            //   启动收尾 finally 会按运行态恢复可用性（成功=true / 失败/取消=false）。
                            button11.Enabled = false;
                            // ★第89轮 P0-1：运行态禁用“关闭相机”，避免运行中拆句柄后假运行
                            try { bnClose.Enabled = false; } catch { }
                            label133.Text = "预备相机1运行";
                        }));
                            if (ShouldPrepareGrabOnRun(0))
                            {
                                this.Invoke(new Action(() =>
                                {
                                    bnStopGrab1.Enabled = false;
                                }));
                                //  cbSoftTrigger1.Enabled = false;

                                _jobs.myjob1.yun = 1;
                                _jobs.myjob1.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(0, out nRet, out MyCamera failedCamera0))
                                {
                                    // ★S1 修复：销毁句柄置 null 交给重连自愈（原来只置 yun=0 → 永久僵尸槽）
                                    ReleaseFailedCameraSlot(0, nRet, "启动取流", failedCamera0);
                                }
                                else
                                {
                                    nPayloadSize1 = m_nBufSizeForDriver[0];
                                    this.Invoke(new Action(() => { bnStartGrab1.Enabled = false; bnStopGrab1.Enabled = true; }));
                                }
                            }

                                this.Invoke(new Action(() =>
                                {
                                    // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                    //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                    try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel1.Enabled = true; bnSetLineSel1.Enabled = true; bnGetLineMode1.Enabled = true; bnSetLineMode1.Enabled = true; checkBox4.Enabled = true; } catch { } })); } catch { }
                                }));
                            // cbSoftTrigger1.Enabled = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        _jobs.myjob1.yun = 0;
                        // _jobs.yunxing = false;
                        _logger.WriteLog("相机1运行" + ex.Message);
                    }
                    ;
                    if (manager1.JobCount > 1)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机2运行";
                            }));
                            if (ShouldPrepareGrabOnRun(1) && manager1.JobCount > 1)
                            {
                                this.Invoke(new Action(() => { bnStopGrab2.Enabled = false; }));
                                _jobs.myjob2.yun = 1;
                                _jobs.myjob2.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(1, out nRet, out MyCamera failedCamera1))
                                {
                                    ReleaseFailedCameraSlot(1, nRet, "启动取流", failedCamera1);
                                }
                                else
                                {
                                    nPayloadSize2 = m_nBufSizeForDriver[1];
                                    this.Invoke(new Action(() => { bnStartGrab2.Enabled = false; bnStopGrab2.Enabled = true; }));
                                }
                            }
                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel2.Enabled = true; bnSetLineSel2.Enabled = true; bnGetLineMode2.Enabled = true; bnSetLineMode2.Enabled = true; checkBox10.Enabled = true; } catch { } })); } catch { }
                            }));
                            // cbSoftTrigger2.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob2.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机2运行" + ex.Message);
                        }
                        ;
                    }
                
                    if (manager1.JobCount > 2)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机3运行";
                            }));
                            if (ShouldPrepareGrabOnRun(2) && manager1.JobCount > 2)
                            {
                                this.Invoke(new Action(() => { bnStopGrab3.Enabled = false; }));
                                _jobs.myjob3.yun = 1;
                                _jobs.myjob3.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(2, out nRet, out MyCamera failedCamera2))
                                {
                                    ReleaseFailedCameraSlot(2, nRet, "启动取流", failedCamera2);
                                }
                                else
                                {
                                    nPayloadSize3 = m_nBufSizeForDriver[2];
                                    this.Invoke(new Action(() => { bnStartGrab3.Enabled = false; bnStopGrab3.Enabled = true; }));
                                }
                            }
                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel3.Enabled = true; bnSetLineSel3.Enabled = true; bnGetLineMode3.Enabled = true; bnSetLineMode3.Enabled = true; checkBox16.Enabled = true; } catch { } })); } catch { }
                            }));
                            //  cbSoftTrigger3.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob3.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机3运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 3)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机4运行";
                            }));
                            if (ShouldPrepareGrabOnRun(3) && manager1.JobCount > 3)
                            {
                                this.Invoke(new Action(() => { bnStopGrab4.Enabled = false; }));
                                _jobs.myjob4.yun = 1;
                                _jobs.myjob4.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(3, out nRet, out MyCamera failedCamera3))
                                {
                                    ReleaseFailedCameraSlot(3, nRet, "启动取流", failedCamera3);
                                }
                                else
                                {
                                    nPayloadSize4 = m_nBufSizeForDriver[3];
                                    this.Invoke(new Action(() => { bnStartGrab4.Enabled = false; bnStopGrab4.Enabled = true; }));
                                }
                            }
                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel4.Enabled = true; bnSetLineSel4.Enabled = true; bnGetLineMode4.Enabled = true; bnSetLineMode4.Enabled = true; checkBox20.Enabled = true; } catch { } })); } catch { }
                            }));
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob4.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机4运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 4)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机5运行";
                            }));
                            if (ShouldPrepareGrabOnRun(4) && manager1.JobCount > 4)
                            {
                                this.Invoke(new Action(() => { bnStopGrab5.Enabled = false; }));
                                _jobs.myjob5.yun = 1;
                                _jobs.myjob5.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(4, out nRet, out MyCamera failedCamera4))
                                {
                                    ReleaseFailedCameraSlot(4, nRet, "启动取流", failedCamera4);
                                }
                                else
                                {
                                    nPayloadSize5 = m_nBufSizeForDriver[4];
                                    this.Invoke(new Action(() => { bnStartGrab5.Enabled = false; bnStopGrab5.Enabled = true; }));
                                }
                            }

                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel5.Enabled = true; bnSetLineSel5.Enabled = true; bnGetLineMode5.Enabled = true; bnSetLineMode5.Enabled = true; checkBox34.Enabled = true; } catch { } })); } catch { }
                            }));
                            // cbSoftTrigger1.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob5.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机5运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 5)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机6运行";
                            }));
                            if (ShouldPrepareGrabOnRun(5) && manager1.JobCount > 5)
                            {
                                this.Invoke(new Action(() => { bnStopGrab6.Enabled = false; }));
                                _jobs.myjob6.yun = 1;
                                _jobs.myjob6.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(5, out nRet, out MyCamera failedCamera5))
                                {
                                    ReleaseFailedCameraSlot(5, nRet, "启动取流", failedCamera5);
                                }
                                else
                                {
                                    nPayloadSize6 = m_nBufSizeForDriver[5];
                                    this.Invoke(new Action(() => { bnStartGrab6.Enabled = false; bnStopGrab6.Enabled = true; }));
                                }
                            }
                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel6.Enabled = true; bnSetLineSel6.Enabled = true; bnGetLineMode6.Enabled = true; bnSetLineMode6.Enabled = true; checkBox40.Enabled = true; } catch { } })); } catch { }
                            }));
                            // cbSoftTrigger2.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob6.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机6运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 6)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机7运行";
                            }));
                            if (ShouldPrepareGrabOnRun(6) && manager1.JobCount > 6)
                            {
                                this.Invoke(new Action(() => { bnStopGrab7.Enabled = false; }));
                                _jobs.myjob7.yun = 1;
                                _jobs.myjob7.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(6, out nRet, out MyCamera failedCamera6))
                                {
                                    ReleaseFailedCameraSlot(6, nRet, "启动取流", failedCamera6);
                                }
                                else
                                {
                                    nPayloadSize7 = m_nBufSizeForDriver[6];
                                    this.Invoke(new Action(() => { bnStartGrab7.Enabled = false; bnStopGrab7.Enabled = true; }));
                                }
                            }
                            this.Invoke(new Action(() =>
                            {
                                // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                                //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                                try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel7.Enabled = true; bnSetLineSel7.Enabled = true; bnGetLineMode7.Enabled = true; bnSetLineMode7.Enabled = true; checkBox46.Enabled = true; } catch { } })); } catch { }
                            }));
                            //  cbSoftTrigger3.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob7.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机7运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 7)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机8运行";
                            }));
                            if (ShouldPrepareGrabOnRun(7) && manager1.JobCount > 7)
                            {
                                this.Invoke(new Action(() => { bnStopGrab8.Enabled = false; }));
                                _jobs.myjob8.yun = 1;
                                _jobs.myjob8.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(7, out nRet, out MyCamera failedCamera7))
                                {
                                    ReleaseFailedCameraSlot(7, nRet, "启动取流", failedCamera7);
                                }
                                else
                                {
                                    nPayloadSize8 = m_nBufSizeForDriver[7];
                                    this.Invoke(new Action(() => { bnStartGrab8.Enabled = false; bnStopGrab8.Enabled = true; }));
                                }
                            }
                            // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                            //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                            try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel8.Enabled = true; bnSetLineSel8.Enabled = true; bnGetLineMode8.Enabled = true; bnSetLineMode8.Enabled = true; checkBox52.Enabled = true; } catch { } })); } catch { }
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob8.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机8运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 8)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机9运行";
                            }));
                            if (ShouldPrepareGrabOnRun(8) && manager1.JobCount > 8)
                            {
                                this.Invoke(new Action(() => { bnStopGrab9.Enabled = false; }));
                                _jobs.myjob9.yun = 1;
                                _jobs.myjob9.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(8, out nRet, out MyCamera failedCamera8))
                                {
                                    ReleaseFailedCameraSlot(8, nRet, "启动取流", failedCamera8);
                                }
                                else
                                {
                                    nPayloadSize9 = m_nBufSizeForDriver[8];
                                    this.Invoke(new Action(() => { bnStartGrab9.Enabled = false; bnStopGrab9.Enabled = true; }));
                                }
                            }
                            // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                            //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                            try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel9.Enabled = true; bnSetLineSel9.Enabled = true; bnGetLineMode9.Enabled = true; bnSetLineMode9.Enabled = true; checkBox76.Enabled = true; } catch { } })); } catch { }
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob9.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机9运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 9)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机10运行";
                            }));
                            if (ShouldPrepareGrabOnRun(9) && manager1.JobCount > 9)
                            {
                                this.Invoke(new Action(() => { bnStopGrab10.Enabled = false; }));
                                _jobs.myjob10.yun = 1;
                                _jobs.myjob10.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(9, out nRet, out MyCamera failedCamera9))
                                {
                                    ReleaseFailedCameraSlot(9, nRet, "启动取流", failedCamera9);
                                }
                                else
                                {
                                    nPayloadSize10 = m_nBufSizeForDriver[9];
                                    this.Invoke(new Action(() => { bnStartGrab10.Enabled = false; bnStopGrab10.Enabled = true; }));
                                }
                            }
                            // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                            //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                            try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel10.Enabled = true; bnSetLineSel10.Enabled = true; bnGetLineMode10.Enabled = true; bnSetLineMode10.Enabled = true; checkBox82.Enabled = true; } catch { } })); } catch { }
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob10.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机10运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 10)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机11运行";
                            }));
                            if (ShouldPrepareGrabOnRun(10) && manager1.JobCount > 10)
                            {
                                this.Invoke(new Action(() => { bnStopGrab11.Enabled = false; }));
                                _jobs.myjob11.yun = 1;
                                _jobs.myjob11.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(10, out nRet, out MyCamera failedCamera10))
                                {
                                    ReleaseFailedCameraSlot(10, nRet, "启动取流", failedCamera10);
                                }
                                else
                                {
                                    nPayloadSize11 = m_nBufSizeForDriver[10];
                                    this.Invoke(new Action(() => { bnStartGrab11.Enabled = false; bnStopGrab11.Enabled = true; }));
                                }
                            }
                            // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                            //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                            try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel11.Enabled = true; bnSetLineSel11.Enabled = true; bnGetLineMode11.Enabled = true; bnSetLineMode11.Enabled = true; checkBox88.Enabled = true; } catch { } })); } catch { }
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob11.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机11运行" + ex.Message);
                        }
                        ;
                    }
                    if (manager1.JobCount > 11)
                    {
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "预备相机12运行";
                            }));
                            if (ShouldPrepareGrabOnRun(11) && manager1.JobCount > 11)
                            {
                                this.Invoke(new Action(() => { bnStopGrab12.Enabled = false; }));
                                _jobs.myjob12.yun = 1;
                                _jobs.myjob12.trriger = 0;
                                _jobs.yunxing = true;
                                int nRet;
                                if (!PrepareCameraGrab(11, out nRet, out MyCamera failedCamera11))
                                {
                                    ReleaseFailedCameraSlot(11, nRet, "启动取流", failedCamera11);
                                }
                                else
                                {
                                    nPayloadSize12 = m_nBufSizeForDriver[11];
                                    this.Invoke(new Action(() => { bnStartGrab12.Enabled = false; bnStopGrab12.Enabled = true; }));
                                }
                            }
                            // ★F2 修复（2026-09-20）：原为裸写——后台线程直接设置控件属性，Debug 跨线程校验(Form1.cs:227)下
                            //   一旦抛『线程间操作无效』会被 per-slot catch 吞掉并置该路 yun=0（静默不检测）。改线程安全投递。
                            try { SafeBeginInvoke(new Action(() => { try { bnGetLineSel12.Enabled = true; bnSetLineSel12.Enabled = true; bnGetLineMode12.Enabled = true; bnSetLineMode12.Enabled = true; checkBox94.Enabled = true; } catch { } })); } catch { }
                            //  cbSoftTrigger4.Enabled = true;
                        }
                        catch (Exception ex)
                        {
                            _jobs.myjob12.yun = 0;
                            // _jobs.yunxing = false;
                            _logger.WriteLog("相机12运行" + ex.Message);
                        }
                        ;
                    }
                    // ★第91轮 P1：启动循环结束、布防前检查是否已取消；取消则整体收口为停止态并直接退出，
                    //   不得再把 yunxing 置 true / ArmCommTrigger 进入“全局运行中但前几路 yun=0”的半开半停状态。
                    if (System.Threading.Volatile.Read(ref _cancelRunStart) != 0)
                    {
                        AdvanceExecutionEpoch();
                        try { _jobs.yunxing = false; } catch { }
                        try
                        {
                            int _cn = _jobs != null && _jobs.Myjobs != null ? Math.Min(12, _jobs.Myjobs.Length) : 0;
                            for (int _ci = 0; _ci < _cn; _ci++)
                            {
                                if (_jobs.Myjobs[_ci] == null) continue;
                                _jobs.Myjobs[_ci].yun = 0;
                                _jobs.Myjobs[_ci].trriger = 0;
                                System.Threading.Volatile.Write(ref _grabRecoveryPending[_ci], 0);
                            }
                        }
                        catch { }
                        DisarmCommTrigger();
                        try { DrainPendingFrames(); } catch { }
                        StopAllGrabsForRunStop();
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                try { button1.Text = "运行"; button1.BackColor = UiSuccess; } catch { }
                                try { button11.BackColor = Color.Green; } catch { }
                                try { checkedListBox1.Enabled = true; numericUpDown3.Enabled = true; } catch { }
                                try { label133.Text = "已取消启动"; } catch { }
                            }));
                        }
                        catch { }
                        return;
                    }
                    _jobs.yunxing = true;
                    this.Invoke(new Action(() =>
                    {
                        numericUpDown3.Enabled = false;
                        checkedListBox1.Enabled = false;
                    }));
                    if (_jobs.myjob1.yun == 0 && _jobs.myjob2.yun == 0 && _jobs.myjob3.yun == 0 && _jobs.myjob4.yun == 0 && _jobs.myjob5.yun == 0 && _jobs.myjob6.yun == 0 && _jobs.myjob7.yun == 0 && _jobs.myjob8.yun == 0 && _jobs.myjob9.yun == 0 && _jobs.myjob10.yun == 0 && _jobs.myjob11.yun == 0 && _jobs.myjob12.yun == 0)
                    {
                        _jobs.yunxing = false;
                        DisarmCommTrigger();
                        _jobs.myjob1.yun = 0;
                        _jobs.myjob2.yun = 0;
                        _jobs.myjob3.yun = 0;
                        _jobs.myjob4.yun = 0;
                        _jobs.myjob5.yun = 0;
                        _jobs.myjob6.yun = 0;
                        _jobs.myjob7.yun = 0;
                        _jobs.myjob8.yun = 0;
                        _jobs.myjob9.yun = 0;
                        _jobs.myjob10.yun = 0;
                        _jobs.myjob11.yun = 0;
                        _jobs.myjob12.yun = 0;
                        this.Invoke(new Action(() =>
                        {
                            checkedListBox1.Enabled = true;
                            numericUpDown3.Enabled = true;
                        }));
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            label133.Text = "启动运行失败";
                            button1.BackColor = UiSuccess;
                            button1.Text = "运行";
                            button11.BackColor = UiDanger;
                            存图测试1ToolStripMenuItem.Checked = false;
                            存图测试1ToolStripMenuItem_Click(null, null);
                            // 存图测试1ToolStripMenuItem.Checked = true;
                        }));

                        // ★规则（2026-09-20 现场定）：相机启动只看方案流程数（JobCount），不再看勾选。
                        //   全 12 路都没起来时给中性提示（原“请选择要开启的相机”已不适用）。
                        _logger.WriteLog("没有任何相机启动成功（流程数=" + manager1.JobCount + "，请检查相机连接与驱动状态）");
                    }
                    else
                    {
                            ArmCommTriggerAfterRunReady();
                            try
                            {
                                this.Invoke(new Action(() =>
                                {
                                    label133.Text = "预备处理图像测试和工具显示";
                                    存图测试1ToolStripMenuItem.Checked = true;
                                    存图测试1ToolStripMenuItem_Click(null, null);
                                    checkBox70.CheckState = CheckState.Unchecked;
                                    checkBox70_CheckedChanged(null, null);
                                    button11.Enabled = true;
                                    label133.Text = "启动运行成功";
                                }));
                            }
                            catch { }


                    }
                    EnableCameraReconnect();
                }
                }
                catch (Exception exStart)
                {
                    // ★N7：启动流程异常兜底——原实现只有 try/finally，异常被 Task 静默吞（后续步骤整段跳过）
                    _logger.WriteLog("启动运行流程异常: " + exStart.Message);
                    try { EnableCameraReconnect(); } catch { }   // ★低危修复：异常路径也恢复相机重连（幂等，原会整段跳过）
                }
                finally
                {
                    Interlocked.Exchange(ref _cancelRunStart, 0);
                    Interlocked.Exchange(ref _startFlowRunning, 0);
                    // ★第89轮 P0-1：启动流程结束（成功/失败/异常）按运行态与已开相机数刷新“关闭相机”可用性
                    // ★第91轮 P1：停止按钮可用性同样按运行态恢复（成功=true，失败/取消/异常=false 防误点）。
                    try
                    {
                        SafeBeginInvoke(new Action(() =>
                        {
                            try { bnClose.Enabled = !_jobs.yunxing && CountOpenedCameras() > 0; } catch { }
                            try { button11.Enabled = _jobs.yunxing; } catch { }
                        }));
                    }
                    catch { }
                }
            });
        }
        public static int Diaohuan(int cc)
        {
            int da;
            int xiao;
            xiao = cc / 65536;
            da = cc % 65536;
            cc = da * 65536 + xiao;
            return cc;
        }
        /// <summary>
        /// 安全解析相机编号（path_number 形如 "1".."12"），返回0基索引，非法时返回-1
        /// </summary>
        private int ParsePathNumberIndex(Myjob myjob)
        {
            int slot;
            if (myjob == null || !int.TryParse(myjob.path_number, out slot))
                return -1;
            slot -= 1;
            return (slot >= 0 && slot < 12) ? slot : -1;
        }

        // 释放相机帧 Bitmap（方案切换提前退出时使用，防止 GDI 句柄泄漏）
        /// <summary>
        /// 释放相机帧 Bitmap（方案切换提前退出时防 GDI 泄漏）
        /// </summary>
        private void ReleaseFrameBitmap(int camIdx)
        {
            if (camIdx >= 0 && camIdx < 12)
            {
                if (bmp[camIdx] != null)
                {
                    try { bmp[camIdx].Dispose(); } catch { }
                }
                bmp[camIdx] = null;
            }
        }

        /// <summary>
        /// 每路独立检测线程：回调只入队最新帧，检测不占用海康 SDK 线程。
        /// </summary>
        private void StartInspectWorkers()
        {
            _inspectStop = false;
            for (int i = 0; i < 12; i++)
            {
                int slot = i;
                _inspectThreads[slot] = new Thread(() => InspectWorker(slot));
                _inspectThreads[slot].IsBackground = true;
                _inspectThreads[slot].Name = "InspectCam" + (slot + 1);
                _inspectThreads[slot].Start();
            }
        }

        /// <summary>
        /// ★ F14: 切换方案前显式释放各相机持有的 VisionPro COM 对象（block/job/newrecod/calib/Cogbmp）。
        /// 调用时机：manager1.Shutdown() 之后、加载新方案之前；此时检测线程已因 _switchingScheme 丢弃帧，
        /// 不会再访问 block，可安全置空并强制 GC 回收 RCW，避免频繁切方案导致 COM 句柄/内存累积。
        /// </summary>
        private void ReleaseAllMyjobVisionObjects()
        {
            // 即使作业数组尚未初始化，也要复位可能已创建的显示宿主和缓存；不能提前 return 留下旧画面。
            // 调用方已完成检测/补取排空；先断开 UI 对旧 record 与旧原图的引用，再释放 block。
            // 必须同步等待 UI 执行：异步 BeginInvoke 可能排在 GC/block=null 之后，旧 record 仍被 ActiveX 持有。
            try
            {
                if (IsHandleCreated && !IsDisposed && InvokeRequired)
                    Invoke(new Action(ClearDisplayForSchemeChange));
                else
                    ClearDisplayForSchemeChange();
            }
            catch { }
            if (_jobs.Myjobs != null)
            {
                for (int i = 0; i < _jobs.Myjobs.Length; i++)
                {
                    var j = _jobs.Myjobs[i];
                    if (j == null) continue;
                    try { j.newrecod = null; } catch { }
                    try { j.block = null; } catch { }
                    try { j.job = null; } catch { }
                    try { j.calib = null; } catch { }
                    try { j.Cogbmp = null; } catch { }
                    // 新方案首帧必须重新 Fit，不能继承旧方案的缩放/平移状态。
                    j.fit = 0;
                }
            }
            // ★第26轮#7：切换方案路径把 12 路的 OwnedIndependent 全赋给同一个 myIndependentJob
            //   （只有启动路径才每路一个字段）——myIndependentJob2..12 因此一直钉住上一方案
            //   已 Shutdown 的 CogJobIndependent，RCW 回收不掉、字段值也与当前方案不符。
            //   这 13 个字段仅是"取到就地调一次 RealTimeQueueFlush"的临时句柄（全仓无其它读取方），
            //   随旧方案一并清空即可。
            myIndependentJob = myIndependentJob2 = myIndependentJob3 = myIndependentJob4 =
                myIndependentJob5 = myIndependentJob6 = myIndependentJob7 = myIndependentJob8 =
                myIndependentJob9 = myIndependentJob10 = myIndependentJob11 = myIndependentJob12 = null;
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
            catch { }
        }

        private bool StopInspectWorkers()
        {
            _inspectionLifecycle.StopAccepting();
            _inspectStop = true;
            for (int i = 0; i < 12; i++)
            {
                try { if (_inspectSignal[i] != null) _inspectSignal[i].Set(); } catch { }
            }
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    if (_inspectThreads[i] != null && _inspectThreads[i].IsAlive)
                        _inspectThreads[i].Join(300);
                }
                catch { }
                if (_inspectLocks[i] == null) continue;
                lock (_inspectLocks[i])
                {
                    // 帧清理原保护 _pendingFrame（死字段已删），锁在此保持对称
                }
            }
            bool idle = _inspectionLifecycle.WaitForIdle(10000);
            // ★第26轮建议3：停线程不等于清队列——残留帧会撑过本次停止，重启检测后被旧帧消费，
            //   而其携带的 CommTriggerSource 早已失效（回执发往旧连接）。切方案路径为此显式 Drain，
            //   停止路径同口径补上。放在 WaitForIdle 之后，此刻队列无消费者，Dispose 图像安全。
            DrainPendingFrames();
            return idle;
        }

        // ★第53轮：帧账本。每个「帧被丢掉但没进检测数」的出口记一笔，供
        //   「设置 → 帧计数归因（只读）」与现场对账（机台触发数 vs 我们的检测数）。
        //   纯计数，不参与任何判定，也不影响原有丢帧行为。
        private readonly FrameAccounting _frameAcct = new FrameAccounting();
        // 限流时戳：每路一格 + 末格给槽位非法（与 _lastWorkerBusyLogTick 同口径，避免互相吃掉窗口）。
        private readonly int[] _lastAcctLogTick = new int[13];
        private readonly int[] _lastGateLogTick = new int[13];

        private sealed class InspectionFrame
        {
            public readonly Bitmap Image;
            public readonly CameraTriggerRecord Trigger;
            /// <summary>★第86轮：SDK 回帧回调进入时刻（Stopwatch.GetTimestamp），随帧传递，
            /// 避免多帧排队时用共享字段互相覆盖导致耗时失真。</summary>
            public readonly long CallbackTimestamp;
            /// <summary>★第86轮：该帧曝光时间（微秒，来自 pFrameInfo.fExposureTime）。</summary>
            public readonly float ExposureUs;
            /// <summary>★第91轮 P1：停止态手动软触发的调机帧（仅画面显示，不计入生产统计/队列漏帧归因）。</summary>
            public readonly bool DisplayOnlyManual;
            public InspectionFrame(Bitmap image, CameraTriggerRecord trigger, long callbackTimestamp, float exposureUs, bool displayOnlyManual = false)
            {
                Image = image;
                Trigger = trigger;
                CallbackTimestamp = callbackTimestamp;
                ExposureUs = exposureUs;
                DisplayOnlyManual = displayOnlyManual;
            }
        }

        private const int InspectQueueDepth = 3;
        private readonly System.Collections.Generic.Queue<InspectionFrame>[] _frameQueue =
            new System.Collections.Generic.Queue<InspectionFrame>[12];
        private readonly int[] _droppedFrameCount = new int[12];
        private readonly DateTime[] _lastDropLogAt = new DateTime[12];
        private readonly int[] _lastDropLogCount = new int[12];
        // ★第88轮：偶发慢帧分段日志限流（每路 5 秒最多一条），用于定位 100ms 级异常耗时来源。
        private readonly int[] _lastSlowLatencyLogTick = new int[12];
        // ★第97轮：VisionPro CogToolBlock/CogToolGroup 默认开启内部 GarbageCollectionEnabled，
        //   每次 Run 的 OnRan 会触发 GC.Collect（全进程 STW），造成每帧 100ms 级停顿。
        //   ★第98轮：进一步发现 VisionPro 各工具块默认 LastRunRecordEnable 会每帧生成
        //   全量子工具记录（含 PatInspect 差异图/掩膜、PMAlign 结果图等），生产原图显示模式
        //   根本不用这些 record，却白烧 CPU/内存；这里按 block 缓存原始配置，需要时关闭/恢复。
        private sealed class VpRecordPropEntry
        {
            public object Tool;
            public System.Reflection.PropertyInfo Prop;
            public object Original;
        }
        private sealed class VpRecordConfig
        {
            public readonly System.Collections.Generic.List<VpRecordPropEntry> Entries =
                new System.Collections.Generic.List<VpRecordPropEntry>();
            public bool RecordDisabled;
            public bool DisableLogged;
        }
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<CogToolBlock, VpRecordConfig> _vpConfigs =
            new System.Runtime.CompilerServices.ConditionalWeakTable<CogToolBlock, VpRecordConfig>();

        /// <summary>递归收集并关闭 VisionPro ToolGroup/ToolBlock 内置的每 Run 强制 GC，
        /// 同时缓存所有工具的 LastRunRecordEnable/LastRunRecordDiagEnable 原值，供按显示模式关闭/恢复记录生成。</summary>
        private static void CollectVisionProToolConfig(ICogTool tool, VpRecordConfig cfg, int depth)
        {
            if (tool == null || depth > 32) return;
            try
            {
                var group = tool as CogToolGroup;
                if (group != null)
                {
                    try { group.GarbageCollectionEnabled = false; } catch { }
                }
                Type t = tool.GetType();
                CollectVpRecordProp(tool, t, "LastRunRecordEnable", cfg);
                CollectVpRecordProp(tool, t, "LastRunRecordDiagEnable", cfg);
                if (group != null)
                {
                    var tools = group.Tools;
                    if (tools != null)
                    {
                        foreach (object item in tools)
                        {
                            var child = item as ICogTool;
                            if (child != null) CollectVisionProToolConfig(child, cfg, depth + 1);
                        }
                    }
                }
            }
            catch { }
        }

        private static void CollectVpRecordProp(object tool, Type t, string propName, VpRecordConfig cfg)
        {
            try
            {
                var prop = t.GetProperty(propName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (prop == null || !prop.CanRead || !prop.CanWrite || prop.GetIndexParameters().Length != 0) return;
                object orig = prop.GetValue(tool, null);
                if (orig == null || !orig.GetType().IsEnum) return;
                cfg.Entries.Add(new VpRecordPropEntry { Tool = tool, Prop = prop, Original = orig });
            }
            catch { }
        }

        private VpRecordConfig GetVpConfig(CogToolBlock block)
        {
            if (block == null) return null;
            return _vpConfigs.GetValue(block, b =>
            {
                var cfg = new VpRecordConfig();
                CollectVisionProToolConfig(b, cfg, 0);
                return cfg;
            });
        }

        private void EnsureVisionProForcedGcDisabled(CogToolBlock block)
        {
            GetVpConfig(block);
        }

        /// <summary>按当前显示模式切换 VisionPro 记录生成：原图显示/不显示时关闭全量 record，
        /// 切回 VisionPro 结果图显示时恢复工具原始记录配置。</summary>
        private void ApplyVisionProRecordMode(CogToolBlock block, bool disable)
        {
            var cfg = GetVpConfig(block);
            if (cfg == null || cfg.RecordDisabled == disable) return;
            foreach (var entry in cfg.Entries)
            {
                try
                {
                    object value = disable ? Enum.ToObject(entry.Prop.PropertyType, 0) : entry.Original;
                    entry.Prop.SetValue(entry.Tool, value, null);
                }
                catch { }
            }
            cfg.RecordDisabled = disable;
            if (disable && !cfg.DisableLogged)
            {
                cfg.DisableLogged = true;
                try { _logger.WriteLog("VisionPro 记录生成已关闭（原图/无显示模式）：工具记录属性 " + cfg.Entries.Count + " 项"); } catch { }
            }
        }

        private void InspectWorker(int slot)
        {
            while (!_inspectStop && !_disposingFlag)
            {
                InspectionFrame frame = null;
                bool tokenHeld = false;   // ★第26轮#6：本帧是否已占住该路 recordBusy（finally 须释放）
                int pendingBacklog = 0;
                lock (_inspectLocks[slot])
                {
                    if (_frameQueue[slot] != null && _frameQueue[slot].Count > 0)
                        frame = _frameQueue[slot].Dequeue();
                    // ★第86轮：出队后仍有排队帧说明检测已落后，本帧主动让出全部显示工作（缩略图/record/光栅化），
                    //   优先把检测队列追平；显示本来就允许丢中间帧，文字结果仍会独立刷新，不影响检测与判定。
                    if (_frameQueue[slot] != null) pendingBacklog = _frameQueue[slot].Count;
                }
                if (frame == null)
                {
                    try { _inspectSignal[slot].WaitOne(200); }
                    catch { break; }
                    continue;
                }
                try
                {
                    if (_switchingScheme || _disposingFlag)
                    {
                        _frameAcct.Note(slot, FrameAccounting.Reason.WorkerStopping);   // ★第53轮
                        continue;
                    }
                    var job = _jobs.Myjobs[slot];
                    // ★第26轮#6：必须先占住该路 recordBusy 再换帧位图。原实现把
                    //   ReleaseFrameBitmap(slot) / bmp[slot] = frame.Image 写在 getrecord 之前、
                    //   令牌之外——UI 手动回图/触发进来的另一个 getrecord 可能正持令牌读 bmp[camIdx]，
                    //   此刻 Dispose + 覆盖 = use-after-dispose（随机崩溃 / 检测读到半死位图）。
                    // ★回归分析修复：手动回图占用 recordBusy 时不再立刻丢帧——通讯触发帧一丢就没有回执，
                    //   PLC 只能等超时。这里最多等 2 秒（20ms 步进）；期间切方案/停检立即放弃，
                    //   仍拿不到令牌才按原逻辑丢帧。手动回图通常远短于 2 秒，不会造成可感知延迟。
                    int tokenWaitMs = 0;
                    while (job != null
                           && !(tokenHeld = System.Threading.Interlocked.CompareExchange(ref job.recordBusy, 1, 0) == 0)
                           && tokenWaitMs < 2000
                           && !_inspectStop && !_disposingFlag && !_switchingScheme)
                    {
                        try { Thread.Sleep(20); } catch { break; }
                        tokenWaitMs += 20;
                    }
                    if (!tokenHeld)
                    {
                        _frameAcct.Note(slot, FrameAccounting.Reason.WorkerBusy);   // ★第53轮
                        if (job != null) job.trriger = 0;   // ★R9 同口径：未消费即回滚回图标志，防粘滞
                        int now = Environment.TickCount;
                        int tslot = (slot >= 0 && slot < 12) ? slot : 12;
                        if (now - _lastWorkerBusyLogTick[tslot] > 5000)
                        {
                            _lastWorkerBusyLogTick[tslot] = now;
                            try { _logger.WriteLog("InspectWorker：相机" + (slot + 1) + "流程占用中（回图/检测未结束），本帧丢弃"); } catch { }
                        }
                        continue;   // frame.Image 由下方 finally 释放
                    }
                    ReleaseFrameBitmap(slot);
                    bmp[slot] = frame.Image;
                    var payload = frame.Trigger != null ? frame.Trigger.Payload : default(System.Collections.Generic.KeyValuePair<string, string>);
                    // ★第93轮 P1-3：把回调时刻确定的 displayOnlyManual 原样透传到检测内核，
                    //   不在出队时按当时运行状态重算，避免“停止点手动后立刻运行/运行中手动后立刻停止”改变帧性质。
                    getrecord(job, payload, frame.Trigger?.Source, frame.Image == null, true,
                        frame.Trigger, frame.CallbackTimestamp, frame.ExposureUs, pendingBacklog > 0,
                        false, frame.DisplayOnlyManual);
                }
                catch (Exception ex)
                {
                    _frameAcct.Note(slot, FrameAccounting.Reason.WorkerException);   // ★第53轮
                    _logger.WriteLog("检测线程异常 相机" + (slot + 1) + ": " + ex.Message);
                }
                finally
                {
                    if (tokenHeld)
                    {
                        tokenHeld = false;
                        try { _jobs.Myjobs[slot].recordBusy = 0; } catch { }
                    }
                    if (bmp[slot] == frame.Image) ReleaseFrameBitmap(slot);
                    else if (frame.Image != null) frame.Image.Dispose();
                }
            }
        }

        /// <summary>★第89轮 P0-2/P0-3：排空单路待检队列（换流程/停采时用，防止旧方案/旧图被新流程消费）。</summary>
        private void DrainPendingFramesForSlot(int slot)
        {
            if (slot < 0 || slot >= 12) return;
            try
            {
                if (_inspectLocks[slot] == null) return;
                lock (_inspectLocks[slot])
                {
                    if (_frameQueue[slot] == null) return;
                    while (_frameQueue[slot].Count > 0)
                    {
                        _frameQueue[slot].Dequeue().Image?.Dispose();
                        _frameAcct.Note(slot, FrameAccounting.Reason.Drained);
                    }
                }
            }
            catch { }
        }

        /// <summary>★第89轮 P0-2：任何 StopAccepting→Resume 路径在放门前统一清在途触发/连续参数并排空待检帧，
        /// 防止暂停期间积压的旧触发与恢复后的新帧错配，或旧方案旧帧进入新流程。</summary>
        private void PurgePendingBeforeResume()
        {
            try { _jobs.ClearAllCommTriggerPending(); } catch { }
            try { DrainPendingFrames(); } catch { }
        }

        /// <summary>★第89轮 P0-2：统一“清 pending + 排空 + 放门”收口，替代裸 Resume。</summary>
        private void ResumeInspectionAfterPurge()
        {
            PurgePendingBeforeResume();
            try { _inspectionLifecycle.Resume(); } catch { }
        }

        private void DrainPendingFrames()
        {
            for (int i = 0; i < 12; i++)
            {
                if (_inspectLocks[i] == null) continue;
                lock (_inspectLocks[i])
                {
                    if (_frameQueue[i] == null) continue;
                    while (_frameQueue[i].Count > 0)
                    {
                        _frameQueue[i].Dequeue().Image?.Dispose();
                        _frameAcct.Note(i, FrameAccounting.Reason.Drained);   // ★第53轮
                    }
                }
            }
        }

        private void EnqueueInspectFrame(int slot, Bitmap owned, CameraTriggerRecord trigger,
            long callbackTimestamp = 0, float exposureUs = 0f, bool displayOnlyManual = false)
        {
            // A null image represents a failed acquisition, processed in order as an NG transaction.
            if (_inspectStop || _disposingFlag || _switchingScheme || slot < 0 || slot >= 12)
            {
                if (!displayOnlyManual) _frameAcct.Note(slot, FrameAccounting.Reason.EnqueueStopped);   // ★第53轮
                owned?.Dispose();
                return;
            }
            // ★回归分析修复：按模式区分队列策略——连续运行只保留最新帧（基线单槽策略是"忙时丢新帧、
            //   空闲处理最新帧"；当前 FIFO 深度 3 会让连续运行画面/结果固定滞后最多 3 帧）。
            //   通讯触发/触发拍照仍保持 FIFO：同一相机的触发与结果必须严格按序（PLC 对账语义不变）。
            bool newestWins = false;
            try { newestWins = NormalizeTriggerMode(_jobs.Myjobs[slot].triggerMode) == "连续运行"; } catch { }
            lock (_inspectLocks[slot])
            {
                if (_frameQueue[slot] == null) _frameQueue[slot] = new System.Collections.Generic.Queue<InspectionFrame>();
                int maxDepth = newestWins ? 1 : InspectQueueDepth;
                while (_frameQueue[slot].Count >= maxDepth)
                {
                    InspectionFrame evicted = _frameQueue[slot].Dequeue();
                    evicted.Image?.Dispose();
                    if (!evicted.DisplayOnlyManual) _frameAcct.Note(slot, FrameAccounting.Reason.QueueEvicted);   // ★第53轮
                    int count = ++_droppedFrameCount[slot];
                    DateTime now = DateTime.Now;
                    // ★第88轮：丢帧日志不再每路每秒写一条（12路连续过载时一天可写百万行，淹没 GcValve 等关键日志）。
                    //   改为：首次立即记录；之后累计每增加 10000 帧或满 5 分钟才补记一条，仍带累计值便于对账。
                    int sinceLog = count - _lastDropLogCount[slot];
                    if (sinceLog >= 10000 || (now - _lastDropLogAt[slot]).TotalSeconds >= 300)
                    {
                        _lastDropLogAt[slot] = now;
                        _lastDropLogCount[slot] = count;
                        _logger.WriteLog("相机" + (slot + 1) + "检测过载：待检队列满，丢弃最旧帧（累计" + count
                            + "，本次新增" + sinceLog + "；后续每5分钟或每满1万帧补记一次）");
                    }
                }
                _frameQueue[slot].Enqueue(new InspectionFrame(owned, trigger, callbackTimestamp, exposureUs, displayOnlyManual));
            }
            try { _inspectSignal[slot].Set(); } catch { }
        }

        // ★第26轮#22 调用约定：本方法会 FreeHGlobal+AllocHGlobal 同一块共享转换缓冲，
        //   调用方必须先持有 m_BufForSaveImageLock[camIndex]，并在"往该缓冲转换 + 从该缓冲复制出图"
        //   全部完成后才释放该锁（释放路径同样持此锁），否则存在 use-after-free。
        private void EnsureConvertBuffer(int camIndex, uint needSize)
        {
            if (camIndex < 0 || camIndex >= 12 || needSize == 0) return;
            if (m_pSaveImageBuf[camIndex] != IntPtr.Zero && m_nSaveImageBufSize[camIndex] >= needSize)
                return;
            if (m_pSaveImageBuf[camIndex] != IntPtr.Zero)
            {
                try { Marshal.FreeHGlobal(m_pSaveImageBuf[camIndex]); } catch { }
                m_pSaveImageBuf[camIndex] = IntPtr.Zero;
                m_nSaveImageBufSize[camIndex] = 0;
            }
            m_pSaveImageBuf[camIndex] = Marshal.AllocHGlobal((int)needSize);
            m_nSaveImageBufSize[camIndex] = needSize;
        }

        // ★借鉴正泰版 CreateCogImageFromBitmap：离线回图路径的 jpg/png 多为 24/32bpp，
        //   原先灰度流程直接 new CogImage8Grey(src) 会抛 CogException → inputOk=false → 整帧判 NG
        //   （现场表现："点回图永远 NG"）。这里按像素格式归一化后再构造，彩色同理。
        //   返回 null 表示格式无法转换，调用方沿用既有 inputOk=false 失败路径即可。
        //   ★第64轮 P3-3 改口：本方法构造 CogImage，依赖 Cognex 程序集，而测试工程走源码链接、
        //   不引 Cognex，故**进不了纯托管单测**（原注释"便于纯托管单测"不成立）。
        //   拷贝语义已用 bin\Debug 真 Cognex dll 四场景实测：彩色转换/灰度转换/灰度直构/彩色直构，
        //   源 Bitmap Dispose 后读像素全过（构造器拷贝像素，不持有源句柄），无 use-after-free。
        internal static ICogImage CreateCogImageFromBitmap(Bitmap src, bool color)
        {
            if (src == null) return null;
            if (color)
            {
                if (src.PixelFormat == PixelFormat.Format24bppRgb)
                    return new CogImage24PlanarColor(src);
                using (Bitmap b24 = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
                using (Graphics g = Graphics.FromImage(b24))
                {
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                    return new CogImage24PlanarColor(b24);
                }
            }
            if (src.PixelFormat == PixelFormat.Format8bppIndexed)
                return new CogImage8Grey(src);
            // ★第99轮：灰度输入不再走 CogImage24PlanarColor + GetIntensityImage（每帧额外分配
            //   5.7MB 彩色 CogImage 与 1.9MB 灰度 CogImage，且中间彩色对象未释放，持续吃内存/GC）。
            //   已用 6 个已知像素实测 VisionPro GetIntensityImage 的灰度公式为 (R+G+B)/3 整数截断，
            //   这里直接逐行转 8bpp 灰度位图后构造 CogImage8Grey，公式完全一致、只分配一张灰度图。
            if (src.PixelFormat == PixelFormat.Format24bppRgb)
            {
                using (Bitmap gray = ConvertToAverageGrayBitmap(src))
                    return new CogImage8Grey(gray);
            }
            using (Bitmap owned = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(owned))
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                using (Bitmap gray = ConvertToAverageGrayBitmap(owned))
                    return new CogImage8Grey(gray);
            }
        }

        /// <summary>★第99轮：24bpp RGB 位图逐行转 8bpp 灰度位图，灰度值=(R+G+B)/3（与 VisionPro
        /// GetIntensityImage 实测公式一致）。用 LockBits + 行缓冲拷贝，避免逐像素 P/Invoke。</summary>
        private static Bitmap ConvertToAverageGrayBitmap(Bitmap src)
        {
            if (src == null) return null;
            int width = src.Width;
            int height = src.Height;
            var dst = new Bitmap(width, height, PixelFormat.Format8bppIndexed);
            try
            {
                ColorPalette palette = dst.Palette;
                for (int i = 0; i < 256; i++) palette.Entries[i] = Color.FromArgb(i, i, i);
                dst.Palette = palette;
                BitmapData srcData = src.LockBits(new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    BitmapData dstData = dst.LockBits(new Rectangle(0, 0, width, height),
                        ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
                    try
                    {
                        int srcStride = srcData.Stride;
                        int dstStride = dstData.Stride;
                        byte[] srcRow = new byte[width * 3];
                        byte[] dstRow = new byte[width];
                        for (int y = 0; y < height; y++)
                        {
                            Marshal.Copy(new IntPtr(srcData.Scan0.ToInt64() + (long)y * srcStride), srcRow, 0, width * 3);
                            int si = 0;
                            int di = 0;
                            for (int x = 0; x < width; x++)
                            {
                                int b = srcRow[si];
                                int g = srcRow[si + 1];
                                int r = srcRow[si + 2];
                                dstRow[di++] = (byte)((r + g + b) / 3);
                                si += 3;
                            }
                            Marshal.Copy(dstRow, 0, new IntPtr(dstData.Scan0.ToInt64() + (long)y * dstStride), width);
                        }
                    }
                    finally { dst.UnlockBits(dstData); }
                }
                finally { src.UnlockBits(srcData); }
                return dst;
            }
            catch
            {
                dst.Dispose();
                throw;
            }
        }

        private void AssignBlockInputImage(CogToolBlock block, Bitmap src, bool color)
        {
            if (block == null || src == null || !block.Inputs.Contains("Input"))
                throw new InvalidOperationException("检测输入图像或 Input 端口不存在");
            object old = null;
            try { old = block.Inputs["Input"].Value; } catch { }
            ICogImage next = CreateCogImageFromBitmap(src, color);
            if (next == null)
                throw new InvalidOperationException("检测输入图像格式无法转换为 CogImage");
            block.Inputs["Input"].Value = next;
            if (!object.ReferenceEquals(old, next))
                RetireInputImage(old);   // ★第51轮：退役帧不再 Dispose、交给 GC（病根与实测依据见 RetireInputImage 上方注释）
        }

        // ★第49轮（现场"建第2个模板时保存方案失败：无法访问已释放的对象 CogImage8Grey"）根修：
        //   VisionPro 的 PMAlign / CogPatInspect 训练时把"训练图"存成**图像引用**而不是拷贝，
        //   训练所用的那一帧正是本类 AssignBlockInputImage 换帧时的 old。此前换一个输入就立刻
        //   TryDisposeCogImage 掉它，此后保存方案序列化到该引用即抛现场那句"无法访问已释放的对象"。
        //   现场流程：图A 训模板1 → 再拍一张照片（图B 换帧 → 图A 被释放）→ 加模板2 → 保存失败。
        //   旁证：根目录历史 Form1.cs（另一套程序）在此处同样立即 Dispose、保存同样是裸
        //   CogSerializer.SaveObjectToFile（无清洗、无暂停），它能存并不说明保存写法有别。
        //
        // ★第51轮（第49/50轮"保留池"方案作废，改为**不再 Dispose、交给 GC**）：
        //   第49轮做"编辑会话期保留池(16张)→【启动检测】释放"，第50轮改成"保留到切方案/退出(128张)"，
        //   两次都是在**猜**哪些帧还有人用，既漏又带来新的失效窗口（现场又报"多模版匹配模板发白"）。
        //   本轮反射确认了一件决定性的事：Cognex.VisionPro.CogImage8Grey **自带 Finalize**
        //   （GetMethod("Finalize",Instance|NonPublic).DeclaringType == CogImage8Grey 自身）。
        //   于是根本不需要我们调用 Dispose：
        //     · 还被 pattern.TrainImage / tool.InputImage 指着的帧 = 托管堆上的**强引用**，
        //       GC 永远不会回收它 → 保存必然成功，且不限编辑会话、不限跨不跨【启动检测】、无数量上限；
        //     · 没人指着的帧 = 没有引用，GC 终结器自动回收，内存不会无限涨。
        //   "谁还指着这张图"这件事，引用关系本身就说得准，比我们按时间窗/数量去猜可靠得多。
        //   同时这也让第49/50轮那套保留池/会话/释放时机整体删除，代码回到单一职责。
        //   注：仍然刻意**不**在编辑入口做 StopAccepting 停检——getrecord 的 TryEnter 门同时挡住
        //   手动回图(trgger==1)与软触发帧，一停就把现场"再拍一张照片"这个动作也一起挡了。
        //
        //   代价与补偿：GC 只按**托管堆**压力决定何时回收，而图像像素在非托管侧、GC 看不见，
        //   所以必须配一个内存触发阀——每 32 张退役帧查一次进程工作集，超阈值就**强制**一次 Gen2。
        //
        // ★第51.2轮（P1，外部实测对照修正第51轮的错误写法）：第51轮写的是
        //   GC.Collect(2, GCCollectionMode.Optimized, false)，还自以为"优化式代价小"。实测
        //   （本机 csc 现编 x64 对照程序，1024×1024 帧 300 张，每模式独立进程读 WorkingSet）证明
        //   它是**零回收**：
        //     · 逐张 Dispose（第48轮及以前）    51MB 全程持平  ✅ 对照组
        //     · 不 Dispose、不 GC               352MB 线性增长
        //     · Optimized（连做两次）           352MB —— 与"什么都不做"逐点一致
        //     · 单次 GC.Collect(2,Forced,true)  50MB 全程持平  ✅ 终结器确实会释放非托管像素
        //   原因：图像包装对象在托管堆上极小，GC 只看托管压力，在这个负载下"让 GC 自己决定"
        //   永远决定什么都不做；而终结器只在**真正发生的 Gen2 回收**里才跑。
        //   更糟的是它与第51.1轮的迟滞互相锁死：工作集不回落 ⇒ _gcValveFired 永真 ⇒ 整个进程
        //   生命期只跑一次 no-op GC，此后连试都不试。故本阀现在是：突破时立刻 Forced + 等终结器，
        //   之后只要仍超阈值就按 256 帧节流**反复**强制；日志仍只在状态翻转时记，不刷屏。
        private const int RetiredFrameGcCheckMask = 31;        // 每 32 张退役帧查一次内存
        // ★第52轮（按与基线 8/22 的逐项对比结论调整）：原 255 / 1.5GB。
        //   基线那 4 处 GC.Collect+WaitForPendingFinalizers **全在安全时机**——切方案前
        //   （ReleaseAllMyjobVisionObjects 里 j.block 已置 null）与退出前，**运行中一次都不做**。
        //   也就是说"运行中强制终结 CogImage8Grey"是本工程独有的机制，也是与基线唯一的实质差异。
        //   风险有实测量级：1920×1080 灰度图 ≈ 2MB，12 路连续跑 ≈ 25MB/帧 ⇒ 1.5GB 只够约 60 帧
        //   ⇒ 阀在工作集越过 1.5GB 之后，每 256 帧（30fps 约 8.5 秒）就终结一次全部 CogImage8Grey。
        //   而终结器释放的就是非托管像素缓冲，**效果等同于对每张图做一次 Dispose**——第49轮
        //   "我们 Dispose 掉一张帧，VisionPro 立刻报无法访问"正是反证：它靠非托管句柄，不是托管强引用。
        //   改法：阈值 1.5GB → 4GB、节流 256 帧 → 1024 帧。4GB 可缓存约 160 帧（12 路 1080P）够跑，
        //   强制终结频率降到 1/16；真超 4GB 仍然兜住，不会 OOM。
        //   ⚠ 换相机分辨率必须重算：4K 灰度 ≈ 8.3MB/张，12 路 ≈ 100MB/帧 ⇒ 4GB 只够 40 帧，
        //     此时应按 (单帧总字节 × 期望缓存帧数) 反推阈值，不要直接沿用 4GB。
        private const int RetiredFrameGcRetryMask = 1023;      // 高位期间每 1024 张退役帧（≈34 秒@30fps）最多再强制一次
        // ★可配置：工作集触发阈值(MB)，默认 4096。4K 相机需按"单帧总字节×期望缓存帧数"重算，
        //   现场可在 code.ini [GcValve] BytesLimitMB 调整，无需改代码重编译。
        private static long _gcValveBytesLimit = 4096L * 1024 * 1024;
        private int _retiredFrameTicks;                        // 退役帧计数（Interlocked，不持锁）
        private volatile bool _gcValveFired;                   // 安全阀是否处于"已突破"状态（迟滞用）
        private int _gcValveWorkerScheduled;                   // 后台 GC 阀单飞标志（0=空闲，1=已排队/执行中）
        // ★第88轮：最近一次 GC 阀结果（供慢帧日志关联判断；单位：ms / TickCount）。
        private static int _gcValveLastEndTick;
        private static int _gcValveStartTick;
        private static int _gcValveRunning;
        private static int _gcValveLastCollectMs;
        private static int _gcValveLastFinalizeMs;

        /// <summary>退役的输入帧：**不再释放**——见上方注释。GC 负责回收"没人引用"的帧，
        /// 而仍被模板训练图/工具运行图引用的帧由引用关系保活，从而保证方案随时可存。
        /// ★第88轮：强制 Gen2 及等待终结器改为后台线程异步执行，绝不在检测线程 block.Run 前后同步停顿；
        ///   原实现 12 路共享 _retiredFrameTicks，1024 帧节流在 12 路×30fps 下约 2.8 秒就触发一次，
        ///   检测线程被 GC+WaitForPendingFinalizers 拖住 100ms 级，是偶发高耗时与队列丢帧的重要嫌疑。</summary>
        private void RetireInputImage(object old)
        {
            if (old == null) return;
            int ticks = System.Threading.Interlocked.Increment(ref _retiredFrameTicks);
            if ((ticks & RetiredFrameGcCheckMask) != 0) return;
            try
            {
                long ws = Environment.WorkingSet;
                bool over = ws > _gcValveBytesLimit;
                if (!over)
                {
                    // 低于阈值：零开销、零日志（第51.1轮的"刷屏"只可能发生在高位，这里彻底避开）
                    if (_gcValveFired)
                    {
                        _gcValveFired = false;
                        _logger.WriteLog("安全阀复位：进程工作集已回落到 " + (ws / 1024 / 1024) + "MB");
                    }
                    return;
                }
                // 日志迟滞：只在"由低到高突破"记一条、回落记一条，持续高位不重复记
                // （多相机线程并发下最多各多记一次——bool 竞态，无害）。
                bool crossed = !_gcValveFired;
                if (crossed)
                {
                    _gcValveFired = true;
                    _logger.WriteLog("退役输入帧由 GC 回收：进程工作集 " + (ws / 1024 / 1024)
                        + "MB 超过 " + (_gcValveBytesLimit / 1024 / 1024)
                        + "MB，将在后台线程强制执行一次 Gen2 并等待终结器"
                        + "（注意：GC 仍为全进程 STW，执行瞬间会暂停检测线程，耗时计入慢帧）");
                }
                if (!crossed && (ticks & RetiredFrameGcRetryMask) != 0) return;
                // 单飞：同一时刻只允许一个后台 GC 阀任务，避免多路相机并发重复触发 GC。
                if (System.Threading.Interlocked.CompareExchange(ref _gcValveWorkerScheduled, 1, 0) != 0) return;
                long wsAtCheck = ws;
                try
                {
                    System.Threading.ThreadPool.QueueUserWorkItem(_ => RunGcValveBackground(wsAtCheck));
                }
                catch
                {
                    System.Threading.Interlocked.Exchange(ref _gcValveWorkerScheduled, 0);
                }
            }
            catch { }
        }

        /// <summary>★第88轮：后台 GC 阀任务——Collect 与等待终结器分开计时，便于确认慢帧来源。</summary>
        private void RunGcValveBackground(long wsBefore)
        {
            try
            {
                System.Threading.Volatile.Write(ref _gcValveStartTick, Environment.TickCount);
                System.Threading.Volatile.Write(ref _gcValveRunning, 1);
                long gcTick0 = System.Diagnostics.Stopwatch.GetTimestamp();
                GC.Collect(2, GCCollectionMode.Forced, true);
                long gcTickCollect = System.Diagnostics.Stopwatch.GetTimestamp();
                GC.WaitForPendingFinalizers();
                long gcTick1 = System.Diagnostics.Stopwatch.GetTimestamp();
                long collectMs = (gcTickCollect - gcTick0) * 1000L / System.Diagnostics.Stopwatch.Frequency;
                long finalizeMs = (gcTick1 - gcTickCollect) * 1000L / System.Diagnostics.Stopwatch.Frequency;
                long gcMs = collectMs + finalizeMs;
                System.Threading.Volatile.Write(ref _gcValveLastCollectMs, (int)Math.Min(collectMs, int.MaxValue));
                System.Threading.Volatile.Write(ref _gcValveLastFinalizeMs, (int)Math.Min(finalizeMs, int.MaxValue));
                System.Threading.Interlocked.Exchange(ref _gcValveLastEndTick, Environment.TickCount);
                long wsAfter = Environment.WorkingSet;
                // 保留「【关注】」「【严重】」与「GcValve: 强制 Gen2 停顿」关键字，现场可直接检索。
                string gcLevel = gcMs > 500 ? "【严重】" : gcMs >= 100 ? "【关注】" : "";
                _logger.WriteLog(gcLevel + "GcValve: 强制 Gen2 停顿 " + gcMs + "ms（Collect " + collectMs
                    + "ms + 终结器 " + finalizeMs + "ms；后台线程发起但仍为全进程 STW，期间暂停检测线程），工作集 "
                    + (wsBefore / 1024 / 1024) + "MB → " + (wsAfter / 1024 / 1024)
                    + "MB，阈值 " + (_gcValveBytesLimit / 1024 / 1024) + "MB");
            }
            catch { }
            finally
            {
                System.Threading.Volatile.Write(ref _gcValveRunning, 0);
                System.Threading.Interlocked.Exchange(ref _gcValveWorkerScheduled, 0);
            }
        }

        // ===== ★第51.6轮：诊断的**主动触发入口**（补上挂了 5 轮的欠账）=====
        // 此前只有一条路径会跑诊断：保存 / 另存为失败的 catch。于是诊断"有单测、无实跑"
        // 连挂 5 轮，而 51.4 / 51.5 的两处口径缺陷恰恰都是**外部构造状态测出来的**——读代码
        // 和跑单测都抓不到"调用到底有没有生效"。现在给它一个菜单入口，让常态（保存成功）
        // 也能跑一次，直接拿到真实的耗时 / 节点 / 覆盖路数 / 发现数，不必等现场出错。
        // 入口在运行时挂到"设置"菜单尾部，**不改 Form1.Designer.cs 与 .resx**——
        // resx 里的非字符串资源 dotnet CLI 不可再生（见 verify.ps1 头部口径，踩过）。
        private ToolStripMenuItem _manualDiagItem;

        private void InstallManualDiagnosisEntry()
        {
            if (_manualDiagItem != null) return;   // 幂等：Form1_Load 只会走一次，但不赌
            ToolStripMenuItem item = new ToolStripMenuItem("已释放图像诊断（只读）");
            item.Name = "手动诊断ToolStripMenuItem";
            item.ToolTipText = "只读扫描工具树里已失效的图像引用，不修改任何对象";
            item.Click += 手动诊断ToolStripMenuItem_Click;
            // 注意：设置菜单每次打开会按 Menu.ini 重建带 SchemeHistoryMenuTag 的历史项，
            // 本项 Tag 为 null，不在重建范围内，不会被它删掉。
            this.设置ToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            this.设置ToolStripMenuItem.DropDownItems.Add(item);
            // ★第51.7轮 P3：字段必须**挂在成功之后**再赋值。原先一进方法就赋值，若下面任何
            // 一句抛异常（菜单未初始化、集合已满…），字段已非 null ⇒ 之后的重试被这句幂等
            // 守卫直接挡掉，入口永久装不上且日志里一行痕迹都没有。
            _manualDiagItem = item;
            // 挂载成功必须留痕：这行是"入口到底装上没有"的唯一可观测证据，
            // 同时直接告诉操作者去哪儿点——否则又变成"看不见的改动"。
            _logger.WriteLog("手动诊断入口已挂载：菜单 设置 → 已释放图像诊断（只读）");
        }

        private ToolStripMenuItem _frameAcctItem;   // ★第53轮：帧计数归因入口（同样运行时挂载，不动 Designer/.resx）

        private void InstallFrameAccountingEntry()
        {
            if (_frameAcctItem != null) return;   // 幂等
            ToolStripMenuItem item = new ToolStripMenuItem("帧计数归因（只读）");
            item.Name = "帧计数归因ToolStripMenuItem";
            item.ToolTipText = "只读打印每路「接收/检测完成/差额归因」，不修改任何对象、不停止检测，运行中也可点";
            item.Click += 帧计数归因ToolStripMenuItem_Click;
            // 紧跟上一项之后：设置 → [分隔] → 已释放图像诊断（只读）→ 帧计数归因（只读）
            this.设置ToolStripMenuItem.DropDownItems.Add(item);
            _frameAcctItem = item;   // 同样在挂载成功后才赋值
            _logger.WriteLog("帧计数归因入口已挂载：菜单 设置 → 帧计数归因（只读）");
        }

        private void 帧计数归因ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // 按行组织：日志侧逐行 WriteLog（与手动诊断明细同口径——一行一条，带各自时间前缀，可检索），
            // 弹窗侧把同一批行拼起来，两边说法必然一致。
            var lines = new System.Collections.Generic.List<string>();
            lines.Add("【帧计数归因（只读）】口径：接收=回调收到的帧数，检测完成=界面「检测数」，差额即界面「漏帧」。");
            lines.Add("「接收前」丢弃不产生接收数、不进漏帧——机台触发数比我们的接收数多，缺口就在这组。");
            lines.Add("「连续运行」的路在统计释放模式显示原因不给数字；在「连续显示」模式显示内部 sum/oksum/rate 实时帧统计（仅观察，非物料计件）。");
            int activeSlots = 0;
            try
            {
                // ★第54轮：显示分摊只读快照。判读"某路画面不刷新"时先分清是显示预算还是检测侧丢帧——
                //   本节的应得间隔只决定"这一帧显不显示"，检测、计数、存图、PLC 反馈都不受它影响。
                int renderNowTick = System.Environment.TickCount;
                var th = _displayThrottle;
                lines.Add("显示分摊｜全局最小间隔=" + _renderMinIntervalMs + "ms（唯一的总量/CPU 旋钮，0=不限速）"
                    + "｜交互期=" + _renderInteractiveIntervalMs + "ms（自动=全局的一半、地板 "
                    + DisplayThrottleSettings.InteractiveFloorMs
                    + "ms；推出来不小于全局时交互期不放宽，所以不再单独开放这一格）｜活跃 "
                    + _renderBudget.ActivePaths(renderNowTick) + " 路（活跃=2 秒内请求过渲染）");
                lines.Add("  参数｜阈值=" + th.ProtectHz + "Hz（封顶放得下时阈值以下一帧不丢，放不下见下方⚠）｜权重="
                    + th.Weight + "｜最大降幅=" + th.MaxCutPercent + "%（权重>0 即主动压快路显示，"
                    + "预算有余也照样压——用显示换 CPU）｜派生值：≥" + th.HighBandHz + "Hz 按最大降幅降，"
                    + th.ProtectHz + "~" + th.HighBandHz + "Hz 之间线性升到它的一半 ≤" + th.MidMaxCutPercent
                    + "%（高频带分界 " + th.HighBandHz + "Hz 固定，第57轮起不开放）"
                    + (th.IsLegacy ? "｜口径=第54轮回退基线（阈值与权重同时为0）" : ""));
                int pressure = _renderBudget.PressureCode(renderNowTick, _renderMinIntervalMs);
                lines.Add("  实况｜水位=" + _renderBudget.WaterLevelFps(renderNowTick, _renderMinIntervalMs)
                    + "fps｜压力=" + RenderPressureText(pressure)
                    + "｜封顶占用=" + _renderBudget.CapUsedPercent(renderNowTick, _renderMinIntervalMs)
                    + "%（主动降幅省下来的余量=100−本值）"
                    + (_renderBudget.ProtectionDemoted(renderNowTick, _renderMinIntervalMs) == 1
                        ? "｜⚠ 封顶不够，有路被剥夺保护带" : ""));
                lines.Add("  实测｜" + RenderCostText("裁决", _claimCost) + "｜"
                    + RenderCostText("record提交(不含光栅化)", _recordRenderCost) + "｜"
                    + RenderCostText("原图换图", _rawRenderCost) + "（单次1秒窗均值/峰值，μs）");
                lines.Add("  末帧补显｜某路停止后，第一个被限速挡掉的帧仍显示一次（每路每次停止最多 1 帧，"
                    + "下面逐路列的\"其中停止补显\"就是这些帧）。救不回来的另一半：接收前就被丢弃的帧没有像素可画。"
                    + "所以\"停止后画面不动\"先看上面的接收前/接收后丢弃计数——多数情况是\"没有新帧\"，不是\"新帧被限频\"。");
                var jobs = _jobs;
                for (int i = 0; i < 12; i++)
                {
                    if (!_frameAcct.HasActivity(i)) continue;   // 只列有账的路，避免 12 行空账
                    activeSlots++;
                    Myjob job = jobs != null && jobs.Myjobs != null && i < jobs.Myjobs.Length
                        ? jobs.Myjobs[i] : null;
                    int received = System.Threading.Volatile.Read(ref m_nFrames[i]);
                    int detected = job != null ? System.Threading.Volatile.Read(ref job.sum) : 0;
                    string mode = job != null ? NormalizeTriggerMode(job.triggerMode) : "";
                    lines.Add("相机" + (i + 1) + "｜模式=" + (mode == "" ? "未设置" : mode)
                        + "｜该路启动=" + (job != null ? job.yun : -1)
                        + " 使能=" + (job != null ? job.en : -1));
                    if (FrameAccounting.IsContinuousMode(mode))
                        lines.Add("  计件口径：连续运行⇒统计释放模式四行不给数字、流水号也不递增；连续显示模式展示内部 sum/oksum/rate（实时帧统计）。本行检测数 "
                            + detected + " 是内部 sum。");
                    lines.Add("  " + _frameAcct.Reconcile(i, received, detected));
                    lines.Add("  接收前丢弃" + _frameAcct.TotalBeforeReceive(i)
                        + "（不计入漏帧）：" + _frameAcct.Breakdown(i, FrameAccounting.ReasonGroup.PreReceive));
                    lines.Add("  备注（不判丢帧）：取图失败仍判NG "
                        + _frameAcct.Get(i, FrameAccounting.Reason.AcquireFailed)
                        + "，手动触发 " + _frameAcct.Get(i, FrameAccounting.Reason.ManualTrigger)
                        + "（其中停止态 " + _frameAcct.Get(i, FrameAccounting.Reason.ManualTriggerStopped)
                        + "，按设计只采图不计数）");
                    int entitledMs = _renderBudget.EntitledMs(i, renderNowTick, _renderMinIntervalMs);
                    int measFps = _renderBudget.MeasuredFps(i, renderNowTick);
                    lines.Add("  显示分摊｜相机" + (i + 1)
                        + " 实测" + (measFps <= 0 ? "无帧率样本（该路不受限速，等采样）"
                                                  : measFps + "fps／周期" + _renderBudget.MeasuredPeriodMs(i) + "ms")
                        + (_renderBudget.IsPathProtected(i, renderNowTick, _renderMinIntervalMs) == 1 ? "｜保护带内" : "")
                        + "｜应得间隔 " + (entitledMs <= 0 ? "0ms（不限速）" : entitledMs + "ms")
                        + (entitledMs <= 0 ? "" : "≈" + (1000 / entitledMs) + " 次/秒")
                        + "｜上一秒显示 " + _renderBudget.GrantedPerSec(i)
                        + " 次（累计 " + _renderBudget.GrantTotal(i) + "）"
                        + (_renderBudget.TailFlushTotal(i) == 0 ? ""
                            : "｜其中停止补显 " + _renderBudget.TailFlushTotal(i) + " 次（旁路额度，不占份额）"));
                }
            }
            catch (Exception ex)
            {
                lines.Add("⚠ 归因读取异常：" + ex.GetType().Name + ": " + ex.Message);
            }
            if (activeSlots == 0)
                lines.Add("取证范围内没有任何路的账：软件启动后该路既没收到过帧，也没丢弃过帧。");

            foreach (string line in lines) _logger.WriteLog(line);
            string text = string.Join("\r\n", lines.ToArray());
            // 弹窗只给现场一眼判读，超长时截断并指向日志（日志才是完整留痕）。
            string popup = text.Length <= 1500 ? text : text.Substring(0, 1500) + "\r\n…（其余见运行日志）";
            MessageBox.Show(this, popup, "帧计数归因（只读）", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// 分摊压力档编码→现场判读。主动降幅口径只有两档（旧草案的"下限不可行·等比降档"与
        /// "下限优先·越封顶"随那两个旋钮一起删除）。1 不是显示 bug：它说明各路想显的总量超过封顶，
        /// 水位在降幅上限之上又压了一刀——此时加权重仍然有效（只会更低），但封顶不是权重造成的。
        /// </summary>
        private static string RenderPressureText(int pressure)
        {
            switch (pressure)
            {
                case 0: return "0（按各自降幅上限分发后封顶还有余）";
                case 1: return "1（水位限速：想显的比封顶多，各路在上限之上再被压一刀）";
                default: return pressure + "（未知编码）";
            }
        }

        /// <summary>
        /// 单次耗时实测一行（微秒）。上一秒没有样本时区分"这条路径本进程从未走过"
        /// 与"刚刚安静下来"——两者对参数判断的含义完全不同。
        /// </summary>
        private static string RenderCostText(string name, RenderCostMeter meter)
        {
            int n = meter.SamplesPerWindow();
            if (n > 0)
                return name + " " + n + "次/秒·均值" + meter.AvgMicroseconds() + "μs·峰值" + meter.PeakMicroseconds() + "μs";
            if (meter.TotalSamples() == 0) return name + " 尚无样本";
            return name + " 上一秒无样本（全程均值" + meter.OverallAvgMicroseconds() + "μs）";
        }

        private void 手动诊断ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // 判定式在 DeadImageScan.ManualEntryRefusal（有单测），日志与弹窗用同一句话，避免两处说法不一。
            // ★第51.7轮 P3：原先只挡"检测运行中/切方案中"两种，漏了"此刻压根没有稳定工具树"——
            //   方案未加载（manager1 空或 JobCount 0）和启动/切型握手未完成（qiehuanzhong 初值即 1）
            //   都会扫出一棵空树，配上本轮新加的 NoteNothingToScan 才是完整说法。
            bool nothingLoaded = false;
            try { nothingLoaded = manager1 == null || manager1.JobCount == 0 || qiehuanzhong == 1; }
            catch (Exception exReady)
            {
                // 读"就绪与否"本身失败时**不据此拒绝**诊断——诊断侧现在会如实报有没有树可扫，
                // 拿一次读失败去挡门只会把一个可信度检查变成新的拒因。但必须留痕。
                _logger.WriteLog("【手动诊断】就绪状态读取失败（不作为拒绝条件）: " + exReady.GetType().Name + ": " + exReady.Message);
            }
            bool runningBefore = _jobs.yunxing, switchingBefore = _switchingScheme;
            string refusal = DeadImageScan.ManualEntryRefusal(runningBefore, switchingBefore, nothingLoaded, _disposingFlag);
            if (refusal != null)
            {
                _logger.WriteLog("【手动诊断】已忽略：" + refusal);
                MessageBox.Show(this, refusal, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _logger.WriteLog("【手动诊断】开始：只读扫描（不修改任何对象），时间上限 "
                + DeadImageScan.MaxElapsedMs + "ms，期间界面会短暂卡住一下，属正常");
            DiagnoseDeadImages("手动诊断");
            // ★第51.7轮 P2-3：守卫读的是**点击那一刻**的状态，而诊断在 UI 线程最多冻结 1.5 秒。
            //   _jobs.yunxing 由 button1_Click 的 Task.Run 在后台线程置真，冻结挡不住它 ⇒ 扫完后复查一次。
            string midScan = DeadImageScan.MidScanStateChangeNote(_jobs.yunxing && !runningBefore,
                _switchingScheme && !switchingBefore);
            if (midScan != null) _logger.WriteLog("【手动诊断】复查：" + midScan);
            // ★第51.7轮 P3：原话"看上一行"是错的——结论行之后还有 ⚠ 行与最多 20 条明细，
            //   照字面看只会看到最后一条明细。改成按场景前缀去找那一行。
            _logger.WriteLog("【手动诊断】结束。判读口径：找【手动诊断】已释放图像诊断 那一行——"
                + "耗时/节点/覆盖与结论都在同一行；结论里出现\"截断/未查全/没有可扫描的工具树\"任一字样即说明没查全，"
                + "按其给出的原因与\"跳过账目\"判断这条结论值多少");
        }

        // ★第51轮：保存失败后的**只读**诊断——把"哪一个工具的哪一条路径上的哪张图已经死了"
        //   原样打进日志。第47/48轮的保存前清洗是"边猜边改"：反射够不到 Multi 的
        //   Operator/Items[] 深层，清洗到的部分又会把模板训练图置空（现场表现"模板发白"），
        //   够不到的部分则照旧失败。两次都是拿现场一张照片反推根因，代价是三版都没修对。
        //   现在改成"先照实说，再决定改不改"：只读遍历，不改任何对象，序列化失败时才跑
        //   （成功路径零开销）。诊断要能走到 CogPMAlignMultiTool.Operator.Items[i].Pattern.TrainImage
        //   这一层——反射不按属性名过滤，而是对所有非原始类型的可读属性递归下钻（深度/环/数量三重限制）。
        private void DiagnoseDeadImages(string scene)
        {
            // ★第51.1轮（自审第51轮抓到的 BUG）：扫描状态改为**每次新建的对象**。
            //   原实现在本类里放 static int 计数、且 DiagnoseDeadImages 从不复位——
            //   第二次诊断一进函数就被 2 万节点预算耗尽挡住，于是照样打出"未找到失效图像引用"。
            //   诊断谎报"没问题"比没有诊断更糟：它会让人基于错误信息继续猜（第47/48轮的老路）。
            // ★第51.3轮：实例提到 try 之外——异常分支也要报得出耗时口径（否则"跑到一半崩了"看不出花了多久）。
            DeadImageScan scan = new DeadImageScan();
            // ★第51.4轮 P2：配一套"走到第几路 job"的覆盖口径——只有耗时 + 节点 + 路数三者齐了，
            //   才判断得出诊断是走完了还是被掐在哪一路。声明在 try 外，异常分支也报得出。
            // ★第51.5轮按外部实测修正两点（文案与计数规则都进了 DeadImageScan.CoverageText，可单测）：
            //   ① 分母不是"12"：Myjobs 是定长 12 数组、字段初始化全非空，totalJobs 恒为 12，
            //      与"真挂了工具树的路线数"无关；未挂树的 job 在 walker 一进门 tool==null 就 return、
            //      零成本，既不该进分母也不该进分子 ⇒ 改按 mj.job != null || mj.block != null 计数。
            //   ② "走到第 N 路" ≠ "第 N 路走完了"：分子在**走进去之前**赋值，break 只能挡住后面的 job，
            //      预算若在最后一路中途到点，原写法会打"走到第 12/12 路"却伴随 BudgetExhausted——
            //      读者以为全走完了（外部模拟实测：Nodes=20001、BudgetExhausted=True 正是这个组合）。
            //      ⇒ 预算耗尽时把最后一路标成"未完"。
            int totalTrees = 0, reachedTrees = 0, lastMyjob = 0, errorTrees = 0, noRootTrees = 0;
            string firstJobError = "";
            try
            {
                foreach (var mj in _jobs.Myjobs)
                    if (mj != null && (mj.job != null || mj.block != null)) totalTrees++;  // 分母=真挂树
                // ★第51.7轮 P2：一棵都没挂时，"没找到"是空话（典型场景：方案没加载就点了诊断）。
                if (totalTrees == 0) scan.NoteNothingToScan();
                int myjobIdx = 0, treeIdx = 0;
                foreach (var mj in _jobs.Myjobs)
                {
                    myjobIdx++;                                       // 与 myjobN 序号一致（路径前缀用它）
                    if (mj == null) continue;
                    if (mj.job == null && mj.block == null) continue; // 未挂树：零成本，不计入覆盖
                    if (scan.BudgetExhausted) break;                  // ★预算已尽：后面几路一个节点都进不去
                    treeIdx++;
                    reachedTrees = treeIdx;                           // 这一棵是"实际走进去"的最后一棵
                    lastMyjob = myjobIdx;
                    try
                    {
                        ICogTool root = mj.job != null ? mj.job.VisionTool : null;
                        if (root == null) root = mj.block;   // job 未挂上（加载异常态）：退回覆盖 mj.block
                        if (root == null)
                        {
                            // 分母已按 mj.job != null 计了它，却取不到根工具 ⇒ 必须记为没走完：
                            // 否则覆盖数会把它算成"走到了"，而实际一个节点都没进。
                            // ★第51.7轮 P3：这一路并没有"抛异常"，措辞不再混进异常里。
                            noRootTrees++;
                            string whyNoRoot = "job" + myjobIdx + " 未取到根工具（job 未挂上且 block 为空）";
                            if (firstJobError == "") firstJobError = whyNoRoot;
                            scan.NoteSkippedTree(whyNoRoot);
                        }
                        else
                        {
                            WalkToolForDeadImages(root, "job" + myjobIdx, scan, 0);
                        }
                    }
                    catch (Exception exJob)
                    {
                        // ★第51.6轮：这一路走进去了却没走完。原实现是 catch{} 静默吞掉 ⇒ 12 路全炸
                        //   也会显示"走到第 12/12 路"且一句不提，与 51.5 修的"末路未完不标"同一类冒充。
                        errorTrees++;
                        string em = exJob.Message ?? "";
                        if (em.Length > 160) em = em.Substring(0, 160) + "...";
                        string whyErr = "job" + myjobIdx + " 遍历中途异常 " + exJob.GetType().Name + ": " + em;
                        if (firstJobError == "") firstJobError = whyErr;
                        scan.NoteSkippedTree(whyErr);   // ★第51.7轮 P1：并进 scan 的硬口径，结论侧同享
                    }
                }
                // ★第51.1轮：结论必须区分"没查完"与"真没有"（DeadImageScan.Conclusion）——
                //   截断时如实说可能漏报，否则"预算耗尽"会被读成"树里没有死引用"。
                // ★第51.3轮：补上耗时/节点口径（第47轮"清洗耗时"那条日志在删清洗时没跟着搬过来）。
                // ★第51.4轮补路数、第51.5轮修正路数语义——三者齐了才能归因到"掐在哪一路"。
                _logger.WriteLog("【" + scene + "】已释放图像诊断：耗时 " + scan.ElapsedMs
                    + "ms、访问 " + scan.Nodes + " 节点、"
                    + scan.CoverageText(totalTrees, reachedTrees, lastMyjob)
                    + " —— " + scan.Conclusion());
                // ★第51.6轮：异常跳过的路必须单独说——不说的话"走到第 N/M"会把它们算成走完了。
                // ★第51.7轮：这行原先**不带【scene】前缀**，而弹窗恰恰教操作者抄
                //   "【保存方案】已释放图像诊断 的几行"——不带前缀的旁证行最容易被漏抄，
                //   漏掉它等于让上层只看到那句会骗人的结论。
                if (errorTrees > 0 || noRootTrees > 0)
                    _logger.WriteLog("【" + scene + "】⚠ 未查全：" + errorTrees + " 路遍历中途异常、"
                        + noRootTrees + " 路未取到根工具（覆盖数含这几路，但结论对它们无效），第一处：" + firstJobError);
                // ★第51.7轮：明细只打前 20 条，而结论说的是全量条数（MaxReport=60，>20 完全可达）。
                //   原先什么都不说，读的人会以为"位置如下"下面就是全部。
                int printedDetails = 0;
                for (int i = 0; i < scan.Dead.Count && i < 20; i++) { _logger.WriteLog("    " + scan.Dead[i]); printedDetails++; }
                if (scan.Dead.Count > printedDetails)
                    _logger.WriteLog("    （其余 " + (scan.Dead.Count - printedDetails) + " 条省略：明细每趟最多打 20 条，"
                        + "结论里的\"共 N 处\"才是全量）");
            }
            catch (Exception exDiag)
            {
                // 异常分支同样报覆盖口径：跑到一半崩了时，"走到第几棵"是判断进度的唯一线索。
                try { _logger.WriteLog("【" + scene + "】已释放图像诊断自身异常（不影响保存结果，已耗时 " + scan.ElapsedMs + "ms、" + scan.CoverageText(totalTrees, reachedTrees, lastMyjob) + (scan.SkippedTrees > 0 ? "、异常 " + scan.SkippedTrees + " 路" : "") + "、已记下 " + scan.Dead.Count + " 处）: " + exDiag.Message); } catch { }
                // ★第51.7轮 P3：原先异常分支只留一句"诊断自身异常"，本轮**已经扫到的确切路径全丢**
                //   ——丢的正是最需要看的东西。补打，且每条单独包 try：日志器本身出问题时不再往上抛。
                for (int i = 0; i < scan.Dead.Count && i < 20; i++)
                {
                    try { _logger.WriteLog("    " + scan.Dead[i]); } catch { break; }
                }
            }
        }

        private static void WalkToolForDeadImages(ICogTool tool, string scope, DeadImageScan scan, int depth)
        {
            if (tool == null) return;
            // ★第51.2轮 P2：到深度上限也要留痕——直接 return 会把"没走到底"说成"没有"
            // ★第51.8轮：留痕改为**带路径**。原来只说"超过 10 层"，根本分不清是 PMAlign 那条
            //   真太深、还是某个无关的 COM 深分支先撞到——两者要往相反方向调，没有路径就是盲调。
            if (depth > DeadImageScan.MaxDepth)
            {
                string who = "";
                try { who = tool.Name; } catch { }
                if (string.IsNullOrEmpty(who)) { try { who = tool.GetType().Name; } catch { } }
                scan.MarkTruncated("下钻深度超过 " + DeadImageScan.MaxDepth + " 层（层号 " + depth
                    + "）：" + scope + "/" + who);
                return;
            }
            if (!scan.CountNode()) return;
            string name = "";
            // 名称取不到只影响这一条边的标签、不丢任何子树 ⇒ 不算"没查全"，不记账（★51.7 口径）
            try { name = tool.Name; } catch { }
            string here = scope + "/" + (name.Length > 0 ? name : tool.GetType().Name);

            CogToolBlock blk = tool as CogToolBlock;
            if (blk != null)
            {
                ScanTerminalsForDeadImages(blk.Inputs, here + ".In", scan);
                ScanTerminalsForDeadImages(blk.Outputs, here + ".Out", scan);
            }

            // 反射下钻：对所有"可读、非原始/非字符串/非枚举"的属性取值再递归——
            // 不按属性名过滤，才能走到 Operator/Items[]/Pattern/TrainImage 这种深层结构。
            try
            {
                foreach (System.Reflection.PropertyInfo pi in tool.GetType().GetProperties(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (pi.GetIndexParameters().Length != 0) continue;
                    if (!pi.CanRead) continue;
                    System.Type pt = pi.PropertyType;
                    if (pt.IsPrimitive || pt.IsEnum || pt == typeof(string) || typeof(System.Delegate).IsAssignableFrom(pt)) continue;
                    object v;
                    try { v = pi.GetValue(tool, null); } catch { scan.NoteSkippedRead(); continue; }
                    if (v == null) continue;
                    if (v is ICogImage) { ReportIfDead(v, here + "." + pi.Name, scan); continue; }
                    if (v is ICogTool) continue;   // 子工具由 Tools/DisabledTools 集合统一走，不重复
                    WalkValueForDeadImages(v, here + "." + pi.Name, scan, depth + 1);
                }
            }
            catch (Exception exProps)
            {
                // ★第51.7轮 P1：这一抛，本工具**剩余属性**全部不再遍历。原先是裸 catch{ }，
                // 状态停在"未截断 + 预算未用尽 + 覆盖走到最后一棵"，结论照样断言"没找到"。
                scan.NoteSkippedBranch(here + " 属性环（" + exProps.GetType().Name + "）");
            }

            if (blk != null)
            {
                try
                {
                    foreach (ICogTool child in blk.Tools) WalkToolForDeadImages(child, here, scan, depth + 1);
                    foreach (ICogTool child in blk.DisabledTools) WalkToolForDeadImages(child, here + "(停用)", scan, depth + 1);
                }
                catch (Exception exBlk)
                {
                    // 两个 foreach 在同一 try 内：Tools 一抛，紧跟的 DisabledTools 整支一个不进。
                    scan.NoteSkippedBranch(here + " 子工具集合+停用集合（" + exBlk.GetType().Name + "）");
                }
            }
            else
            {
                CogToolGroup grp = tool as CogToolGroup;
                if (grp != null)
                {
                    try
                    {
                        foreach (ICogTool child in grp.Tools) WalkToolForDeadImages(child, here, scan, depth + 1);
                        foreach (ICogTool child in grp.DisabledTools) WalkToolForDeadImages(child, here + "(停用)", scan, depth + 1);
                    }
                    catch (Exception exGrp)
                    {
                        scan.NoteSkippedBranch(here + " 子组集合+停用集合（" + exGrp.GetType().Name + "）");
                    }
                }
            }
        }

        /// <summary>非工具对象（Operator / Pattern / 集合元素）里的图像引用：直接测 + 再递归一层属性。</summary>
        private static void WalkValueForDeadImages(object v, string path, DeadImageScan scan, int depth)
        {
            if (v == null) return;
            // ★第51.9轮 P1：反射元数据整条链禁止下钻（实测真因，判定见 DeadImageScan.IsReflectionMetadata）。
            //   位置很重要——放在深度检查与 CountNode **之前**：它既不该占深度、也不该占节点预算。
            //   实测就是这条链把 50000 节点吃光（Inputs[0].ValueType → Type → Module → Assembly
            //   → DefinedTypes[] → BaseType → …，可无限深），第 2 路 job 因此根本没走到。
            //   这里**不留痕**：不是"没查完"，是"本来就不该查"——留痕会平白把结论降级。
            if (DeadImageScan.IsReflectionMetadata(v)) return;
            // ★第51.2轮 P2：同上，深度截断必须留痕
            // ★第51.8轮：同样带路径——这一处是"值对象链"（Operator/Items/Pattern/TrainImage），
            //   正是要走到 TrainImage 的那条路，路径信息在这里最值钱。
            if (depth > DeadImageScan.MaxDepth)
            {
                scan.MarkTruncated("下钻深度超过 " + DeadImageScan.MaxDepth + " 层（层号 " + depth
                    + "）：" + path);
                return;
            }
            if (!scan.CountNode()) return;
            if (!scan.TryVisit(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(v))) return;   // 同一实例只下钻一次（防环/防重复）
            if (v is string || v.GetType().IsPrimitive) return;

            System.Collections.IEnumerable en = v as System.Collections.IEnumerable;
            if (en != null)
            {
                int i = 0;
                try
                {
                    foreach (object item in en)
                    {
                        if (item == null) { i++; continue; }
                        if (item is ICogImage) ReportIfDead(item, path + "[" + i + "]", scan);
                        else WalkValueForDeadImages(item, path + "[" + i + "]", scan, depth + 1);
                        i++;
                        if (scan.Dead.Count >= DeadImageScan.MaxReport)
                        { scan.MarkTruncated("报告条数已达 " + DeadImageScan.MaxReport); break; }
                        if (i > 200) { scan.MarkTruncated("集合元素超过 200 个"); break; }   // ★第51.2轮 P2：截断留痕
                    }
                }
                catch (Exception exEnum)
                {
                    // ★第51.7轮 P1：枚举器一抛，该集合**剩余元素**全部没走（原为裸 catch{ }）。
                    scan.NoteSkippedBranch(path + " 集合枚举（" + exEnum.GetType().Name + "）");
                }
                return;
            }

            try
            {
                foreach (System.Reflection.PropertyInfo pi in v.GetType().GetProperties(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (pi.GetIndexParameters().Length != 0) continue;
                    if (!pi.CanRead) continue;
                    System.Type pt = pi.PropertyType;
                    if (pt.IsPrimitive || pt.IsEnum || pt == typeof(string) || typeof(System.Delegate).IsAssignableFrom(pt)) continue;
                    object pv;
                    try { pv = pi.GetValue(v, null); } catch { scan.NoteSkippedRead(); continue; }
                    if (pv == null) continue;
                    if (pv is ICogImage) ReportIfDead(pv, path + "." + pi.Name, scan);
                    else WalkValueForDeadImages(pv, path + "." + pi.Name, scan, depth + 1);
                }
            }
            catch (Exception exValProps)
            {
                // ★第51.7轮 P1：原为裸 catch{ }——本对象剩余属性全部没走，却一句不提。
                scan.NoteSkippedBranch(path + " 属性环（" + exValProps.GetType().Name + "）");
            }
        }

        private static void ScanTerminalsForDeadImages(CogToolBlockTerminalCollection terminals, string scope, DeadImageScan scan)
        {
            if (terminals == null) return;
            // ★第51.7轮 P1 口径核对：这里的 try 在 for **体内**，是逐端子粒度——抛一个只丢那一格，
            // 剩余端子照常扫，故记软口径（NoteSkippedRead）而不是结构性中断。
            // 但集合本身取 Count/整体枚举失败会**逃出本方法**（调用处不在 try 内），落到 job 层
            // 被计成"整路遍历异常"——归因偏大、方向仍安全，不改。
            for (int i = 0; i < terminals.Count; i++)
            {
                try
                {
                    object v;
                    try { v = terminals[i].Value; } catch { scan.NoteSkippedRead(); continue; }
                    ICogImage img = v as ICogImage;
                    if (img != null) ReportIfDead(img, scope + "[" + terminals[i].Name + "]", scan);
                }
                catch { scan.NoteSkippedRead(); }
            }
        }

        /// <summary>图像是否已失效（底层句柄被释放）。读 Width/Height 即可探明，不碰像素。</summary>
        private static bool IsCogImageUsable(ICogImage img)
        {
            try { int w = img.Width; int h = img.Height; return true; }
            catch { return false; }
        }

        private static void ReportIfDead(object imgObj, string path, DeadImageScan scan)
        {
            ICogImage img = imgObj as ICogImage;
            if (img == null || IsCogImageUsable(img)) return;
            string tn = "";
            try { tn = img.GetType().Name; } catch { }
            scan.Add(path + "  →  " + tn);
        }

        #endregion
        #region 检测主流程（getrecord）
        /// <summary>
        /// 检测主流程：取图→block.Run 检测→输出 OK/NG→统计/存图（检测线程执行，不在海康回调里跑）
        /// ★ 2026-09-06（②参数错位修复）：增加 payload 参数，将通讯触发时刻的 inputKey/selection 快照
        /// 在检测前写入 block 输入，避免多触发连续到达时共享 block.Inputs 被覆盖。
        /// </summary>
        private void getrecord(Myjob myjob, System.Collections.Generic.KeyValuePair<string, string> payload, CommTriggerSource frameSrc = null, bool acquisitionFailed = false, bool tokenHeldByCaller = false,
            CameraTriggerRecord frameTrigger = null, long frameCallbackTimestamp = 0, float frameExposureUs = -1f, bool shedDisplay = false,
            bool recordBusyHeldByCaller = false, bool displayOnlyManual = false)
        {
            // ★G1 修复：每槽 recordBusy CAS 互斥——UI 手动回图(~24处)与检测线程都汇流到本方法→block.Run，
            //   _inspectionLifecycle.TryEnter 只是暂停门+计数（允许多个并发进入），挡不住同 block 双线程 Run。
            //   占用中则丢弃本次：通讯触发帧由 PLC 超时判 NG（既有约定），手动回图提示后重点即可。
            // ★第26轮#6：tokenHeldByCaller=true 表示调用方（InspectWorker）已占住本路令牌并在自己的
            //   finally 里释放——本方法不再抢/放，"位图换帧"因此得以落在令牌保护范围内。
            // ★第90轮 P1-5：recordBusyHeldByCaller=true 供后台回图任务使用——调用方已把“占牌→换图→置标志”
            //   原子完成并持有 recordBusy，本方法不再重复抢/放令牌（也不把回图计入漏帧对账）。
            bool busyClaimed = false;
            if (myjob != null && !tokenHeldByCaller && !recordBusyHeldByCaller)
                busyClaimed = System.Threading.Interlocked.CompareExchange(ref myjob.recordBusy, 1, 0) == 0;
            if (myjob != null && !busyClaimed && !tokenHeldByCaller && !recordBusyHeldByCaller)
            {
                int now = Environment.TickCount;
                int tslot = BusyLogSlot(myjob);
                if (now - _lastRecordBusyLogTick[tslot] > 5000)
                {
                    _lastRecordBusyLogTick[tslot] = now;
                    try { _logger.WriteLog("getrecord：相机流程(" + (myjob.path_number ?? "") + ")忙（检测/回图占用中），本次调用丢弃"); } catch { }
                }
                // ★R9（第25轮）：未消费的提前返回必须回滚回图标志——trriger 粘滞 1 时，回图按钮的
                //   `if (trriger == 0)` 门槛会短路此后所有回图点击（该路永久无法回图，只能重启）。
                myjob.trriger = 0;
                return;
            }
            try
            {
                if (!_inspectionLifecycle.TryEnter())
                {
                    if (myjob != null) myjob.trriger = 0; // ★R9：同上，暂停丢弃也回滚（img 保留，下次点击覆盖时释放）
                    // ★第53轮：只有来自检测线程（本帧确实计入 m_nFrames）才记账，
                    //   UI 手动回图被暂停挡下不参与漏帧对账。
                    if (tokenHeldByCaller)
                        NoteRecordDrop(myjob, FrameAccounting.Reason.RecordPaused,
                            "检测暂停中（保存/切方案/停采），本帧已接收但未检测，计入漏帧", true);
                    return;
                }
                try
                {
                    if (_switchingScheme || _disposingFlag)
                    {
                        if (myjob != null) myjob.trriger = 0; // ★R9：同上
                        if (tokenHeldByCaller)
                            NoteRecordDrop(myjob, FrameAccounting.Reason.RecordStopping,
                                "切方案/关窗中，本帧已接收但未检测，计入漏帧", true);
                        return;
                    }
                    GetRecordCore(myjob, payload, frameSrc, acquisitionFailed, tokenHeldByCaller,
                        frameTrigger, frameCallbackTimestamp, frameExposureUs, shedDisplay, displayOnlyManual);
                }
                finally { _inspectionLifecycle.Exit(); }
            }
            finally
            {
                if (busyClaimed) myjob.recordBusy = 0;
                // ★第26轮建议9：回图标志复位收口于此——本轮无论走通还是异常逃逸，trriger 都不再残留 1。
                //   原先只在 GetRecordCore 正常路径深处清一次，异常时粘滞 → 回图按钮的 `if (trriger == 0)`
                //   门槛永久短路该路后续回图（与 R9 同一失效模式）。
                if (myjob != null) myjob.trriger = 0;
            }
        }
        // ★第26轮建议10：限流时戳按路分槽。原先三路各只有一个共享字段，12 条相机轮流通用——
        //   任一路频繁占用就会替其它路"吃掉"这 5 秒窗口，最需要看日志的那路反而一声不响。
        //   末槽(12)给 path_number 解析不出来的道路。
        private readonly int[] _lastRecordBusyLogTick = new int[13];
        private readonly int[] _lastWorkerBusyLogTick = new int[13];   // ★第26轮#6：InspectWorker 丢帧限流独立节流，不与回图侧互相压制
        private readonly int[] _lastReplaySkipLogTick = new int[13];
        private int BusyLogSlot(Myjob job)
        {
            int slot = ParsePathNumberIndex(job);
            return slot >= 0 ? slot : 12;
        }

        /// <summary>
        /// ★第53轮：接收后（已计入 m_nFrames）的丢弃记一笔 + 限流留痕。
        /// 这类丢弃必须与界面「漏帧」逐项对上，所以只在帧确实被丢弃、且未产生检测数时调用；
        /// 取图失败判 NG 那一类走 FrameAccounting.Reason.AcquireFailed（备注组，不在此处）。
        /// </summary>
        private void NoteRecordDrop(Myjob myjob, FrameAccounting.Reason reason, string what, bool log)
        {
            try
            {
                if (myjob == null) return;
                int slot = ParsePathNumberIndex(myjob);
                if (slot >= 0 && slot < 12)
                {
                    _frameAcct.Note(slot, reason);
                    if (!log) return;
                    int now = Environment.TickCount;
                    if (now - _lastGateLogTick[slot] <= 5000) return;
                    _lastGateLogTick[slot] = now;
                    _logger.WriteLog("相机" + (slot + 1) + " " + what + "（该类累计"
                        + _frameAcct.Get(slot, reason) + "）");
                }
                else if (log)
                {
                    _logger.WriteLog("相机流程(" + (myjob.path_number ?? "") + ") " + what);
                }
            }
            catch { }
        }

        // ★手动回图位图泄漏修复：myjob.img 只在使用后(getrecord 消费)或本次覆盖时释放。
        //   ★第25轮 R9 更正（原注释失实）：timer7 的 Tick 只在 trriger==0 时翻页选择项，不会重发 getrecord，
        //   所以"提前返回时 img 必须存活到重试"这一前提并不成立；三条未消费提前返回已改为回滚 trriger，
        //   img 保留到下次回图覆盖时释放即可。
        // ★W4 修复（2026-09-23 第23轮）：覆盖+Dispose 必须与 getrecord 同一把 recordBusy 互斥，
        //   否则 yunxing 刚翻真的瞬间可能与正在读旧 img 的检测并发导致 use-after-dispose。
        // ★第90轮 P1-5：原流程“SetReplayImg（抢放令牌）→ 调用方置 trriger → getrecord（再抢令牌）”
        //   两步之间令牌已释放，检测线程可能插进来，且图片加载失败仍会置标志继续跑旧图；同时 block.Run
        //   在 UI 线程同步执行会卡死界面。现收口为 RequestReplay 原子入口：
        //   先加载图片（失败直接返回，不动现有状态）→ 占住 recordBusy 后换图并置 trriger → 后台线程执行检测。
        //   返回 false 表示本路正忙或图片读取失败，调用方必须立即 return。
        private bool RequestReplay(Myjob job, string filePath)
        {
            if (job == null || string.IsNullOrEmpty(filePath)) return false;
            if (_jobs.yunxing) return false;   // 运行中不允许回图（防调用方判断与调用之间状态翻转）
            Bitmap newImg = null;
            try
            {
                newImg = new Bitmap(filePath);
            }
            catch (Exception ex)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "replay-load-" + BusyLogSlot(job), m => _logger.WriteLog(m),
                    "回图读取图片失败(" + (job.path_number ?? "") + "): " + filePath + " " + ex.Message, 5000);
                return false;
            }
            if (System.Threading.Interlocked.CompareExchange(ref job.recordBusy, 1, 0) != 0)
            {
                newImg.Dispose();
                int now = Environment.TickCount;
                int tslot = BusyLogSlot(job);
                if (now - _lastReplaySkipLogTick[tslot] > 5000)
                {
                    _lastReplaySkipLogTick[tslot] = now;
                    try { _logger.WriteLog("回图跳过：相机流程(" + (job.path_number ?? "") + ")仍在执行中，稍后再点一次回图即可: " + filePath); } catch { }
                }
                return false;
            }
            try
            {
                // 持有 recordBusy 期间完成“换图 + 置回图标志”，检测线程无法插入；
                // 随后由后台任务以“令牌已持有”方式进入 getrecord，直至本次 block.Run 结束才释放令牌。
                Bitmap old = job.img;
                job.img = newImg;
                newImg = null;
                try { if (old != null) old.Dispose(); } catch { }
                System.Threading.Volatile.Write(ref job.trriger, 1);
            }
            catch (Exception ex)
            {
                if (newImg != null) { try { newImg.Dispose(); } catch { } }
                System.Threading.Volatile.Write(ref job.recordBusy, 0);
                try { _logger.WriteLog("回图准备失败(" + (job.path_number ?? "") + "): " + ex.Message); } catch { }
                return false;
            }
            try
            {
                System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        getrecord(job, default(System.Collections.Generic.KeyValuePair<string, string>),
                            null, false, false, null, 0, -1f, false, true);
                    }
                    catch (Exception ex)
                    {
                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                            "replay-run-" + BusyLogSlot(job), m => _logger.WriteLog(m),
                            "回图检测异常(" + (job.path_number ?? "") + "): " + ex.Message, 5000);
                    }
                    finally
                    {
                        System.Threading.Volatile.Write(ref job.trriger, 0);
                        System.Threading.Volatile.Write(ref job.recordBusy, 0);
                    }
                });
            }
            catch (Exception ex)
            {
                // 任务未能排入线程池：还原状态，避免 trriger/recordBusy 粘滞导致该路永久无法回图/检测。
                try { if (job.img != null) { job.img.Dispose(); job.img = null; } } catch { }
                System.Threading.Volatile.Write(ref job.trriger, 0);
                System.Threading.Volatile.Write(ref job.recordBusy, 0);
                try { _logger.WriteLog("回图任务启动失败(" + (job.path_number ?? "") + "): " + ex.Message); } catch { }
                return false;
            }
            return true;
        }

        /// <summary>★第86轮：把 Stopwatch ticks 换算成毫秒。</summary>
        private static double StopwatchTicksToMs(long ticks)
        {
            if (ticks <= 0) return 0;
            return ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>
        /// ★第88轮：界面显示的“采集+处理”耗时(ms) = 本帧曝光时间 + 检测入口到结果生成的处理耗时。
        /// 口径对齐 VisionMaster：只统计本帧采集(曝光)与检测处理本身，不含待检队列/令牌/触发前等待，
        /// 因此连续运行时每次显示稳定；真实端到端等待仍由 ComputeFrameLatencyMs 计算并用于监控超时判定与帧账本。
        /// </summary>
        private static double ComputeDisplayLatencyMs(float frameExposureUs, long resultTimestamp, long inspectStartTimestamp)
        {
            double latency = 0;
            try
            {
                double exposureMs = frameExposureUs > 0f ? frameExposureUs / 1000.0 : 0;
                double processMs = inspectStartTimestamp > 0 && resultTimestamp >= inspectStartTimestamp
                    ? StopwatchTicksToMs(resultTimestamp - inspectStartTimestamp) : 0;
                latency = exposureMs + processMs;
            }
            catch { latency = 0; }
            if (double.IsNaN(latency) || double.IsInfinity(latency) || latency < 0) latency = 0;
            return latency;
        }

        /// <summary>
        /// ★第86轮：真实端到端总耗时(ms)，仅用于监控超时判定与问题诊断（界面耗时显示已改为 ComputeDisplayLatencyMs）。
        /// 口径：
        /// 1) 软件/通讯触发：触发登记时刻（发软触发命令前）→ 结果生成时刻；
        /// 2) 硬件 Line0 触发 / 连续运行：主机没有硬件触发沿时刻，用回帧回调时刻 + 本帧曝光时间 → 结果生成时刻；
        /// 3) 离线回图/重放：无拍照触发，用本次检测入口 → 结果生成时刻。
        /// 结果始终为非负有限值；异常返回 0，绝不抛异常影响检测。
        /// </summary>
        private static double ComputeFrameLatencyMs(CameraTriggerRecord frameTrigger, long frameCallbackTimestamp,
            float frameExposureUs, long resultTimestamp, long inspectStartTimestamp)
        {
            double latency = 0;
            try
            {
                if (frameTrigger != null && frameTrigger.TriggeredAtTimestamp > 0
                    && resultTimestamp >= frameTrigger.TriggeredAtTimestamp)
                {
                    latency = StopwatchTicksToMs(resultTimestamp - frameTrigger.TriggeredAtTimestamp);
                }
                else if (frameCallbackTimestamp > 0)
                {
                    double fromCallback = resultTimestamp >= frameCallbackTimestamp
                        ? StopwatchTicksToMs(resultTimestamp - frameCallbackTimestamp) : 0;
                    double exposureMs = frameExposureUs > 0f ? frameExposureUs / 1000.0 : 0;
                    latency = exposureMs + fromCallback;
                }
                else if (inspectStartTimestamp > 0 && resultTimestamp >= inspectStartTimestamp)
                {
                    latency = StopwatchTicksToMs(resultTimestamp - inspectStartTimestamp);
                }
            }
            catch { latency = 0; }
            if (double.IsNaN(latency) || double.IsInfinity(latency) || latency < 0) latency = 0;
            return latency;
        }

        /// <summary>
        /// ★第88轮：偶发慢帧分段日志（每路 5 秒最多一条）。
        /// 端到端或“曝光+处理”≥80ms 时记录：入口前等待/采集、输入与预览准备、block.Run、输出读取、曝光，
        /// 并附带最近 5 秒内 GC 阀的 Collect/终结器耗时，用于定位 100ms 级高耗时到底是排队、GC 还是算法本身。
        /// 仅记录日志，不改变检测逻辑，异常全部吞掉不影响检测。
        /// </summary>
        private void LogSlowInspectionIfNeeded(int camIdx, bool fromInspectQueue, CameraTriggerRecord frameTrigger,
            long frameCallbackTimestamp, float frameExposureUs, long inspectStartTimestamp,
            long runStartTimestamp, long runEndTimestamp, long resultTimestamp, double processMs, double endToEndMs,
            double vpRuntimeMs, double rawPreviewMs, int gc0Delta, int gc1Delta, int gc2Delta)
        {
            try
            {
                if (!fromInspectQueue || camIdx < 0 || camIdx >= 12) return;
                double exposureMs = frameExposureUs > 0f ? frameExposureUs / 1000.0 : 0;
                if (processMs + exposureMs < 80 && endToEndMs < 80) return;
                int now = Environment.TickCount;
                if (unchecked(now - _lastSlowLatencyLogTick[camIdx]) < 5000) return;
                _lastSlowLatencyLogTick[camIdx] = now;
                double prepMs = runStartTimestamp > 0 && runStartTimestamp >= inspectStartTimestamp
                    ? StopwatchTicksToMs(runStartTimestamp - inspectStartTimestamp) : 0;
                if (rawPreviewMs < 0) rawPreviewMs = 0;
                if (rawPreviewMs > prepMs) rawPreviewMs = prepMs;
                double inputPrepMs = Math.Max(0, prepMs - rawPreviewMs);
                double runMs = runEndTimestamp > 0 && runStartTimestamp > 0 && runEndTimestamp >= runStartTimestamp
                    ? StopwatchTicksToMs(runEndTimestamp - runStartTimestamp) : 0;
                long outBase = runEndTimestamp > 0 ? runEndTimestamp : runStartTimestamp;
                double outMs = outBase > 0 && resultTimestamp >= outBase
                    ? StopwatchTicksToMs(resultTimestamp - outBase) : 0;
                double beforeMs = 0;
                if (frameTrigger != null && frameTrigger.TriggeredAtTimestamp > 0
                    && inspectStartTimestamp >= frameTrigger.TriggeredAtTimestamp)
                    beforeMs = StopwatchTicksToMs(inspectStartTimestamp - frameTrigger.TriggeredAtTimestamp);
                else if (frameCallbackTimestamp > 0 && inspectStartTimestamp >= frameCallbackTimestamp)
                    beforeMs = StopwatchTicksToMs(inspectStartTimestamp - frameCallbackTimestamp);
                string gcHint = "";
                int gcEnd = System.Threading.Volatile.Read(ref _gcValveLastEndTick);
                int sinceGc = unchecked(now - gcEnd);
                if (System.Threading.Volatile.Read(ref _gcValveRunning) != 0)
                {
                    gcHint = "，GC阀正在执行（全进程STW，暂停检测线程；已持续"
                        + unchecked(now - System.Threading.Volatile.Read(ref _gcValveStartTick)) + "ms）";
                }
                else if (gcEnd != 0 && sinceGc >= 0 && sinceGc <= Math.Max(5000, (int)Math.Min(60000, endToEndMs + 500)))
                {
                    gcHint = "，距GC阀结束" + sinceGc + "ms(Collect" + System.Threading.Volatile.Read(ref _gcValveLastCollectMs)
                        + "ms/终结" + System.Threading.Volatile.Read(ref _gcValveLastFinalizeMs)
                        + "ms；GC为全进程STW，可能拉长本帧耗时)";
                }
                _logger.WriteLog("【耗时异常】相机" + (camIdx + 1) + " 端到端" + endToEndMs.ToString("F1")
                    + "ms，处理" + processMs.ToString("F1") + "ms[输入准备" + inputPrepMs.ToString("F1")
                    + "ms, 原图预览" + rawPreviewMs.ToString("F1") + "ms, Run" + runMs.ToString("F1")
                    + "ms(VP内部" + vpRuntimeMs.ToString("F1") + "ms), 输出" + outMs.ToString("F1")
                    + "ms]，GC次数+" + gc0Delta + "/" + gc1Delta + "/" + gc2Delta
                    + "，检测入口前" + beforeMs.ToString("F1") + "ms，曝光" + exposureMs.ToString("F1") + "ms" + gcHint);
            }
            catch { }
        }

        private void GetRecordCore(Myjob myjob, System.Collections.Generic.KeyValuePair<string, string> payload, CommTriggerSource frameSrc, bool acquisitionFailed, bool fromInspectQueue = false,
            CameraTriggerRecord frameTrigger = null, long frameCallbackTimestamp = 0, float frameExposureUs = -1f, bool shedDisplay = false,
            bool displayOnlyManual = false)
        {
            // ★第86轮：检测入口时刻（仅离线回图等没有触发/回帧时间戳时兜底计算耗时）。
            long inspectStartTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
            // ★第97轮：慢帧诊断补充 GC 次数与预览分段（只读计数，开销极低）。
            int gc0AtEntry = GC.CollectionCount(0);
            int gc1AtEntry = GC.CollectionCount(1);
            int gc2AtEntry = GC.CollectionCount(2);
            long rawPreviewStartTimestamp = 0;
            long rawPreviewEndTimestamp = 0;
            EnsureCameraOutWork(); // ★P2-1：本帧用输出队列，惰性初始化一次
            // ★第53轮：本帧是否已在「总数计算」处计入检测数——异常逃逸时据此决定要不要记丢帧。
            bool countedThisFrame = false;
            bool acctQueue = fromInspectQueue && !displayOnlyManual;
            try
            {
                if (myjob?.block == null)
                {
                    if (fromInspectQueue && !(frameTrigger != null && frameTrigger.IsManual))
                        NoteRecordDrop(myjob, FrameAccounting.Reason.MasterGate,
                            "该路检测流程未加载（block 为空），本帧已接收但未检测，计入漏帧", true);
                    return;
                }
                // ★第97轮：关闭 VisionPro 内置每 Run GC.Collect（根因：CogToolGroup.OnRan 在每次 Run 后强制 GC）
                EnsureVisionProForcedGcDisabled(myjob.block);
                int jobnumber = 0;
                int camIdx = ParsePathNumberIndex(myjob);
                string cuowu1;
                string fins = "无";
                string temptime = "";
                string tempout1;
                string tempout2;
                string tempout3;
                string modbustcps = "无";
                string modbusrtus = "无";
                // ★第91轮 P1 / ★第93轮 P1-3：displayOnlyManual 已由回调时刻随 InspectionFrame 透传进来，
                //   这里不再按出队时刻的 yunxing/yun/en 重算（避免同一帧在回调与检测内核被判定成两种性质）。
                //if (myjob.IOyanshi == 0)
                //    tempyanshi = false;
                if (displayOnlyManual || (((_jobs.yunxing == true && myjob.yun == 1) || myjob.trriger == 1) && myjob.en == 1))
                {
                    if (_jobs.yunxing && myjob.yun == 1 && myjob.trriger == 0
                        && IsCommTriggerMode(myjob.triggerMode) && !_jobs.CommTriggerArmed)
                    {
                        if (acctQueue)
                            NoteRecordDrop(myjob, FrameAccounting.Reason.MasterGate,
                                "运行中但通讯触发未布防（PLC 链路断开/未使能），本帧已接收但未检测，计入漏帧", true);
                        return;
                    }

                    if (myjob.job.State == CogJobStateConstants.Stopped)
                    {

                        // ★ 输入准备是否成功：取图 / 传图 / payload 写入任一失败则为 false。
                        //   为 false 时不再执行 block.Run()（原实现会拿上一件的图像/参数生成本件结果）。
                        bool inputOk = !acquisitionFailed;
                        if ((!myjob.trrigerEn) && (myjob.trriger == 0) || (myjob.trriger == 0 && myjob.trrigerEn))
                        {

                            try
                            {

                                _jobs.ApplyContinuousParameters(camIdx, myjob);
                                #region 取图
                                if (camIdx >= 0 && camIdx < 12 && bmp[camIdx] != null)
                                {
                                    AssignBlockInputImage(myjob.block, bmp[camIdx], myjob.Color);
                                    if (zhuanpanEn == true && camIdx == 0)
                                    {
                                        // ★第90轮 P1-5：检测线程不再直读/直写 UI 控件 numericUpDown3，
                                        //   改用 Volatile 字段快照推进夹具号，UI 仅异步回显。
                                        int cur = Volatile.Read(ref _zhuanpanJiajuValue);
                                        int next = (cur == 16) ? 1 : cur + 1;
                                        if (next < 1 || next > 16) next = 1;
                                        Volatile.Write(ref _zhuanpanJiajuValue, next);
                                        decimal jiajutemp = next;
                                        SafeBeginInvoke(new Action(() =>
                                        {
                                            // ★第91轮：标记程序回写，ValueChanged 不得反向覆盖更新的快照
                                            try
                                            {
                                                _zhuanpanEchoFromDetection = true;
                                                numericUpDown3.Value = jiajutemp;
                                            }
                                            catch { }
                                            finally { _zhuanpanEchoFromDetection = false; }
                                        }));
                                        _jobs.myjob1.block.Inputs["jiajuhao"].Value = jiajutemp;
                                    }
                                }
                                #endregion

                                // ★ 2026-09-06（②参数错位修复）：把随帧携带的 payload 写入 block 输入
                                // ★修复（通讯输入语义）：流程里没有同名输入端口，只表示该流程不需要这项通讯参数，
                                //   跳过写入即可继续检测。原实现对 FINS/Modbus 直接抛 InvalidOperationException →
                                //   inputOk=false → 整帧不检测判失败（"相机N 输入准备失败"），属过度报错。
                                if (!string.IsNullOrEmpty(payload.Key))
                                {
                                    if (myjob.block.Inputs.Contains(payload.Key))
                                    {
                                        try { myjob.block.Inputs[payload.Key].Value = payload.Value; }
                                        catch (Exception exPayload) { inputOk = false; _logger.WriteLog("相机" + myjob.path_number + " payload 写入失败: " + exPayload.Message); }
                                    }
                                    else
                                    {
                                        // 限流提示便于现场核对参数名，但不影响本帧检测。
                                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                            "[通讯输入-" + (frameSrc == null ? 0 : frameSrc.Proto) + "-" + payload.Key + "-端口不存在]",
                                            m => _logger.WriteLog(m),
                                            "流程(" + myjob.path_number + ") 无输入端口 \"" + payload.Key
                                                + "\"，本帧跳过该通讯参数继续检测（该流程不需要此项通讯信息）", 5000);
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                inputOk = false;
                                _logger.WriteLog(ex.ToString() + "相机" + myjob.path_number + "取图");
                            };

                        }

                        if (acquisitionFailed || myjob.trriger == 1 || (camIdx >= 0 && camIdx < 12 && bmp[camIdx] != null))
                        {
                            jobnumber = myjob.numberng;

                            cuowu1 = "";
                            if (myjob.trriger == 1)
                            {
                                try
                                {
                                    AssignBlockInputImage(myjob.block, myjob.img, myjob.Color);
                                    myjob.img.Dispose();
                                    myjob.img = null; // ★R9（第25轮）：消费即置空——残留已释放引用会被后续路径再触（拿死位图判 NG）
                                }
                                catch (Exception exIn)
                                {
                                    // ★ 原为空 catch：输入图准备失败被静默吞掉，后续仍拿旧输入跑 Run
                                    inputOk = false;
                                    _logger.WriteLog("相机" + myjob.path_number + " 输入图像准备失败: " + exIn.Message);
                                }
                            }
                            else
                            {
                                #region 传图（序号递增）
                                // ★功能修复③（第41轮·Form1 首个改动点）：triggerMode 判定一律收口
                                //   NormalizeTriggerMode 归一化后再比较（原裸 == 对空白/大小写/变体漏判）。
                                if (NormalizeTriggerMode(myjob.triggerMode) != "连续运行")
                                {
                                    myjob.numberng++;
                                    if (myjob.numberng > 999)
                                        myjob.numberng = 0;
                                    if (zhuanpanEn == true && camIdx == 0)
                                        myjob.numberng = Volatile.Read(ref _zhuanpanJiajuValue);
                                    jobnumber = myjob.numberng;
                                }
                                #endregion
                            }
                            if (_switchingScheme)
                            {
                                if (acctQueue)
                                    NoteRecordDrop(myjob, FrameAccounting.Reason.RecordStopping,
                                        "方案切换中丢弃旧帧，本帧已接收但未检测，计入漏帧", true);
                                ReleaseFrameBitmap(camIdx);
                                return;   // 方案切换中：丢弃旧帧，停止检测
                            }
                            // getrecord 的生命周期保护覆盖输入、运行和结果快照。
                            bool runOk = false;
                            // ★第88轮：慢帧分段计时用（输入准备/预览、block.Run、输出读取各自耗时）。
                            long runStartTimestamp = 0;
                            long runEndTimestamp = 0;
                            // ★第78轮：原图在 block.Run() 前已投递时为 true；检测后只更新结果文字，
                            //   不再等检测结束后第二次缩放/转换，避免“第一张图要等整套工具跑完”。
                            bool rawPreviewHandledBeforeRun = false;
                            if (!inputOk)
                            {
                                // ★ 输入准备失败：终止本帧，不跑检测，后续统一按失败输出（Reject/NG），
                                //   避免用上一件的图像或参数生成当前件的结果。
                                _logger.WriteLog("相机" + myjob.path_number + " 输入准备失败，本帧判失败（不再检测）");
                            }
                            else
                            {
                                // ★第86轮：检测前原图预览只做“在线源位图已就绪”的轻量路径：
                                //   · 手动回图/重放（trriger==1）源在图位图里且已交给 block，不再在 Run 前做全图 ToBitmap 转换；
                                //   · 显示关闭（xuanran=false）或 ROI 交互期间不生成；
                                //   · 整段独立 try/catch：任何显示层异常都不得中断 block.Run 或把本帧变成漏检/丢帧。
                                if (!shedDisplay && myjob.xuanran && !myjob.roi && myjob.trriger != 1
                                    && camIdx >= 0 && camIdx < 12 && IsRawDisplayActive(camIdx)
                                    && bmp[camIdx] != null)
                                {
                                    try
                                    {
                                        rawPreviewStartTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                                        rawPreviewHandledBeforeRun = TryQueueRawPreviewBeforeRun(camIdx, bmp[camIdx]);
                                        rawPreviewEndTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                                    }
                                    catch (Exception exPreRaw)
                                    {
                                        rawPreviewHandledBeforeRun = false;
                                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                            "raw-pre-run-" + camIdx, m => _logger.WriteLog(m),
                                            "相机" + (camIdx + 1) + " 检测前原图预览异常（不影响检测）: " + exPreRaw.Message, 10000);
                                    }
                                }
                                try
                                {
                                    // 新一次检测开始即作废“最近 record 缓存”，切回结果时不得复用旧件。
                                    if (camIdx >= 0 && camIdx < 12)
                                        System.Threading.Volatile.Write(ref _resultRecordDirty[camIdx], 1);
                                    // ★第98轮：原图显示已接管画面/结果文字时，关闭 VisionPro 全量 LastRunRecord 生成；
                                    //   仅在 VisionPro 结果图显示（非原图且非 ROI 编辑）或原图预览投递失败需回退时才保留记录。
                                    bool disableVpRecord = camIdx >= 0 && camIdx < 12 && !myjob.roi
                                        && (!myjob.xuanran || (IsRawDisplayActive(camIdx) && rawPreviewHandledBeforeRun));
                                    try { ApplyVisionProRecordMode(myjob.block, disableVpRecord); } catch { }
                                    runStartTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                                    myjob.block.Run();
                                    runEndTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                                    runOk = myjob.block.RunStatus.Result != CogToolResultConstants.Error;
                                    // ★借鉴正泰版：脚本持续报错时每帧都写日志会刷屏（12路×30fps 可达数百行/秒）。
                                    //   用现成的限流日志器，每个相机一个 tag，5 秒最多一行并补报累计次数。
                                    if (!runOk)
                                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                            "runstatus-" + myjob.path_number,
                                            msg => _logger.WriteLog(msg),
                                            "相机" + myjob.path_number + " 工具块运行状态为 Error", 5000);
                                }
                                catch (Exception exRun)
                                {
                                    _logger.WriteLog("相机" + myjob.path_number + " block.Run异常: " + exRun.Message);
                                }
                            }
                            if (_switchingScheme)
                            {
                                ReleaseFrameBitmap(camIdx);
                                return;   // 检测期间发起切换：丢弃该帧结果，不再输出
                            }

                            if (myjob.tishi && runOk)
                            {
                                try
                                {
                                    cuowu1 = myjob.block.Outputs["tishi"].Value.ToString();
                                }
                                catch
                                {
                                    cuowu1 = "NG";
                                }
                            }

                            else
                                cuowu1 = "NG";
                            if (!runOk)
                            {
                                tempout1 = "Reject";
                                tempout2 = "Reject";
                                tempout3 = "空";
                                cuowu1 = "NG";
                            }
                            else if (myjob.block.Outputs.Contains("Output"))
                                tempout1 = myjob.block.Outputs["Output"].Value.ToString();
                            else
                                tempout1 = "Reject";
                            if (runOk && myjob.block.Outputs.Contains("Output1"))
                                tempout2 = myjob.block.Outputs["Output1"].Value.ToString();
                            else if (!runOk)
                                tempout2 = "Reject";
                            else
                                tempout2 = "Reject";

                            if (runOk && myjob.block.Outputs.Contains("Output3"))
                                tempout3 = myjob.block.Outputs["Output3"].Value.ToString();
                            else if (!runOk)
                                tempout3 = "空";
                            else
                                tempout3 = "空";

                            // ★ 修复【存图静默失效】：此处原先提前 Dispose 并置空 bmp[camIdx]，
                            //   导致后续存图块 4583 的 if(bmp!=null).Clone() 恒为 null，OK/NG 图从不落盘。
                            //   本帧 Bitmap 已由 InspectWorker 的 finally（bmp[slot]==frame 时 ReleaseFrameBitmap）
                            //   在 getrecord 返回后统一释放，故这里无需（也不能）提前释放。
                            // Thread.Sleep(15);
                            try
                            {
                                myjob.runtime = runOk ? myjob.block.RunStatus.ProcessingTime : 0;
                            }
                            catch
                            {
                                myjob.runtime = 0;
                            }
                            // ★第88轮：界面显示“采集+处理”耗时（曝光 + 本帧处理），口径同VM、连续运行稳定；
                            //   真实端到端总耗时（含排队等待）仍写入 myjob.time 供监控超时判定/诊断，不被界面展示混淆。
                            long resultTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                            double processMs = inspectStartTimestamp > 0 && resultTimestamp >= inspectStartTimestamp
                                ? StopwatchTicksToMs(resultTimestamp - inspectStartTimestamp) : 0;
                            myjob.latencyMs = ComputeDisplayLatencyMs(frameExposureUs, resultTimestamp, inspectStartTimestamp);
                            double endToEndMs = ComputeFrameLatencyMs(frameTrigger, frameCallbackTimestamp, frameExposureUs,
                                resultTimestamp, inspectStartTimestamp);
                            myjob.time = (long)Math.Round(endToEndMs, MidpointRounding.AwayFromZero);
                            double rawPreviewMs = rawPreviewStartTimestamp > 0 && rawPreviewEndTimestamp >= rawPreviewStartTimestamp
                                ? StopwatchTicksToMs(rawPreviewEndTimestamp - rawPreviewStartTimestamp) : 0;
                            LogSlowInspectionIfNeeded(camIdx, acctQueue, frameTrigger, frameCallbackTimestamp,
                                frameExposureUs, inspectStartTimestamp, runStartTimestamp, runEndTimestamp,
                                resultTimestamp, processMs, endToEndMs, myjob.runtime, rawPreviewMs,
                                GC.CollectionCount(0) - gc0AtEntry, GC.CollectionCount(1) - gc1AtEntry, GC.CollectionCount(2) - gc2AtEntry);
                            // ★第89轮 P1-1：统一最终判定——超时NG必须同时落到所有下游通道，
                            //   原实现只改 tempout1/tempout2，tempout3/fins/tcp/serial 仍按 runOk 正常输出，
                            //   导致同一超时件在统计/IO/存图/原图文字/PLC回写之间得出相反结果。
                            bool timeoutNg = NG && myjob.time >= jiankongshijian;
                            if (timeoutNg)
                            {
                                tempout1 = "Reject";
                                tempout2 = "Reject";
                                tempout3 = "Reject";
                                cuowu1 = "NG";
                            }
                            bool effectiveNg = !runOk || timeoutNg || tempout1 != "Accept";
                            string finalResultText = effectiveNg ? "Reject" : "Accept";
                            bool forceFailedOutputs = !runOk || timeoutNg;   // 协议按失败块/Reject；普通NG保留流程自定义NG码
                            int executionEpoch = Volatile.Read(ref _executionEpoch);   // ★第90轮 P1-2：本帧异步任务代次快照
                            // ★第86轮：原图模式的“结果+耗时”文字在结果确定后立刻刷新，与图片渲染降频/单飞/最小化完全解耦；
                            //   每路至多1个UI刷新委托在途（最新值覆盖），不再受200ms/5fps限流，也不因本帧图片被丢而不更新。
                            if (myjob.xuanran && camIdx >= 0 && camIdx < 12 && IsRawDisplayActive(camIdx))
                            {
                                // ★第91轮：恢复 Output3 优先显示（原图文字保留现场具体 NG 原因/代码），
                                //   超时/失败分支已把 tempout3 覆写为 Reject/空，口径仍与统一判定一致。
                                try { UpdateRawResultText(camIdx, tempout1, tempout3, myjob.latencyMs); }
                                catch (Exception exRawText)
                                {
                                    WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                        "raw-text-update-" + camIdx, m => _logger.WriteLog(m),
                                        "相机" + (camIdx + 1) + " 原图结果文字刷新异常（不影响检测）: " + exRawText.Message, 10000);
                                }
                            }
                       
                            // ★第91轮 P1：生产侧输出（IO/协议/自动曝光/工具记录/统计/CSV）整段对
                            //   “停止态手动调机帧”关闭，只保留下面的画面显示与结果文字。
                            if (!displayOnlyManual)
                            {
                            #region 流程封

                            // ★第90轮 P2：原 if (myjob.IO) 恒为 true（全仓只有初始化置 true、从不清零），
                            //   属误导性死判断，直接移除包裹（IO 输出始终按需执行）。
                            {


                                #region IO输出
                                #endregion
                                // ★ 输出任务瘦身（性能优先）：IO 脉冲与 TCP/串口仅在真正需要输出时才创建 Task，
                                //   不再每帧生成空转任务 + 12 次 path_number 字符串循环比较。
                                if (myjob.time >= jiankongshijian)
                                    myjob.runcishu++;
                                // ★第96轮：IO输出1/IO输出2 独立判定——Output 控制 IO输出1（Line1），
                                //   Output1 控制 IO输出2（Line2），各管各的输出；值等于 shuchuqufan（未取反="Accept"、
                                //   已反转="Reject"）时对应输出线 ON。两路互不排斥，可同帧同时输出。
                                //   超时/流程失败分支已把 tempout1/tempout2 统一覆写为 Reject，口径与最终判定一致。
                                bool sendOkPulse = string.Equals(tempout1, shuchuqufan, StringComparison.OrdinalIgnoreCase);
                                bool sendNgPulse = string.Equals(tempout2, shuchuqufan, StringComparison.OrdinalIgnoreCase);
                                // ★第91轮/第92轮/第96轮：两路各自独立可重触发单稳态脉冲（保持期内同极性结果只续期不拉低，
                                //   无队列积压；停止/切型/退出立即复位；IOyanshi 预延时由控制器可中断执行；
                                //   timer17 测试勾选期间禁止生产侧触发避免双头写线）。
                                if (camIdx >= 0 && camIdx < 12 && !_ioTestMode)
                                {
                                    int holdMs = IOOutputMs(myjob);
                                    var ioPulseOk = _cameraIoPulses != null ? _cameraIoPulses[camIdx] : null;
                                    if (sendOkPulse && ioPulseOk != null && myjob.outputok < 3)
                                        ioPulseOk.Trigger(true, holdMs, myjob.IOyanshi, executionEpoch);
                                    var ioPulseNg = _cameraIoPulseNg != null ? _cameraIoPulseNg[camIdx] : null;
                                    if (sendNgPulse && ioPulseNg != null && myjob.outputng < 3)
                                        ioPulseNg.Trigger(false, holdMs, myjob.IOyanshi, executionEpoch);
                                }
                            }
                            // ★修复（无协议反馈语义，现场确认）：无协议没有反馈寄存器，反馈就是沿该连接的
                            //   串口/TCP 原路返回，所以"该连接配置了这台相机的拍照触发"即视为"配置了反馈"。
                            //   结果输出遍历无协议连接 1~4，凡 HasPhotoTriggerFor(camIdx) 的连接都在它自己勾选的
                            //   通道上回传；主界面 TCP使能/串口使能 仍作为总开关，决定发送哪一组输出值。
                            //   触发来源不再限制反馈范围（跨协议触发/连续运行时，配置了该流程触发的无协议连接也能收到）。
                            if (myjob.tcp || myjob.serial)
                            {
                                bool sendTcp = myjob.tcp;
                                bool sendSerial = myjob.serial;
                                string tcpVal = null;
                                string serialVal = null;
                                // 在检测线程上快照输出值，避免后台任务跨线程读 VisionPro COM(block.Outputs) 引发竞态
                                if (sendTcp)
                                {
                                    try { tcpVal = forceFailedOutputs ? "Reject" : myjob.block.Outputs["tcp"].Value.ToString(); }
                                    catch (Exception ex) { _logger.WriteLog("相机" + (camIdx + 1) + " TCP输出失败: " + ex.Message); tcpVal = "无"; }
                                }
                                if (sendSerial)
                                {
                                    try { serialVal = forceFailedOutputs ? "Reject" : myjob.block.Outputs["serial"].Value.ToString(); }
                                    catch (Exception ex) { _logger.WriteLog("相机" + (camIdx + 1) + " 串口输出失败: " + ex.Message); serialVal = "无"; }
                                }
                                // ★ 2026-09-13：接入 per-相机 FIFO 队列，保证同一相机结果按帧序发送。
                                // ★P2-3：非法 camIdx 不再回落到相机1的队列（会让一条不属于相机1的结果占用其 FIFO），
                                //   直接丢弃并限流留痕；正常流程 camIdx 由 ParsePathNumberIndex 得到，必在 0..11。
                                if (camIdx >= 0 && camIdx < 12)
                                {
                                    // ★第76轮：实际触发来源的无协议连接必须收到结果，即使该路触发字符为空
                                    // （空=任意字符）；其他连接仍只按非空 triggerzifuN 配置广播，避免空框串发。
                                    int sourceNoProtoLink = (frameSrc != null && frameSrc.Proto == NoProtoProto)
                                        ? frameSrc.LinkId : 0;
                                    _cameraResultWork[camIdx].Enqueue(() =>
                                    {
                                        if (Volatile.Read(ref _executionEpoch) != executionEpoch) return;   // ★第90轮 P1-2：旧方案/旧运行结果不回写
                                        WriteNoProtoResultToConfiguredLinks(camIdx, tcpVal, serialVal, sendTcp, sendSerial, sourceNoProtoLink);
                                    });
                                }
                                else
                                {
                                    LogInvalidResultSlot(camIdx, "无协议结果");
                                }
                            }
                            if (_comm.Omron.CanWriteResultOutput())
                            {
                                try
                                {
                                    fins = forceFailedOutputs ? "Reject" : myjob.block.Outputs["fins"].Value.ToString();
                                }
                                catch
                                {
                                    fins = "无";
                                }
                            }
                            if (_comm.Modbustcp.CanWriteResultOutput())
                            {
                                try
                                {
                                    modbustcps = forceFailedOutputs ? "Reject" : myjob.block.Outputs["modbustcp"].Value.ToString();
                                }
                                catch
                                {
                                    modbustcps = "无";
                                }
                            }
                            if (_comm.ModbusRtu.CanWriteResultOutput())
                            {
                                try
                                {
                                    modbusrtus = forceFailedOutputs ? "Reject" : myjob.block.Outputs["modbusrtu"].Value.ToString();
                                }
                                catch
                                {
                                    modbusrtus = "无";
                                }
                            }
                            // ★修复（反馈语义，现场确认）：结果不是"只回触发连接"——只要拍了照，
                            //   同协议内配置了该流程反馈的那条连接（1~4 任一）+ 其它协议里配置了该流程反馈的连接，
                            //   都应收到结果；未配置反馈通道的连接由 WriteCameraOutput→xie 内 [5]=="无" 自动跳过。
                            //   触发只决定"哪条连接消费自己的触发参数"，不限制反馈范围；
                            //   同协议内一台相机只归一条连接（CommCameraGuard 防呆），按协议遍历 1~4 不会重复命中。
                            // ★ 2026-09-13：结果经 per-相机 FIFO 队列，保证同一相机结果按帧序发送。
                            // ★F9：结果回写走专用队列（不丢）
                            // ★P2-3：同无协议分支，非法槽位不得回落相机1队列。
                            if (camIdx >= 0 && camIdx < 12)
                            {
                                _cameraResultWork[camIdx].Enqueue(() =>
                                {
                                    if (Volatile.Read(ref _executionEpoch) != executionEpoch) return;   // ★第90轮 P1-2：旧方案/旧运行结果不回写
                                    // ★第89轮 P1-1：检测失败或超时NG统一按失败块写（已有999故障码/Reject语义），普通NG保留流程码
                                    WriteResultToProtocolOwners(camIdx, fins, modbustcps, modbusrtus, forceFailedOutputs);
                                });
                            }
                            else
                            {
                                LogInvalidResultSlot(camIdx, "协议结果");
                            }
                            if (runOk && myjob.zidongbaoguang && camIdx >= 0 && camIdx < 12 && _cameraCtrl.Cameras[camIdx] != null)
                            {
                                // ★ 按需创建（性能优先）：未启用自动曝光的相机不再每帧生成空转任务
                                // 在调用线程快照 UI 曝光基准与补偿输出值，避免后台任务跨线程读控件/VisionPro COM
                                // ★fix①②：① 基准曝光按本路相机取值（tbExposure[camIdx]），原恒取 tbExposure1 导致 2~12 路开自动曝光时
                                //   共用相机1的输入值（12 路各有独立 cameraN.exposure 配置，属长期漏写）；
                                //   ② 检测线程跨线程读控件包 try/catch（P3.1 Debug 开校验时避免 InvalidOperationException 冒泡到 getrecord
                                //   外层 catch 跳过整帧的统计/数据记录/存图），失败给配置默认值 1000。
                                // ★第90轮 P1-5：不跨线程读 TextBox，使用 UI 线程维护的文本快照
                                string exposureText = _exposureTextSnapshot[camIdx];
                                if (string.IsNullOrEmpty(exposureText)) exposureText = "1000";
                                string buchangOut;
                                try { buchangOut = myjob.block.Outputs["buchang"].Value.ToString(); }
                                catch { buchangOut = "无"; }
                                int autoExpEpoch = executionEpoch;
                                Task.Run(() =>
                                {
                                    if (Volatile.Read(ref _executionEpoch) != autoExpEpoch) return;   // ★第90轮 P1-2：过期的自动曝光任务不得作用到新方案/新相机
                                    try
                                    {
                                        float baseExposure;
                                        if (!float.TryParse(exposureText.Trim(), out baseExposure)) baseExposure = 0f;
                                        float compens;
                                        if (!float.TryParse(buchangOut, out compens)) compens = 0f;
                                        float baoguang_temp = baseExposure * (255 - compens / 255);
                                        _cameraCtrl.Cameras[camIdx].MV_CC_SetEnumValue_NET("ExposureAuto", 0);
                                        // ★借鉴正泰版：补偿后曝光可能超出相机允许范围，先读 fMin/fMax 夹住再下发，
                                        //   否则 SDK 直接返回错误、每帧刷 "Set Exposure Time Fail!"。
                                        MyCamera.MVCC_FLOATVALUE expRange = new MyCamera.MVCC_FLOATVALUE();
                                        if (_cameraCtrl.Cameras[camIdx].MV_CC_GetFloatValue_NET("ExposureTime", ref expRange) == MyCamera.MV_OK)
                                        {
                                            if (baoguang_temp < expRange.fMin) baoguang_temp = expRange.fMin;
                                            if (baoguang_temp > expRange.fMax) baoguang_temp = expRange.fMax;
                                        }
                                        // ★第93轮 P2-2：SDK 调用前复查代次，旧方案的自动曝光任务不得再改新方案相机
                                        if (Volatile.Read(ref _executionEpoch) != autoExpEpoch) return;
                                        int nRet = _cameraCtrl.Cameras[camIdx].MV_CC_SetFloatValue_NET("ExposureTime", baoguang_temp);
                                        if (nRet != MyCamera.MV_OK)
                                        {
                                            _logger.WriteLog("Set Exposure Time Fail!+1+" + nRet);
                                        }
                                        else
                                        {
                                            // ★第92轮 P2-5 / ★第93轮 P2-2：写记录前复查代次，避免停止/切型/换流程期间
                                            //   SDK 调用返回后把旧方案曝光值写回已被 AdvanceExecutionEpoch 清零的数组
                                            if (Volatile.Read(ref _executionEpoch) != autoExpEpoch) return;
                                            if (baoguang_temp > 0)
                                                Interlocked.Exchange(ref _autoExposureUs[camIdx],
                                                    (long)Math.Ceiling((double)baoguang_temp));
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.WriteLog("相机" + (camIdx + 1) + " 自动曝光调节失败: " + ex.Message);
                                    }
                                });
                            }
                            if (gongjujilu == 1 && (myjob.trrigerEn == true || NormalizeTriggerMode(myjob.triggerMode) == "通讯触发"))
                            {
                                // ★第91轮：不再 Task.Run 后台二次抢令牌/同步 Invoke——就在检测线程上（仍持有本路令牌，
                                //   block.Run 刚结束）读取子工具状态为纯 C# 快照，UI 只做异步赋值（SafeBeginInvoke）。
                                try
                                {
                                    gongjukuai(myjob.path_number, tempout1);
                                }
                                catch (Exception ex)
                                {
                                    _logger.WriteLog("相机" + (camIdx + 1) + " 工具记录异常: " + ex.Message);
                                }
                            }
                           
                            if (myjob.trrigerEn == true || NormalizeTriggerMode(myjob.triggerMode) == "通讯触发" || cuntu == 1)
                            {
                                temptime = DateTime.Now.ToLongTimeString().ToString();
                            }
                            #region 总数计算
                            // ★第26轮建议9：本处的 myjob.trriger = 0 已上收到 getrecord 的最外层 finally
                            //   （核心流程任何异常逃逸都不再把回图标志粘在 1）。
                            Interlocked.Increment(ref myjob.sum);
                            countedThisFrame = true; // ★第53轮：自此本帧已有检测数，后续异常不再记丢帧
                            #endregion
                            // P2-1 fix: oksum/NG count are critical stats, not queueable (queue drop = miscount).
                            // Back to detection-thread sync; live COM myjob.block.Outputs snapshotted to string first.
                            try
                            {
                                // ★第89轮 P1-1：统计与所有下游统一用 effectiveNg（含超时NG/runOk失败）
                                if (!effectiveNg)
                                {
                                    Interlocked.Increment(ref myjob.oksum);
                                }
                                else
                                {
                                    if (_jobs.yunxing)
                                    {
                                        if (myjob.trrigerEn == true || NormalizeTriggerMode(myjob.triggerMode) == "通讯触发")
                                        {
                                            int _n = int.Parse(myjob.path_number);
                                            // ★A fix：检测线程不再直读 WinForms 控件（P3.1 Debug 开跨线程校验时，读 CheckState/Items 会抛
                                            //  InvalidOperationException 被外层 catch 吞掉，连带跳过 out_end=8 与 rate 计算）。
                                            // 检测线程只快照所需字符串，把"读 CheckBox/ListBox + 写 ListBox/表格"整段收口到 UI 线程执行。
                                            string _recentMsg = String.Join(":", temptime, cuowu1, jobnumber);
                                            string _statErr = cuowu1 == null ? "" : cuowu1.ToString();
                                            void RecordRecentFailure(ListBox lb, CheckBox cb, Action<string, int> setbox)
                                            {
                                                if (cb.CheckState == CheckState.Checked)
                                                {
                                                    setbox(lb.Items[3].ToString(), 4);
                                                    setbox(lb.Items[2].ToString(), 3);
                                                    setbox(lb.Items[1].ToString(), 2);
                                                    setbox(lb.Items[0].ToString(), 1);
                                                    setbox(_recentMsg, 0);
                                                }
                                            }
                                            SafeBeginInvoke(() =>
                                            {
                                                try
                                                {
                                                    RecordRecentFailure(_recentListBox[_n - 1], _recentCheckBox[_n - 1], _recentSetbox[_n - 1]);
                                                    if (_n >= 9)
                                                    {
                                                        // 相机9-12 在原代码中额外写入第二组最近记录列表
                                                        RecordRecentFailure(_recentListBox2[_n - 9], _recentCheckBox2[_n - 9], _recentSetbox2[_n - 9]);
                                                    }
                                                    var _dgv = _statDgv[_n - 1];
                                                    var _d = _statD[_n - 1];
                                                    var _tbl = _jobs.Myjobs[_n - 1].myTable;
                                                    if (_statCheckBox[_n - 1].CheckState == CheckState.Checked)
                                                    {
                                                        // ★性能#8 + 功能（第41轮）：原 Visible=false→true 包住更新：每 NG 帧 Hide+Show 双重布局/闪烁，
                                                        //   比被更新的表本身还贵；且无条件 Visible=true 会把被"表格"开关隐藏的统计表重新弹出来。
                                                        //   改 SuspendLayout/ResumeLayout（同 CommGridUiSink 惯例），保持原可见性不变。
                                                        _dgv.SuspendLayout();
                                                        try { UpdateJobErrorTable(_tbl, _d, _statErr); }
                                                        finally { _dgv.ResumeLayout(true); }
                                                    }
                                                }
                                                catch { }
                                            });
                                            myjob.out_end = 8;
                                        }
                                    }
                                }
                                // ★第26轮#29：float 除零不抛异常而是得 NaN——与"清零"按钮并发时
                                //   sum 可能刚被清成 0，合格率会显示成 "合格率:NaN" 并一直挂到下一帧。
                                int _sumSnap = Volatile.Read(ref myjob.sum);
                                int _okSnap = Volatile.Read(ref myjob.oksum);
                                myjob.rate = _sumSnap > 0 ? _okSnap * 1.000f / _sumSnap : 0f;
                            }
                            catch (Exception ex)
                            {
                                _logger.WriteLog("统计" + ex.Message + "相机" + myjob.path_number);
                            }
                            if (_jobs.yunxing || !_jobs.yunxing)
                            {
                                if (datajilu == 1)   // ★ 前置开关（性能优先）：默认 datajilu=0 时不再每帧创建空转记录任务
                                {
                                // ★B fix：检测线程先快照 tianbiao 字符串（活读 block.Outputs），Task.Run 里不再活 COM，
                                // 切型释放 block 后残留任务不会访问已释放 COM 对象。
                                string _tianbiaoSnap;
                                try { _tianbiaoSnap = ""; for (int _ti = 0; _ti < myjob.block.Outputs.Count; _ti++) { if (myjob.block.Outputs[_ti].Name.Contains("ji")) _tianbiaoSnap += myjob.block.Outputs[_ti].Value + ","; } }
                                catch { _tianbiaoSnap = ""; }
                                int csvEpoch = executionEpoch;
                                Task.Run(() =>
                                {
                                    if (Volatile.Read(ref _executionEpoch) != csvEpoch) return;   // ★第90轮 P1-2：旧方案CSV任务丢弃
                                    #region 统计
                                    if (datajilu == 1)
                                    {
                                        try
                                        {
                                            if (myjob.trrigerEn == true || NormalizeTriggerMode(myjob.triggerMode) == "通讯触发")
                                            {
                                                if (!effectiveNg)
                                                {
                                                    runlog1(1, 0, myjob.path_number);
                                                    // ★第32轮 W2：原为共享字段读写改（赋快照→判逗号→Remove 回写→同字段传两遍），
                                                    //   2026-09-13 那次"避免共享字段交错串帧"只改了 NG 分支，Accept 分支漏改。
                                                    //   现与 NG 分支同构：全程用任务局部字符串，字段仅作最终状态登记。
                                                    string _tb = _tianbiaoSnap;
                                                    bool _tbHasComma = _tb.Contains(",");
                                                    if (_tbHasComma) _tb = _tb.Remove(_tb.Length - 1, 1);
                                                    myjob.tianbiao = _tb;
                                                    if (_tbHasComma) runlog2(_tb, _tb, myjob.path_number, 1);
                                                }
                                                else
                                                {
                                                    runlog1(0, 1, myjob.path_number);
                                                    // ★ 2026-09-13 修复：同 Accept 分支，改用任务局部字符串，避免共享字段交错串帧。
                                                    string _tb = _tianbiaoSnap;
                                                    bool _tbHasComma = _tb.Contains(",");
                                                    if (_tbHasComma) _tb = _tb.Remove(_tb.Length - 1, 1);
                                                    myjob.tianbiao = _tb;
                                                    if (_tbHasComma) runlog2(_tb, _tb, myjob.path_number, 0);
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            try
                                            {
                                                // 原代码此处写死 myjob1（原作者遗留笔误）：异常重建 CSV 时会去建"相机1"的目录、
                                                // 并套用"相机1"的表头，而紧跟其后的统计写入却用当前 myjob，前后不一致。
                                                // 各路 biaotou 在初始化时按自身 block.Outputs 独立赋值，故改为当前相机。
                                                _statistics.CreateDirectoryCsvPath(myjob.path_number);
                                                //  if (myjob.biaotou.Contains(","))
                                                _statistics.CreateCsvPath(myjob.path_number, myjob.biaotou);
                                                if (!effectiveNg)
                                                {
                                                    runlog1(1, 0, myjob.path_number);
                                                    // ★第32轮 W2：同主分支，局部变量传参，避免读到别帧写入的共享字段
                                                    //   （本分支历史上就不去尾逗号，保持原语义不变）。
                                                    string _tb = _tianbiaoSnap;
                                                    myjob.tianbiao = _tb;
                                                    if (_tb.Contains(","))
                                                        runlog2(_tb, _tb, myjob.path_number, 1);
                                                }
                                                else
                                                {
                                                    runlog1(0, 1, myjob.path_number);
                                                    string _tb = _tianbiaoSnap;   // ★第32轮 W2：同上
                                                    myjob.tianbiao = _tb;
                                                    if (_tb.Contains(","))
                                                        runlog2(_tb, _tb, myjob.path_number, 0);
                                                }
                                            }
                                            catch { }
                                            _logger.WriteLog(ex.Message + "相机" + myjob.path_number + "-22");
                                        };
                                    }
                                    #endregion
                                });
                                }
                            }
                            }   // ★第91轮 P1：结束生产输出段（displayOnlyManual 时整段跳过）
                            // ★第86轮：检测已落后(本帧出队后队列仍非空)时跳过本帧全部显示调度（含 CreateLastRunRecord/原图缩略图），
                            //   只保留上面的结果文字快照刷新，确保显示永不拖慢检测追帧。
                            if (!shedDisplay && myjob.xuanran && !myjob.roi)
                            {
                                int parsedSlot;
                                if (!int.TryParse(myjob.path_number, out parsedSlot) || parsedSlot < 1 || parsedSlot > 12)
                                {
                                    // ★第86轮：显示层不得因流程号异常抛到外层 catch 而跳过本帧后续存图等逻辑。
                                    WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                        "render-slot-parse-" + (myjob.path_number ?? ""), m => _logger.WriteLog(m),
                                        "流程号非法（\"" + (myjob.path_number ?? "") + "\"），本帧跳过显示（检测结果不受影响）", 10000);
                                }
                                else
                                {
                                int slotRender = parsedSlot - 1;
                                // ★第78轮：检测前已处理原图的帧，检测后不再进入 _renderBusy/CreateLastRunRecord/二次取图。
                                // ★第86轮：结果文字/耗时已在检测结果确定处独立刷新（与本处渲染降频/单飞无关），这里只管图片。
                                if (rawPreviewHandledBeforeRun && IsRawDisplayActive(slotRender))
                                {
                                }
                                else
                                {
                                // ★ 渲染节流（性能优先）：每相机至多 1 个渲染请求在飞。
                                //   UI 尚未消化完上一帧渲染时本帧直接丢弃（允许漏显示中间帧），
                                //   避免高频下渲染委托在 UI 消息队列无限积压、拖垮界面线程与 CPU。
                                // ★ 显示降载（2026-09-19）：单飞之上再叠全局速率门控（两次渲染启动最小间隔，
                                //   code.ini [Display]RenderMinIntervalMs 可调），给光栅化总量封顶。
                                //   封顶之内**怎么分**由 RenderBudget 裁决（第54轮按需求解分摊、
                                //   第56轮阈值保护带 + 权重主动降幅）：每路有自己的到期时隙，
                                //   不再需要早期那版"被拒 40 次放行一次"的饥饿逃生阀（已随第54轮删除）。
                                if (slotRender >= 0 && slotRender < 12
                                    && Interlocked.CompareExchange(ref _renderBusy[slotRender], 1, 0) == 0)
                                {
                                    // ★第86轮：显示调度异常兜底隔离——任何显示层异常都不得冒泡到检测主流程（否则会跳过后续存图等逻辑），
                                    //   且必须释放本次占用的 _renderBusy，防止该路从此永久不再刷新。
                                    try
                                    {
                                    bool rawDisplay = IsRawDisplayActive(slotRender);
                                    int displayEpoch = CaptureDisplayEpoch(slotRender);
                                    bool renderClaimed;
                                    bool tailShown = false;
                                    if (rawDisplay)
                                    {
                                        // 原图只生成小 Bitmap，不走 VisionPro 光栅化预算；每路独立 10fps，首帧立即放行。
                                        // ★第78轮：检测前已尝试但失败的帧必须允许检测后兜底，不能被同一节拍二次挡掉。
                                        int rawNow = Environment.TickCount;
                                        renderClaimed = !rawPreviewHandledBeforeRun
                                            || _rawLastEnqueueTick[slotRender] == 0
                                            || unchecked(rawNow - _rawLastEnqueueTick[slotRender]) >= RawDisplayIntervalMs;
                                        if (renderClaimed) _rawLastEnqueueTick[slotRender] = rawNow;
                                    }
                                    else
                                    {
                                        renderClaimed = TryClaimRenderBudget(slotRender);
                                        // ★第56轮 P5：本路已停（yun==0）时，被限速挡掉的那一帧补显示一次
                                        //   （每路每次停止只一次，运行态顺手复位额度）。可救的只有"已经跑完
                                        //   检测、像素还在手上"的这一帧；接收前就被丢的帧（队列溢出、停止排空）
                                        //   没有像素可画，救不回来——所以这不是"保证显示最后一帧"。
                                        tailShown = _renderBudget.TryClaimTailFrame(slotRender,
                                            Environment.TickCount, myjob.yun != 0, !renderClaimed);
                                    }
                                    if (!renderClaimed && !tailShown)
                                    {
                                        Volatile.Write(ref _renderBusy[slotRender], 0);
                                    }
                                    else if (rawDisplay)
                                    {
                                        int rawEpoch = displayEpoch;
                                        // ★ 原图快速路径：UI 只换 PictureBox 的 Image，跳过 record 深拷贝与 overlay 光栅化。
                                        //   像素在检测线程自包含复制（与存图同纪律），UI 不碰 VisionPro COM。
                                        Bitmap rawCopy = null;
                                        try
                                        {
                                            if (camIdx >= 0 && camIdx < 12 && bmp[camIdx] != null)
                                            {
                                                Bitmap src = bmp[camIdx];
                                                rawCopy = BuildRawPreviewBitmap(slotRender, src);
                                            }
                                        }
                                        catch (Exception exRaw)
                                        {
                                            _logger.WriteLog("相机" + (slotRender + 1) + " 原图拷贝失败: " + exRaw.Message);
                                            rawCopy = null;
                                        }
                                        if (rawCopy == null && inputOk)
                                        {
                                            // 与正泰慢速兜底一致：回调 Bitmap 不可用时，从本帧 block.Inputs["Input"]
                                            // 取实际送进 VisionPro 的 ICogImage，转 Bitmap 后再生成小预览。
                                            // ★输入准备失败时禁止读取 Input：那里保留的是上一件旧图，不能冒充本帧。
                                            try
                                            {
                                                ICogImage inputImage = null;
                                                // 本方法已持有该路 recordBusy，且 block.Run 已结束，可只读 Inputs。
                                                if (myjob.block.Inputs.Contains("Input"))
                                                    inputImage = myjob.block.Inputs["Input"].Value as ICogImage;
                                                if (inputImage != null)
                                                {
                                                    using (Bitmap inputBitmap = inputImage.ToBitmap())
                                                        rawCopy = BuildRawPreviewBitmap(slotRender, inputBitmap);
                                                }
                                            }
                                            catch (Exception exInputBmp)
                                            {
                                                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                                    "raw-input-bitmap-" + slotRender,
                                                    m => _logger.WriteLog(m),
                                                    "相机" + (slotRender + 1) + " 从检测输入图生成原图预览失败: " + exInputBmp.Message, 10000);
                                            }
                                        }
                                        if (rawCopy != null)
                                        {
                                            if (!TryBeginInvoke(() => ShowRawFrame(slotRender, rawCopy, rawEpoch)))
                                            {
                                                rawCopy.Dispose();
                                                Volatile.Write(ref _renderBusy[slotRender], 0);
                                            }
                                        }
                                        else if (inputOk)
                                        {
                                            //   自动回退到本帧 VisionPro record，不能让原图模式表现为“触发了却没有图像”。
                                            bool fallbackQueued = false;
                                            try
                                            {
                                                ICogRecord fallbackRec = CreateResultRecordByIndex(myjob.block, slotRender);
                                                if (fallbackRec != null)
                                                {
                                                    RememberResultRecord(slotRender, myjob.block, fallbackRec);
                                                    fallbackQueued = TryBeginInvoke(() => RenderCameraFrame(slotRender, fallbackRec, myjob, camIdx, true, rawEpoch, myjob.block));
                                                }
                                            }
                                            catch (Exception exFallback)
                                            {
                                                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                                    "raw-fallback-record-" + slotRender,
                                                    m => _logger.WriteLog(m),
                                                    "相机" + (slotRender + 1) + " 原图无可用 Bitmap，且回退 record 失败: " + exFallback.Message, 10000);
                                            }
                                            if (!fallbackQueued)
                                            {
                                                Volatile.Write(ref _renderBusy[slotRender], 0);
                                                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                                    "raw-no-bitmap-" + slotRender,
                                                    m => _logger.WriteLog(m),
                                                    "相机" + (slotRender + 1) + " 原图/回退显示均未投递（camIdx=" + camIdx + "）", 10000);
                                            }
                                        }
                                        else
                                        {
                                            // 取图/输入失败：没有本帧图像，保留上一帧画面；结果文字已在结果确定处独立刷新。
                                            Volatile.Write(ref _renderBusy[slotRender], 0);
                                        }
                                    }
                                    else
                                    {
                                        try
                                        {
                                            // ★ 仅在真正需要渲染本帧时才生成运行记录（原代码无论渲染开关、无论本帧是否被节流丢弃，每帧都执行 CreateLastRunRecord）
                                            // ★第85轮：按该路配置的 LastRun 子记录索引取图，越界自动回退 0。
                                            ICogRecord rec = CreateResultRecordByIndex(myjob.block, slotRender);
                                            if (rec == null)
                                            {
                                                // 没有可用子记录：保留上一帧画面，释放单飞标志等待下一帧重试。
                                                Volatile.Write(ref _renderBusy[slotRender], 0);
                                            }
                                            else
                                            {
                                                RememberResultRecord(slotRender, myjob.block, rec);
                                                if (!TryBeginInvoke(() => RenderCameraFrame(slotRender, rec, myjob, camIdx, false, displayEpoch, myjob.block)))
                                                    Volatile.Write(ref _renderBusy[slotRender], 0);
                                            }
                                        }
                                        catch (Exception exRender)
                                        {
                                            // ★ 修复：创建记录或投递失败时必须释放单飞标志。
                                            //   标志只在 RenderCameraFrame 内部复位，若此处抛异常则渲染函数根本不会被调用，
                                            //   该相机后续所有帧都会被 CompareExchange 挡住 —— 表现为这一路永久停止刷新。
                                            Volatile.Write(ref _renderBusy[slotRender], 0);
                                            _logger.WriteLog("相机" + (slotRender + 1) + " 渲染记录创建/投递失败: " + exRender.Message);
                                        }
                                    }
                                    }
                                    catch (Exception exDispatch)
                                    {
                                        Volatile.Write(ref _renderBusy[slotRender], 0);
                                        try
                                        {
                                            _logger.WriteLog("相机" + (slotRender + 1) + " 显示调度异常（检测结果不受影响）: " + exDispatch.Message);
                                        }
                                        catch { }
                                    }
                                }
                                }
                                }
                            }
                            if (!displayOnlyManual && (myjob.cuntu || cuntu == 1) && _jobs.yunxing)
                            {
                                // ★ 性能优先策略（2026-09-04）：存图改"每相机单飞 + 忙则丢"。
                                //   同一相机同时至多 1 张在后台写盘；上一张未写完时本帧存图直接丢弃（允许漏存），
                                //   避免线程池任务积压与追赶式写盘拉高 CPU 峰值、避免无界 COM 图像对象滞留。
                                //   帧像素在检测线程此刻（bmp[camIdx] 仍有效）自包含复制，后台写盘不再依赖
                                //   block.Inputs 的引用生命周期（消除旧 tempimage 被下帧 AssignBlockInputImage 释放的竞态）。
                                bool gate = myjob.trrigerEn == true || NormalizeTriggerMode(myjob.triggerMode) == "通讯触发" || cuntu == 1;
                                // ★第91轮：恢复原版 Output3 优先的存图分流语义（Output3 非“空”时按 Output3 判定），
                                //   超时/失败分支已统一覆写 tempout1/tempout3，因此超时NG仍强制落 NG 目录。
                                bool wantOk = gate && myjob.cunok && (tempout3 == "空" ? tempout1 == "Accept" : tempout3 == "Accept");
                                bool wantNg = gate && myjob.cunng && (tempout3 == "空" ? tempout1 != "Accept" : tempout3 == "Reject");
                                bool wantSave = (wantOk || wantNg) && camIdx >= 0 && camIdx < 12;
                                bool saveClaimed = wantSave && Interlocked.CompareExchange(ref _saveFlying[camIdx], 1, 0) == 0;
                                if (wantSave && !saveClaimed)
                                {
                                    // ★第90轮 P1-3：单飞忙丢此前完全静默——现场看到漏存图无法区分“没勾选”与“写盘没跟上”。
                                    //   每路累计计数 + 10 秒限流一条日志，明确标出丢的是 OK 还是 NG 图。
                                    long dropped = Interlocked.Increment(ref _saveBusyDropCount[camIdx]);
                                    int nowTick = Environment.TickCount;
                                    int lastTick = Volatile.Read(ref _saveBusyDropLastLogTick[camIdx]);
                                    if (lastTick == 0 || unchecked(nowTick - lastTick) >= 10000)
                                    {
                                        if (Interlocked.CompareExchange(ref _saveBusyDropLastLogTick[camIdx], nowTick, lastTick) == lastTick)
                                        {
                                            _logger.WriteLog("相机" + (camIdx + 1) + " 存图忙，丢弃本帧"
                                                + (wantOk && wantNg ? "OK/NG" : (wantOk ? "OK" : "NG"))
                                                + "图（累计丢弃" + dropped + "张，10 秒内不重复）");
                                        }
                                    }
                                }
                                if (saveClaimed)
                                {
                                    Bitmap saveCopy = null;
                                    try
                                    {
                                        if (bmp[camIdx] != null)
                                        {
                                            // ★ 存图修复：Bitmap.Clone(Rectangle, PixelFormat) 为真深拷贝，
                                            //   生成完全独立的像素副本，与源 Bitmap 生命周期解耦；对黑白 Mono8
                                            //   (Format8bppIndexed) 与彩色(24bpp) 均有效。
                                            //   原 DrawImage 方案对索引格式调用 Graphics.FromImage 每帧必抛
                                            //   （GDI+ 不允许为 8bppIndexed 创建 Graphics），导致黑白相机存图静默失败。
                                            Bitmap src = bmp[camIdx];
                                            saveCopy = src.Clone(new Rectangle(0, 0, src.Width, src.Height), src.PixelFormat);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.WriteLog("相机" + (camIdx + 1) + " 存图拷贝失败: " + ex.Message);
                                        saveCopy = null;
                                    }
                                    if (saveCopy == null)
                                    {
                                        Volatile.Write(ref _saveFlying[camIdx], 0);
                                    }
                                    else
                                    {
                                        // ★第90轮 P1-2/P1-3：任务启动前快照本帧参数——切型/停止/跨日后旧任务
                                        //   不得把旧方案结果写进新目录，也不得读取已被下一帧改写的共享字段。
                                        int saveEpoch = executionEpoch;
                                        string saveDay = day1;
                                        string saveOkRoot = myjob.pathhead_ok;
                                        string saveNgRoot = myjob.pathhead_ng;
                                        string savePathNumber = myjob.path_number;
                                        bool saveColor = myjob.Color;
                                        bool saveUnlimited = cuntu == 1;
                                        Task.Run(() =>
                                        {
                                            try
                                            {
                                                try
                                                {
                                                    using (saveCopy)
                                                    {
                                                        if (Volatile.Read(ref _executionEpoch) != saveEpoch) return;   // ★第90轮 P1-2：停止/切型/换流程后的旧存图任务丢弃
                                                        if (!Directory.Exists(saveOkRoot + saveDay + "\\"))
                                                        {
                                                            Directory.CreateDirectory(saveOkRoot + saveDay + "\\");
                                                        }
                                                        if (!Directory.Exists(saveNgRoot + saveDay + "\\"))
                                                        {
                                                            Directory.CreateDirectory(saveNgRoot + saveDay + "\\");
                                                        }
                                                        // wrapper 引用 saveCopy 像素（只读），同一帧内 OK/NG 共用；写完后一并释放
                                                        // ICogImage 接口未实现 IDisposable，故按具体类型分别 using
                                                        Action<ICogImage> doSave = imgSave =>
                                                        {
                                                            if (wantOk)
                                                            {
                                                                if (myjob.ok1 == 0)
                                                                {
                                                                    myjob.ok1 = 1;
                                                                    try
                                                                    {
                                                                        cuntu_fangfa(jobnumber, saveOkRoot, "OK", temptime, imgSave, saveUnlimited, saveDay);
                                                                    }
                                                                    finally { myjob.ok1 = 0; }
                                                                }
                                                            }
                                                            if (wantNg)
                                                            {
                                                                if (myjob.ng1 == 0)
                                                                {
                                                                    myjob.ng1 = 1;
                                                                    try
                                                                    {
                                                                        cuntu_fangfa(jobnumber, saveNgRoot, cuowu1, temptime, imgSave, saveUnlimited, saveDay);
                                                                    }
                                                                    finally { myjob.ng1 = 0; }
                                                                }
                                                            }
                                                        };
                                                        if (saveColor)
                                                        {
                                                            using (var imgSave = new CogImage24PlanarColor(saveCopy))
                                                                doSave(imgSave);
                                                        }
                                                        else
                                                        {
                                                            using (var imgSave = new CogImage8Grey(saveCopy))
                                                                doSave(imgSave);
                                                        }
                                                    }
                                                }
                                                catch (Exception ex)
                                                {
                                                    // ★低风险修复：原实现跨通道清全部 12 路的 ok1/ng1——
                                                    //   一台相机存图失败会误清其它 11 路尚未处理的输出标志。
                                                    //   与上方 finally 一致，只清本路。
                                                    myjob.ng1 = 0;
                                                    myjob.ok1 = 0;
                                                    _logger.WriteLog(ex.Message + "相机" + savePathNumber + "存图");
                                                }
                                            }
                                            finally
                                            {
                                                Volatile.Write(ref _saveFlying[camIdx], 0);
                                            }
                                        });
                                    }
                                }
                            }

                        }
                        else
                        {
                            // switch (myjob.path_number)
                            //  {
                            // case "1":
                            if (!myjob.trrigerEn)
                            {
                                _jobs.myjob1.danwu_cishu++;
                                // ★ 2026-09-05：同步 Invoke 改异步，避免"未触发"高频帧每帧阻塞检测线程
                                string dwcTxt = _jobs.myjob1.danwu_cishu.ToString();
                                SafeBeginInvoke(() =>
                                {
                                    label133.Text = dwcTxt;
                                });
                            }
                            //   break;
                            // }

                        }
                        // Thread.Sleep(1);
                    }
                    else
                    {
                        // ★第53轮：这道门原先无 else、无日志——作业状态不是 Stopped 时整段检测被跳过，
                        //   帧已接收（漏帧+1）却一声不响。
                        if (acctQueue)
                            NoteRecordDrop(myjob, FrameAccounting.Reason.JobNotStopped,
                                "VisionPro 作业状态不是 Stopped（当前=" + myjob.job.State + "），整段检测被跳过，计入漏帧", true);
                    }
                }
                else
                {
                    // ★第53轮：总门不通过（问题1 的落点——停止态手动软触发的帧正是从这里静默溜走）。
                    if (acctQueue)
                        NoteRecordDrop(myjob, FrameAccounting.Reason.MasterGate,
                            "总门不通过（运行中=" + (_jobs.yunxing ? "是" : "否")
                            + " 该路已启动=" + myjob.yun + " 该路使能=" + myjob.en
                            + " 回图/重放标志=" + myjob.trriger
                            + "；停止态下单机软触发只采图、按设计不计入检测数），本帧已接收但未检测，计入漏帧", true);
                }
            }
            catch (Exception ex)
            {

                _logger.WriteLog(ex.ToString() + "相机" + myjob.path_number);
                // ★第53轮：异常逃逸的帧没有产生检测数（若已自增则不算丢，避免归因超出差额）。
                if (acctQueue && !countedThisFrame)
                    NoteRecordDrop(myjob, FrameAccounting.Reason.CoreException,
                        "检测流程异常，本帧未产生检测数，计入漏帧", true);
            };
        }

        public int zhuanhuan = 0;

        // ★第26轮#26：BeginInvoke 背压标志。zhuanhuan 只由后台线程自己翻转，与委托是否已在 UI
        //   线程执行完无关——UI 一旦繁忙（大记录渲染、模态弹窗、磁盘等待），每 35ms 就再排一个
        //   委托，消息队列无界增长（内存持续上涨 + 界面越卡越深的雪崩）。
        //   现按相位各挂一个"在飞"标志：委托体内 finally 复位，未复位前本相位的刷新直接跳过
        //   （跳帧而非排队；显示的本来就是瞬时统计值，跳帧无副作用）。
        private int _uiStatInFlight;
        private int _uiLabelInFlight;

        // ★第53轮：统计关闭时"检测数:"这类种子标签会一直停在没有数字的状态，和漏计数看不出区别。
        //   下面这个一次性标志保证"(统计关闭)"只补画一次；统计重新开启时由刷新体复位。
        private volatile bool _statOffNoted;

        /// <summary>ListBox 统计行只在文本真的变了时赋值（UI 线程调用；重复赋同值会触发无谓重绘）。</summary>
        private void SetStatRowIfChanged(int index, string text)
        {
            try
            {
                object cur = listBox2.Items[index];
                if (cur != null && text.Equals(cur.ToString())) return;
                listBox2.Items[index] = text;
            }
            catch { }
        }

        #endregion
        #endregion
        #region 界面监控与统计
        /// <summary>
        /// 界面监控：35ms 周期刷新各相机状态/丢帧数/统计显示
        /// </summary>
        private Thread _uiMonitorThread;
        // ★W6 修复（2026-09-23 第23轮）：原"IsAlive 判活"有竞态——旧线程已判定 _disposingFlag 退出中
        //   但尚未结束（IsAlive 仍 true）时，Ensure 跳过启动；线程一死就再无人复活（统计冻结）。
        //   改为 _uiMonitorLock + _uiMonitorActive 显式交接：启动方与退出方在同一把锁下翻转标志，
        //   "活跃"以线程自己复位为准，不依赖 IsAlive 采样时机；同一锁也杜绝双开。
        private readonly object _uiMonitorLock = new object();
        private bool _uiMonitorActive;
        // ★审核建议③（2026-09-23）：仅"活跃标志"仍有一道微缝——旧线程已决定退出（刚 break 出 while）
        //   但还没执行到复位，Ensure 见 active==true 直接跳过；线程随后复位 → 复活请求丢失。
        //   现 Ensure 见活跃不再空手返回，而是挂"复活请求"：正在退出的线程在锁内看到请求会自行重跑，
        //   健康运行中的线程则要等真正退出时才消费一次（多跑两圈空转即自然收敛，无副作用）。
        private bool _uiMonitorRestartReq;

        /// <summary>
        /// ★G5-④修复：UI_monitor 以 _disposingFlag 为退出条件——"取消关闭"回滚路径复位标志后
        ///   线程已退出，不会自己复活（界面统计/丢帧采样永久冻结）。提供幂等重启入口。
        /// </summary>
        private void EnsureUiMonitorRunning()
        {
            lock (_uiMonitorLock)
            {
                if (_uiMonitorActive) { _uiMonitorRestartReq = true; return; }
                _uiMonitorActive = true;
                _uiMonitorRestartReq = false;
                try
                {
                    _uiMonitorThread = new Thread(() =>
                    {
                        bool again;
                        // ★复审修复②（2026-09-23）：运行中抛异常原"记日志→线程退出"，统计/丢帧采样冻结到
                        //   下次 Ensure（启动/取消关窗）才复活。现异常且非关窗期直接自复跑，
                        //   并按"连跳封顶"防确定性异常死循环：60 秒窗口内最多自跳 3 次（退避 1/2/4s），
                        //   第 4 次起不再自跳，落到锁内退让——本线程只"读"Ensure 可能挂上的复活请求，
                        //   绝不自己写：Ensure 与本退出判定同持 _uiMonitorLock，互斥已保证交接无丢失
                        //   （Ensure 先入见 active==true → 挂请求，本线程随后读到并复跑；
                        //    本线程先入见无请求 → active=false 退出，其后的 Ensure 直接启新线程）。
                        long exFirstTick = 0; int exRestarts = 0;
                        do
                        {
                            bool crashed = false;
                            try { UI_monitor(); }
                            catch (Exception exM)
                            {
                                crashed = true;
                                try { _logger.WriteLog("UI_monitor 异常退出: " + exM.ToString()); } catch { }
                            }
                            again = false;
                            if (crashed && !_disposingFlag)
                            {
                                long now = Environment.TickCount;
                                if (exRestarts == 0 || unchecked((int)(now - exFirstTick)) > 60000)
                                {
                                    exFirstTick = now;
                                    exRestarts = 0;   // 新窗口：3 次预算重新计
                                }
                                if (exRestarts < 3)
                                {
                                    exRestarts++;
                                    try { Thread.Sleep(1000 * (1 << (exRestarts - 1))); } catch { }
                                    again = true;
                                }
                                // exRestarts 已达 3 → 不自跳，落到下面的退让
                            }
                            if (!again)
                            {
                                lock (_uiMonitorLock)
                                {
                                    if (_uiMonitorRestartReq) { _uiMonitorRestartReq = false; again = true; }
                                    else { _uiMonitorActive = false; }
                                }
                            }
                        } while (again);
                    });
                    _uiMonitorThread.IsBackground = true;
                    _uiMonitorThread.Name = "UI_monitor";
                    _uiMonitorThread.Start();
                }
                catch (Exception ex)
                {
                    _uiMonitorActive = false;
                    _logger.WriteLog("UI_monitor 启动失败: " + ex.Message);
                }
            }
        }

        private void UI_monitor()
        {
            while (!_disposingFlag)
            {
                Thread.Sleep(35);
                SampleLostFrames(); // ★P2-2：后台线程采样丢帧数（UI 线程不再 P/Invoke）
                if (_disposingFlag) break;
                if (zhuanhuan == 0)
                {
                    zhuanhuan = 1;
                    // ★第53轮 P0-2：统计关闭时也要把话说一遍（原先是一片没有数字的空标签，
                    //   和"漏计数"看起来一模一样）。_statOffNoted 保证只画一次，不新增常驻 UI 负担。
                    int statMode = tongji;
                    if ((statMode != 0 || !_statOffNoted) && Interlocked.CompareExchange(ref _uiStatInFlight, 1, 0) == 0)
                    {
                        bool statOn = statMode != 0;
                        bool continuousShow = statMode == 2;

                        bool queuedStat = TryBeginInvoke(() =>
                        {
                            // ★#26 第一条语句即复位：本委托已被 UI 线程取走执行，允许排下一帧。
                            //   最坏情况队列里只有 2 项（1 在执行 + 1 在等），不再无界增长。
                            Volatile.Write(ref _uiStatInFlight, 0);
                            if (manager1 == null) return;
                            if (statOn) _statOffNoted = false;
                            int jobCount = manager1.JobCount;
                            // ★第88轮：整轮统计刷新批量重绘一次，且数字行也走 SetStatRowIfChanged；
                            //   避免12路连续显示时每70ms几十次 ListBox 项修改逐次重绘推高UI线程CPU。
                            bool listCanUpdate = listBox2 != null && !listBox2.IsDisposed;
                            if (listCanUpdate) listBox2.BeginUpdate();
                            try
                            {
                            for (int _i = 0; _i < 12; _i++)
                            {
                                if (listBox2.Items.Count < 6 + _i * 6) continue;   // 该路未铺行（原守卫同口径）
                                int _base = 1 + _i * 6;
                                if (!statOn)
                                {
                                    SetStatRowIfChanged(_base, "检测数:(统计关闭)");
                                    SetStatRowIfChanged(_base + 1, "OK数:(统计关闭)");
                                    SetStatRowIfChanged(_base + 2, "NG数:(统计关闭)");
                                    SetStatRowIfChanged(_base + 3, "合格率:(统计关闭)");
                                    continue;
                                }
                                bool inScheme = _i == 0 || jobCount > _i;
                                if (!inScheme)
                                {
                                    // 不刷新 ≠ 零：按启动规则只有前 JobCount 路参与检测，
                                    // 其余路的行必须自己说明原因，否则又是一处"看不见的改动"。
                                    SetStatRowIfChanged(_base, "检测数:(该路不在方案流程数" + jobCount + "内)");
                                    SetStatRowIfChanged(_base + 1, "OK数:(不参与检测)");
                                    SetStatRowIfChanged(_base + 2, "NG数:(不参与检测)");
                                    SetStatRowIfChanged(_base + 3, "合格率:(不参与检测)");
                                }
                                else if (FrameAccounting.IsContinuousMode(_jobs.Myjobs[_i].triggerMode) && !continuousShow)
                                {
                                    // ★第55轮：连续运行相机自由跑帧，统计释放(1)下按设计不参与计件展示；
                                    //   ★第87轮：新增"连续显示"(2)模式后，continuousShow=true 会走下方数字分支实时显示
                                    //   内部 sum/oksum/rate（仅观察用，不改变流水号/计件日志口径）。
                                    SetStatRowIfChanged(_base, "检测数:(连续运行不参与计件)");
                                    SetStatRowIfChanged(_base + 1, "OK数:(连续运行不参与计件)");
                                    SetStatRowIfChanged(_base + 2, "NG数:(连续运行不参与计件)");
                                    SetStatRowIfChanged(_base + 3, "合格率:(连续运行不参与计件)");
                                }
                                else
                                {
                                    SetStatRowIfChanged(_base, "检测数:" + _jobs.Myjobs[_i].sum.ToString());
                                    SetStatRowIfChanged(_base + 1, "OK数:" + _jobs.Myjobs[_i].oksum.ToString());
                                    SetStatRowIfChanged(_base + 2, "NG数:" + (_jobs.Myjobs[_i].sum - _jobs.Myjobs[_i].oksum).ToString());
                                    SetStatRowIfChanged(_base + 3, "合格率:" + _jobs.Myjobs[_i].rate.ToString("F3"));
                                }
                            }
                            }
                            finally
                            {
                                if (listCanUpdate)
                                {
                                    try { listBox2.EndUpdate(); } catch { }
                                }
                            }
                            if (!statOn) _statOffNoted = true;
                        });
                        if (!queuedStat) Volatile.Write(ref _uiStatInFlight, 0);   // 未能入队（关窗/句柄已毁）：不遗留占用
                    }
                }
                else
                {
                    zhuanhuan = 0;

                    if (Interlocked.CompareExchange(ref _uiLabelInFlight, 1, 0) == 0)
                    {
                    bool queuedLabel = TryBeginInvoke(() =>
                    {
                        // ★#26 同上一相位：取走即复位，最坏 2 项在队，不再每 35ms 无界排队
                        Volatile.Write(ref _uiLabelInFlight, 0);
                        // ★第88轮：原图结果/耗时文字随标签相位统一刷新（约14Hz，每路有脏标记才改标签），
                        //   检测线程不再逐帧 BeginInvoke 触发标签重绘；统计限制模式下也照常刷新原图文字。
                        try { RefreshDirtyRawResultLabels(); } catch { }
                        if (tongji != 0)
                        {
                            // ★第26轮#5：各路"是否已开相机"的守卫原先写成 m_nCanOpenDeviceNum > N —— 该字段是
                            //   每次开设备 ++ 的累计数（反复开关会虚高、且中间槽位掉线不体现），改成按槽位判定。
                            if (_jobs.myjob1.shijianEn && IsCameraSlotOpen(0))
                            {
                                label153.Text = _jobs.myjob1.outputok2.ToString();
                                // label71.Text = _jobs.myjob1.outputok.ToString();
                                label85.Text = zhen;
                                label86.Text = _lostFrameCache[0];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label134.Text = (m_nFrames[0] - _jobs.myjob1.sum).ToString();
                            }
                            if (_jobs.myjob2.shijianEn && IsCameraSlotOpen(1))
                            {
                                label62.Text = _jobs.myjob2.address;
                                label52.Text = _lostFrameCache[1];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label49.Text = (m_nFrames[1] - _jobs.myjob2.sum).ToString();
                            }
                            if (_jobs.myjob3.shijianEn && IsCameraSlotOpen(2))
                            {
                                label23.Text = _jobs.myjob3.address;
                                label53.Text = _lostFrameCache[2];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label50.Text = (m_nFrames[2] - _jobs.myjob3.sum).ToString();
                            }
                            if (_jobs.myjob4.shijianEn && IsCameraSlotOpen(3))
                            {
                                label16.Text = _jobs.myjob4.address;
                                label54.Text = _lostFrameCache[3];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label51.Text = (m_nFrames[3] - _jobs.myjob4.sum).ToString();
                            }
                            if (_jobs.myjob5.shijianEn && IsCameraSlotOpen(4))
                            {
                                label93.Text = _jobs.myjob5.address;
                                label90.Text = _lostFrameCache[4];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label135.Text = (m_nFrames[4] - _jobs.myjob5.sum).ToString();
                            }
                            if (_jobs.myjob6.shijianEn && IsCameraSlotOpen(5))
                            {
                                label103.Text = _jobs.myjob6.address;
                                label100.Text = _lostFrameCache[5];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label136.Text = (m_nFrames[5] - _jobs.myjob6.sum).ToString();
                            }
                            if (_jobs.myjob7.shijianEn && IsCameraSlotOpen(6))
                            {
                                label114.Text = _jobs.myjob7.address;
                                label110.Text = _lostFrameCache[6];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label137.Text = (m_nFrames[6] - _jobs.myjob7.sum).ToString();
                            }
                            if (_jobs.myjob8.shijianEn && IsCameraSlotOpen(7))
                            {
                                label124.Text = _jobs.myjob8.address;
                                label121.Text = _lostFrameCache[7];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label138.Text = (m_nFrames[7] - _jobs.myjob8.sum).ToString();
                            }
                            if (_jobs.myjob9.shijianEn && IsCameraSlotOpen(8))
                            {
                                label235.Text = _jobs.myjob9.address;
                                label236.Text = _lostFrameCache[8];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label237.Text = (m_nFrames[8] - _jobs.myjob9.sum).ToString();
                            }
                            if (_jobs.myjob10.shijianEn && IsCameraSlotOpen(9))
                            {
                                label241.Text = _jobs.myjob10.address;
                                label242.Text = _lostFrameCache[9];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label243.Text = (m_nFrames[9] - _jobs.myjob10.sum).ToString();
                            }
                            if (_jobs.myjob11.shijianEn && IsCameraSlotOpen(10))
                            {
                                label247.Text = _jobs.myjob11.address;
                                label248.Text = _lostFrameCache[10];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label249.Text = (m_nFrames[10] - _jobs.myjob11.sum).ToString();
                            }
                            if (_jobs.myjob12.shijianEn && IsCameraSlotOpen(11))
                            {
                                label253.Text = _jobs.myjob12.address;
                                label254.Text = _lostFrameCache[11];   // ★P2-2 读后台采样缓存（原 GetLostFrame 每圈 P/Invoke）
                                label255.Text = (m_nFrames[11] - _jobs.myjob12.sum).ToString();
                            }
                        }
                        // ★第91轮：离线提示/授权到期/耗时等公共标签移出 if (tongji != 0)，
                        //   统计限制模式下也持续刷新，不再全部停刷。
                        // ★2026-11-23：离线相机显示——在 UI 线程直接按"方案内(block绑定)但句柄为空"判据
                        //   计算，持续显示、不闪；不依赖 timer2 是否已启用或 cameraState 的临时拼接。
                        try
                            {
                                int jcUI = (manager1 != null) ? manager1.JobCount : 0;
                                System.Text.StringBuilder offUI = new System.Text.StringBuilder();
                                for (int ci = 0; ci < 12 && ci < jcUI; ci++)
                                {
                                    // ★第91轮 P0：运行稳定后（非启动流程中）yun==0 或未取流也视为离线/未采，
                                    //   避免“句柄在线但根本没开流”的静默停检相机不显示任何提示。
                                    bool notGrabbingInRun = System.Threading.Volatile.Read(ref _startFlowRunning) == 0
                                        && _jobs != null && _jobs.yunxing && _jobs.Myjobs != null && ci < _jobs.Myjobs.Length
                                        && _jobs.Myjobs[ci] != null
                                        && (_jobs.Myjobs[ci].yun == 0 || !IsCameraGrabbing(ci));
                                    if (_cameraCtrl.Cameras[ci] == null
                                        || System.Threading.Volatile.Read(ref _cameraSdkFault[ci]) == 1
                                        || notGrabbingInRun)
                                    {
                                        if (offUI.Length > 0) offUI.Append("  ");
                                        offUI.Append("相机").Append(ci + 1).Append("离线");
                                    }
                                }
                                label74.Text = offUI.ToString();
                            }
                            catch { label74.Text = _camOfflineSnapshot; }
                            label77.Text = daoqi;
                            // 过期警告弹窗（只弹一次）
                            if (!string.IsNullOrEmpty(daoqi) && !daoqi_popup_shown)
                            {
                                daoqi_popup_shown = true;
                                MessageBox.Show(daoqi + "\n\n请尽快联系厂家续期！", "授权到期提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            try
                            {
                                label14.Text = frm3.monitor;
                                // ★第86轮：耗时统一显示“拍照触发→出结果”的端到端耗时(latencyMs)，不再显示仅工具块算法耗时(runtime)。
                                label15.Text = _jobs.myjob1.latencyMs.ToString("F2");
                                label24.Text = _jobs.myjob2.latencyMs.ToString("F2");
                                label31.Text = _jobs.myjob3.latencyMs.ToString("F2");
                                label39.Text = _jobs.myjob4.latencyMs.ToString("F2");
                                label8.Text = _jobs.myjob1.latencyMs.ToString("F2");
                                label19.Text = _jobs.myjob2.latencyMs.ToString("F2");
                                label30.Text = _jobs.myjob3.latencyMs.ToString("F2");
                                label29.Text = _jobs.myjob4.latencyMs.ToString("F2");
                                label128.Text = _jobs.myjob5.latencyMs.ToString("F2");
                                label129.Text = _jobs.myjob6.latencyMs.ToString("F2");
                                label132.Text = _jobs.myjob7.latencyMs.ToString("F2");
                                label131.Text = _jobs.myjob8.latencyMs.ToString("F2");
                                label130.Text = _jobs.myjob9.latencyMs.ToString("F2");
                                label232.Text = _jobs.myjob10.latencyMs.ToString("F2");
                                label233.Text = _jobs.myjob11.latencyMs.ToString("F2");
                                label234.Text = _jobs.myjob12.latencyMs.ToString("F2");
                                // 更新监控画面总耗时标签（同为端到端耗时，取整毫秒）
                                for (int _ti = 0; _ti < 12; _ti++)
                                {
                                    if (monitorTotalTimeLabels != null && monitorTotalTimeLabels[_ti] != null)
                                    {
                                        // ★第91轮：监控页“总耗时”必须显示端到端耗时 myjob.time（排队+曝光+处理+输出），
                                        //   latencyMs 只是显示口径（曝光+处理），不能用在这里。
                                        long t = _jobs.Myjobs[_ti].time;
                                        monitorTotalTimeLabels[_ti].Text = "总:" + t.ToString() + "ms";
                                    }
                                }
                                label58.Text = _jobs.myjob1.runcishu.ToString();
                                label59.Text = _jobs.myjob2.runcishu.ToString();
                                label60.Text = _jobs.myjob3.runcishu.ToString();
                                label61.Text = _jobs.myjob4.runcishu.ToString();
                            }
                            catch { }
                        if (_jobs.yunxing == true)
                        {
                            
                            打开ToolStripMenuItem.Enabled = false;
                            保存ToolStripMenuItem.Enabled = false;
                            另存为ToolStripMenuItem.Enabled = false;
                            rOI设置ToolStripMenuItem.CheckState = CheckState.Unchecked;
                        }
                        else
                        {
                            
                            打开ToolStripMenuItem.Enabled = true;
                            保存ToolStripMenuItem.Enabled = true;
                            另存为ToolStripMenuItem.Enabled = true;
                        }
                        if (frm5.mark == 1)
                        {
                            设置ToolStripMenuItem.Enabled = true;
                            numericUpDown22.Enabled = true;
                            button31.Enabled = true;
                        }
                        else
                        {
                            设置ToolStripMenuItem.Enabled = false;
                            numericUpDown22.Enabled = false;
                            button31.Enabled = false;
                            nudOutTime.Enabled = false;
                            nudContOut.Enabled = false;
                            comboBox1.Enabled = false;
                            comboBox4.Enabled = false;
                            comboBox5.Enabled = false;
                            comboBox8.Enabled = false;
                            comboBox25.Enabled = false;
                            comboBox28.Enabled = false;
                            comboBox31.Enabled = false;
                            comboBox34.Enabled = false;
                            comboBox43.Enabled = false;
                            comboBox47.Enabled = false;
                            comboBox51.Enabled = false;
                            comboBox55.Enabled = false;
                            触发设置ToolStripMenuItem.Checked = false;
                            输出时间ToolStripMenuItem.Checked = false;
                            存图测试1ToolStripMenuItem.Checked = false;

                            rOI设置ToolStripMenuItem.Checked = false;
                        }
                    });
                    if (!queuedLabel) Volatile.Write(ref _uiLabelInFlight, 0);   // 未能入队：不遗留占用
                    }
                }
            }
        }

        /// <summary>
        /// UI 线程执行单相机渲染（原 getrecord 内联的渲染块提取）。
        /// 由 _renderBusy 门控保证每相机同时至多 1 个渲染请求；无论成败 finally 都会释放标志。
        /// </summary>
        private void RenderCameraFrame(int slot, ICogRecord temprecord, Myjob myjob, int camIdx, bool allowRawFallback = false,
            int displayEpoch = 0, CogToolBlock expectedBlock = null)
        {
            // ★第56轮 P0：量一次 record 上屏提交耗时。★第90轮 P1-5 口径澄清：此处只含 Record 赋值、
            //   Invalidate 派发等 UI 侧同步开销，**不含 WM_PAINT 实际光栅化**（那部分在消息泵里异步发生），
            //   诊断文案已改为“record提交(不含光栅化)”以免现场把该数值当成整帧真实渲染耗时。
            long renderT0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                // ★借鉴正泰版：最小化时无人看画，跳过 record 置位/光栅化，这次上屏成本直接归零。
                //   放在 try 内——finally 照常复位 _renderBusy 与成本计量；连续模式下恢复后下一帧立即刷新。
                if (WindowState == FormWindowState.Minimized) return;
                if (displayEpoch != CaptureDisplayEpoch(slot)) return;
                if (expectedBlock != null && (myjob == null || !object.ReferenceEquals(myjob.block, expectedBlock))) return;
                // ROI 手柄挂在同一个 ActiveX 上：任何迟到的普通/回退 record 都不得重设 Record 将其清掉。
                if (IsRoiInteractionActive(slot)) return;
                // ★第74轮：防止“投递时是 record、上屏前已切到原图”的迟到帧重新盖住 PictureBox。
                // ★第77轮：allowRawFallback=true 是原图模式无 Bitmap 时的显式回退，允许临时显示 VisionPro。
                if (IsRawDisplayActive(slot) && !allowRawFallback) return;
                if (allowRawFallback)
                {
                    // 原图无法生成时只揭开 PictureBox 覆盖层；Cog 控件始终保持可见，避免 ActiveX 显隐重建。
                    // ★第90轮 P1-5：去掉进入回退时的 _cogDisplay.Refresh() 同步全量重绘——随后就会赋新 Record
                    //   并 Invalidate()，这次强制重绘既重复又阻塞 UI（原 Record 的整幅光栅化白做一遍）。
                    _rawFallbackActive[slot] = true;
                    var rawPb = _rawBox[slot];
                    if (rawPb != null) rawPb.Visible = false;
                }
                Cognex.VisionPro.CogRecordDisplay _cd = _cogDisplay[slot];
                var _mj = _jobs.Myjobs[slot];
                try
                {
                    _cd.DrawingEnabled = false;
                    _cd.Record = temprecord;
                    _cd.BackColor = Color.FromArgb(255, 60, 60, 60);
                    _cd.DrawingEnabled = true;
                    // ★ 降载：Refresh() 强制 UI 线程同步光栅化完才返回；Invalidate() 回到消息泵异步绘制，
                    //   高频下多次失效自动合并成一次绘制。
                    _cd.Invalidate();
                    if (_mj.fit == 0)
                    {
                        _cd.Fit(true);
                        _mj.fit = 1;
                    }
                }
                catch (Exception ex)
                {
                    // ★借鉴正泰版：record 置位失败不再每帧刷日志，按相机限流 10s 一条并补报累计次数，
                    //   保留完整异常文本供现场取证。
                    WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                        "render-record-" + slot,
                        msg => _logger.WriteLog(msg),
                        ex.ToString() + "相机" + (slot + 1) + "record", 10000);
                }
                try
                {
                    if (camIdx >= 0 && camIdx < f9.Length && f9[camIdx] != null && f9[camIdx].Inspect1 != null
                        && f9[camIdx].input_tu == null && _mj != null)
                    {
                        // ★第90轮 P1-5：CreateCurrentRecord/CreateLastRunRecord 是 VisionPro COM 访问，
                        //   不能与同路检测线程的 block.Run 并发。先尝试占住该路 recordBusy（非阻塞），
                        //   拿不到就留给下一帧渲染再补取，绝不并发读 COM。
                        if (Interlocked.CompareExchange(ref _mj.recordBusy, 1, 0) == 0)
                        {
                            try
                            {
                                if (f9[camIdx].Inspect1 != null && f9[camIdx].input_tu == null)
                                {
                                    try
                                    {
                                        ICogRecord curRecord = f9[camIdx].Inspect1.CreateCurrentRecord();
                                        if (curRecord != null)
                                            f9[camIdx].input_tu = curRecord.SubRecords["TrainedPatternImage"];
                                    }
                                    catch { }
                                    try
                                    {
                                        ICogRecord lastRecord = f9[camIdx].Inspect1.CreateLastRunRecord();
                                        string key = f9[camIdx].comboBox1.Text;
                                        if (lastRecord != null && !string.IsNullOrEmpty(key))
                                            f9[camIdx].trian_tu = lastRecord.SubRecords[key];
                                    }
                                    catch { }
                                }
                            }
                            finally
                            {
                                Volatile.Write(ref _mj.recordBusy, 0);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                        "render-f9-record-" + slot, m => _logger.WriteLog(m),
                        "缺陷窗口记录读取异常(相机" + (slot + 1) + "): " + ex.Message, 10000);
                }
            }
            finally
            {
                // 方案/流程切换会使旧委托失效并复位单飞锁；旧委托不得误清属于新 epoch 的占用。
                if (displayEpoch == CaptureDisplayEpoch(slot))
                    Volatile.Write(ref _renderBusy[slot], 0);
                _recordRenderCost.Record(System.Diagnostics.Stopwatch.GetTimestamp() - renderT0,
                    System.Environment.TickCount);
            }
        }

        /// <summary>
        /// 渲染限速入口（检测线程调用）。窗体侧只决定**用多大的全局间隔**：最近 120ms 内有
        /// 鼠标/键盘活动时把间隔临时放宽到交互间隔（仅当它更小才生效；0=不限速不参与）；
        /// 拿到间隔之后，"这一帧显不显示、轮到哪一路"全部交给 RenderBudget 按路分摊。
        /// Environment.TickCount 为 int 毫秒，差值运算对回绕自洽。
        /// </summary>
        private bool TryClaimRenderBudget(int slot)
        {
            int now = Environment.TickCount;
            int interval = _renderMinIntervalMs;
            if (interval > 0
                && _renderInteractiveIntervalMs < interval
                && unchecked(now - _lastUserTick) < 120)
                interval = _renderInteractiveIntervalMs;
            // ★第56轮 P0：裁决自身也量。本轮新口径每路要多解 2~3 轮二分（每轮遍历 12 路），
            //   "限频不能反过来加重负荷"这条不能靠推测——弹窗里读 _claimCost 的实测微秒值。
            //   开销只有两次 GetTimestamp（数十纳秒级）加一次无锁累加，相对被测的 2~3 微秒可忽略。
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            bool claimed = _renderBudget.TryClaim(slot, now, interval);
            _claimCost.Record(System.Diagnostics.Stopwatch.GetTimestamp() - t0, now);
            return claimed;
        }

        /// <summary>
        /// 只读消息过滤器：仅记录最后一次用户交互的 tick，永不吞消息（恒返回 false）。
        /// PreFilterMessage 在 UI 线程执行；_lastUserTick 为 volatile，检测线程直接读。
        /// </summary>
        private sealed class UserActivityFilter : IMessageFilter
        {
            private readonly Form1 _owner;
            public UserActivityFilter(Form1 owner) { _owner = owner; }
            // ★ 必须写全名：本工程 Datas.cs 里有自定义 class Message（同命名空间会遮蔽），
            //   写 ref Message 会解析到它 → 不匹配 IMessageFilter.PreFilterMessage → CS0535 编译失败。
            public bool PreFilterMessage(ref System.Windows.Forms.Message m)
            {
                switch (m.Msg)
                {
                    case 0x0200: // WM_MOUSEMOVE
                    case 0x0201: // WM_LBUTTONDOWN
                    case 0x0204: // WM_RBUTTONDOWN
                    case 0x00A1: // WM_NCLBUTTONDOWN
                    case 0x0100: // WM_KEYDOWN
                    case 0x020A: // WM_MOUSEWHEEL
                        _owner._lastUserTick = Environment.TickCount;
                        break;
                }
                return false;
            }
        }

        /// <summary>
        /// 原图快速路径 UI 侧：直接换 PictureBox 的 Image，不走 VisionPro record/光栅化。
        /// 控件首帧惰性创建，与对应 CogRecordDisplay 同父容器同位置同锚定，盖在其上。
        /// 单飞标志在 finally 释放；未成功交给控件的位图由本方法负责 Dispose。
        /// </summary>
        private void ShowRawFrame(int slot, Bitmap frame, int epoch = 0)
        {
            bool assigned = false;
            // ★第56轮 P0：与 record 路径分开的实测——原图只是换 PictureBox.Image，
            //   成本低一个量级；两条路径的成本都必须有数，否则"要不要放开封顶"无从判断。
            long renderT0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                // ★借鉴正泰版：最小化时无人看画，跳过换图；本方法对未交接的 frame 负所有权，
                //   必须在此归还，否则每帧泄漏一张位图。finally 照常复位单飞标志。
                if (WindowState == FormWindowState.Minimized)
                {
                    if (frame != null) frame.Dispose();
                    return;
                }
                PictureBox pb = _rawBox[slot];
                if (epoch != CaptureDisplayEpoch(slot))
                {
                    // 方案/流程已切换：旧帧不得在清理后重新显示。
                    frame.Dispose();
                    return;
                }
                if (pb == null)
                {
                    EnsureRawHost(slot);
                    pb = _rawBox[slot];
                }
                if (pb == null || !IsRawDisplayActive(slot))
                {
                    // 投递后、上屏前用户切回了 VisionPro：本帧不再显示，所有权仍归本方法。
                    frame.Dispose();
                    return;
                }
                if (!pb.Visible)
                {
                    // 只在“从结果/回退状态重新盖上”时调整一次层级；连续帧绝不重复 BringToFront。
                    pb.BringToFront();
                }
                pb.Visible = true;
                // ★第79轮：不再隐藏/显示 CogRecordDisplay，也不每帧 BringToFront/Invalidate，避免无谓重绘与 Z 序抖动。
                _rawFallbackActive[slot] = false;
                var label = _rawResultLabel[slot];
                if (label != null)
                {
                    string resultText = _rawResultText[slot];
                    if (!string.IsNullOrEmpty(resultText)) label.Text = resultText;
                    label.ForeColor = Color.FromArgb(Volatile.Read(ref _rawResultArgb[slot]));
                }
                var old = pb.Image as Bitmap;
                pb.Image = frame;
                assigned = true;
                Volatile.Write(ref _rawHasFrame[slot], true);
                if (!_rawFirstFrameLogged[slot])
                {
                    _rawFirstFrameLogged[slot] = true;
                    _logger.WriteLog("相机" + (slot + 1) + " 原图首帧已上屏：" + frame.Width + "x" + frame.Height
                        + " " + frame.PixelFormat + "，控件=" + pb.Width + "x" + pb.Height
                        + "，Visible=" + pb.Visible + "，父容器=" + (pb.Parent == null ? "无" : pb.Parent.GetType().Name)
                        + "，PB屏幕矩形=" + pb.RectangleToScreen(pb.ClientRectangle)
                        + "，VP屏幕矩形=" + (_cogDisplay[slot] == null ? "无" : _cogDisplay[slot].RectangleToScreen(_cogDisplay[slot].ClientRectangle).ToString()));
                }
                if (old != null) old.Dispose();
            }
            catch (Exception ex)
            {
                if (!assigned) frame.Dispose();
                _logger.WriteLog("相机" + (slot + 1) + " 原图显示失败: " + ex.Message);
            }
            finally
            {
                // 与 record 路径同口径：只释放本显示版本的单飞占用，避免旧帧委托清掉新帧锁。
                if (epoch == CaptureDisplayEpoch(slot))
                    Volatile.Write(ref _renderBusy[slot], 0);
                _rawRenderCost.Record(System.Diagnostics.Stopwatch.GetTimestamp() - renderT0,
                    System.Environment.TickCount);
            }
        }

        /// <summary>
        /// 安全执行 BeginInvoke，防止窗口句柄销毁时抛出异常
        /// </summary>
        private void SafeBeginInvoke(Action action)
        {
            TryBeginInvoke(action);
        }

        private bool TryBeginInvoke(Action action)
        {
            try
            {
                if (_disposingFlag || !IsHandleCreated || IsDisposed) return false;
                BeginInvoke(action);
                return true;
            }
            catch { return false; }
        }

        /// <summary>
        /// 安全执行 BeginInvoke（接受自定义委托）
        /// </summary>
        private void SafeBeginInvoke(Delegate method, params object[] args)
        {
            try
            {
                if (!_disposingFlag && this.IsHandleCreated && !this.IsDisposed)
                {
                    this.BeginInvoke(method, args);
                }
            }
            catch (InvalidOperationException)
            {
                // 窗口句柄已销毁或正在释放，静默忽略
            }
            catch
            {
                // 其他异常不做处理
            }
        }

        private object locker_1 = new object();
        private object locker_2 = new object();
        private object locker_3 = new object();
        private object locker_4 = new object();
        private object locker_5 = new object();
        private object locker_6 = new object();
        private object locker_7 = new object();
        private object locker_8 = new object();
        private object locker = new object();
        private object locker1 = new object();
        private object locker2 = new object();
        private object locker3 = new object();
        private object locker4 = new object();
        private object locker5 = new object();
        private object locker6 = new object();
        private object locker7 = new object();
        private object locker8 = new object();
        private object locker9 = new object();
        private object locker10 = new object();
        private object locker11 = new object();
        private object locker12 = new object();
        private object lockern = new object();
        private object locker1ng = new object();

        private void runlog1(int a, int b, string path)
        {
            lock (locker)
            {
                _statistics.WriteDate(a, b, path);

            }
        }

        #endregion
        #region IO 输出控制
        /// <summary>
        /// 相机1 OK 线输出（由 outputok 属性赋值触发，异步线程执行）
        /// </summary>
        public void IO1OK()
        {
            try
            {
                if (_jobs.myjob1.outputok == 0)
                {
                    output_camera(1, false);
                    SafeBeginInvoke(() => {
                        button55.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob1.outputok >= 1)
                {
                    if (_jobs.myjob1.outputok2 == 1)
                    {
                        if (_jobs.myjob1.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob1.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob1.outputok >= 1 && _jobs.myjob1.outputok2 == 1)
                        {
                            output_camera(1, true);
                            SafeBeginInvoke(() => {
                                button55.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                _logger.WriteLog("IO1OK异常: " + ex.Message);
            }
        }
        public void IO2OK()
        {
            try
            {
                if (_jobs.myjob2.outputok == 0)
                {
                    output_camera2(1, false);
                    SafeBeginInvoke(() => {
                        button59.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob2.outputok >= 1)
                {
                    if (_jobs.myjob2.outputok2 == 1)
                    {
                        if (_jobs.myjob2.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob2.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob2.outputok >= 1 && _jobs.myjob2.outputok2 == 1)
                        {
                            output_camera2(1, true);
                            SafeBeginInvoke(() => {
                                button59.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                _logger.WriteLog("IO2OK异常: " + ex.Message);
            }
        }
        public void IO3OK()
        {
            try
            {
                if (_jobs.myjob3.outputok == 0)
                {
                    output_camera3(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button61.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob3.outputok >= 1)
                {
                    if (_jobs.myjob3.outputok2 == 1)
                    {
                        if (_jobs.myjob3.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob3.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob3.outputok >= 1 && _jobs.myjob3.outputok2 == 1)
                        {
                            output_camera3(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button61.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO3OK异常: " + ex.Message); }
        }
        public void IO4OK()
        {
            try
            {
                if (_jobs.myjob4.outputok == 0)
                {
                    output_camera4(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button63.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob4.outputok >= 1)
                {
                    if (_jobs.myjob4.outputok2 == 1)
                    {
                        if (_jobs.myjob4.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob4.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob4.outputok >= 1 && _jobs.myjob4.outputok2 == 1)
                        {
                            output_camera4(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button63.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO4OK异常: " + ex.Message); }
        }
        public void IO5OK()
        {
            try
            {
                if (_jobs.myjob5.outputok == 0)
                {
                    output_camera5(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button68.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob5.outputok >= 1)
                {
                    if (_jobs.myjob5.outputok2 == 1)
                    {
                        if (_jobs.myjob5.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob5.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob5.outputok >= 1 && _jobs.myjob5.outputok2 == 1)
                        {
                            output_camera5(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button68.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO5OK异常: " + ex.Message); }
        }
        public void IO6OK()
        {
            try
            {
                if (_jobs.myjob6.outputok == 0)
                {
                    output_camera6(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button71.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob6.outputok >= 1)
                {
                    if (_jobs.myjob6.outputok2 == 1)
                    {
                        if (_jobs.myjob6.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob6.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob6.outputok >= 1 && _jobs.myjob6.outputok2 == 1)
                        {
                            output_camera6(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button71.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO6OK异常: " + ex.Message); }
        }
        public void IO7OK()
        {
            try
            {
                if (_jobs.myjob7.outputok == 0)
                {

                    output_camera7(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button73.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob7.outputok >= 1)
                {
                    if (_jobs.myjob7.outputok2 == 1)
                    {
                        if (_jobs.myjob7.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob7.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob7.outputok >= 1 && _jobs.myjob7.outputok2 == 1)
                        {
                            output_camera7(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button73.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO7OK异常: " + ex.Message); }
        }
        public void IO8OK()
        {
            try
            {
                if (_jobs.myjob8.outputok == 0)
                {
                    output_camera8(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button75.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob8.outputok >= 1)
                {
                    if (_jobs.myjob8.outputok2 == 1)
                    {
                        if (_jobs.myjob8.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob8.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob8.outputok >= 1 && _jobs.myjob8.outputok2 == 1)
                        {
                            output_camera8(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button75.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO8OK异常: " + ex.Message); }
        }
        public void IO9OK()
        {
            try
            {
                if (_jobs.myjob9.outputok == 0)
                {
                    output_camera9(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button87.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob9.outputok >= 1)
                {
                    if (_jobs.myjob9.outputok2 == 1)
                    {
                        if (_jobs.myjob9.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob9.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob9.outputok >= 1 && _jobs.myjob9.outputok2 == 1)
                        {
                            output_camera9(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button87.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO9OK异常: " + ex.Message); }
        }
        public void IO10OK()
        {
            try
            {
                if (_jobs.myjob10.outputok == 0)
                {
                    output_camera10(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button94.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob10.outputok >= 1)
                {
                    if (_jobs.myjob10.outputok2 == 1)
                    {
                        if (_jobs.myjob10.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob10.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob10.outputok >= 1 && _jobs.myjob10.outputok2 == 1)
                        {
                            output_camera10(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button94.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO10OK异常: " + ex.Message); }
        }
        public void IO11OK()
        {
            try
            {
                if (_jobs.myjob11.outputok == 0)
                {
                    output_camera11(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button101.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob11.outputok >= 1)
                {
                    if (_jobs.myjob11.outputok2 == 1)
                    {
                        if (_jobs.myjob11.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob11.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob11.outputok >= 1 && _jobs.myjob11.outputok2 == 1)
                        {
                            output_camera11(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button101.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO11OK异常: " + ex.Message); }
        }
        public void IO12OK()
        {
            try
            {
                if (_jobs.myjob12.outputok == 0)
                {
                    output_camera12(1, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button108.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob12.outputok >= 1)
                {
                    if (_jobs.myjob12.outputok2 == 1)
                    {
                        if (_jobs.myjob12.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob12.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob12.outputok >= 1 && _jobs.myjob12.outputok2 == 1)
                        {
                            output_camera12(1, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button108.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO12OK异常: " + ex.Message); }
        }
        public void IO1NG()
        {
            try
            {
                if (_jobs.myjob1.outputng == 0)
                {
                    output_camera1ng(2, false);
                    SafeBeginInvoke(() => {
                        button56.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob1.outputng >= 1)
                {
                    if (_jobs.myjob1.outputng2 == 1)
                    {
                        if (_jobs.myjob1.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob1.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob1.outputng >= 1 && _jobs.myjob1.outputng2 == 1)
                        {
                            output_camera1ng(2, true);
                            SafeBeginInvoke(() => {
                                button56.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                _logger.WriteLog("IO1NG异常: " + ex.Message);
            }
        }
        public void IO2NG()
        {
            try
            {
                if (_jobs.myjob2.outputng == 0)
                {
                    output_camera2(2, false);
                    SafeBeginInvoke(() => {
                        button58.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob2.outputng >= 1)
                {
                    if (_jobs.myjob2.outputng2 == 1)
                    {
                        if (_jobs.myjob2.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob2.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob2.outputng >= 1 && _jobs.myjob2.outputng2 == 1)
                        {
                            output_camera2(2, true);
                            SafeBeginInvoke(() => {
                                button58.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                _logger.WriteLog("IO2NG异常: " + ex.Message);
            }
        }
        public void IO3NG()
        {
            try
            {
                if (_jobs.myjob3.outputng == 0)
                {
                    output_camera3(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button60.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob3.outputng >= 1)
                {
                    if (_jobs.myjob3.outputng2 == 1)
                    {
                        if (_jobs.myjob3.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob3.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob3.outputng >= 1 && _jobs.myjob3.outputng2 == 1)
                        {
                            output_camera3(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button60.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO3NG异常: " + ex.Message); }
        }
        public void IO4NG()
        {
            try
            {
                if (_jobs.myjob4.outputng == 0)
                {
                    output_camera4(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button62.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob4.outputng >= 1)
                {
                    if (_jobs.myjob4.outputng2 == 1)
                    {
                        if (_jobs.myjob4.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob4.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob4.outputng >= 1 && _jobs.myjob4.outputng2 == 1)
                        {
                            output_camera4(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button62.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO4NG异常: " + ex.Message); }
        }
        public void IO5NG()
        {
            try
            {
                if (_jobs.myjob5.outputng == 0)
                {
                    output_camera5(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button64.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob5.outputng >= 1)
                {
                    if (_jobs.myjob5.outputng2 == 1)
                    {
                        if (_jobs.myjob5.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob5.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob5.outputng >= 1 && _jobs.myjob5.outputng2 == 1)
                        {
                            output_camera5(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button64.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO5NG异常: " + ex.Message); }
        }
        public void IO6NG()
        {
            try
            {
                if (_jobs.myjob6.outputng == 0)
                {
                    output_camera6(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button69.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob6.outputng >= 1)
                {
                    if (_jobs.myjob6.outputng2 == 1)
                    {
                        if (_jobs.myjob6.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob6.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob6.outputng >= 1 && _jobs.myjob6.outputng2 == 1)
                        {
                            output_camera6(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button69.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO6NG异常: " + ex.Message); }
        }
        public void IO7NG()
        {
            try
            {
                if (_jobs.myjob7.outputng == 0)
                {
                    output_camera7(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button72.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob7.outputng >= 1)
                {
                    if (_jobs.myjob7.outputng2 == 1)
                    {
                        if (_jobs.myjob7.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob7.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob7.outputng >= 1 && _jobs.myjob7.outputng2 == 1)
                        {
                            output_camera7(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button72.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO7NG异常: " + ex.Message); }
        }
        public void IO8NG()
        {
            try
            {
                if (_jobs.myjob8.outputng == 0)
                {
                    output_camera8(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button74.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob8.outputng >= 1)
                {
                    if (_jobs.myjob8.outputng2 == 1)
                    {
                        if (_jobs.myjob8.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob8.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob8.outputng >= 1 && _jobs.myjob8.outputng2 == 1)
                        {
                            output_camera8(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button74.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO8NG异常: " + ex.Message); }
        }
        public void IO9NG()
        {
            try
            {
                if (_jobs.myjob9.outputng == 0)
                {
                    output_camera9(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button86.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob9.outputng >= 1)
                {
                    if (_jobs.myjob9.outputng2 == 1)
                    {
                        if (_jobs.myjob9.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob9.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob9.outputng >= 1 && _jobs.myjob9.outputng2 == 1)
                        {
                            output_camera9(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button86.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO9NG异常: " + ex.Message); }
        }
        public void IO10NG()
        {
            try
            {
                if (_jobs.myjob10.outputng == 0)
                {
                    output_camera10(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button93.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob10.outputng >= 1)
                {
                    if (_jobs.myjob10.outputng2 == 1)
                    {
                        if (_jobs.myjob10.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob10.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob10.outputng >= 1 && _jobs.myjob10.outputng2 == 1)
                        {
                            output_camera10(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button93.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO10NG异常: " + ex.Message); }
        }
        public void IO11NG()
        {
            try
            {
                if (_jobs.myjob11.outputng == 0)
                {
                    output_camera11(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button100.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob11.outputng >= 1)
                {
                    if (_jobs.myjob11.outputng2 == 1)
                    {
                        if (_jobs.myjob11.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob11.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob11.outputng >= 1 && _jobs.myjob11.outputng2 == 1)
                        {
                            output_camera11(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button100.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO11NG异常: " + ex.Message); }
        }
        public void IO12NG()
        {
            try
            {
                if (_jobs.myjob12.outputng == 0)
                {
                    output_camera12(2, false);
                    SafeBeginInvoke(() => {
                        // 更新UI操作
                        button107.BackColor = Color.Red;
                    });

                }
                else if (_jobs.myjob12.outputng >= 1)
                {
                    if (_jobs.myjob12.outputng2 == 1)
                    {
                        if (_jobs.myjob12.IOyanshi != 0)
                            Thread.Sleep(_jobs.myjob12.IOyanshi);
                        // 延时期间可能有更新的复位/更新请求，重新校验后再置位，防止过期请求误输出（输出卡死）
                        if (_jobs.myjob12.outputng >= 1 && _jobs.myjob12.outputng2 == 1)
                        {
                            output_camera12(2, true);
                            SafeBeginInvoke(() => {
                                // 更新UI操作
                                button107.BackColor = Color.Green;
                            });
                        }

                    }
                }

            }
            catch (Exception ex) { _logger.WriteLog("IO12NG异常: " + ex.Message); }
        }
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        
        private void runlog2(string a, string b, string path, int c)
        {
            lock (lockern)
            {
                _statistics.WriteDate1(b, path, c);

            }
        }
        // ★IO 输出模式自愈（现场确认）：客户忘记把 IO2 配置成输出模式时，LineInverter 会返回
        //   0x80000106（MV_E_GC_ACCESS：节点访问条件错误）。首次失败且相机在线时，自动把 IO2
        //   切为 Output 并重试一次；每台相机只尝试一次，失败后不再反复写。
        //   Line0 / Line1 不自动改（现场确认这两根不用管，Line0 多为外部触发输入），Line3/4 也不碰。
        private readonly int[,] _lineOutputModeState = new int[12, 16]; // 0未试 1已切输出 2尝试失败不再试
        private readonly int[,] _lineOutputErrTick = new int[12, 16];
        private readonly object _lineOutputModeSync = new object();

        /// <summary>★第92轮 P1-4/P2-3：返回物理写线是否真正成功（拦截/失败返回 false，不再让上层误记已到位）。</summary>
        private bool SetCameraLineOutput(int camIndex, uint line, bool value, string tag)
        {
            if (_disposingFlag || camIndex < 0 || camIndex >= 12) return false;
            var cam = _cameraCtrl.Cameras[camIndex];
            if (cam == null) return false;
            // ★现场确认：只有 IO2 需要“忘记设输出模式”的自愈；Line0/Line1 不用管。
            uint requestedLine = line;
            if (dahua)
            {
                if (line == 0) line = 0; else line = line - 1;
            }
            int nRet = cam.MV_CC_SetEnumValue_NET("LineSelector", line);
            if (nRet != MyCamera.MV_OK)
            {
                LogLineOutputError(camIndex, line, tag + ": LineSelector失败", nRet, " line=" + line);
                return false;
            }
            nRet = cam.MV_CC_SetBoolValue_NET("LineInverter", value);
            if (nRet == MyCamera.MV_E_GC_ACCESS && requestedLine == 2 && TrySwitchOutputLine(camIndex, line))
            {
                // 已自动把 IO2 切成输出模式：重试一次，成功则不再记异常
                nRet = cam.MV_CC_SetBoolValue_NET("LineInverter", value);
            }
            if (nRet != MyCamera.MV_OK)
            {
                LogLineOutputError(camIndex, line, tag + ": LineInverter失败", nRet, " val=" + value);
                return false;
            }
            return true;
        }

        /// <summary>首次 LineInverter 因“节点访问条件”失败时，尝试把该线切为输出模式（每线一次）。</summary>
        private bool TrySwitchOutputLine(int camIndex, uint line)
        {
            if (line == 0 || line >= 16) return false;   // Line0 多为触发输入，绝不自动改
            var cam = _cameraCtrl.Cameras[camIndex];
            if (cam == null) return false;
            int idx = (int)line;
            lock (_lineOutputModeSync)
            {
                int state = _lineOutputModeState[camIndex, idx];
                if (state == 1) return true;
                if (state == 2) return false;
                try
                {
                    if (!cam.MV_CC_IsDeviceConnected_NET()) return false;   // 断线时不标记，重连后可再试
                    var st = new MyCamera.MVCC_ENUMVALUE();
                    int r = cam.MV_CC_GetEnumValue_NET("LineMode", ref st);
                    if (r != MyCamera.MV_OK)
                    {
                        _lineOutputModeState[camIndex, idx] = 2;
                        _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line + " 读取 LineMode 失败(ret=0x"
                            + HkRet(r) + ")，无法自动切换为输出模式，请检查相机 IO 配置");
                        return false;
                    }
                    bool supportsOutput = false;
                    // ★防御式加固：SDK 返回的 nSupportedNum 超出固定数组长度时不得越界读。
                    int supportedNum = (st.nSupportValue == null)
                        ? 0
                        : Math.Min((int)st.nSupportedNum, st.nSupportValue.Length);
                    for (int i = 0; i < supportedNum; i++)
                        if (st.nSupportValue[i] == 1) { supportsOutput = true; break; }
                    if (st.nCurValue == 1)
                    {
                        _lineOutputModeState[camIndex, idx] = 2;
                        _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line
                            + " 已是输出模式但 LineInverter 写入失败，请检查该线是否被占用或相机是否支持取反");
                        return false;
                    }
                    if (!supportsOutput)
                    {
                        _lineOutputModeState[camIndex, idx] = 2;
                        _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line
                            + " 不支持输出模式，请改用可配置为输出的 IO 线");
                        return false;
                    }
                    r = cam.MV_CC_SetEnumValue_NET("LineMode", 1);   // 1 = Output
                    if (r != MyCamera.MV_OK)
                    {
                        _lineOutputModeState[camIndex, idx] = 2;
                        _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line
                            + " 自动切换为输出模式失败(ret=0x" + HkRet(r) + ")，请在 MVS 中手动把该线设为 Output");
                        return false;
                    }
                    _lineOutputModeState[camIndex, idx] = 1;
                    _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line
                        + " 原为输入模式，已自动切换为输出模式（后续输出正常）");
                    return true;
                }
                catch (Exception ex)
                {
                    _lineOutputModeState[camIndex, idx] = 2;
                    _logger.WriteLog("相机" + (camIndex + 1) + " IO输出线" + line + " 自动切换输出模式异常: " + ex.Message);
                    return false;
                }
            }
        }

        /// <summary>IO 输出失败日志限流：同一相机同一线 5 秒最多一条，避免每帧刷屏。</summary>
        private void LogLineOutputError(int camIndex, uint line, string what, int nRet, string detail)
        {
            if (camIndex < 0 || camIndex >= 12 || line >= 16) return;
            int idx = (int)line;
            int now = Environment.TickCount;
            if (now - _lineOutputErrTick[camIndex, idx] < 5000) return;
            _lineOutputErrTick[camIndex, idx] = now;
            _logger.WriteLog(what + " ret=0x" + HkRet(nRet) + detail);
        }

        private void output_camera(uint a, Boolean b)
        {
            // ★ 关键修复：检查是否正在释放或相机对象是否为空
            if (_disposingFlag || _cameraCtrl.Cameras[0] == null) return;
            lock (locker1) { SetCameraLineOutput(0, a, b, "IO输出1"); }
        }
        private void output_camera1ng(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[0] == null) return;
            lock (locker1) { SetCameraLineOutput(0, a, b, "IO输出1-NG"); }
        }
        private void output_camera2(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[1] == null) return;
            if (manager1 == null || manager1.JobCount <= 1) return;
            lock (locker2) { SetCameraLineOutput(1, a, b, "IO输出2"); }
        }
        private void output_camera3(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[2] == null) return;
            if (manager1 == null || manager1.JobCount <= 2) return;
            lock (locker3) { SetCameraLineOutput(2, a, b, "IO输出3"); }
        }
        private void output_camera4(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[3] == null) return;
            if (manager1 == null || manager1.JobCount <= 3) return;
            lock (locker4) { SetCameraLineOutput(3, a, b, "IO输出4"); }
        }
        private void output_camera5(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[4] == null) return;
            if (manager1 == null || manager1.JobCount <= 4) return;
            lock (locker5) { SetCameraLineOutput(4, a, b, "IO输出5"); }
        }
        private void output_camera6(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[5] == null) return;
            if (manager1 == null || manager1.JobCount <= 5) return;
            lock (locker6) { SetCameraLineOutput(5, a, b, "IO输出6"); }
        }
        private void output_camera7(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[6] == null) return;
            if (manager1 == null || manager1.JobCount <= 6) return;
            lock (locker7) { SetCameraLineOutput(6, a, b, "IO输出7"); }
        }
        private void output_camera8(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[7] == null) return;
            if (manager1 == null || manager1.JobCount <= 7) return;
            lock (locker8) { SetCameraLineOutput(7, a, b, "IO输出8"); }
        }
        private void output_camera9(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[8] == null) return;
            if (manager1 == null || manager1.JobCount <= 8) return;
            lock (locker9) { SetCameraLineOutput(8, a, b, "IO输出9"); }
        }
        private void output_camera10(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[9] == null) return;
            if (manager1 == null || manager1.JobCount <= 9) return;
            lock (locker10) { SetCameraLineOutput(9, a, b, "IO输出10"); }
        }
        private void output_camera11(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[10] == null) return;
            if (manager1 == null || manager1.JobCount <= 10) return;
            lock (locker11) { SetCameraLineOutput(10, a, b, "IO输出11"); }
        }
        private void output_camera12(uint a, Boolean b)
        {
            if (_disposingFlag || _cameraCtrl.Cameras[11] == null) return;
            if (manager1 == null || manager1.JobCount <= 11) return;
            lock (locker12) { SetCameraLineOutput(11, a, b, "IO输出12"); }
        }
        // 在 Form1_FormClosed 后，WinForms 会调用 Dispose(bool)
        // 避免在 Dispose 中 base.Dispose(disposing) 释放 CogRecordDisplay 的 COM RCW 时报
        // "RaceOnRCWCleanup" 错误，需要先停止所有后台活动
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SafeCleanupBeforeDispose();
            }
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            _disposingFlag = true;
            base.Dispose(disposing);
        }

        /// <summary>
        /// 在 Dispose 前安全停止所有后台活动，防止 RaceOnRCWCleanup（RCW 竞态）。
        /// 注意：相机资源已在 Form1_FormClosing → ReleaseAllCameras() 中释放
        /// 此方法只做最终的兜底清理，避免重复操作导致异常
        /// </summary>
        #endregion
        #region 资源清理与程序退出
        private void SafeCleanupBeforeDispose()
        {
            // ★修复（全代码复审）：幂等守卫——FormClosing 之后 FormClosed 会再调一次本方法，
            //   原实现无守卫，重复 StopInspectWorkers/GC.Collect 代价大且可能二次 Dispose。
            if (Interlocked.Exchange(ref _cleanupDone, 1) != 0) return;
            // ★第32轮 W1 配套：存图清理定时器改为字段持有后不会再被 GC"顺带"回收，
            //   退出时必须显式停掉，否则线程池回调会在 _jobs/日志资源收尾后继续访问它们。
            try
            {
                var cleanupTimer = _saveImageCleanupTimer;
                _saveImageCleanupTimer = null;
                if (cleanupTimer != null) cleanupTimer.Dispose();
            }
            catch { }

            // ★低风险加固：释放原图显示（RawImageMode）各路最后一张位图——
            //   ShowRawFrame 只 Dispose 被替换的旧图，退出时最后一张无人释放（进程兜底），此处收口。
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    var pb = _rawBox[i];
                    if (pb != null)
                    {
                        var img = pb.Image as Bitmap;
                        pb.Image = null;
                        if (img != null) img.Dispose();
                    }
                    var menu = _rawDisplayMenu[i];
                    if (menu != null)
                    {
                        if (_cogDisplay != null && _cogDisplay[i] != null
                            && ReferenceEquals(_cogDisplay[i].ContextMenuStrip, menu))
                            _cogDisplay[i].ContextMenuStrip = null;
                        menu.Dispose();
                    }
                }
                catch { }
            }
            // ★第33轮复审①：常驻 FolderBrowserDialog 的释放收口到退出路径（原实现在 button1_Click 的
            //   运行流程里每次点【运行】Dispose 一次，被 ShowPictureList 复用后即成半截地雷）。
            //   myjob2.dlg 同样在 InitializeJobManager 创建（当前无 ShowDialog 调用方），一并收口。
            try
            {
                foreach (var dlgJob in new[] { _jobs.myjob1, _jobs.myjob2 })
                {
                    if (dlgJob == null || dlgJob.dlg == null) continue;
                    try { dlgJob.dlg.Dispose(); } catch { }
                    dlgJob.dlg = null;
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("dlg 退出释放异常: " + ex.Message);
            }
            // ★第91轮：退出路径先释放 12 路 IO 脉冲控制器（Dispose 内部会先复位两路输出再退出线程），
            //   再释放结果回写队列；均不置 null，残留调用对已释放对象自动 no-op/返回 false，不会 NRE。
            try
            {
                if (_cameraIoPulses != null)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (_cameraIoPulses[i] != null) _cameraIoPulses[i].Dispose();
                    }
                }
                if (_cameraIoPulseNg != null)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (_cameraIoPulseNg[i] != null) _cameraIoPulseNg[i].Dispose();
                    }
                }
                // ★F9：结果回写专用队列同样释放（不置 null，理由同上）
                if (_cameraResultWork != null)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (_cameraResultWork[i] != null) _cameraResultWork[i].Dispose();
                    }
                }
            }
            catch { }
            _disposingFlag = true;
            try
            {
                if (!StopInspectWorkers())
                {
                    _logger.WriteLog("检测仍未结束，跳过 VisionPro/相机资源释放");
                    return;
                }
                // ★ F14: 退出时释放各相机持有的 VisionPro COM 对象
                ReleaseAllMyjobVisionObjects();
                // 1. 释放全部相机（停止抓流 → 等回调归零 → 关闭设备 → 等 → 销毁句柄）。
                //    ★修复（回审）：收成「停流 → 等回调归零 → 再销毁」——先关门并等回调静止，再走
                //    ReleaseAllCameras 的三阶段等待（等待都发生在销毁之前，替代原先"销毁后盲等 500ms"）。
                //    ★有意为之——超时仍继续释放，请勿改成"超时中止"：退出路径无"重试"可言，中止等于没关；
                //    而 GigE 句柄未优雅 Destroy 会残留占用，下次开机可能连不上相机（0x80000007 资源占用）。
                _inspectionLifecycle.StopAccepting();
                if (!_inspectionLifecycle.WaitForIdle(2000))
                    _logger.WriteLog("SafeCleanupBeforeDispose：等待回调静止超时(2s)，仍继续释放（退出路径，进程即将结束）");
                _cameraCtrl.ReleaseAllCameras(500, 100);

                // 2. 清空 bmp 引用（防止 ImageCallBack 残留引用）
                for (int i = 0; i < 12; i++)
                {
                    if (bmp[i] != null)
                    {
                        try { bmp[i].Dispose(); } catch { }
                        bmp[i] = null;
                    }
                }

                // 3. 释放非托管内存（防止泄漏）
                for (int i = 0; i < 12; i++)
                {
                    lock (m_BufForSaveImageLock[i])   // ★#22：与回调侧"转换+复制"同锁，防释放中仍有回调往该缓冲写像素
                    {
                        if (m_pSaveImageBuf[i] != IntPtr.Zero)
                        {
                            try { Marshal.FreeHGlobal(m_pSaveImageBuf[i]); } catch { }
                            m_pSaveImageBuf[i] = IntPtr.Zero;
                        }
                    }
                }

                // 4. 强制 GC 回收 RCW（确保 COM 对象被正确释放）
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
            catch (Exception ex)
            {
                _logger.WriteLog("SafeCleanupBeforeDispose异常: " + ex.Message);
            }
        }

        /// <summary>
        /// FormClosed 事件处理 - 由 Designer 绑定
        /// ★修复（全代码复审）：原注释称"SafeCleanupBeforeDispose 已在 Dispose 中执行"，但本方法末尾
        ///   直接 Environment.Exit(0)；而 WinForms 的 Dispose 在 FormClosed 之后才调用 → 清理整段被跳过
        ///   （存图清理定时器、VisionPro COM、队列、子管理器）。现先显式收口一次（幂等），再退出进程。
        /// </summary>
        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            try
            {
                if (_userActivityFilter != null)
                    Application.RemoveMessageFilter(_userActivityFilter);
                CrashMonitor.MarkExitedCleanly();
            }
            catch { }
            // ★修复（全代码复审）：退出前显式做一次完整收口（内部有幂等守卫，重复调用无副作用）。
            try { SafeCleanupBeforeDispose(); } catch (Exception ex) { try { _logger.WriteLog("FormClosed 收口异常: " + ex.Message); } catch { } }
            // 子窗体（Form3/Form5/通讯窗）会 Cancel 关闭只隐藏，前台线程也会拖住进程。
            // 主窗已关，直接结束进程，否则 VS 会一直停在“正在调试”。
            Environment.Exit(0);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                // ★ 关键修复：防止关闭对话框重复弹出
                // 关闭流程重入时会再次触发 FormClosing 事件
                if (_isFormClosing)
                {
                    // 已经在关闭过程中，直接允许关闭，不再弹出对话框
                    e.Cancel = false;
                    return;
                }

                // 第一次进入，标记正在关闭
                _isFormClosing = true;

                if (MessageBox.Show("将要关闭检测，是否继续？", "询问", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    _logger.WriteLog("软件关闭");

                    // ★第92轮 P1-4：此处不再提前置 _disposingFlag=true。
                    //   原实现先置位会让稍后的 IO 复位在 output_camera/SetCameraLineOutput 首行被直接拦截：
                    //   物理 LineInverter 没拉低，界面灯却置红、控制器也清 _physicalLine 报“复位成功”。
                    //   本窗口内后台回路由 StopInspectWorkers 设置的 _inspectStop + StopAccepting + 已停定时器/通讯屏蔽；
                    //   _disposingFlag 延后到 ResetMyJobOutputs(true) 真正确认物理拉低之后再置位。

                    // 停止检测入队线程，避免关相机后仍消费旧帧
                    if (!StopInspectWorkers())
                    {
                        _logger.WriteLog("关闭中止：检测事务仍在执行，未释放资源");
                        // ★P0 修复：中止关闭必须回滚，否则系统被永久卡死——
                        //   原实现把"停定时器 / 停通讯轮询 / 重置IO输出"放在本检查之前执行，
                        //   一旦在此中止，这些不可逆副作用已经发生，且 _disposingFlag 未复位
                        //   → 窗口还在但界面永久不再刷新、定时器与通讯全停，只能杀进程。
                        //   现把所有不可逆步骤后移到本检查之后；中止时按"能否安全恢复"分两种处理：
                        bool anyAlive = false;
                        for (int i = 0; i < 12; i++)
                        {
                            if (_inspectThreads[i] != null && _inspectThreads[i].IsAlive) { anyAlive = true; break; }
                        }

                        if (!anyAlive)
                        {
                            // ① 检测线程已全部退出：可安全完整恢复（线程可重启；定时器/通讯尚未被动过）
                            // ★ 竞态修复：_disposingFlag 必须在 StartInspectWorkers() 之前复位。
                            //   新 worker 线程入口判 while (!_inspectStop && !_disposingFlag)，
                            //   若标志仍为 true，新线程会在启动瞬间立即退出 → 界面看似正常但该路永久无检测。
                            _inspectStop = false;
                            ResumeInspectionAfterPurge();
                            _disposingFlag = false;
                            StartInspectWorkers();
                            EnsureUiMonitorRunning(); // ★G5-④：标志置 true 期间 UI_monitor 已自退，回滚必须复活
                            _isFormClosing = false;
                            e.Cancel = true;
                            MessageBox.Show("已取消关闭：检测已恢复运行。", "关闭已取消");
                        }
                        else
                        {
                            // ② 仍有线程卡在不可中断的检测中：不能重启（避免同槽位出现重复消费者），
                            //    保持停检态；但必须复位 _disposingFlag 让界面恢复刷新，并明确告知需重启，
                            //    避免"窗口看似正常、实则已停止检测"的欺骗状态。
                            _disposingFlag = false;
                            EnsureUiMonitorRunning(); // ★G5-④：界面已恢复刷新，统计监控线程同步复活
                            _isFormClosing = false;
                            e.Cancel = true;
                            MessageBox.Show("关闭已取消。注意：检测线程尚未结束，系统当前处于停止状态且无法自动恢复，请稍候再次关闭，或重启软件。", "关闭已取消");
                        }
                        return;
                    }

                    // ===== 以下为"确定关闭"的不可逆步骤（必须在停止检测成功之后执行）=====
                    // 先禁用所有计时器，停止后台任务
                    try { timer1.Enabled = false; } catch { }
                    try { timer2.Enabled = false; } catch { }
                    try { timer17.Enabled = false; } catch { }

                    // ★修复（全代码复审）：等在途自动重连 Task 落地后再拆设备——否则已通过入口检查
                    //   （_disposingFlag 置位之前）的 Task 会拿旧 device1 缓存把刚拆的槽重新打开（幽灵相机）。
                    //   与 bnClose 同口径：泵消息让 Task 的 Invoke 能执行，最多等 2 秒。
                    _cameraReconnectEnabled = false;
                    // ★修复（低项复审）：泵消息期间禁用与 bnClose 同批入口——否则 DoEvents 允许
                    //   用户点"打开设备/打开/保存/另存为/设置"，与随后的拆除交错。
                    //   （本路径不会再恢复：窗口即将关闭。）
                    try
                    {
                        bnOpen.Enabled = false;
                        // ★修复（低项复审）：泵消息 2 秒内 timer10（切方案）与"关闭相机"仍可能触发，
                        //   与随后的拆除叠加——一并禁用（本路径即将退出，不再恢复）。
                        try { bnClose.Enabled = false; } catch { }
                        try { timer10.Enabled = false; } catch { }
                        打开ToolStripMenuItem.Enabled = false;
                        保存ToolStripMenuItem.Enabled = false;
                        另存为ToolStripMenuItem.Enabled = false;
                        设置ToolStripMenuItem.Enabled = false;
                    }
                    catch { }

                    // ★修复（低项复审）：通讯轮询必须在泵消息之前停——否则这 2 秒 DoEvents 里
                    //   FINS/Modbus 轮询仍会照常收帧、经事件桥接排 Task，Task 的 Invoke 恰好在泵消息时
                    //   在界面线程执行 xinghao_qiehuan（切方案会把已停的检测/相机再拉起来）。
                    //   原实现把这一步放在泵之后，后台轮询要到泵排空才看到"正在关闭"。
                    //   Stop() 只 Join 轮询线程（每实例最多 1 秒），轮询侧 UI 投递均为 BeginInvoke，不会阻塞本线程。
                    StopAllCommPolling();

                    for (int w = 0; w < 40 && !_reconnectSettled.Wait(50); w++)
                    {
                        try { Application.DoEvents(); } catch { }
                    }
                    if (chonglianzhong)
                        _logger.WriteLog("FormClosing：等待在途重连 2 秒超时仍未落地，继续关闭（窗口已极小）");

                    // 重置IO输出
                    try { button11_Click_1(null, null); } catch { }
                    Thread.Sleep(100);
                    ResetMyJobOutputs(true);

                    // ★第92轮 P1-4：IO 物理复位完成并确认成功后才置释放标志，阻止后续 ImageCallBack/UI 回调；
                    //   复位失败时 ResetMyJobOutputs(true) 已打印超时告警，控制器保留 _physicalLine=高，不会假报成功。
                    _disposingFlag = true;

                    // ★修复（全代码复审）：清空在途通讯触发记录，避免跨会话粘滞到下次启动（同 bnClose）。
                    try { _jobs.ClearAllCommTriggerPending(); } catch { }

                    // ★ 核心修复：按正确顺序释放相机资源（只做这一件事）
                    ReleaseAllCameras();

                    // ★第82轮：不再在 FormClosing 内调用 Application.Exit()。
                    //   原调用会在窗体关闭过程中再次进入 WinForms 关闭流程，引发
                    //   "集合已修改；可能无法执行枚举操作"（现场日志 2026-12-12 10:57:35），
                    //   使本方法提前跳入 catch，后续清理链路存在被跳过风险。
                    //   放行本次关闭即可：Form1_FormClosed 会执行 SafeCleanupBeforeDispose 并 Environment.Exit(0)。
                    _logger.WriteLog("关闭清理完成，放行窗体关闭");
                }
                else
                {
                    // 用户取消关闭，重置标志位以便下次还能弹出对话框
                    _isFormClosing = false;
                    e.Cancel = true;
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("关闭时异常：" + ex.Message);
                e.Cancel = false;
            }
        }

        /// <summary>
        /// 安全释放所有已连接的相机资源（停止抓流→关闭设备→销毁对象）
        /// </summary>
        private void ReleaseAllCameras()
        {
            // ★ F24：先设置释放标志，让 ImageCallBack 入口立即返回，避免回调进入正在释放的 SDK
            _disposingFlag = true;

            // ★修复（回审）：收成「停流 → 等回调归零 → 再销毁」。原先只有"释放完再盲等 300ms"，
            //   等待发生在销毁之后，保护不了最危险的销毁时刻；现先关门并等回调静止，再走三阶段释放。
            //   ★有意为之——超时仍继续释放，请勿改成"超时中止"：本路径是退出路径（随后 Application.Exit），
            //   没有"重试"可言；中止只会把"关相机"推迟到进程结束时由系统兜底（等于没关），而海康 GigE
            //   句柄未被优雅 Destroy 时资源仍被 SDK 占用，下次开机可能出现 0x80000007(资源占用)、相机绑不回
            //   （见 Form1.ErrorDisplay.cs 重连路径的同类记载）。对产线而言"重启后连不上相机"比"退出时
            //   极偶发异常"更难收拾。按钮关相机是会话内操作、可重试，那里才是"超时中止"（见 bnClose_Click）。
            _inspectionLifecycle.StopAccepting();
            if (!_inspectionLifecycle.WaitForIdle(2000))
                _logger.WriteLog("ReleaseAllCameras：等待回调静止超时(2s)，仍继续释放（退出路径，进程即将结束）");

            // ★ S4：释放所有权收口到 CameraController —— 停止抓流(等500ms) → 关闭设备(等100ms) → 销毁句柄。
            //    逐路逐操作容错；已为空的槽位自动跳过（可重复调用）。
            _cameraCtrl.ReleaseAllCameras(500, 100);

            // ★ F24：注销回调委托引用，断开 SDK 与托管回调的连接，防止 GC 延迟回收委托导致回调进入已释放资源
            cbImage = null;
            cbException = null;   // ★P0：异常回调委托同样注销（与 cbImage 对称）
            GC.Collect();
            GC.WaitForPendingFinalizers();

            // 重置抓取状态标志
            m_bGrabbing1 = false;
            m_bGrabbing2 = false;
            m_bGrabbing3 = false;
            m_bGrabbing4 = false;
            m_bGrabbing5 = false;
            m_bGrabbing6 = false;
            m_bGrabbing7 = false;
            m_bGrabbing8 = false;
            m_bGrabbing9 = false;
            m_bGrabbing10 = false;
            m_bGrabbing11 = false;
            m_bGrabbing12 = false;

            // 释放非托管内存
            for (int i = 0; i < 12; i++)
            {
                lock (m_BufForSaveImageLock[i])   // ★#22：与回调侧"转换+复制"同锁
                {
                    if (m_pSaveImageBuf[i] != IntPtr.Zero)
                    {
                        try { Marshal.FreeHGlobal(m_pSaveImageBuf[i]); } catch { }
                        m_pSaveImageBuf[i] = IntPtr.Zero;
                    }
                }
            }

            // 释放Bitmap资源
            for (int i = 0; i < 12; i++)
            {
                if (bmp[i] != null)
                {
                    try { bmp[i].Dispose(); } catch { }
                    bmp[i] = null;
                }
            }

            _logger.WriteLog("所有相机资源已安全释放");
        }

        /// <summary>
        /// 全量复位 12 个相机的 IO 输出标志（停止/启动时调用，输出线回断态）
        /// </summary>
        private void ResetMyJobOutputs(bool waitForCompletion = false)
        {
            // ★第26轮#28：原实现 48 个无锁裸赋值挤在同一个 try 里——任一路 job 为 null 就整体跳出，
            //   后段各路的输出状态残留旧值；且 outputok/outputok2 与 outputng/outputng2 在
            //   JobService.SetOk/SetNg、timer17 测试输出中都是按 locker_ok/locker_ng 成对加锁写的，
            //   这里不加锁直接清，可与脉冲线程交叉成"半新半旧"配对（指示灯显示与实际输出不一致）。
            // ★第91轮：IO 脉冲改由各路线程控制的可重触发单稳态控制器管理——先异步通知 12 路
            //   放弃保持并强制复位两路输出；waitForCompletion=true（启动前/关闭前）时共享 1500ms
            //   预算等待各路真正回到断态，保证复位完成后再继续后续流程。
            var jobs = _jobs;
            if (jobs == null || jobs.Myjobs == null) return;
            var ioPulses = _cameraIoPulses;
            var ioPulsesNg = _cameraIoPulseNg;
            if (ioPulses != null || ioPulsesNg != null)
            {
                int count = ioPulses != null ? Math.Min(12, ioPulses.Length) : 0;
                int countNg = ioPulsesNg != null ? Math.Min(12, ioPulsesNg.Length) : 0;
                for (int i = 0; i < count; i++)
                {
                    var p = ioPulses[i];
                    if (p != null) p.RequestReset();
                }
                for (int i = 0; i < countNg; i++)
                {
                    var p = ioPulsesNg[i];
                    if (p != null) p.RequestReset();
                }
                if (waitForCompletion)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    bool allOff = true;
                    for (int i = 0; i < count; i++)
                    {
                        var p = ioPulses[i];
                        if (p == null) continue;
                        int remaining = 1500 - (int)sw.ElapsedMilliseconds;
                        if (remaining < 1 || !p.WaitForOutputsOff(remaining))
                        {
                            allOff = false;
                            break;
                        }
                    }
                    if (allOff)
                    {
                        for (int i = 0; i < countNg; i++)
                        {
                            var p = ioPulsesNg[i];
                            if (p == null) continue;
                            int remaining = 1500 - (int)sw.ElapsedMilliseconds;
                            if (remaining < 1 || !p.WaitForOutputsOff(remaining))
                            {
                                allOff = false;
                                break;
                            }
                        }
                    }
                    if (!allOff)
                        _logger.WriteLog("复位输出：等待各路 IO 输出回断态超时(1500ms)，输出线可能未全部回到断态");
                }
                return;
            }
            // 控制器尚未惰性初始化（首次启动前无采集帧）：保留直接复位路径，但把 TryEnter(0) 改为有界等锁，
            // 抢不到锁时不再无锁写，避免成对字段半新半旧；单路最多等 100ms，最坏情况受总路数限制。
            // 队列尚未惰性初始化（首次启动前无采集帧）：保留直接复位路径，但把 TryEnter(0) 改为有界等锁，
            // 抢不到锁时不再无锁写，避免成对字段半新半旧；单路最多等 100ms，最坏情况受总路数限制。
            int nowTick = Environment.TickCount;
            for (int i = 0; i < 12 && i < jobs.Myjobs.Length; i++)
            {
                var job = jobs.Myjobs[i];
                if (job == null) continue;
                try
                {
                    bool gotOk = System.Threading.Monitor.TryEnter(job.locker_ok, 100);
                    if (gotOk)
                    {
                        try
                        {
                            job.outputok = 0;
                            job.outputok2 = -1;
                        }
                        finally { System.Threading.Monitor.Exit(job.locker_ok); }
                    }

                    bool gotNg = System.Threading.Monitor.TryEnter(job.locker_ng, 100);
                    if (gotNg)
                    {
                        try
                        {
                            job.outputng = 0;
                            job.outputng2 = -1;
                        }
                        finally { System.Threading.Monitor.Exit(job.locker_ng); }
                    }

                    if ((!gotOk || !gotNg) && (nowTick - _lastOutputResetBusyTick[i]) >= 5000)
                    {
                        _lastOutputResetBusyTick[i] = nowTick;
                        _logger.WriteLog("复位相机" + (i + 1) + "输出：该路脉冲写入方持续持锁（100ms 未取得），本次跳过复位待下次重试");
                    }
                }
                catch (Exception ex)
                {
                    try { _logger.WriteLog("复位相机" + (i + 1) + "输出状态失败: " + ex.Message); } catch { }
                }
            }
        }

        // ★第27轮⑥：IO 复位争用日志的按路限流时戳（停止按钮/启动/关闭都会调，不能每次 12 路刷屏）
        private readonly int[] _lastOutputResetBusyTick = new int[12];

        /// <summary>
        /// ★第30轮：海康 SDK 返回码统一按 8 位十六进制输出。原日志用 Convert.ToString 按 16 进制转 nRet——
        /// MV_CC 的 0x80000000 段状态码按 int 是负数，会被打成 "ret=0x-80000000" 这种既错又无法对照
        /// 手册的写法，小值还不补零（0x57 而非 0x00000057）。
        /// </summary>
        private static string HkRet(int nRet)
        {
            return ((uint)nRet).ToString("X8");
        }

        /// <summary>
        /// ★第28轮②：某路流程绑定中途抛异常时，把该路打回"未绑定"空态（与 ReleaseAllMyjobVisionObjects 一致）。
        /// 第27轮把 12 路绑定改成逐路 try 后，失败路不再连带让后续路空绑定，而 flowBindOk 只查 job/block 非空——
        /// 若异常发生在 <c>job.block = ...</c> 之后（典型如 <c>block.Inputs["Input"]</c> 键不存在），
        /// 该路 job/block 均非空、Color/tishi/biaotou/zidongbaoguang/output3 却仍是上一方案的值，
        /// 校验判通过并回 PLC"切换成功"= 带错标志开始检测（质量逃逸）。置空后回执必被抑制。
        /// </summary>
        private static void InvalidateRouteBinding(Myjob job)
        {
            if (job == null) return;
            job.job = null;
            job.block = null;
        }

        /// <summary>
        /// ★第30轮④：把 listBox2 中第 slotOneBased 组（1 基，每组固定 6 项）的首行标记为"(未绑定)"。
        /// 组项已由绑定前按 JobCount 定序预填，失败路的整组仍在绝对索引 6*(路号-1) 的原位上，
        /// 只改首行文字即可让"列表看着正常"与"job/block 已置空、无 PLC 回执"两种状态一致。
        /// 只在 UI 线程调用（本方法所在的绑定段已整体收口到 this.Invoke）。
        /// </summary>
        private void MarkRouteListSlotUnbound(int slotOneBased)
        {
            int idx = (slotOneBased - 1) * 6;
            if (idx < 0 || idx >= listBox2.Items.Count) return;
            string label = "产品类型:相机" + slotOneBased;
            var cur = listBox2.Items[idx];
            if (cur == null || !cur.ToString().StartsWith(label)) return;
            listBox2.Items[idx] = label + "(未绑定)";
        }

        /// <summary>
        /// ★第28轮③：关闭仍钉着上一方案块的辅助窗体（切方案成功收尾与重运行收尾两处共用，原来两处各写一份且口径不一）。
        /// Close() 抛异常的窗体很可能仍然存活（如 FormClosing 里再访问已释放对象），此时**保留引用**等下次收尾重试——
        /// 提前丢引用等于造出一个没人能关的孤儿窗口，它继续钉着已 Shutdown 的 CogToolBlock，正是本项要修的问题本身。
        /// </summary>
        private void CloseStaleAuxWindows(string where)
        {
            try
            {
                if (frm6 != null)
                {
                    for (int _fw = frm6.Count - 1; _fw >= 0; _fw--)
                    {
                        Form6 w6 = frm6[_fw];
                        if (w6 == null) { frm6.RemoveAt(_fw); continue; }
                        try { if (!w6.IsDisposed) w6.Close(); }
                        catch (Exception exC) { _logger.WriteLog(where + "关闭Form6异常（引用已保留，下次收尾重试）：" + exC.Message); }
                        if (w6.IsDisposed) frm6.RemoveAt(_fw);
                    }
                }
                if (f9 != null)
                {
                    for (int _f9 = 0; _f9 < f9.Length; _f9++)
                    {
                        Form9 w9 = f9[_f9];
                        if (w9 == null) continue;
                        try { if (!w9.IsDisposed) w9.Close(); }
                        catch (Exception exC) { _logger.WriteLog(where + "关闭Form9异常（引用已保留，下次打开前重试）：" + exC.Message); }
                        if (w9.IsDisposed) f9[_f9] = null;   // 置空：下次打开会 new
                    }
                }
                // f1 的 block_1..8 只在"当前不可见"时才重读各路 block（Camera18Events 的 Visible 守卫），
                // 隐藏即可让下次打开重读当前方案，不必销毁。
                if (f1 != null && !f1.IsDisposed && f1.Visible) f1.Visible = false;
            }
            catch (Exception exWin) { _logger.WriteLog(where + "关闭辅助窗体异常：" + exWin.Message); }
        }

        /// <summary>
        /// 无协议结果"原路反馈"：遍历无协议连接 1~4，凡配置了该相机拍照触发的连接（配置触发即配置反馈），
        /// 就在该连接自己勾选的 TCP客户机/服务器/串口通道上发送（changeok 内部按各自复选框选通道）。
        /// 主界面 TCP使能/串口使能 仍作为总开关，决定发送 tcp/serial 哪一组输出值。
        /// </summary>
        private void WriteNoProtoResultToConfiguredLinks(int camIdx, string tcpVal, string serialVal, bool sendTcp, bool sendSerial, int sourceNoProtoLink = 0)
        {
            if (camIdx < 0 || camIdx >= 12) return;
            for (int link = 1; link <= 4; link++)
            {
                Form3 target;
                if (link <= 1)
                {
                    target = frm3;
                }
                else
                {
                    try { target = (frmCommManager != null && !frmCommManager.IsDisposed) ? frmCommManager.GetNoProtoLink(link) : null; }
                    catch { target = null; }
                }
                if (target == null || target.IsDisposed) continue;
                bool configured;
                try { configured = target.HasPhotoTriggerFor(camIdx); }
                catch { configured = false; }
                if (!configured && link != sourceNoProtoLink) continue;
                if (sendTcp)
                {
                    // ★修复（回归复审）：只走 TCP 通道，避免 tcp/serial 两个值在同一勾选通道上重复发送。
                    try { target.changeokTcp(tcpVal); }
                    catch (Exception ex) { _logger.WriteLog("相机" + (camIdx + 1) + " 无协议连接" + link + " TCP输出失败: " + ex.Message); }
                }
                if (sendSerial)
                {
                    try { target.changeokSerial(serialVal); }
                    catch (Exception ex) { _logger.WriteLog("相机" + (camIdx + 1) + " 无协议连接" + link + " 串口输出失败: " + ex.Message); }
                }
            }
        }

        private int _lastInvalidResultSlotLogTick = int.MinValue;

        /// <summary>★P2-3：结果队列遇到非法相机槽位时限流留痕（5s 一条），不影响本帧其它统计/存图逻辑。</summary>
        private void LogInvalidResultSlot(int camIdx, string resultKind)
        {
            try
            {
                int now = Environment.TickCount;
                if (now - _lastInvalidResultSlotLogTick <= 5000) return;
                _lastInvalidResultSlotLogTick = now;
                _logger.WriteLog(resultKind + "入队被忽略：相机槽位非法(" + camIdx
                    + ")。请检查方案路径与相机序号解析（ParsePathNumberIndex）。");
            }
            catch { }
        }

        /// <summary>
        /// 检测结果按"配置了该流程反馈的连接"广播：对每条协议遍历连接 1~4，谁在该协议的
        /// camera_dic 里绑定了这台相机就回写给谁；未绑定/未使能/反馈通道为"无"的连接内部自然 no-op。
        /// 触发来源不参与本方法——同一协议内相机归属唯一，跨协议可各自拥有同一流程的反馈。
        /// </summary>
        private void WriteResultToProtocolOwners(int camIdx, string finsVal, string modbustcpVal, string modbusrtuVal, bool isNg)
        {
            if (camIdx < 0 || camIdx >= 12) return;
            int camNo = camIdx + 1;
            for (int link = 1; link <= 4; link++)
            {
                string[] cfg;
                try
                {
                    if (_comm.Omron.TryGetLinkCamera(link, camNo, out cfg))
                    {
                        if (link == 1) _comm.Omron.WriteCameraOutput(camIdx, finsVal, isNg);
                        else _comm.Omron.WriteCameraOutputForLink(link, camIdx, finsVal, isNg);
                    }
                }
                catch (Exception ex) { _logger.WriteLog("相机" + camNo + " FINS连接" + link + "输出失败: " + ex.Message); }

                try
                {
                    if (_comm.Modbustcp.TryGetLinkCamera(link, camNo, out cfg))
                    {
                        if (link == 1) _comm.Modbustcp.WriteCameraOutput(camIdx, modbustcpVal, isNg);
                        else _comm.Modbustcp.WriteCameraOutputForLink(link, camIdx, modbustcpVal, isNg);
                    }
                }
                catch (Exception ex) { _logger.WriteLog("相机" + camNo + " ModbusTCP连接" + link + "输出失败: " + ex.Message); }

                try
                {
                    if (_comm.ModbusRtu.TryGetLinkCamera(link, camNo, out cfg))
                    {
                        if (link == 1) _comm.ModbusRtu.WriteCameraOutput(camIdx, modbusrtuVal, isNg);
                        else _comm.ModbusRtu.WriteCameraOutputForLink(link, camIdx, modbusrtuVal, isNg);
                    }
                }
                catch (Exception ex) { _logger.WriteLog("相机" + camNo + " ModbusRTU连接" + link + "输出失败: " + ex.Message); }
            }
        }

        /// <summary>
        /// 停止所有通讯窗体的轮询线程（程序关闭前调用，避免后台线程在进程退出时操作半释放资源）
        /// </summary>
        private void StopAllCommPolling()
        {
            try { _comm.Modbustcp?.StopPolling(); } catch { }
            try { _comm.ModbusRtu?.StopPolling(); } catch { }
            try { _comm.Omron?.StopPolling(); } catch { }
            // ★P1-2：无协议连接 1（主窗 frm3）同样停止接收线程，避免关窗泵消息期间继续上报帧。
            try { if (frm3 != null && !frm3.IsDisposed) frm3.RequestStopReceiving(); } catch { }
            // ★修复（回归分析 #4）：连接 2~4 的整窗实例在 FormCommManager 的常驻池里，不在 _comm 的三个单例中；
            //   原实现只停连接 1，关窗泵消息这 2 秒里 2~4 的 FINS/Modbus 仍在轮询。
            //   这里只置停止标志、不 Join（每实例 Join 最多 1 秒，UI 线程不能为 12 条运行时排队空等）。
            //   ★P1-2：该调用现同时覆盖无协议连接 2~4 的 Form3 接收线程。
            try { if (frmCommManager != null && !frmCommManager.IsDisposed) frmCommManager.RequestStopAllLinkPolling(); } catch { }
        }



        #endregion
        #region 显示控件事件与相机重连
        private void cogRecordDisplay1_MouseMove(object sender, MouseEventArgs e)
        {
            //x1 = e.X;
            //y1 = e.Y;

        }




        private void cogRecordDisplay1_Click(object sender, EventArgs e)
        {

            //try
            //{
            //    if (x1 != out_x && y1 != out_y)
            //    {
            //        ICogTransform2D myTranform1 = cogRecordDisplay1.GetTransform(cogRecordDisplay1.Image.SelectedSpaceName, ".");
            //        myTranform1.MapPoint(x1, y1, out out_x, out out_y);
            //        Color c = new Color();
            //        Bitmap bitmap = new Bitmap(cogRecordDisplay1.Image.ToBitmap());
            //        c = bitmap.GetPixel((int)out_x, (int)out_y);
            //        label6.Text = string.Format("X={0},Y={1},R={2},G={3},B={4}", out_x, out_y, c.R, c.G, c.B);
            //        bitmap.Dispose();
            //    }
            //}
            //catch (Exception ex)
            //{ MessageBox.Show(ex.Message); }; 
        }



        private delegate void ltbox2(string sum1, string ok1, string rate1, string sum2, string ok2, string rate2, string sum3, string ok3, string rate3, string sum4, string ok4, string rate4);
        private void SetBox(ListBox lb, string aa, int bb)
        {
            if (lb.InvokeRequired)
                lb.Invoke(new Action<string, int>((x, y) => lb.Items[y] = x), aa, bb);
            else
                lb.Items[bb] = aa;
        }

        private void UpdateJobErrorTable(DataTable table, Dictionary<string, int> d, string cuowu)
        {
            if (d.ContainsKey(cuowu))
            {
                d[cuowu]++;
                try { table.Rows.Clear(); } catch { }
                foreach (string aaa1 in d.Keys)
                    table.Rows.Add(aaa1, d[aaa1].ToString());
            }
            else
            {
                d.Add(cuowu, 1);
                table.Rows.Add(cuowu, "1");
            }
        }

        private void setbox6(string aa, int bb) => SetBox(listBox3, aa, bb);
        private void setbox5(string aa, int bb) => SetBox(listBox1, aa, bb);
        private void setbox7(string aa, int bb) => SetBox(listBox7, aa, bb);
        private void setbox8(string aa, int bb) => SetBox(listBox6, aa, bb);
        private void setbox10(string aa, int bb) => SetBox(listBox14, aa, bb);
        private void setbox11(string aa, int bb) => SetBox(listBox15, aa, bb);
        private void setbox12(string aa, int bb) => SetBox(listBox18, aa, bb);
        private void setbox13(string aa, int bb) => SetBox(listBox17, aa, bb);
        private void setbox14(string aa, int bb) => SetBox(listBox19, aa, bb);
        private void setbox15(string aa, int bb) => SetBox(listBox20, aa, bb);
        private void setbox16(string aa, int bb) => SetBox(listBox21, aa, bb);
        private void setbox17(string aa, int bb) => SetBox(listBox22, aa, bb);
        private void setbox18(string aa, int bb) => SetBox(listBox16, aa, bb);
        private void setbox19(string aa, int bb) => SetBox(listBox23, aa, bb);
        private void setbox20(string aa, int bb) => SetBox(listBox24, aa, bb);
        private void setbox21(string aa, int bb) => SetBox(listBox25, aa, bb);

        private void Form1_MinimumSizeChanged(object sender, EventArgs e)
        {
            // tabControl1.Size.Width = 212;
            // tabControl1.Size.Height= 212;
            timer1.Enabled = true;

        }


        [System.Runtime.InteropServices.DllImportAttribute("user32.dll")]
        public static extern bool FlashWindow(IntPtr handle, bool bInvert);
        private void timer1_Tick(object sender, EventArgs e)
        {
            FlashWindow(this.Handle, true);
        }

        private void Form1_MaximumSizeChanged(object sender, EventArgs e)
        {
            timer1.Enabled = false;
        }

        private void Form1_Move(object sender, EventArgs e)
        {
            //if (Frm2.start == 1)
            //{
            //    Thread.Sleep(10);
            //    this.WindowState = FormWindowState.Maximized;
            //}
        }
        string cameraState = "";
        // ★2026-11-23：离线状态持久快照——cameraState 每次 timer2 tick 都被清空重建，
        //   跨线程读时有时无导致界面"相机N离线"闪烁、看不清。这里由 timer2 每轮重算一次
        //   离线相机列表并发布到 volatile 快照（内容不变则不赋值，避免 UI 无谓重绘），UI 持续显示之。
        private volatile string _camOfflineSnapshot = "";
        volatile bool chonglianzhong = false;   // ★低风险加固：UI 线程(timer2_Tick)读写、Task.Run 后台 finally 复位，跨线程需 volatile 保证可见性
        // ★R2 修复（2026-09-23 第24轮）：bnClose 有界等待在途重连落地的确定性信号（初判有信号=无在途 Task）。
        //   原实现靠 Thread.Sleep 轮询 chonglianzhong，UI 线程完全不泵消息，在途 Task 的 this.Invoke 必挂。
        private readonly System.Threading.ManualResetEventSlim _reconnectSettled = new System.Threading.ManualResetEventSlim(true);
        /// <summary>运行或打开设备后启用，用于断线/热插拔重连。</summary>
        // ★低风险加固：UI 线程写、timer2 的 Task.Run 后台读，改 volatile 保证可见性（与 chonglianzhong 同口径）
        private volatile bool _cameraReconnectEnabled = false;
        // ★2026-11-23：0 台相机时的"发现重连"节流——timer2 每 400ms tick，但无相机时每 3s 才真正枚举一次，
        //   避免 A4 担心的全网 GigE 广播风暴；一旦枚举到设备并连上，此节流自然不再触发。
        private int _lastDiscoveryTick;

        /// <summary>与 bnOpen_Click 相同：chUserDefinedName==camera_name[N] 绑定流程槽位</summary>
        private bool TryResolveCameraSlotByName(string devName, out int slot)
        {
            // ★2026-11-24：与 bnOpen 的 MapToSlots 统一口径（去 \0/Trim + 大小写不敏感），
            //   且取"第一个匹配"（与 MapToSlots 一致）——原精确匹配+取最后一个，在重名/名称漂移时
            //   会与 bnOpen 绑出不同槽位，造成错绑。这里只解析槽位；index 由成功认领空槽位的建链分支提交。
            slot = -1;
            string want = HikCameraEnumerator.Normalize(devName);
            if (want.Length == 0) return false;
            for (int i = 0; i < 12; i++)
            {
                if (string.Equals(want, HikCameraEnumerator.Normalize(camera_name[i]), StringComparison.OrdinalIgnoreCase))
                {
                    slot = i;
                    return true;   // 第一个匹配即返回，与 MapToSlots 的 break 同口径
                }
            }
            return false;
        }

        private bool IsConfiguredCameraName(string devName)
        {
            // ★2026-11-24：与 bnOpen 的 MapToSlots 统一口径（去 \0/Trim + 大小写不敏感），
            //   原精确 == 在相机名大小写/尾随空格漂移时会把本系统相机判成外来设备、重扫不重连。
            string want = HikCameraEnumerator.Normalize(devName);
            if (want.Length == 0) return false;
            for (int i = 0; i < 12; i++)
                if (string.Equals(want, HikCameraEnumerator.Normalize(camera_name[i]), StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>热插拔重连：遍历枚举列表，绑定规则与 bnOpen_Click 一致</summary>
        private bool TryReconnectDeviceLikeBnOpen(MyCamera.MV_CC_DEVICE_INFO devInfo, int deviceArrayIndex, out int slot, out int nRet, out bool nameMatched)
        {
            slot = -1;
            nRet = -1;
            nameMatched = false;
            // ★R1 修复（2026-09-23 第24轮）：按名重扫分支此前不复查中止标志（只有 CheckAndReconnectCamera:7869
            //   和热插拔 ReconnectCameraSlot:448 复查）——timer2_Tick 入口(7771)只在 Task 启动前判一次，
            //   关闭/切型/开机若在 Task 跑到此处之后才置位，本函数仍会 Create+Open 相机成"幽灵相机"，
            //   且 7855 空 catch 吞异常。现复用同款四标志复查，命中即返回不碰硬件。
            if (!_cameraReconnectEnabled || _disposingFlag || _switchingScheme || dakaizhong) return false;
            string devName = "";

            if (devInfo.nTLayerType == MyCamera.MV_GIGE_DEVICE)
            {
                MyCamera.MV_GIGE_DEVICE_INFO gigeInfo = (MyCamera.MV_GIGE_DEVICE_INFO)MyCamera.ByteToStruct(devInfo.SpecialInfo.stGigEInfo, typeof(MyCamera.MV_GIGE_DEVICE_INFO));
                devName = gigeInfo.chUserDefinedName;
                if (!IsConfiguredCameraName(devName)) return false;
                // ★2026-11-24：nameMatched 移到 slot 解析成功之后——原置 true 后若解析失败返回，
                //   外层据 nameMatched 做 i_temp++ 会造成 device1[] 索引错位、后续错绑槽位。
                if (!TryResolveCameraSlotByName(devName, out slot)) return false;
                nameMatched = true;
            }
            else if (devInfo.nTLayerType == MyCamera.MV_USB_DEVICE)
            {
                MyCamera.MV_USB3_DEVICE_INFO usbInfo = (MyCamera.MV_USB3_DEVICE_INFO)MyCamera.ByteToStruct(devInfo.SpecialInfo.stGigEInfo, typeof(MyCamera.MV_USB3_DEVICE_INFO));
                devName = usbInfo.chUserDefinedName;
                if (!IsConfiguredCameraName(devName)) return false;
                // ★2026-11-24：同上，nameMatched 移到 slot 解析成功之后
                if (!TryResolveCameraSlotByName(devName, out slot)) return false;
                nameMatched = true;
            }
            else
            {
                return false;
            }

            // ★第32轮 W3：原先在名字校验之前就把 devInfo 写进共享数组 device1[]，
            //   名称不匹配（网上别人的相机）或槽位解析失败时也照样覆盖——该枚举位的设备信息
            //   就此被外来设备顶掉，后续任何按 device1[i] 建链的路径都可能 CreateDevice 到错的设备。
            //   现在确认是本系统配置的相机之后才落盘。
            device1[deviceArrayIndex] = devInfo;

            if (_cameraCtrl.Cameras[slot] != null) return false;

            lock (_cameraLock)
            {
                if (_cameraCtrl.Cameras[slot] == null)
                    _cameraCtrl.Cameras[slot] = new MyCamera();
                if (_cameraCtrl.Cameras[slot] == null) return false;
                // 只有原本为空且已进入建链的槽位才提交新 index；同名第二台不得覆盖已开槽位。
                _jobs.Myjobs[slot].index = deviceArrayIndex;

                nRet = _cameraCtrl.Cameras[slot].MV_CC_CreateDevice_NET(ref device1[deviceArrayIndex]);
                if (nRet != MyCamera.MV_OK) return false;

                nRet = _cameraCtrl.Cameras[slot].MV_CC_OpenDevice_NET();
                if (nRet != MyCamera.MV_OK)
                {
                    // 打开失败时销毁已创建的设备句柄，防止句柄泄漏
                    try { _cameraCtrl.Cameras[slot].MV_CC_DestroyDevice_NET(); } catch { }
                    return false;
                }

                m_nCanOpenDeviceNum++;
                m_pDeviceInfo[deviceArrayIndex] = device1[deviceArrayIndex];
                m_slotTLayerType[slot] = device1[deviceArrayIndex].nTLayerType;   // ★第26轮建议1：按槽位记传输层

                if (device1[deviceArrayIndex].nTLayerType == MyCamera.MV_GIGE_DEVICE)
                {
                    int nPacketSize = _cameraCtrl.Cameras[slot].MV_CC_GetOptimalPacketSize_NET();
                    if (nPacketSize > 0)
                        _cameraCtrl.Cameras[slot].MV_CC_SetIntValue_NET("GevSCPSPacketSize", (uint)nPacketSize);
                }
                try
                {
                    _cameraCtrl.Cameras[slot].MV_CC_RegisterExceptionCallBack_NET(cbException, (IntPtr)slot);
                    nRet = _cameraCtrl.Cameras[slot].MV_CC_RegisterImageCallBackEx_NET(cbImage, (IntPtr)slot);
                }
                catch
                {
                    nRet = -1;
                }
                if (nRet != MyCamera.MV_OK)
                {
                    _logger.WriteLog("相机" + (slot + 1) + "按名重扫注册回调失败: 0x" + HkRet(nRet) + "，释放句柄等待重扫");
                    Interlocked.Exchange(ref _slotClosing[slot], 1);
                    try
                    {
                        lock (m_BufForSaveImageLock[slot])
                        {
                            try { _cameraCtrl.Cameras[slot].MV_CC_CloseDevice_NET(); } catch { }
                            try { _cameraCtrl.Cameras[slot].MV_CC_DestroyDevice_NET(); } catch { }
                            _cameraCtrl.Cameras[slot] = null;
                        }
                    }
                    finally
                    {
                        Interlocked.Exchange(ref _slotClosing[slot], 0);
                    }
                    return false;
                }
                return true;
            }
        }

        /// <summary>★第26轮#5：按槽位判断相机是否已打开。m_nCanOpenDeviceNum 是累计++的计数，
        /// 既会随反复开/关虚高，也无法表达"只开了相机 3、5"这类稀疏槽位，不能当作"某路是否在线"用。</summary>
        private bool IsCameraSlotOpen(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            return _cameraCtrl.Cameras[slot] != null;
        }

        private int CountOpenedCameras()
        {
            int count = 0;
            // ★第26轮#3：不再按 min(12, JobCount) 截断——相机是按 12 个槽位独立打开的，
            //   打开路数可多于方案流程数，且切换方案瞬间 manager1/JobCount 会短暂为 null/0。
            //   截断使已打开的相机不计数 → 误判"0 台在线"、bnClose 被禁、自动重连不启用。
            //   本方法语义是"当前打开了几台"，只应以句柄存在与否为准。
            for (int i = 0; i < 12; i++)
            {
                if (_cameraCtrl.Cameras[i] == null) continue;
                try
                {
                    if (_cameraCtrl.Cameras[i].MV_CC_IsDeviceConnected_NET())
                        count++;
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("相机" + (i + 1) + " 连接检测异常: " + ex.Message);
                }
            }
            return count;
        }

        /// <summary>启用相机断线及热插拔重连定时器（方案已加载且点击运行后调用）。</summary>
        private void EnableCameraReconnect()
        {
            if (manager1 == null || manager1.JobCount <= 0)
                return;
            _cameraReconnectEnabled = true;
            try
            {
                if (InvokeRequired)
                    BeginInvoke(new Action(() => { if (!IsDisposed && !_disposingFlag) timer2.Enabled = true; }));
                else if (!IsDisposed && !_disposingFlag)
                    timer2.Enabled = true;
            }
            catch { }
        }

        private void SyncCameraParamsAfterConnect(int slot)
        {
            try
            {
                switch (slot)
                {
                    case 0: bnSetParam_Click(null, null); bnGetParam_Click(null, null); break;
                    case 1: bnSetParam2_Click(null, null); bnGetParam2_Click(null, null); break;
                    case 2: bnSetParam3_Click(null, null); bnGetParam3_Click(null, null); break;
                    case 3: bnSetParam4_Click(null, null); bnGetParam4_Click(null, null); break;
                    case 4: bnSetParam5_Click(null, null); bnGetParam5_Click(null, null); break;
                    case 5: bnSetParam6_Click(null, null); bnGetParam6_Click(null, null); break;
                    case 6: bnSetParam7_Click(null, null); bnGetParam7_Click(null, null); break;
                    case 7: bnSetParam8_Click(null, null); bnGetParam8_Click(null, null); break;
                    case 8: bnSetParam9_Click(null, null); bnGetParam9_Click(null, null); break;
                    case 9: bnSetParam10_Click(null, null); bnGetParam10_Click(null, null); break;
                    case 10: bnSetParam11_Click(null, null); bnGetParam11_Click(null, null); break;
                    case 11: bnSetParam12_Click(null, null); bnGetParam12_Click(null, null); break;
                }
            }
            catch { }
        }

        private void ApplyTriggerModeAfterConnect(int slot)
        {
            if (dahua) return;
            ApplyTriggerModeToCameraHardware(slot);
        }

        private void ApplyCameraUiAfterConnect(int slot)
        {
            SyncCameraParamsAfterConnect(slot);
            ApplyTriggerModeAfterConnect(slot);
        }

        private void EnableAllConnectedCameraControls()
        {
            if (CountOpenedCameras() > 0)
            {
                bnOpen.Enabled = false;
                // ★第89轮 P0-1：重连/刷新按钮态时也不能把运行中的“关闭相机”重新点亮
                bnClose.Enabled = !_jobs.yunxing;
            }
        }

        /// <summary>重连成功后刷新在线/使用设备数等 UI（须在 UI 线程调用）。</summary>
        private void RefreshCameraDeviceCountUi()
        {
            try
            {
                m_nCanOpenDeviceNum = CountOpenedCameras();
                // ★B8 修复：不再调用 DeviceListAcq()——它内含 GC.Collect()（全停顿）与全网设备枚举
                //   （数十~数百 ms），本方法是重连收尾在 UI 线程执行的，每次重连成功都会卡一次界面。
                //   设备下拉列表留给用户手动打开相机时枚举；这里只做轻量计数与按钮态刷新。
                tbUseNum.Text = m_nCanOpenDeviceNum.ToString("d");
                EnableAllConnectedCameraControls();
                // ★B8：同步各路"开始/停止采集"按钮态，避免重连恢复采流后 UI 仍显示"开始采集"，
                //   用户误点触发 StartGrabFor 对已采集相机重复 StartGrabbing（已知误清标志缺陷）。
                int _jc = (manager1 != null) ? manager1.JobCount : 0;
                for (int _gi = 0; _gi < 12 && _gi < _jc; _gi++)
                {
                    try
                    {
                        if (_cameraCtrl.Cameras[_gi] != null && IsCameraGrabbing(_gi))
                            SetStartGrabButtonState(_gi, false);
                    }
                    catch { }
                }
            }
            catch { }
        }

        /// <summary>
        /// ★ 2026-09-13：触发回帧超时恢复（详见 TriggerFrameTimeoutMs 字段注释）。
        /// 针对「软触发命令返回成功、相机却一直不回帧，且 IsDeviceConnected 仍为 true 因而不会触发设备级重连」
        /// 这一盲区：pending 占满(容量 3)后将持续拒绝该路新触发。
        /// 约束：
        ///   ① 不能删除旧记录继续触发（会重新引入「记录-图像」配对错位），必须整条链路归零；
        ///   ② 恢复期间必须禁止该路新触发（_triggerRecovering 同时被触发路径检查），
        ///      否则新登记成功的记录会被本流程的 Clear 清掉，再次破坏配对；
        ///   ③ 停采必须确认成功后才清记录；重建失败要保留状态下轮重试（独立于 pending/在线状态）。
        /// </summary>
        private void RecoverStaleTriggers()
        {
            for (int i = 0; i < 12; i++)
            {
                if (_switchingScheme || _disposingFlag) return;
                // ★第89轮 P0-3：人工停采（单路或全局停止）期间绝不允许看门狗自动重建重新开流；
                //   停采时 pending 已由 StopGrabFor/全局停止清掉，这里兜底清恢复标志。
                if (System.Threading.Volatile.Read(ref _manualGrabStopped[i]) != 0
                    || !_jobs.yunxing || _jobs.Myjobs[i] == null || _jobs.Myjobs[i].yun == 0)
                {
                    if (System.Threading.Volatile.Read(ref _grabRecoveryPending[i]) != 0)
                        System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 0);
                    try { _jobs.ClearCommTriggerPending(i); } catch { }
                    continue;
                }
                // ★第89轮 P0-3：未在采集且非“自动恢复未完成”状态时，不做触发超时/连续停摆自动重建
                //   （手动单路停采、停止运行后相机已停流，不能靠看门狗自己开回来）。
                if (System.Threading.Volatile.Read(ref _grabRecoveryPending[i]) == 0 && !IsCameraGrabbing(i))
                    continue;
                // ★B7 修复：连续运行(相机自由跑帧)回帧看门狗——触发模式已有 pending 超时看门狗，但"连续运行"
                //   模式没有任何 pending 记录：取流静默停摆(帧不再回调)时无任何检测，且 IsDeviceConnected 仍为
                //   true 时设备级重连也不触发（与 TriggerFrameTimeoutMs 注释所述盲区同源）。
                //   判据：软件认为在采集(IsCameraGrabbing=true) + 该槽启用(yun=1) + 模式为"连续运行"
                //         + 相机在线 + 非恢复中 + SDK 未报断连 + 帧计数 ContFrameStallTimeoutMs 内无增长 → 重建取流。
                if (_jobs.Myjobs[i] != null && _jobs.Myjobs[i].yun == 1 && NormalizeTriggerMode(_jobs.Myjobs[i].triggerMode) == "连续运行"
                    && IsCameraGrabbing(i)
                    && System.Threading.Volatile.Read(ref _grabRecoveryPending[i]) == 0
                    && System.Threading.Volatile.Read(ref _cameraSdkFault[i]) == 0
                    && _cameraCtrl.Cameras[i] != null)
                {
                    int _cfNow = System.Threading.Volatile.Read(ref m_nFrames[i]);
                    int _tickNow = Environment.TickCount;
                    int _cfLast = System.Threading.Volatile.Read(ref _contFrameLast[i]);
                    if (_cfNow != _cfLast)
                    {
                        // 有新帧：刷新基线
                        System.Threading.Volatile.Write(ref _contFrameLast[i], _cfNow);
                        System.Threading.Volatile.Write(ref _contFrameLastMs[i], _tickNow);
                    }
                    else
                    {
                        int _cfLastMs = System.Threading.Volatile.Read(ref _contFrameLastMs[i]);
                        int _effContStallMs = EffectiveContFrameStallTimeoutMs;
                        if (System.Threading.Volatile.Read(ref _contFrameBaselineSet[i]) != 0
                            && (uint)(_tickNow - _cfLastMs) > (uint)_effContStallMs)
                        {
                            if (System.Threading.Interlocked.CompareExchange(ref _triggerRecovering[i], 1, 0) == 0)
                            {
                                try
                                {
                                    _logger.WriteLog("相机" + (i + 1) + " 连续运行 " + (_effContStallMs / 1000) + " 秒无新帧，判定取流停摆：停采重建取流");
                                    System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 1);
                                    RebuildGrabFor(i, "连续停摆");
                                    // 重置基线，避免下一轮立即重复触发（重建失败则由 _grabRecoveryPending 接力重试）
                                    System.Threading.Volatile.Write(ref _contFrameLast[i], System.Threading.Volatile.Read(ref m_nFrames[i]));
                                    System.Threading.Volatile.Write(ref _contFrameLastMs[i], Environment.TickCount);
                                }
                                finally
                                {
                                    System.Threading.Volatile.Write(ref _triggerRecovering[i], 0);
                                }
                            }
                            continue;
                        }
                    }
                }
                // ★ 优先重试「上次恢复未完成」的相机：不依赖 pending（已被清空），也独立于设备在线状态。
                if (System.Threading.Volatile.Read(ref _grabRecoveryPending[i]) != 0)
                {
                    // ★第26轮建议4：本分支原先既不判空也不加 try——
                    //   ① 槽位设备已不在位时重建必然失败，恢复标志再无人清零，该路从此永久拒绝新触发；
                    //      按"首次"分支同构清干净待回帧记录并复位标志。
                    //   ② 任何未捕获异常会顺着 for 上抛（外层只有整方法级 try），中断本轮其余各路的恢复扫描。
                    if (_cameraCtrl.Cameras[i] == null)
                    {
                        _jobs.ClearCommTriggerPending(i);
                        System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 0);
                        _logger.WriteLog("相机" + (i + 1) + " 恢复重试：设备已不在位，清除待回帧记录与恢复标志");
                        continue;
                    }
                    if (System.Threading.Interlocked.CompareExchange(ref _triggerRecovering[i], 1, 0) == 0)
                    {
                        try { RebuildGrabFor(i, "重试"); }
                        catch (Exception ex) { _logger.WriteLog("相机" + (i + 1) + " 恢复重试异常: " + ex.Message); }
                        finally { System.Threading.Volatile.Write(ref _triggerRecovering[i], 0); }
                    }
                    continue;
                }
                double age = _jobs.OldestPendingTriggerAgeMs(i);
                if (age < 0 || age < EffectiveTriggerFrameTimeoutMs) continue;
                if (System.Threading.Interlocked.CompareExchange(ref _triggerRecovering[i], 1, 0) != 0) continue;
                try
                {
                    if (_cameraCtrl.Cameras[i] == null)
                    {
                        _jobs.ClearCommTriggerPending(i);
                        continue;
                    }
                    _logger.WriteLog("相机" + (i + 1) + " 触发后 " + (int)age + "ms 未回帧（且未触发设备重连），判定采集异常：禁止新触发 -> 停采 -> 清记录 -> 重建取流");
                    System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 1);  // 先标记：恢复未完成(同时用于禁止新触发)
                    RebuildGrabFor(i, "首次");
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("相机" + (i + 1) + " 触发回帧超时恢复异常: " + ex.Message);
                }
                finally
                {
                    System.Threading.Volatile.Write(ref _triggerRecovering[i], 0);
                }
            }
        }

        /// <summary>停采并确认成功 → 排空在途回调 → 清 pending → 重建取流；成功才清除"恢复未完成"标志。</summary>
        private void RebuildGrabFor(int i, string phase)
        {
            // ★ 2026-09-13：仅当仍处于采集态时才停采。若上一轮已停采成功、只是重建失败，
            //   此处对"已停止"的设备重复调 StopGrabbing 的返回行为不确定，可能被误判为停采失败，
            //   从而永远卡在重试前。用 IsCameraGrabbing 判断后，已停则直接进入重建。
            if (IsCameraGrabbing(i))
            {
                int stopRet = -1;
                // ★第89轮 P0-3：重建前停流也必须持 _cameraLock，与关闭/重连/手动停采的 SDK 调用串行化。
                lock (_cameraLock)
                {
                    var rebuildCam = _cameraCtrl.Cameras[i];
                    if (rebuildCam != null)
                    {
                        try { stopRet = rebuildCam.MV_CC_StopGrabbing_NET(); } catch { stopRet = -1; }
                    }
                }
                if (stopRet != MyCamera.MV_OK)
                {
                    // ★ 2026-09-13：停采失败时绝不能改软件采集标志（IsCameraGrabbing 读的是软件布尔值）。
                    //   否则下一轮会误判"已停止"而跳过停采、直接清记录并重建 —— 而此时设备可能仍在采集，
                    //   会留下「帧在路上、记录已删」的错配。保留原状态，下轮继续确认停采。
                    _logger.WriteLog("相机" + (i + 1) + " 触发回帧恢复(" + phase + ")：停止采集失败 " + stopRet + "，保留待回帧记录与采集状态，下轮重试");
                    return;
                }
                SetCameraGrabbing(i, false);
                // 排空在途回调：StopGrabbing 返回后，仍在途的回调可能稍后才结束，短暂等待避免旧帧迟到污染新记录
                try { System.Threading.Thread.Sleep(100); } catch { }
            }
            _jobs.ClearCommTriggerPending(i);   // 此时该路新触发已被 _grabRecoveryPending 挡住，不会误清新记录
            int nRet;
            bool ok;
            try { ok = PrepareCameraGrab(i, out nRet); }
            catch (Exception ex) { ok = false; nRet = -1; _logger.WriteLog("相机" + (i + 1) + " 重建取流异常: " + ex.Message); }
            if (ok)
            {
                System.Threading.Volatile.Write(ref _grabRecoveryPending[i], 0);
                _logger.WriteLog("相机" + (i + 1) + " 触发回帧恢复(" + phase + ")完成：已重建取流");
            }
            else
            {
                _logger.WriteLog("相机" + (i + 1) + " 触发回帧恢复(" + phase + ")：重建取流失败 " + nRet + "，保留状态下轮重试");
            }
        }

        private void timer2_Tick(object sender, EventArgs e)
        {
            // 在UI线程判断并发标志，避免Task.Run内非原子check-then-set导致重连任务重叠
            if (!_cameraReconnectEnabled || manager1 == null)
                return;
            if (dakaizhong || chonglianzhong)
                return;
            chonglianzhong = true;
            _reconnectSettled.Reset();   // ★R2：标记"有重连在途"，bnClose 据此有界等待
            Task.Run(() =>
            {
                try
                {
                    // ★ 触发回帧超时恢复（命令成功但不回帧、又未触发设备重连时的兜底）
                    try { RecoverStaleTriggers(); } catch (Exception exT) { _logger.WriteLog("触发回帧超时恢复异常: " + exT.Message); }
                    cameraState = "";
                    int nRet = 1;
                    bool reconnectedThisTick = false;
                    try
                    {
                        if (manager1.JobCount > 0)
                        {
                                // 先检查是否有尚未打开的相机（_cameraCtrl.Cameras[i] == null）
                                bool hasNullCamera = false;
                                for (int _checkNull = 0; _checkNull < 12 && _checkNull < manager1.JobCount; _checkNull++)
                                {
                                    if (_cameraCtrl.Cameras[_checkNull] == null)
                                    {
                                        hasNullCamera = true;
                                        break;
                                    }
                                }
                                if (hasNullCamera)
                                {
                                    // ★2026-11-23 发现节流：0 台相机时 timer2 每 400ms tick 会触发全网枚举，
                                    //   这里限制"有槽位为空"的发现枚举最快 3s 一次（有相机在线时通常 hasNullCamera=false，不受影响）。
                                    int discNow = Environment.TickCount;
                                    if ((uint)(discNow - _lastDiscoveryTick) < 3000u)
                                        return;   // finally 会复位 chonglianzhong；下次 tick 再试
                                    _lastDiscoveryTick = discNow;
                                    // 只在有未打开的相机时才重新枚举，避免不必要的性能开销
                                    MyCamera.MV_CC_DEVICE_INFO_LIST reconnectList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
                                    int enumRet = MyCamera.MV_CC_EnumDevices_NET(MyCamera.MV_GIGE_DEVICE | MyCamera.MV_USB_DEVICE, ref reconnectList);
                                    if (enumRet == 0 && reconnectList.nDeviceNum > 0)
                                    {
                                        m_nDevNum = (int)reconnectList.nDeviceNum;
                                        int i_temp = 0;
                                        for (int j = 0; j < reconnectList.nDeviceNum; j++)
                                        {
                                            try
                                            {
                                                // ★R1 修复：逐台再查一次中止标志——关闭/切型落在枚举循环中间时，
                                                //   后续设备一并放弃（TryReconnectDeviceLikeBnOpen 内另有同判据兜底）
                                                if (!_cameraReconnectEnabled || _disposingFlag || _switchingScheme || dakaizhong)
                                                {
                                                    _logger.WriteLog("按名重扫中止：关闭/切型/开机进行中（枚举第 " + j + " 台时命中中止标志）");
                                                    return;
                                                }
                                                MyCamera.MV_CC_DEVICE_INFO devInfo = (MyCamera.MV_CC_DEVICE_INFO)Marshal.PtrToStructure(reconnectList.pDeviceInfo[j], typeof(MyCamera.MV_CC_DEVICE_INFO));
                                                bool nameMatched;
                                                int boundSlot;
                                                if (TryReconnectDeviceLikeBnOpen(devInfo, i_temp, out boundSlot, out nRet, out nameMatched))
                                                {
                                                    int capturedSlot = boundSlot;
                                                    this.Invoke(new Action(() => ApplyCameraUiAfterConnect(capturedSlot)));
                                                    // ★第91轮 P0：单独识别“运行中但该路被人工停采”——重连只恢复句柄，不开流，
                                                    //   日志明确标注“保持人工停采，未开流”，不得再假报“重连成功”。
                                                    bool keepManualStopped = _jobs.yunxing
                                                        && System.Threading.Volatile.Read(ref _manualGrabStopped[capturedSlot]) != 0;
                                                    if (_jobs.yunxing && !keepManualStopped)
                                                    {
                                                        _jobs.Myjobs[capturedSlot].yun = 1;
                                                        int grabRet;
                                                        // ★B2 修复：原实现丢弃 PrepareCameraGrab 返回值——GigE 回归后
                                                        //   StartGrabbing/PayloadSize 失败时该槽"已连接但不采集"永久僵死
                                                        //   （下一轮 IsDeviceConnected 直接 return，再无重试路径），软触发恒被拒。
                                                        //   失败则回滚 yun 并完整销毁置 null，交给下一轮按名重扫（可自愈）。
                                                        MyCamera attemptedCamera = null;
                                                        if (!PrepareCameraGrab(capturedSlot, out grabRet, out attemptedCamera))
                                                        {
                                                            _jobs.Myjobs[capturedSlot].yun = 0;
                                                            // ★P0-2：统一走失败收口——置 _slotClosing、停流→等回调→Close/Destroy→
                                                            //   锁内置 null、清 pending、复位传输层缓存。原内联实现漏掉这些，
                                                            //   会在 Destroy 与在途像素转换之间留下崩溃窗口，并让旧触发记录配到重连后的第一帧。
                                                            ReleaseFailedCameraSlot(capturedSlot, grabRet, "重连后启动取流", attemptedCamera);
                                                            cameraState += "相机" + (capturedSlot + 1) + "重连后启动取流失败，等待下一轮重连\r\n";
                                                        }
                                                        else
                                                        {
                                                            // ★B8 修复：重连恢复采流后同步"开始/停止采集"按钮态，
                                                            //   否则 UI 仍显示"开始采集"，用户再点会触发 StartGrabFor 已知误清标志缺陷。
                                                            try { this.Invoke(new Action(() => { try { SetStartGrabButtonState(capturedSlot, false); } catch { } })); } catch { }
                                                        }
                                                    }
                                                    cameraState += "相机" + (capturedSlot + 1) + "已重连\r\n";
                                                    if (keepManualStopped)
                                                        _logger.WriteLog("相机" + (capturedSlot + 1) + "已重连（保持人工停采，未开流），deviceIndex=" + i_temp);
                                                    else
                                                        _logger.WriteLog("相机" + (capturedSlot + 1) + "重连成功，deviceIndex=" + i_temp);
                                                    reconnectedThisTick = true;
                                                }
                                                if (nameMatched)
                                                    i_temp++;
                                            }
                                            // ★低风险加固：原为裸 catch{}，设备枚举/匹配/重建取流抛异常时
                                            //   静默跳过，现场只见"相机没连上"却查不到原因。与旁支
                                            //   CheckAndReconnectCamera 的口径一致，补记异常日志。
                                            catch (Exception exDevice)
                                            {
                                                _logger.WriteLog("按名重扫第 " + j + " 台重连异常: " + exDevice.Message);
                                            }
                                        }
                                    }
                                }

                                                                for (int _ci = 0; _ci < 12 && _ci < manager1.JobCount; _ci++)
                                    CheckAndReconnectCamera(_ci);

                                // 原 12 路复制粘贴的重连逻辑统一抽取为下方局部函数；顺手修复历史不一致：
                                // 原相机4/8/9/10/11/12 失败字符串缺 "\r\n"、相机8/9 缺"断线开始重连/重连失败"日志，现已统一为规范格式。
                                void CheckAndReconnectCamera(int slot)
                                {
                                    // ★B1 修复：每路执行前复查中止标志——本 Task 可能在关闭/切型/开机中才跑到这里，
                                    //   原实现只在 timer2_Tick 入口判一次，Task 体内不再复查。
                                    if (!_cameraReconnectEnabled || _disposingFlag || _switchingScheme || dakaizhong) return;
                                    // ★B3 修复：per-slot 异常隔离——原实现任一路抛异常会中断本轮其余路，
                                    //   且被外层空 catch 吞掉（无日志）。包一层保证单路异常只影响该路。
                                    try { CheckAndReconnectCameraCore(slot); }
                                    catch (Exception exSlot)
                                    {
                                        try { _logger.WriteLog("相机" + (slot + 1) + "重连处理异常(不影响其它路): " + exSlot.Message); } catch { }
                                    }
                                }
                                void CheckAndReconnectCameraCore(int slot)
                                {
                                    var job = _jobs.Myjobs[slot];
                                    if (_cameraCtrl.Cameras[slot] == null)
                                    {
                                        cameraState += "相机" + (slot + 1) + "不在线\r\n";
                                        return;
                                    }
                                    if (_cameraCtrl.Cameras[slot].MV_CC_IsDeviceConnected_NET())
                                    {
                                        // ★B7：SDK 异常回调报过"设备断连"的槽，即使 IsDeviceConnected 仍报 true 也按断线处理
                                        //   （回调是权威信号；否则该路会因判据失真静默停摆，且 RecoverStaleTriggers 也不覆盖连续模式）。
                                        if (System.Threading.Volatile.Read(ref _cameraSdkFault[slot]) == 1)
                                        {
                                            System.Threading.Volatile.Write(ref _cameraSdkFault[slot], 0);
                                            _logger.WriteLog("相机" + (slot + 1) + " SDK 断连标志置位（IsDeviceConnected 仍为 true），强制走重连流程");
                                        }
                                        else
                                        {
                                            cameraState += "\r\n";
                                            return;
                                        }
                                    }
                                    string camName = "相机" + (slot + 1);
                                    _logger.WriteLog(camName + "断线，开始重连...");
                                    if (!ReconnectCameraSlot(slot, job.index, out nRet))
                                    {
                                        _logger.WriteLog(camName + "重连失败: 0x" + HkRet(nRet));
                                        cameraState += "0x" + HkRet(nRet) + camName + "断线\r\n";
                                    }
                                    else
                                    {
                                        // ★第91轮 P0：人工停采路重连只恢复句柄、不开流，日志明确说明。
                                        bool keepManualStopped = _jobs.yunxing
                                            && System.Threading.Volatile.Read(ref _manualGrabStopped[slot]) != 0;
                                        if (keepManualStopped)
                                            _logger.WriteLog(camName + "已重连（保持人工停采，未开流）");
                                        else
                                            _logger.WriteLog(camName + "重连成功");
                                        reconnectedThisTick = true;
                                        job.state = camName + "断线\r\n";
                                        this.Invoke(new Action(() => ApplyCameraUiAfterConnect(slot)));
                                        if (_jobs.yunxing && !keepManualStopped)
                                        {
                                            job.yun = 1;
                                            int grabRet;
                                            // ★B2 修复（与 capturedSlot 分支同）：启动取流失败则回滚 yun 并销毁置 null，交给按名重扫自愈
                                            MyCamera attemptedCamera = null;
                                            if (!PrepareCameraGrab(slot, out grabRet, out attemptedCamera))
                                            {
                                                job.yun = 0;
                                                // ★P0-2：同 capturedSlot 分支，统一走 ReleaseFailedCameraSlot，禁止再内联拆解。
                                                ReleaseFailedCameraSlot(slot, grabRet, "重连后启动取流", attemptedCamera);
                                                cameraState += "相机" + (slot + 1) + "重连后启动取流失败，等待下一轮重连\r\n";
                                            }
                                            else
                                            {
                                                // ★B8 修复：重连恢复采流后同步"开始/停止采集"按钮态，
                                                //   否则 UI 仍显示"开始采集"，用户再点会触发 StartGrabFor 已知误清标志缺陷。
                                                try { this.Invoke(new Action(() => { try { SetStartGrabButtonState(slot, false); } catch { } })); } catch { }
                                            }
                                        }
                                        job.state = "";
                                    }
                                }
                        }
                        }
                    catch (Exception exTick)
                    {
                        // ★B3 修复：原空 catch——本轮重连异常被完全吞掉，无任何日志可查
                        try { _logger.WriteLog("自动重连本轮异常: " + exTick.Message); } catch { }
                    }

                    // ★2026-11-23：发布稳定的"离线相机"快照给 UI（替代闪烁的 cameraState）。
                    //   判据修正：该路在方案流程内(block 已绑定，即 ci < JobCount)但句柄为空 → 离线。
                    //   原用 yun==1 作判据是错的——取流失败后 ReleaseFailedCameraSlot 把 yun 置 0，
                    //   于是"已启动但掉线"的相机反而被判成"没启动"而不显示（现场相机2正是此况：
                    //   JobCount=2、相机2 block=OK，但取流失败句柄置 null → 应显示离线）。
                    //   内容不变则不重新赋值，UI 显示稳定不闪。
                    try
                    {
                        int jc = (manager1 != null) ? manager1.JobCount : 0;
                        System.Text.StringBuilder off = new System.Text.StringBuilder();
                        for (int ci = 0; ci < 12 && ci < jc; ci++)
                        {
                            // ★第91轮 P0：与 UI 线程口径一致——运行稳定后 yun==0 或未取流也显示离线/未采。
                            bool notGrabbingInRun = System.Threading.Volatile.Read(ref _startFlowRunning) == 0
                                && _jobs != null && _jobs.yunxing && _jobs.Myjobs != null && ci < _jobs.Myjobs.Length
                                && _jobs.Myjobs[ci] != null
                                && (_jobs.Myjobs[ci].yun == 0 || !IsCameraGrabbing(ci));
                            if (_cameraCtrl.Cameras[ci] == null
                                || System.Threading.Volatile.Read(ref _cameraSdkFault[ci]) == 1
                                || notGrabbingInRun)
                            {
                                if (off.Length > 0) off.Append("  ");
                                off.Append("相机").Append(ci + 1).Append("离线");
                            }
                        }
                        string offlineText = off.ToString();
                        if (_camOfflineSnapshot != offlineText) _camOfflineSnapshot = offlineText;
                    }
                    catch { }

                    if (!cameraState.Contains("相"))
                        cameraState = "";
                    if (reconnectedThisTick)
                    {
                        try { this.Invoke(new Action(() => { RefreshCameraDeviceCountUi(); display(); })); } catch { }
                    }
                }
                finally
                {
                    chonglianzhong = false;
                    _reconnectSettled.Set();   // ★R2：本轮重连彻底落地，放行 bnClose 的有界等待
                }
            });
            if (day1 != DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture))
            {
                day1 = DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
                // ★第90轮 P1-3：跨日目录变更，清空存图目录索引，新目录首次写入时惰性重扫。
                _saveDirIndex.Clear();
                _jobs.myjob1.fileng = new FileInfo(_jobs.myjob1.pathhead_ng + day1 + "\\");
                _jobs.myjob2.fileng = new FileInfo(_jobs.myjob2.pathhead_ng + day1 + "\\");
                _jobs.myjob1.fileok = new FileInfo(_jobs.myjob1.pathhead_ok + day1 + "\\");
                _jobs.myjob2.fileok = new FileInfo(_jobs.myjob2.pathhead_ok + day1 + "\\");
                _jobs.myjob3.fileng = new FileInfo(_jobs.myjob3.pathhead_ng + day1 + "\\");
                _jobs.myjob4.fileng = new FileInfo(_jobs.myjob4.pathhead_ng + day1 + "\\");
                _jobs.myjob3.fileok = new FileInfo(_jobs.myjob3.pathhead_ok + day1 + "\\");
                _jobs.myjob4.fileok = new FileInfo(_jobs.myjob4.pathhead_ok + day1 + "\\");
                info1ok = new DirectoryInfo(_jobs.myjob1.pathhead_ok + day1 + "\\");
                info1ng = new DirectoryInfo(_jobs.myjob1.pathhead_ng + day1 + "\\");
                info2ok = new DirectoryInfo(_jobs.myjob2.pathhead_ok + day1 + "\\");
                info2ng = new DirectoryInfo(_jobs.myjob2.pathhead_ng + day1 + "\\");
                info3ok = new DirectoryInfo(_jobs.myjob3.pathhead_ok + day1 + "\\");
                info3ng = new DirectoryInfo(_jobs.myjob3.pathhead_ng + day1 + "\\");
                info4ok = new DirectoryInfo(_jobs.myjob4.pathhead_ok + day1 + "\\");
                info4ng = new DirectoryInfo(_jobs.myjob4.pathhead_ng + day1 + "\\");
                _jobs.myjob5.fileng = new FileInfo(_jobs.myjob5.pathhead_ng + day1 + "\\");
                _jobs.myjob6.fileng = new FileInfo(_jobs.myjob6.pathhead_ng + day1 + "\\");
                _jobs.myjob5.fileok = new FileInfo(_jobs.myjob5.pathhead_ok + day1 + "\\");
                _jobs.myjob6.fileok = new FileInfo(_jobs.myjob6.pathhead_ok + day1 + "\\");
                _jobs.myjob7.fileng = new FileInfo(_jobs.myjob7.pathhead_ng + day1 + "\\");
                _jobs.myjob8.fileng = new FileInfo(_jobs.myjob8.pathhead_ng + day1 + "\\");
                _jobs.myjob7.fileok = new FileInfo(_jobs.myjob7.pathhead_ok + day1 + "\\");
                _jobs.myjob8.fileok = new FileInfo(_jobs.myjob8.pathhead_ok + day1 + "\\");
                info5ok = new DirectoryInfo(_jobs.myjob5.pathhead_ok + day1 + "\\");
                info5ng = new DirectoryInfo(_jobs.myjob5.pathhead_ng + day1 + "\\");
                info6ok = new DirectoryInfo(_jobs.myjob6.pathhead_ok + day1 + "\\");
                info6ng = new DirectoryInfo(_jobs.myjob6.pathhead_ng + day1 + "\\");
                info7ok = new DirectoryInfo(_jobs.myjob7.pathhead_ok + day1 + "\\");
                info7ng = new DirectoryInfo(_jobs.myjob7.pathhead_ng + day1 + "\\");
                info8ok = new DirectoryInfo(_jobs.myjob8.pathhead_ok + day1 + "\\");
                info8ng = new DirectoryInfo(_jobs.myjob8.pathhead_ng + day1 + "\\");
                info9ok = new DirectoryInfo(_jobs.myjob9.pathhead_ok + day1 + "\\");
                info9ng = new DirectoryInfo(_jobs.myjob9.pathhead_ng + day1 + "\\");
                info10ok = new DirectoryInfo(_jobs.myjob10.pathhead_ok + day1 + "\\");
                info10ng = new DirectoryInfo(_jobs.myjob10.pathhead_ng + day1 + "\\");
                info11ok = new DirectoryInfo(_jobs.myjob11.pathhead_ok + day1 + "\\");
                info11ng = new DirectoryInfo(_jobs.myjob11.pathhead_ng + day1 + "\\");
                info12ok = new DirectoryInfo(_jobs.myjob12.pathhead_ok + day1 + "\\");
                info12ng = new DirectoryInfo(_jobs.myjob12.pathhead_ng + day1 + "\\");
                Task.Run(() =>
                {
                    daoqi_jiankong();
                });

            }
            if (this.WindowState == FormWindowState.Minimized)
            {

                timer1.Enabled = true;
            }
            else
                timer1.Enabled = false;
            // });
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            button11.Enabled = true;
            _jobs.myjob1.trriger = 0;
        }

        private void timer3_Tick(object sender, EventArgs e)
        {
            if (button11.Enabled == true)
                timecount++;
            if (timecount >= 3)
            {
                button11.Enabled = false;
                timecount = 0;
            }
        }


        private void timer4_Tick(object sender, EventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                label3.Text = DateTime.Now.ToLongTimeString().ToString();
            }));
        }

        private void timer5_Tick(object sender, EventArgs e)
        {
            int now = 0;
            int forword = _jobs.myjob1.sum;
            // Thread.Sleep(10000);
            now = _jobs.myjob1.sum;
            this.Invoke(new Action(() =>
            {
            }));
        }
        Form3 frm3;
        Form5 frm5;
        FormMySQL frmMySQL;   // MySQL 数据库查询窗体
        FormMES frmMES;       // MES 通讯窗体（Apifox 式 HTTP 接口调试等）
        private readonly CommunicationService _comm = AppHost.Services.Resolve<CommunicationService>();

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // ★第26轮#2/#4：改为统一入口（持 _cameraLock 下发 + 未授权回滚 UI + 模式变化清待处理记录）
            ApplyTriggerModeSelection(0, comboBox1);
        }
        private void RecvInfo(string str)
        {
            textBox1.Text = str;
        }
        #endregion
        #region 通讯触发与切型
        // 无协议（串口/TCP）触发协议号：与 FINS=1/ModbusTCP=2/ModbusRTU=3 配对，唯一定位“发出触发的那条无协议连接”
        private const int NoProtoProto = 4;

        /// <summary>★第76轮：该路是否属于当前方案的主界面有效流程。
        /// 流程数=3 时，相机4~12 的通讯配置即使收到值也一律视为无效：不比较、不触发、不写失败/未绑定日志。
        /// manager 可用时以 JobCount 为准；manager 暂不可用时回退该路 en，避免误放行已停用槽位。</summary>
        private bool IsActiveWorkflowCamera(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            try
            {
                if (manager1 != null)
                {
                    int jobCount = manager1.JobCount;
                    if (jobCount > 0) return slot < jobCount;
                }
            }
            catch { }
            try
            {
                var job = _jobs == null || _jobs.Myjobs == null ? null : _jobs.Myjobs[slot];
                return job != null && job.en == 1;
            }
            catch { return false; }
        }

        private void DataChange(object sender, Form3.SelectionChangedEventArgs e)
        {
            // ★第76轮：触发字符必须取自“收到本帧的那条无协议连接”。
            //   连接1兼容原全局 myjob.triggerZifu；连接2~4 读各自 Form3 的快照，禁止回退连接1，
            //   否则子连接界面上的字符配置不生效，还会出现“配的是 A，按连接1的 B 触发”。
            Form3 sourceForm = sender as Form3;
            if (sourceForm == null && e.LinkId <= 1) sourceForm = frm3;
            Func<int, string> resolveTriggerZifu = delegate(int slot)
            {
                if (!IsActiveWorkflowCamera(slot)) return null;
                string linkValue;
                if (sourceForm != null && sourceForm.TryGetPhotoTriggerZifu(slot, out linkValue))
                    return linkValue;
                if (e.LinkId > 1)
                    return null; // 子连接配置不可用：本路不触发，绝不回退连接1
                return _jobs.Myjobs[slot].triggerZifu ?? "";
            };
            // ★修复（回审缺陷3）：无协议连接 2~4 的“切方案”事件（e.SchemePath 非空）——
            //   按来源连接路由切型。原实现由子窗直接改写连接 1 主窗的 lujing/zifu、再由 timer10 轮询处理，
            //   多条无协议连接同刻命中不同方案会互相覆盖、且丢失来源连接号。
            if (!string.IsNullOrEmpty(e.SchemePath))
            {
                RouteNoProtoSchemeSwitch(e.SchemePath, e.LinkId);
                return;
            }
            // ★G6 修复（2026-09-23）：本事件由 Form3 串口/TCP 接收线程发出，原首行裸写 textBox1.Text——
            //   Debug 版必抛"线程间操作无效"并把异常打回接收线程（该连接接收中断），Release 版与 UI 竞写。
            SafeBeginInvoke(new Action(() => { textBox1.Text = e.Selection; }));
            // 阶段：无协议连接 2~4 触发经主窗宿主转发，事件内已通过 e.LinkId 携带“原始来源链路号”，
            // 记录到相机使检测结果能回到发出触发的那条无协议连接（修复结果串到连接 1）。
            int nopSrcLink = e.LinkId;
            for (int slot = 0; slot < 12; slot++)
            {
                if (IsActiveWorkflowCamera(slot))
                    _jobs.StageContinuousParameter(slot, "jieshou", e.Selection);
            }
            // ★第72轮：相机不存在/未打开的路直接跳过（不发起触发、不打日志）——现场只装了部分相机时，
            //   3~12 路留空（留空=任意字符）会在每个字符上触发并各报一条失败，纯噪音。
            string triggerZifu0 = resolveTriggerZifu(0);
            if (_cameraCtrl.Cameras[0] != null && triggerZifu0 != null && (triggerZifu0.Length == 0 || e.Selection == triggerZifu0))
                {
                    _jobs.myjob1.jieshouZifu = triggerZifu0;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(0, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(1, nRet);
                }
            }
            string triggerZifu1 = resolveTriggerZifu(1);
            if (_cameraCtrl.Cameras[1] != null && triggerZifu1 != null && (triggerZifu1.Length == 0 || e.Selection == triggerZifu1))
                {
                    _jobs.myjob2.jieshouZifu = triggerZifu1;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(1, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(2, nRet);
                }
            }
            string triggerZifu2 = resolveTriggerZifu(2);
            if (_cameraCtrl.Cameras[2] != null && triggerZifu2 != null && (triggerZifu2.Length == 0 || e.Selection == triggerZifu2))
                {
                    _jobs.myjob3.jieshouZifu = triggerZifu2;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(2, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(3, nRet);
                }
            }
            string triggerZifu3 = resolveTriggerZifu(3);
            if (_cameraCtrl.Cameras[3] != null && triggerZifu3 != null && (triggerZifu3.Length == 0 || e.Selection == triggerZifu3))
                {
                    _jobs.myjob4.jieshouZifu = triggerZifu3;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(3, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(4, nRet);
                }
            }
            string triggerZifu4 = resolveTriggerZifu(4);
            if (_cameraCtrl.Cameras[4] != null && triggerZifu4 != null && (triggerZifu4.Length == 0 || e.Selection == triggerZifu4))
                {
                    _jobs.myjob5.jieshouZifu = triggerZifu4;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(4, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(5, nRet);
                }
            }
            string triggerZifu5 = resolveTriggerZifu(5);
            if (_cameraCtrl.Cameras[5] != null && triggerZifu5 != null && (triggerZifu5.Length == 0 || e.Selection == triggerZifu5))
                {
                    _jobs.myjob6.jieshouZifu = triggerZifu5;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(5, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(6, nRet);
                }
            }
            string triggerZifu6 = resolveTriggerZifu(6);
            if (_cameraCtrl.Cameras[6] != null && triggerZifu6 != null && (triggerZifu6.Length == 0 || e.Selection == triggerZifu6))
                {
                    _jobs.myjob7.jieshouZifu = triggerZifu6;
                // ch:触发命令 | en:Trigger command
                int nRet = _jobs.RequestTrigger(6, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(7, nRet);
                }
            }
            string triggerZifu7 = resolveTriggerZifu(7);
            if (_cameraCtrl.Cameras[7] != null && triggerZifu7 != null && (triggerZifu7.Length == 0 || e.Selection == triggerZifu7))
                {
                    _jobs.myjob8.jieshouZifu = triggerZifu7;
                int nRet = _jobs.RequestTrigger(7, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(8, nRet);
                }
            }
            string triggerZifu8 = resolveTriggerZifu(8);
            if (_cameraCtrl.Cameras[8] != null && triggerZifu8 != null && (triggerZifu8.Length == 0 || e.Selection == triggerZifu8))
                {
                    _jobs.myjob9.jieshouZifu = triggerZifu8;
                int nRet = _jobs.RequestTrigger(8, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(9, nRet);
                }
            }
            string triggerZifu9 = resolveTriggerZifu(9);
            if (_cameraCtrl.Cameras[9] != null && triggerZifu9 != null && (triggerZifu9.Length == 0 || e.Selection == triggerZifu9))
                {
                    _jobs.myjob10.jieshouZifu = triggerZifu9;
                int nRet = _jobs.RequestTrigger(9, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(10, nRet);
                }
            }
            string triggerZifu10 = resolveTriggerZifu(10);
            if (_cameraCtrl.Cameras[10] != null && triggerZifu10 != null && (triggerZifu10.Length == 0 || e.Selection == triggerZifu10))
                {
                    _jobs.myjob11.jieshouZifu = triggerZifu10;
                int nRet = _jobs.RequestTrigger(10, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(11, nRet);
                }
            }
            string triggerZifu11 = resolveTriggerZifu(11);
            if (_cameraCtrl.Cameras[11] != null && triggerZifu11 != null && (triggerZifu11.Length == 0 || e.Selection == triggerZifu11))
                {
                    _jobs.myjob12.jieshouZifu = triggerZifu11;
                int nRet = _jobs.RequestTrigger(11, new System.Collections.Generic.KeyValuePair<string, string>("jieshou", e.Selection), new CommTriggerSource(nopSrcLink, NoProtoProto, e.Selection));
                if (MyCamera.MV_OK != nRet)
                {
                    LogNoProtoTriggerFail(12, nRet);
                }
            }
        }

        /// <summary>
        /// 无协议连接切方案：把子窗上报的方案路径收口到整机唯一切型入口 xinghao_qiehuan。
        /// 本事件由子窗的串口/TCP 接收线程发出，故经 Task.Run + Invoke 切到 UI 线程执行；
        /// 无协议串口/TCP 切换不产生通讯回执（ackProto 取默认 0，与连接 1 的 timer10 口径一致）。
        /// 来源连接号仅用于日志标识。
        /// ★第61轮：与 FINS/Modbus/RTU 三条连接 2~4 分支同判据先比 path_1——旧写法靠 timer10
        ///   "消费后清空 lujing"顺带合并了同一批命中帧，改事件直投后这层合并没了，不判同路径就会
        ///   让同一方案的连续命中各起一次整机卸载/重载（几十秒停检）。
        /// ★第63轮：在途判定分两层，缺一层就盖不住（上一轮这里只写了 CAS 一层，注释还把它说成
        ///   "切换在途时在源头挡下"，那是错的）：
        ///   ①`_switchingScheme`＝整机切方案在途——它在切换前言里置真、在**后台卸载/加载任务**收尾置假，
        ///     正是那几十秒；本方法的 CAS 只到 xinghao_qiehuan 返回为止（它把实活 Task.Run 出去就回来了），
        ///     单靠 CAS 在这几十秒里是空的，同连接每枚命中帧仍会各起一次 Task.Run+Invoke，
        ///     最后撞 xinghao_qiehuan 那句**不限流**的"已有切换在途"日志；
        ///   ②按连接 CAS＝"请求已接收、前言还没跑起来"那段（UI 线程排队/忙）的窗口。
        /// </summary>
        private void RouteNoProtoSchemeSwitch(string schemePath, int sourceLink)
        {
            if (string.IsNullOrEmpty(schemePath)) return;
            string target = schemePath.Replace("\0", "");
            if (target.Length == 0 || PathLayout.SchemePathEquals(path_1, target))
            {
                // 同路径（或规范化后为空）：不切换。限流报一行，现场能从日志确认"请求到过、被有意忽略"。
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "[无协议-连接" + sourceLink + "-同路径切方案]",
                    m => _logger.WriteLog(m),
                    "切方案请求与当前方案相同（" + target + "），已忽略", 5000);
                return;
            }
            if (sourceLink < 0 || sourceLink >= _noProtoSwitchLock.Length) return;
            // ①整机在途（覆盖后台卸载/加载那几十秒；复用上一轮已定的"切方案在途"tag，不新增检索锚）
            if (_switchingScheme)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "[无协议-连接" + sourceLink + "-切方案在途]",
                    m => _logger.WriteLog(m),
                    "整机方案切换在途（旧方案卸载/新方案加载未完），本次请求已忽略（" + target + "）", 5000);
                return;
            }
            // ②本连接请求已接收、但切换前言还没跑起来（UI 线程排队/正忙）这段窗口
            if (Interlocked.CompareExchange(ref _noProtoSwitchLock[sourceLink], 1, 0) != 0)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "[无协议-连接" + sourceLink + "-切方案在途]",
                    m => _logger.WriteLog(m),
                    "连接" + sourceLink + " 已有请求在排队（尚未进入切换前言），本次请求已忽略（" + target + "）", 5000);
                return;
            }
            Task.Run(() =>
            {
                try
                {
                    if (InvokeRequired)
                        Invoke(new Action(() => xinghao_qiehuan(target)));
                    else
                        xinghao_qiehuan(target);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("无协议连接" + sourceLink + " 切方案失败: " + ex.Message);
                }
                finally
                {
                    // 无论成功失败都复位，防止该连接切方案被永久锁死（与 FINS 的 finally SetSwitchLock(0) 同）
                    Interlocked.Exchange(ref _noProtoSwitchLock[sourceLink], 0);
                }
            });
        }

        // 无协议切方案的“本连接请求已接收、尚未进入切换前言”门控（按连接号）：0=空闲，1=已接收。
        // 只覆盖 UI 线程排队/正忙那一段；真正切换在途那几十秒由 _switchingScheme 判（见
        // RouteNoProtoSchemeSwitch 头注释，第63轮订正：此前这里写成“切换在途时在源头挡下”，是夸大了——
        // xinghao_qiehuan 把实活 Task.Run 出去就返回，本锁在那一刻已放开）。
        private readonly int[] _noProtoSwitchLock = new int[16];

        // 方案路径等价判据已搬到 PathLayout.SchemePathEquals——Form1.cs 依赖 Cognex、不进测试编译集，
        // 判据留在这里被改坏不会有测试变红（第62轮复审 P2-1）。

        /// <summary>★第62轮：切方案请求被**有意跳过**时的限流留痕。此前 FINS/Modbus/RTU 三条连接 2~4 分支
        /// 的"同路径/未持锁/在途"跳过全静默，现场问"PLC 发了换型字符却没反应"只能靠猜；无协议那条
        /// （RouteNoProtoSchemeSwitch）第61轮已有同类日志，这里补齐同一口径。
        /// tag 只含协议名+连接号（有限集合），符合 RateLimitedLog 对 tag 的约束。</summary>
        private void LogSchemeSwitchSkip(string proto, int linkId, string target, string reason)
        {
            WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                "[" + proto + "-连接" + linkId + "-切方案跳过]",
                m => _logger.WriteLog(m),
                "切方案请求已跳过：" + reason + "｜目标=" + target, 5000);
        }

        /// <summary>
        /// 无协议通讯（串口/TCP）：由 Form3 界面"拍照触发字符"文本框写入，
        /// 直接赋给所有相机的 triggerZifu，不再依赖 VP 方案。
        /// </summary>
        public void SetTriggerZifu(string zifu)
        {
            if (_jobs == null) return;
            string v = zifu ?? "";
            if (_jobs.Myjobs != null)
            {
                for (int i = 0; i < _jobs.Myjobs.Length && i < 12; i++)
                {
                    if (_jobs.Myjobs[i] != null)
                        _jobs.Myjobs[i].triggerZifu = v;
                }
            }
        }

        /// <summary>
        /// 设置单台相机（0-based 索引）的拍照触发字符。
        /// </summary>
        public void SetTriggerZifu(int idx, string zifu)
        {
            if (_jobs == null || idx < 0 || idx >= 12) return;
            if (_jobs.Myjobs != null && idx < _jobs.Myjobs.Length && _jobs.Myjobs[idx] != null)
                _jobs.Myjobs[idx].triggerZifu = zifu ?? "";
        }

        /// <summary>
        /// 检查触发条件是否满足
        /// </summary>
        /// <param name="receivedValue">接收到的数据值</param>
        /// <param name="triggerChar">配置的触发字符</param>
        /// <param name="mode">触发模式: 相等/包含/范围</param>
        /// <param name="val1">触发值（相等/包含时用；范围时为最小值）</param>
        /// <param name="val2">范围模式时的最大值</param>
        /// <returns>是否满足触发条件</returns>


        private static void GetCamTrigParams(string[] camRow, out string mode, out string val1, out string val2)
        {
            CommTriggerHelper.GetCamTrigParams(camRow, out mode, out val1, out val2);
        }

        /// <summary>
        /// 方案切换成功后（xinghao_qiehuan 成功收尾）统一发送通讯回执：
        /// 由触发切换的协议把“相机13 返回值”写回“切换”通道；未配置/未启用则不写。
        /// 手动切换与失败路径不会走到这里（proto 已被清零）。
        /// </summary>
        private void SendSchemeSwitchAck(int ackProto, int ackLinkId)
        {
            // ★M4 修复：来源（proto/linkId）由本次切型随参数传入，不再读写全局单槽——
            //   原全局单槽 _schemeAckProto/_schemeAckLinkId 在两条连接几乎同时切型时后写覆盖先写：
            //   一条连接的回执会被另一条连接的收尾提前发出/发到另一条连接（ModbusTCP+RTU 混用时存在）。
            if (ackProto == 0) return;
            try
            {
                if (ackProto == 1 && _comm.Omron != null)
                    _comm.Omron.WriteSchemeSwitchAck(ackLinkId);
                else if (ackProto == 2 && _comm.Modbustcp != null)
                    _comm.Modbustcp.WriteSchemeSwitchAck(ackLinkId);
                else if (ackProto == 3 && _comm.ModbusRtu != null)
                    _comm.ModbusRtu.WriteSchemeSwitchAck(ackLinkId);
            }
            catch (Exception ex)
            {
                _logger.WriteLog("方案切换回执失败:" + ex.Message);
            }
        }

        /// <summary>
        /// OMRON Fins 通讯触发：收到切型指令后异步执行方案切换
        /// </summary>
        private void DataChange_fins(object sender, FormOmron.SelectionChangedEventArgs e)
        {
            if (_jobs.yunxing)
            {
                for (int i = 0; i < 12; i++)
                {
                    if (e.Camera != (i + 1).ToString()) continue;
                    if (!IsActiveWorkflowCamera(i)) continue;

                    // 阶段 5：记下本次检测由哪条连接触发，检测结果只回写给这条连接。
                    // 阶段 7：同时记下协议（1=FINS），与 linkId 配对才能唯一定位一条连接。

                    // 阶段 5 多连接：触发条件取自“发出触发的那条连接”自己的相机绑定；
                    // 连接 1（LinkId<=1）继续走下面的原路径，行为逐字不变。
                    string[] linkCam;
                    if (e.LinkId > 1 && _comm.Omron.TryGetLinkCamera(e.LinkId, i + 1, out linkCam))
                    {
                        GetCamTrigParams(linkCam, out string lmode, out string ltv1, out string ltv2);
                        _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, lmode, ltv1, ltv2, "fins", new CommTriggerSource(e.LinkId, 1, e.Selection));
                        continue;
                    }
                    // ★P1-1：连接2~4 取不到自己的绑定时必须忽略本次触发，禁止回退连接1的 camera_dic。
                    //   否则会用连接1的触发模式/比较值处理来自连接N的触发，而来源仍记 N，造成误判/漏检与错连接回写。
                    if (e.LinkId > 1)
                    {
                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                            "linkcam-miss-fins-" + e.LinkId + "-" + (i + 1),
                            m => _logger.WriteLog(m),
                            "FINS连接" + e.LinkId + "触发相机" + (i + 1)
                                + "，但该连接未绑定此相机（或子实例未注册），本次触发已忽略（不再回退连接1参数）", 5000);
                        continue;
                    }

                    if (!_comm.Omron.camera_dic.ContainsKey(i + 1)) continue;
                    GetCamTrigParams(_comm.Omron.camera_dic[i + 1], out string mode, out string tv1, out string tv2);
                    _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, mode, tv1, tv2, "fins", new CommTriggerSource(e.LinkId, 1, e.Selection));
                }
            }
            if (e.Camera.Contains("13"))
            {
                // 阶段 5 多连接：连接 2~4 的切方案走独立分支——
                // 用该连接自己命中的方案路径（e.SchemePath），并用独立的切换锁；
                // 不占用连接 1 的 lujing / qiehuanzhong / camera_dic[13]，避免互相串扰。
                if (e.LinkId > 1)
                {
                    string linkPath = (e.SchemePath ?? "").Replace("\0", "");
                    if (linkPath.Length > 0 && !PathLayout.SchemePathEquals(path_1, linkPath) && _comm.Omron.GetSwitchLock(e.LinkId) == 0)
                    {
                        _comm.Omron.SetSwitchLock(e.LinkId, 1);
                        // ★M4：回执来源随调用参数传递（连接 1=FINS）
                        int ackProto = 1;
                        int ackLinkId = e.LinkId;
                        Task.Run(() =>
                        {
                            try
                            {
                                // 方案切换涉及大量 UI 操作，收口到 UI 线程执行
                                if (InvokeRequired)
                                    Invoke(new Action(() => xinghao_qiehuan(linkPath, ackProto, ackLinkId)));
                                else
                                    xinghao_qiehuan(linkPath, ackProto, ackLinkId);
                            }
                            finally
                            {
                                // 无论成功失败都复位，防止该通道切换被永久锁死
                                _comm.Omron.SetSwitchLock(e.LinkId, 0);
                            }
                        });
                    }
                    else
                    {
                        // ★第62轮：三种"有意跳过"以前全静默，现场只能靠猜。锁由本分支取放（==0 才切），
                        //   所以锁非 0 就是该连接上一次切换还在途。
                        LogSchemeSwitchSkip("FINS", e.LinkId, linkPath,
                            _comm.Omron.GetSwitchLock(e.LinkId) != 0 ? "该连接上一次切换尚未结束"
                            : (linkPath.Length == 0 ? "该连接方案路径为空" : "与当前方案相同，不重复切换"));
                    }
                }
                else if (path_1 != _comm.Omron.lujing.Replace("\0", "") && qiehuanzhong == 0)
                {
                    // ★2026-12-08：触发切换不再要求勾选“返回值”（勾选只决定切型成功/同方案时是否回写），
                    //   只要切换通道已分配、请求值能映射到方案且路径不同，就执行切换。
                    // ★M4：回执来源随调用参数传递（连接 1=FINS）
                    int ackProto = 1;
                    int ackLinkId = e.LinkId;
                    Task.Run(() =>
                    {
                        try
                        {
                            // 方案切换涉及大量 UI 操作，收口到 UI 线程执行（原在后台线程直接操作控件）
                            if (InvokeRequired)
                                Invoke(new Action(() => xinghao_qiehuan(_comm.Omron.lujing.Replace("\0", ""), ackProto, ackLinkId)));
                            else
                                xinghao_qiehuan(_comm.Omron.lujing.Replace("\0", ""), ackProto, ackLinkId);
                        }
                        finally
                        {
                            // 无论成功失败都复位，防止该通道切换被永久锁死
                            _comm.Omron.qiehuanzhong = 0;
                        }
                    });
                }
                else
                {
                    // 同路径或切换中：不触发切换（同方案的“不切换直接回写返回值”已在轮询侧完成），只复位切换锁
                    _comm.Omron.qiehuanzhong = 0;
                }
            }
            // ★G6 修复（2026-09-23）：本事件处理器跑在协议轮询线程上，原裸同步 this.Invoke——
            //   句柄未建/销毁中直接抛，异常沿事件链打回轮询循环（该连接本轮全部触发/回写丢失）；
            //   且每次触发都让轮询线程阻塞等 UI。此段纯显示返回值，改守护式异步投递（最坏丢启动期一帧显示）。
            SafeBeginInvoke(new Action(() =>
            {
                textBox1.Text = e.Selection;
            }));
        }
        private void DataChange_modbustcp(object sender, FormModbus.SelectionChangedEventArgs e)
        {
            if (_jobs.yunxing)
            {
                for (int i = 0; i < 12; i++)
                {
                    if (e.Camera != (i + 1).ToString()) continue;
                    if (!IsActiveWorkflowCamera(i)) continue;
                    // 阶段 7：补齐触发来源（原缺失，导致连接 2~4 触发的结果被广播回连接 1）
                    // 阶段 7 补强：连接2~4 触发参数取该连接自己 camera_dic 的绑定（对齐 FINS TryGetLinkCamera）
                    string[] linkCam;
                    if (e.LinkId > 1 && _comm.Modbustcp.TryGetLinkCamera(e.LinkId, i + 1, out linkCam))
                    {
                        GetCamTrigParams(linkCam, out string lmode, out string ltv1, out string ltv2);
                        _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, lmode, ltv1, ltv2, "modbustcp", new CommTriggerSource(e.LinkId, 2, e.Selection));
                        continue;
                    }
                    // ★P1-1：同 FINS——连接2~4 未取到自身绑定时忽略，禁止回退连接1。
                    if (e.LinkId > 1)
                    {
                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                            "linkcam-miss-mbptcp-" + e.LinkId + "-" + (i + 1),
                            m => _logger.WriteLog(m),
                            "ModbusTCP连接" + e.LinkId + "触发相机" + (i + 1)
                                + "，但该连接未绑定此相机（或子实例未注册），本次触发已忽略（不再回退连接1参数）", 5000);
                        continue;
                    }
                    if (!_comm.Modbustcp.camera_dic.ContainsKey(i + 1)) continue;
                    GetCamTrigParams(_comm.Modbustcp.camera_dic[i + 1], out string mode, out string tv1, out string tv2);
                    _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, mode, tv1, tv2, "modbustcp", new CommTriggerSource(e.LinkId, 2, e.Selection));
                }
            }
            if (e.Camera.Contains("13"))
            {
                // 阶段 7 补强：连接 2~4 切方案走独立分支——用该连接自己的方案路径与切换锁，不占用连接 1 的 lujing/qiehuanzhong。
                if (e.LinkId > 1)
                {
                    string linkPath = (_comm.Modbustcp.GetLinkSchemePath(e.LinkId) ?? "").Replace("\0", "");
                    // 连接2~4 的切型锁已由本连接 TrySchemeSwitch 命中切型时置 1；此处以“仍持有锁”作为防重入保单，
                    // 切换完成后在 finally 复位（与连接 1 锁互不干扰）。
                    if (linkPath.Length > 0 && !PathLayout.SchemePathEquals(path_1, linkPath) && _comm.Modbustcp.GetSwitchLock(e.LinkId) != 0)
                    {
                        // ★M4：回执来源随调用参数传递（连接 1=ModbusTCP）
                        int ackProto = 2;
                        int ackLinkId = e.LinkId;
                        Task.Run(() =>
                        {
                            try
                            {
                                // 方案切换涉及大量 UI 操作，收口到 UI 线程执行
                                if (InvokeRequired)
                                    Invoke(new Action(() => xinghao_qiehuan(linkPath, ackProto, ackLinkId)));
                                else
                                    xinghao_qiehuan(linkPath, ackProto, ackLinkId);
                            }
                            finally
                            {
                                // 无论成功失败都复位，防止该通道切换被永久锁死
                                _comm.Modbustcp.SetSwitchLock(e.LinkId, 0);
                            }
                        });
                    }
                    else
                    {
                        // ★C4 修复：子实例轮询侧命中切型已置锁（qiehuanzhong=1），但主窗判定
                        //   "路径已相同/无需切换"时不进入上方分支 → 该连接锁永不复位，
                        //   TrySchemeSwitch 首行恒 false → 该通道切型静默死。此处补 else 复位本连接锁。
                        // ★第62轮：跳过留痕。锁状态必须在复位**之前**取快照——复位后再读恒为 0，
                        //   "未持有切换锁"这一支会永远命中、"同路径"永远读不到（本分支判据与 FINS 相反：
                        //   要求"仍持有锁"才切，所以锁为 0 是轮询侧没命中/已被复位，与"同路径"是两回事）。
                        bool heldByPoll = _comm.Modbustcp.GetSwitchLock(e.LinkId) != 0;
                        _comm.Modbustcp.SetSwitchLock(e.LinkId, 0);
                        LogSchemeSwitchSkip("ModbusTCP", e.LinkId, linkPath,
                            !heldByPoll ? "该连接未持有切换锁（轮询侧未命中或已复位）"
                            : (linkPath.Length == 0 ? "该连接方案路径为空" : "与当前方案相同，不重复切换"));
                    }
                }
                else if (path_1 != _comm.Modbustcp.lujing.Replace("\0", "") && qiehuanzhong == 0)
                {
                    // ★2026-12-08：触发切换不再要求勾选“返回值”（勾选只决定是否回写），只要通道已分配且路径不同就切换。
                    // ★M4：回执来源随调用参数传递（连接 1=ModbusTCP）
                    int ackProto = 2;
                    int ackLinkId = e.LinkId;
                    Task.Run(() =>
                    {
                        try
                        {
                            // 方案切换涉及大量 UI 操作，收口到 UI 线程执行（原在后台线程直接操作控件）
                            if (InvokeRequired)
                                Invoke(new Action(() => xinghao_qiehuan(_comm.Modbustcp.lujing.Replace("\0", ""), ackProto, ackLinkId)));
                            else
                                xinghao_qiehuan(_comm.Modbustcp.lujing.Replace("\0", ""), ackProto, ackLinkId);
                        }
                        finally
                        {
                            // 无论成功失败都复位，防止该通道切换被永久锁死
                            _comm.Modbustcp.qiehuanzhong = 0;
                        }
                    });
                }
                else
                {
                    // 同路径或切换中：不触发切换，也无需预置回执（fins_xie 无消费者），只复位切换锁
                    _comm.Modbustcp.qiehuanzhong = 0;
                }
            }
            SafeBeginInvoke(new Action(() =>   // ★G6：同 FINS 处理器尾部——轮询线程禁裸同步 Invoke，改守护式异步投递
            {
                textBox1.Text = e.Selection;
            }));
        }
        private void DataChange_modbusrtu(object sender, FormModbusRtu.SelectionChangedEventArgs e)
        {
            if (_jobs.yunxing)
            {
                for (int i = 0; i < 12; i++)
                {
                    if (e.Camera != (i + 1).ToString()) continue;
                    if (!IsActiveWorkflowCamera(i)) continue;
                    // 阶段 7：补齐触发来源（原缺失，导致连接 2~4 触发的结果被广播回连接 1）
                    // 阶段 7 补强：连接2~4 触发参数取该连接自己 camera_dic 的绑定（对齐 FINS TryGetLinkCamera）
                    string[] linkCam;
                    if (e.LinkId > 1 && _comm.ModbusRtu.TryGetLinkCamera(e.LinkId, i + 1, out linkCam))
                    {
                        GetCamTrigParams(linkCam, out string lmode, out string ltv1, out string ltv2);
                        _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, lmode, ltv1, ltv2, "modbusrtu", new CommTriggerSource(e.LinkId, 3, e.Selection));
                        continue;
                    }
                    // ★P1-1：同 FINS——连接2~4 未取到自身绑定时忽略，禁止回退连接1。
                    if (e.LinkId > 1)
                    {
                        WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                            "linkcam-miss-mbprtu-" + e.LinkId + "-" + (i + 1),
                            m => _logger.WriteLog(m),
                            "ModbusRTU连接" + e.LinkId + "触发相机" + (i + 1)
                                + "，但该连接未绑定此相机（或子实例未注册），本次触发已忽略（不再回退连接1参数）", 5000);
                        continue;
                    }
                    if (!_comm.ModbusRtu.camera_dic.ContainsKey(i + 1)) continue;
                    GetCamTrigParams(_comm.ModbusRtu.camera_dic[i + 1], out string mode, out string tv1, out string tv2);
                    _jobs.ApplyCommTrigger(_jobs.Myjobs[i], i, e.Selection, mode, tv1, tv2, "modbusrtu", new CommTriggerSource(e.LinkId, 3, e.Selection));
                }
            }
            if (e.Camera.Contains("13"))
            {
                // 阶段 7 补强：连接 2~4 切方案走独立分支——用该连接自己的方案路径与切换锁，不占用连接 1 的 lujing/qiehuanzhong。
                if (e.LinkId > 1)
                {
                    string linkPath = (_comm.ModbusRtu.GetLinkSchemePath(e.LinkId) ?? "").Replace("\0", "");
                    // 连接2~4 的切型锁已由本连接 TrySchemeSwitch 命中切型时置 1；此处以“仍持有锁”作为防重入保单，
                    // 切换完成后在 finally 复位（与连接 1 锁互不干扰）。
                    if (linkPath.Length > 0 && !PathLayout.SchemePathEquals(path_1, linkPath) && _comm.ModbusRtu.GetSwitchLock(e.LinkId) != 0)
                    {
                        // ★M4：回执来源随调用参数传递（连接 1=ModbusRTU）
                        int ackProto = 3;
                        int ackLinkId = e.LinkId;
                        Task.Run(() =>
                        {
                            try
                            {
                                // 方案切换涉及大量 UI 操作，收口到 UI 线程执行
                                if (InvokeRequired)
                                    Invoke(new Action(() => xinghao_qiehuan(linkPath, ackProto, ackLinkId)));
                                else
                                    xinghao_qiehuan(linkPath, ackProto, ackLinkId);
                            }
                            finally
                            {
                                // 无论成功失败都复位，防止该通道切换被永久锁死
                                _comm.ModbusRtu.SetSwitchLock(e.LinkId, 0);
                            }
                        });
                    }
                    else
                    {
                        // ★C4 修复（同 ModbusTCP）：已置锁但主窗判定无需切换时补复位，防该通道切型静默死
                        // ★第62轮：跳过留痕，锁状态同样取复位前的快照（复位后再读恒为 0，会永远报成
                        //   "未持有切换锁"、"同路径"那一支永远读不到）。
                        bool heldByPoll = _comm.ModbusRtu.GetSwitchLock(e.LinkId) != 0;
                        _comm.ModbusRtu.SetSwitchLock(e.LinkId, 0);
                        LogSchemeSwitchSkip("ModbusRTU", e.LinkId, linkPath,
                            !heldByPoll ? "该连接未持有切换锁（轮询侧未命中或已复位）"
                            : (linkPath.Length == 0 ? "该连接方案路径为空" : "与当前方案相同，不重复切换"));
                    }
                }
                else if (path_1 != _comm.ModbusRtu.lujing.Replace("\0", "") && qiehuanzhong == 0)
                {
                    // ★2026-12-08：触发切换不再要求勾选“返回值”（勾选只决定是否回写），只要通道已分配且路径不同就切换。
                    // ★M4：回执来源随调用参数传递（连接 1=ModbusRTU）
                    int ackProto = 3;
                    int ackLinkId = e.LinkId;
                    Task.Run(() =>
                    {
                        try
                        {
                            // 方案切换涉及大量 UI 操作，收口到 UI 线程执行（原在后台线程直接操作控件）
                            if (InvokeRequired)
                                Invoke(new Action(() => xinghao_qiehuan(_comm.ModbusRtu.lujing.Replace("\0", ""), ackProto, ackLinkId)));
                            else
                                xinghao_qiehuan(_comm.ModbusRtu.lujing.Replace("\0", ""), ackProto, ackLinkId);
                        }
                        finally
                        {
                            // 无论成功失败都复位，防止该通道切换被永久锁死
                            _comm.ModbusRtu.qiehuanzhong = 0;
                        }
                    });
                }
                else
                {
                    // 同路径或切换中：不触发切换，也无需预置回执（fins_xie 无消费者），只复位切换锁
                    _comm.ModbusRtu.qiehuanzhong = 0;
                }
            }
            SafeBeginInvoke(new Action(() =>   // ★G6：同 FINS 处理器尾部——轮询线程禁裸同步 Invoke，改守护式异步投递
            {
                textBox1.Text = e.Selection;
            }));
        }
        public delegate void changedata(string data);
        public event changedata changedata_event;

        private void button9_Click(object sender, EventArgs e)
        {
            changedata_event?.Invoke(textBox1.Text);
            frm3.textBox9.Text = textBox1.Text;
        }

        private void button8_Click_1(object sender, EventArgs e)
        {
            ShowPictureList(textBox2, listBox4);
        }
        private void ShowPictureList(TextBox text, ListBox list)
        {
            if (_jobs.yunxing == false)
            {
                // ★第33轮：删掉此处原有的 dlg.Dispose()——myjobN.dlg 是启动期一次性创建、之后反复复用的
                //   常驻对话框，"每次先 Dispose 再 ShowDialog"= 复用已 Dispose 的对象；只是 .NET 4.6 的
                //   FolderBrowserDialog.Dispose 恰好不释放任何状态才没出事（同款 FileDialog 这样会抛
                //   ObjectDisposedException）。真正的释放已收口到退出路径 SafeCleanupBeforeDispose。
                if (_jobs.myjob1.dlg.ShowDialog() == DialogResult.OK)
                {
                    string dir = _jobs.myjob1.dlg.SelectedPath;

                    text.Text = dir;
                    // 清空显示
                    list.Items.Clear();

                    // 遍历所有的文件，检查文件名后缀
                    string[] fff = Directory.GetFiles(dir);
                    foreach (string f in fff)
                    {
                        if (f.EndsWith(".jpg")
                            || f.EndsWith(".jpeg")
                            || f.EndsWith(".png") || f.EndsWith(".bmp"))
                        {
                            // 取得文件名
                            PictureListItem item = new PictureListItem();
                            item.filePath = f;
                            item.name = Path.GetFileName(f);
                            // 加到列表框显示
                            list.Items.Add(item);
                        }
                    }

                    // 默认打开第一个文件显示
                    if (list.Items.Count > 0)
                        list.SetSelected(0, true);
                }

            }

        }
        private void Showjob(ComboBox box, int job_number)
        {

            // 遍历所有的文件，检查文件名后缀
            box.Items.Clear();
            // ★第32轮：wenjianjia\1..12 全仓无任何代码创建（首启/换机/手工清理方案目录后必缺），
            //   裸 Directory.GetFiles 抛 DirectoryNotFoundException → 一点下拉就弹全局"程序崩溃"窗并写
            //   minidump，且每次复现。目录缺失/读取失败只记日志、下拉留空。
            try
            {
                string dir = wenjianjia + "\\" + job_number;
                if (!Directory.Exists(dir))
                {
                    _logger.WriteLog("方案下拉: 目录不存在，本路无可选方案 (相机" + job_number + "): " + dir);
                    return;
                }
                string[] fff = Directory.GetFiles(dir);
                foreach (string f in fff)
                {
                    if (f.EndsWith(".vpp"))
                    {
                        // 加到列表框显示
                        box.Items.Add(Path.GetFileName(f));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("方案下拉: 读取方案目录失败 (相机" + job_number + "): " + ex.Message);
            }
        }
        class PictureListItem
        {
            public string name;
            public string filePath;

            public override string ToString()
            {
                return name;
            }
        }

        private void listBox4_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                PictureListItem item = (PictureListItem)listBox4.SelectedItem;
                if (item == null) return;
                if (_jobs.yunxing == false)
                {
                    // ★第90轮 P1-5：统一原子回图入口（失败/忙直接跳过，后台执行不再阻塞 UI）
                    if (!RequestReplay(_jobs.myjob1, item.filePath)) return;
                }
            }
            catch { }

        }
        int trriger1_temp = 0;
        int trriger2_temp = 0;
        int trriger3_temp = 0;
        int trriger4_temp = 0;
        int trriger5_temp = 0;
        int trriger6_temp = 0;
        int trriger7_temp = 0;
        int trriger8_temp = 0;
        int trriger9_temp = 0;
        int trriger10_temp = 0;
        int trriger11_temp = 0;
        int trriger12_temp = 0;
        private void button10_Click(object sender, EventArgs e)
        {
            if (_jobs.yunxing == false)
            {
                PictureListItem item = (PictureListItem)listBox4.SelectedItem;
                if (item == null)
                {
                    MessageBox.Show("请选择图片");
                    return;
                }
                else
                {
                    if (!RequestReplay(_jobs.myjob1, item.filePath)) return;
                    trriger1_temp = 1;
                    ApplyReplayInterval(timer7, textBox6);
                    timer7.Enabled = true;
                }
            }
            // picture_trigger(listBox4,ref timer7, textBox6,ref _jobs.myjob1, out int trriger1_temp);
        }
        private void picture_trigger(ListBox list, ref System.Windows.Forms.Timer tim, TextBox text, ref Myjob myjob, out int trriger_temp)
        {
            trriger_temp = 0;
            if (_jobs.yunxing == false)
            {
                PictureListItem item = (PictureListItem)list.SelectedItem;
                if (item == null)
                {
                    MessageBox.Show("请选择图片");
                }
                else
                {
                    if (!RequestReplay(myjob, item.filePath)) return;
                    trriger_temp = 1;
                    ApplyReplayInterval(tim, text);
                    tim.Enabled = true;
                }
            }
        }
        // ★R10（第25轮）：回图间隔文本框原先全走 int.Parse 直达 Timer.Interval——操作员输错（空/小数/非数字/0）
        //   即抛未捕获异常 = 程序崩溃弹 minidump。统一安全入口：非法则保持当前间隔、只记日志，永不抛。
        private void ApplyReplayInterval(System.Windows.Forms.Timer tim, TextBox text)
        {
            int ms;
            if (!int.TryParse((text.Text ?? "").Trim(), out ms) || ms < 1)
            {
                try { _logger.WriteLog("回图间隔输入非法（需 ≥1 的整数毫秒），保持当前值: \"" + (text.Text ?? "") + "\""); } catch { }
                return;
            }
            try { tim.Interval = ms; }
            catch (ArgumentOutOfRangeException)
            {
                try { _logger.WriteLog("回图间隔超出 Timer 允许范围，保持当前值: " + ms); } catch { }
            }
        }
        // ★R7（第25轮）：ini→NumericUpDown 回写统一就近钳位到该控件 [Minimum,Maximum]，
        //   越界不再抛 ArgumentOutOfRangeException 打断启动巨型 try（表现为静默半初始化）。
        private static decimal ClampToNud(NumericUpDown nud, decimal v)
        {
            if (v < nud.Minimum) return nud.Minimum;
            if (v > nud.Maximum) return nud.Maximum;
            return v;
        }
        CogPMAlignTool pma;//PMA工具全局变量
        private void 设置ROIToolStripMenuItem_Click(object sender, EventArgs e)
        {


        }
        private void menuitem_Click(object sender, EventArgs e)
        {
            if (ManualSchemeSwitchBlockedIfBusy()) return;   // ★R3：在途切换时拒绝，path_1 不动
            // ★第24轮复审建议②：改写字段前抓快照，CAS 拒绝分支据此回滚（防闸后后台切型抢跑）
            string _swOldPath = path_1, _swTarget = sender.ToString();
            label75.Text = sender.ToString().Split('\\').Last();
            label173.Text = sender.ToString();
            // ★修复（2026-09-20）：path_1 必须先更新为本次选中的方案，再取 wenjianjia——
            //   原顺序在 path_1 更新前取 Path.GetDirectoryName(path_1)（旧方案目录），
            //   导致日志"方案文件夹:"与分流程 vpp 目录（wenjianjia\N\xxx.vpp）都指向旧方案目录。
            path_1 = sender.ToString();
            try
            {
                wenjianjia = Path.GetDirectoryName(path_1);
                _logger.WriteLog("方案文件夹:" + wenjianjia);
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.Message);
            }
            StreamReader sr = null;
            // ★第26轮#12：本段在 path_1 已更新之后、xinghao_qiehuan 之前，原实现整段裸露：
            //   菜单历史文件读/写（只读盘、无权限、盘符不存在）或 DropDownItems 索引一旦抛，
            //   既是 UI 线程未捕获异常（弹 minidump），又让本次切换根本不执行——
            //   留下"path_1 已指向新方案、系统仍在跑旧方案"的错位状态。历史仅为便利功能，
            //   失败只记日志，绝不拦住切换。（原实现另有两处自伤：sr.Dispose() 后再 Close() 必抛，
            //   截断失败的 catch 又对可能为 null 的 stream 二次 Flush/Close。）
            try
            {
                string menuIni = (Path.GetDirectoryName(path_1) ?? "") + "\\Menu.ini";
                try
                {
                    int i = 0;
                    using (sr = new StreamReader(menuIni))
                    {
                        while (sr.Peek() >= 0) { i++; sr.ReadLine(); }
                    }
                    sr = null;
                    if (i > 5)
                    {
                        using (FileStream stream = File.Open(menuIni, FileMode.OpenOrCreate, FileAccess.Write))
                        {
                            stream.Seek(0, SeekOrigin.Begin);
                            stream.SetLength(0);
                            stream.Flush();
                        }
                    }
                }
                catch (Exception exRead)
                {
                    _logger.WriteLog("Menu.ini 历史读取/截断失败（忽略，不影响切换）: " + exRead.Message);
                }
                var historyItems = this.设置ToolStripMenuItem.DropDownItems;
                bool needAppend = historyItems.Count == 0
                    || historyItems[historyItems.Count - 1].Text != path_1;
                if (needAppend)
                {
                    using (StreamWriter s = new StreamWriter(menuIni, true))
                    {
                        s.WriteLine(path_1);
                        s.Flush();
                    }
                }
            }
            catch (Exception exMenu)
            {
                _logger.WriteLog("Menu.ini 历史记录写入失败（已忽略，不影响切换）: " + exMenu.Message);
            }
            // ★M4：手动切换不产生通讯回执（来源参数默认 0，无全局状态需清零）
            // ★第24轮复审建议②：附目标+旧路径快照，拒绝时在 xinghao_qiehuan 一处回滚
            xinghao_qiehuan("", 0, 1, _swTarget, _swOldPath);
        }
        // ★第26轮#18/#19：原 ToolStripMenuItem menuitem 共享字段已删除——历史项改为局部变量，
        //   不再需要一个字段跨多次插入复用（旧写法每次插入都改写同一字段，易被误当作"当前项"引用）。
        private void 设置ToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }
        private void cogRecordDisplay2_MouseDown(object sender, MouseEventArgs e)
        {
            //try
            //{
            //    if (!blnDraw)
            //    {
            //        myTranform = cogRecordDisplay2.GetTransform(cogRecordDisplay2.Image.SelectedSpaceName, "*");
            //        myTranform.MapPoint(x2, y2, out out_x, out out_y);
            //        start.X = (int)out_x;
            //        start.Y = (int)out_y;
            //        //Invalidate();
            //        start_1 = e.Location;

            //        blnDraw = true;
            //    }
            //}
            //catch
            //{ }
        }
        private void cogRecordDisplay2_MouseUp(object sender, MouseEventArgs e)
        {
            //if (blnDraw)
            //{
            //    try
            //    {
            //        if (pma != null)
            //        {
            //            myTranform = cogRecordDisplay2.GetTransform(cogRecordDisplay2.Image.SelectedSpaceName, "*");
            //            myTranform.MapPoint(x2, y2, out out_x, out out_y);
            //            end222.X = (int)out_x;
            //            end222.Y = (int)out_y;
            //            tempEndPoint = end222; //记录框的位置和大小


            //            rect.SetXYWidthHeight(Math.Min(start.X, tempEndPoint.X), Math.Min(start.Y, tempEndPoint.Y), Math.Abs(start.X - tempEndPoint.X), Math.Abs(start.Y - tempEndPoint.Y));
            //            // rect.SetCenterWidthHeight(Math.Min(start.X, tempEndPoint.X), Math.Min(start.Y, tempEndPoint.Y), Math.Abs(start.X - tempEndPoint.X), Math.Abs(start.Y - tempEndPoint.Y));
            //            pma.SearchRegion = rect;
            //            //允许调整搜索区域大小
            //            rect.GraphicDOFEnable = CogRectangleDOFConstants.Position | CogRectangleDOFConstants.Size;
            //            //允许鼠标选择搜索区域
            //            rect.Interactive = true;
            //            CogRectangle mRectangle = new CogRectangle();
            //            mRectangle.X = Math.Min(start.X, tempEndPoint.X);
            //            mRectangle.Y = Math.Min(start.Y, tempEndPoint.Y);
            //            mRectangle.Width = Math.Abs(start.X - tempEndPoint.X);
            //            mRectangle.Height = Math.Abs(start.Y - tempEndPoint.Y);
            //            //添加到图像中
            //            cogRecordDisplay2.StaticGraphics.Add(mRectangle, "mRectangle");
            //            pma = null;
            //        }
            //    }
            //    catch(Exception ex)
            //    { _logger.WriteLog(ex.Message); };
            //}
            //blnDraw = false;

        }
        bool check = false;
        bool check2 = false;
        private void DataChangef1(object sender, WindowsFormsApplication1.SubSet.SelectionChangedEventArgs e)
        {
            check = e.Check;
            string select = e.Selection;
            CogToolBlock toolblock = e.Toolblock;
            Thread.Sleep(20);
            if (toolblock != null)
            {
                roiset1(toolblock, select, check);
            }
        }
        private void DataChangef2(object sender, WindowsFormsApplication1.SubSet.SelectionChangedEventArgs2 e)
        {
            check2 = e.Check;
            string select = e.Selection;
            CogToolBlock toolblock = e.Toolblock;
            Thread.Sleep(20);
            if (toolblock != null)
            {
                roiset1(toolblock, select, check2);
            }
        }
        private void cogRecordDisplay2_MouseMove(object sender, MouseEventArgs e)
        {
            //x2 = e.X;
            //y2 = e.Y;
            //try
            //{
            //    if (blnDraw)
            //    {
            //        if (e.Button != MouseButtons.Left)//判断是否按下左键
            //            return;

            //        end_1 = e.Location;
            //        //设置搜索区域





            //      //rect_1.Location = new Point(
            //      //Math.Min(start_1.X, end_1.X),
            //      //Math.Min(start_1.Y, end_1.Y));
            //      //rect_1.Size = new Size(
            //      //Math.Abs(start_1.X - end_1.X),
            //      //Math.Abs(start_1.Y - end_1.Y));
            //     // Invalidate();
            //      }
            //    }
            //    catch(Exception ex)
            //{
            //    _logger.WriteLog(ex.Message);     
            //};


        }

        private void cogRecordDisplay2_Click(object sender, EventArgs e)
        {
            //try
            //{
            //    if (x1 != out_x && y1 != out_y)
            //    {
            //        ICogTransform2D myTranform1 = cogRecordDisplay2.GetTransform(cogRecordDisplay2.Image.SelectedSpaceName, "*");
            //        myTranform1.MapPoint(x2, y2, out out_x, out out_y);
            //        Color c = new Color();
            //        Bitmap bitmap = new Bitmap(cogRecordDisplay2.Image.ToBitmap());
            //        c = bitmap.GetPixel((int)out_x, (int)out_y);
            //        label6.Text = string.Format("X={0},Y={1},R={2},G={3},B={4}", out_x, out_y, c.R, c.G, c.B);
            //        bitmap.Dispose();
            //    }
            //}
            //catch (Exception ex)
            //{ MessageBox.Show(ex.Message); }; 
        }

        private void 保存ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // ★R5 修复（2026-09-23 第24轮）：切换在途/manager1 非 Loaded 时序列化会存出半写方案或直接 NRE，入口拒绝。
            if (SchemeSwitchInProgressForSave())
            {
                MessageBox.Show("方案正在切换或尚未加载完成，不能保存。请等待切换结束后重试。", "提示");
                return;
            }
            try
            {
                保存ToolStripMenuItem.Enabled = false;
                // ★G4 修复（2026-09-23）：检测线程 block.Run 对 block.Inputs 的读写会和
                //   SaveObjectToFile 序列化并发 → 存出损坏/半改写方案或 COM 异常。复用切方案同款
                //   "关门排空"：StopAccepting → WaitForIdle 再序列化；若别的流程已关门则不再重复关门/开门。
                bool saveNeedResume = !_inspectionLifecycle.IsPaused;
                if (saveNeedResume) _inspectionLifecycle.StopAccepting();
                try
                {
                    // ★R5 修复②（第24轮复审）：超时 throw 必须发生在内层 try 之内——原实现在 StopAccepting 之后、
                    //   进入内层 try 之前就抛，finally 的 Resume 被跳过：一次 5s 静止等待超时 = _inspectionLifecycle
                    //   永久 IsPaused → 后续帧全部拒收（全系统停检），且再次保存因 saveNeedResume=false 静默掩盖。
                    //   （与 W1 修的"早退跳过 Resume"同类错误。）
                    if (saveNeedResume && !_inspectionLifecycle.WaitForIdle(5000))
                        throw new TimeoutException("保存中止：等待在途检测静止超时(5s)，检测仍在运行，此时序列化可能写坏方案");
                    // ★第49轮：不再做"保存前清洗"——反射只能下钻一层，CogPatInspectMultiTool 的
                    //   Operator.Items[] 里那些模板训练图够不到（现场"多模板保存失败"清洗后照旧失败即此），
                    //   而够得到的部分又会把工具运行图/训练图一并置空。改为根修：编辑/训练会话期间退役的
                    //   输入帧不释放（见 RetireInputImage），训练用的那一帧因此一直活着。保存即纯快照；
                    //   真有别的死引用则明着失败，AtomicFileSave 保证原 .vpp 分毫不动。
                    // ★第47轮：原子写——先写 .saving 临时文件，全部成功才替换目标（旧文件滚动 .bak）。
                    //   现场"一保存就把好方案写成残文件"即因直写目标、序列化中途异常留半截所致。
                    AtomicFileSave.Write(path_1, tmp => CogSerializer.SaveObjectToFile(manager1, tmp));
                }
                finally
                {
                    // ★第89轮 P0-2：放门前清 pending + 排空待检帧，防止保存暂停期间积压触发与恢复后帧错配
                    if (saveNeedResume) ResumeInspectionAfterPurge();
                }
                MessageBox.Show("保存方案成功!");
            }
            catch (Exception ex)
            {
                // ★第47轮：区分"死图像引用"与其它失败；原方案文件由原子写保证未被改动。
                // ★第48轮复审：P2-1 IntegrityLost=连 .bak 还原回原路径都失败，文案不得再称"未被改动"，
                //   必须改口按消息里的 .bak 指引恢复；P3③ 死图像判断改走顺 InnerException 找三层的
                //   IsDeadImageException（COM 包层裹一层/英文消息不再漏判）。
                bool lost = ex is AtomicFileSave.IntegrityLostException;
                bool deadImage = !lost && AtomicFileSave.IsDeadImageException(ex);
                // ★第51轮：只把"死引用在哪"照实打进日志，本轮不改任何对象——
                //   第47/48轮的清洗是边猜边改，够不到深层、够得到的又毁模板，两版都没修对现场。
                if (deadImage) DiagnoseDeadImages("保存方案");
                _logger.WriteLog("保存方案失败"
                    + (lost ? "（原方案文件需按提示用 .bak 核对恢复）"
                        : deadImage ? "（方案中仍有已释放的图像引用）" : "")
                    + ": " + ex.Message);
                MessageBox.Show(lost
                    ? "保存方案失败！落位异常，请按消息中的 .bak 备份核对并恢复原方案：\r\n" + ex.Message
                    : deadImage
                        ? "保存方案失败！原方案文件未被改动。\r\n方案中仍有已释放的图像引用（多为模板训练图或工具运行图）。\r\n处理：把用到这些图的模板重新训练一次 → 立刻保存；若仍失败，把日志里【保存方案】已释放图像诊断 的几行原样发给我们——它会列出死引用的确切路径。\r\n" + ex.Message
                        : "保存方案失败！原方案文件未被改动。若反复失败，请先重启软件后再保存。\r\n" + ex.Message);
            }
            finally
            {
                保存ToolStripMenuItem.Enabled = true;
            }
        }

        private void button11_Click(object sender, EventArgs e)
        {

        }

        private void comboBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedValueChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button11_Click_1(object sender, EventArgs e)
        {
                // ★第91轮 P1：启动流程进行中收到停止请求（按钮已禁用，这里兜底程序化调用/关闭路径）——
                //   置取消标志让 button1_Click 中止逐路开流，并在收尾走统一停止收口。
                if (System.Threading.Volatile.Read(ref _startFlowRunning) != 0)
                {
                    System.Threading.Interlocked.Exchange(ref _cancelRunStart, 1);
                    try { _logger.WriteLog("启动过程中收到停止请求：取消本次启动"); } catch { }
                }
                // ★第89轮 P0-3：停止运行一开始就置位运行态/全部 yun/撤防/清 pending/排空队列，并持 _cameraLock
                //   统一停流，避免循环停流期间看门狗/重连/PLC 继续触发，或并发操作 SDK 原生句柄。
                AdvanceExecutionEpoch();   // ★第90轮 P1-2：旧运行在途异步任务全部作废
                try { _jobs.yunxing = false; } catch { }
                try
                {
                    int _stopCount = _jobs != null && _jobs.Myjobs != null ? Math.Min(12, _jobs.Myjobs.Length) : 0;
                    for (int _si = 0; _si < _stopCount; _si++)
                    {
                        if (_jobs.Myjobs[_si] == null) continue;
                        _jobs.Myjobs[_si].yun = 0;
                        _jobs.Myjobs[_si].trriger = 0;
                        // ★第91轮 P0：全局停止不再置人工停采标志（仅单路 StopGrabFor 置位），
                        //   否则运行中某路首次开流失败后，重连永远被该标志挡住而不开流。
                        System.Threading.Volatile.Write(ref _grabRecoveryPending[_si], 0);
                    }
                }
                catch { }
                try { DisarmCommTrigger(); } catch { }
                try { DrainPendingFrames(); } catch { }
                StopAllGrabsForRunStop();
                try
                {
                    checkBox70.CheckState = CheckState.Checked;
                    if (m_bGrabbing1 == true)
                    {
                        // ch:标志位设为false | en:Set flag bit false
                        m_bGrabbing1 = false;
                        // m_hReceiveThread.Join();
                        // ch:停止采集 | en:Stop Grabbing
                        int nRet = _cameraCtrl.Cameras[0].MV_CC_StopGrabbing_NET();
                        if (nRet != MyCamera.MV_OK)
                        {
                            ShowErrorMsg("Stop Grabbing Fail!", nRet);
                        }
                    }

                    bnStartGrab1.Enabled = false;
                    bnStopGrab1.Enabled = false;
                    this.Invoke(new Action(() =>
                    {
                        // 更新UI操作
                        button11.BackColor = Color.Green;
                        button1.Text = "运行";
                        button1.BackColor = Color.LightGreen;
                    }));

                    _jobs.myjob1.yun = 0;
                    // 停止时复位所有相机 IO 输出（防止输出线保持高电平无法恢复）
                    ResetMyJobOutputs();

                }
                catch (Exception ex)
                {
                    bnStartGrab1.Enabled = false;
                    bnStopGrab1.Enabled = false;
                    _jobs.myjob1.yun = 0;
                    _logger.WriteLog("相机1停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 1)
                    {
                        if (m_bGrabbing2 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing2 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[1].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab2.Enabled = false;
                        bnStopGrab2.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.Text = "运行";
                            button1.BackColor = Color.LightGreen;
                        }));


                        _jobs.myjob2.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab2.Enabled = false;
                    bnStopGrab2.Enabled = false;
                    _jobs.myjob2.yun = 0;
                    _logger.WriteLog("相机2停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 2)
                    {
                        if (m_bGrabbing3 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing3 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[2].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab3.Enabled = false;
                        bnStopGrab3.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob3.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab3.Enabled = false;
                    bnStopGrab3.Enabled = false;
                    _jobs.myjob3.yun = 0;
                    _logger.WriteLog("相机3停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 3)
                    {
                        if (m_bGrabbing4 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing4 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[3].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab4.Enabled = false;
                        bnStopGrab4.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob4.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab4.Enabled = false;
                    bnStopGrab4.Enabled = false;
                    _jobs.myjob4.yun = 0;
                    _logger.WriteLog("相机4停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 4)
                    {
                        if (m_bGrabbing5 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing5 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[4].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab5.Enabled = false;
                        bnStopGrab5.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob5.yun = 0;
                    }
                }
                catch (Exception ex)
                {
                    bnStartGrab5.Enabled = false;
                    bnStopGrab5.Enabled = false;
                    _jobs.myjob5.yun = 0;
                    _logger.WriteLog("相机5停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 5)
                    {
                        if (m_bGrabbing6 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing6 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[5].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab6.Enabled = false;
                        bnStopGrab6.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob6.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab6.Enabled = false;
                    bnStopGrab6.Enabled = false;
                    _jobs.myjob6.yun = 0;
                    _logger.WriteLog("相机6停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 6)
                    {
                        if (m_bGrabbing7 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing7 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[6].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab7.Enabled = false;
                        bnStopGrab7.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob7.yun = 0;
                    }
                }
                catch (Exception ex)
                {
                    bnStartGrab7.Enabled = false;
                    bnStopGrab7.Enabled = false;
                    _jobs.myjob7.yun = 0;
                    _logger.WriteLog("相机7停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 7)
                    {
                        if (m_bGrabbing8 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing8 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[7].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab8.Enabled = false;
                        bnStopGrab8.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob8.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab8.Enabled = false;
                    bnStopGrab8.Enabled = false;
                    _jobs.myjob8.yun = 0;
                    _logger.WriteLog("相机8停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 8)
                    {
                        if (m_bGrabbing9 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing9 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[8].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab9.Enabled = false;
                        bnStopGrab9.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob9.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab9.Enabled = false;
                    bnStopGrab9.Enabled = false;
                    _jobs.myjob9.yun = 0;
                    _logger.WriteLog("相机9停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 9)
                    {
                        if (m_bGrabbing10 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing10 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[9].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab10.Enabled = false;
                        bnStopGrab10.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob10.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab10.Enabled = false;
                    bnStopGrab10.Enabled = false;
                    _jobs.myjob10.yun = 0;
                    _logger.WriteLog("相机10停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 10)
                    {
                        if (m_bGrabbing11 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing11 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[10].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab11.Enabled = false;
                        bnStopGrab11.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob11.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab11.Enabled = false;
                    bnStopGrab11.Enabled = false;
                    _jobs.myjob11.yun = 0;
                    _logger.WriteLog("相机11停止" + ex.Message);
                }
                ;
                try
                {
                    if (manager1.JobCount > 11)
                    {
                        if (m_bGrabbing12 == true)
                        {
                            // ch:标志位设为false | en:Set flag bit false
                            m_bGrabbing12 = false;
                            // ch:停止采集 | en:Stop Grabbing
                            int nRet = _cameraCtrl.Cameras[11].MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                            {
                                ShowErrorMsg("Stop Grabbing Fail!", nRet);
                            }
                        }

                        bnStartGrab12.Enabled = false;
                        bnStopGrab12.Enabled = false;
                        this.Invoke(new Action(() =>
                        {
                            // 更新UI操作
                            button11.BackColor = Color.Green;
                            button1.BackColor = Color.LightGreen;
                            button1.Text = "运行";
                        }));


                        _jobs.myjob12.yun = 0;
                    }

                }
                catch (Exception ex)
                {
                    bnStartGrab12.Enabled = false;
                    bnStopGrab12.Enabled = false;
                    _jobs.myjob12.yun = 0;
                    _logger.WriteLog("相机12停止" + ex.Message);
                }
                ;
                _jobs.yunxing = false;
                DisarmCommTrigger();
                // ★第89轮 P0-1：停止完成恢复“关闭相机”按钮（仅在仍有已打开相机且未运行时可点）
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        this.Invoke(new Action(() => { try { bnClose.Enabled = !_jobs.yunxing && CountOpenedCameras() > 0; } catch { } }));
                }
                catch { }
                numericUpDown3.Enabled = true;
                checkedListBox1.Enabled = true;
                if (存图测试1ToolStripMenuItem.Checked == false)
                    存图测试1ToolStripMenuItem_Click(null, null);
        }        

        private void button3_KeyDown(object sender, KeyEventArgs e)
        {
            // button3.BackColor = Color.Green;
        }

        private void button3_KeyUp(object sender, KeyEventArgs e)
        {
            // button3.BackColor = Color.LightGreen;
        }

        private void 触发设置ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (触发设置ToolStripMenuItem.CheckState == CheckState.Checked)
            {
                comboBox1.Enabled = false;
                comboBox4.Enabled = false;
                comboBox5.Enabled = false;
                comboBox8.Enabled = false;
                comboBox25.Enabled = false;
                comboBox28.Enabled = false;
                comboBox31.Enabled = false;
                comboBox34.Enabled = false;
                comboBox43.Enabled = false;
                comboBox47.Enabled = false;
                comboBox51.Enabled = false;
                comboBox55.Enabled = false;
                触发设置ToolStripMenuItem.Checked = false;
            }
            else
            {
                comboBox1.Enabled = true;
                comboBox4.Enabled = true;
                comboBox5.Enabled = true;
                comboBox8.Enabled = true;
                comboBox25.Enabled = true;
                comboBox28.Enabled = true;
                comboBox31.Enabled = true;
                comboBox34.Enabled = true;
                comboBox43.Enabled = true;
                comboBox47.Enabled = true;
                comboBox51.Enabled = true;
                comboBox55.Enabled = true;
                触发设置ToolStripMenuItem.Checked = true;

            }

        }

        private void 存图测试1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (存图测试1ToolStripMenuItem.CheckState == CheckState.Checked)
            {
                listBox4.Visible = false; listBox5.Visible = false;
                textBox2.Visible = false;
                listBox5.Visible = false;
                textBox10.Visible = false;
                listBox8.Visible = false;
                textBox12.Visible = false;
                listBox9.Visible = false;
                textBox17.Visible = false;
                listBox10.Visible = false;
                listBox11.Visible = false;
                listBox12.Visible = false;
                listBox13.Visible = false;
                textBox22.Visible = false;
                textBox28.Visible = false;
                textBox34.Visible = false;
                textBox40.Visible = false;
                listBox19.Visible = false;
                textBox43.Visible = false;
                listBox20.Visible = false;
                textBox46.Visible = false;
                listBox21.Visible = false;
                textBox49.Visible = false;
                listBox22.Visible = false;
                textBox52.Visible = false;
                button8.Visible = false;
                button10.Visible = false;
                button13.Visible = false;
                button23.Visible = false;
                button24.Visible = false;
                button25.Visible = false;
                button22.Visible = false;
                button26.Visible = false;
                button27.Visible = false;
                button37.Visible = false;
                button38.Visible = false;
                button39.Visible = false;
                button36.Visible = false;
                button40.Visible = false;
                button41.Visible = false;
                button52.Visible = false;
                button53.Visible = false;
                button54.Visible = false;
                button65.Visible = false;
                button66.Visible = false;
                button67.Visible = false;
                button78.Visible = false;
                button79.Visible = false;
                button80.Visible = false;
                button85.Visible = false;
                button90.Visible = false;
                button91.Visible = false;
                button92.Visible = false;
                button97.Visible = false;
                button98.Visible = false;
                button99.Visible = false;
                button104.Visible = false;
                button105.Visible = false;
                button106.Visible = false;
                button111.Visible = false;
                button112.Visible = false;
                dataGridView1.Visible = true;
                dataGridView2.Visible = true;
                dataGridView3.Visible = true;
                dataGridView4.Visible = true;
                dataGridView5.Visible = true;
                dataGridView6.Visible = true;
                dataGridView7.Visible = true;
                dataGridView8.Visible = true;
                checkBox11.Visible = true;
                checkBox8.Visible = true;
                checkBox56.Visible = true;
                checkBox57.Visible = true;
                checkBox58.Visible = true;
                checkBox59.Visible = true;
                checkBox60.Visible = true;
                checkBox61.Visible = true;
                dataGridView9.Visible = true;
                dataGridView10.Visible = true;
                dataGridView11.Visible = true;
                dataGridView12.Visible = true;
                checkBox73.Visible = true;
                checkBox79.Visible = true;
                checkBox85.Visible = true;
                checkBox91.Visible = true;
                存图测试1ToolStripMenuItem.Checked = false;
            }
            else
            {
                listBox5.Visible = true;
                textBox10.Visible = true;
                listBox4.Visible = true;
                textBox2.Visible = true;
                listBox8.Visible = true;
                textBox12.Visible = true;
                listBox9.Visible = true;
                textBox17.Visible = true;
                listBox10.Visible = true;
                listBox11.Visible = true;
                listBox12.Visible = true;
                listBox13.Visible = true;
                textBox22.Visible = true;
                textBox28.Visible = true;
                textBox34.Visible = true;
                textBox40.Visible = true;
                button8.Visible = true;
                button10.Visible = true;
                button13.Visible = true;
                button23.Visible = true;
                button24.Visible = true;
                button25.Visible = true;
                button22.Visible = true;
                button26.Visible = true;
                button27.Visible = true;
                button37.Visible = true;
                button38.Visible = true;
                button39.Visible = true;
                button36.Visible = true;
                button40.Visible = true;
                button41.Visible = true;
                button52.Visible = true;
                button53.Visible = true;
                button54.Visible = true;
                button65.Visible = true;
                button66.Visible = true;
                button67.Visible = true;
                button78.Visible = true;
                button79.Visible = true;
                button80.Visible = true;
                listBox19.Visible = true;
                textBox43.Visible = true;
                listBox20.Visible = true;
                textBox46.Visible = true;
                listBox21.Visible = true;
                textBox49.Visible = true;
                listBox22.Visible = true;
                textBox52.Visible = true;
                button85.Visible = true;
                button90.Visible = true;
                button91.Visible = true;
                button92.Visible = true;
                button97.Visible = true;
                button98.Visible = true;
                button99.Visible = true;
                button104.Visible = true;
                button105.Visible = true;
                button106.Visible = true;
                button111.Visible = true;
                button112.Visible = true;
                dataGridView1.Visible = false;
                dataGridView2.Visible = false;
                dataGridView3.Visible = false;
                dataGridView4.Visible = false;
                dataGridView5.Visible = false;
                dataGridView6.Visible = false;
                dataGridView7.Visible = false;
                dataGridView8.Visible = false;
                checkBox11.Visible = false;
                checkBox8.Visible = false;
                checkBox56.Visible = false;
                checkBox57.Visible = false;
                checkBox58.Visible = false;
                checkBox59.Visible = false;
                checkBox60.Visible = false;
                checkBox61.Visible = false;
                dataGridView9.Visible = false;
                dataGridView10.Visible = false;
                dataGridView11.Visible = false;
                dataGridView12.Visible = false;
                checkBox73.Visible = false;
                checkBox79.Visible = false;
                checkBox85.Visible = false;
                checkBox91.Visible = false;
                存图测试1ToolStripMenuItem.Checked = true;

            }
        }

        private void 输出时间ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (输出时间ToolStripMenuItem.CheckState == CheckState.Checked)
            {
                nudOutTime.Enabled = false;
                nudContOut.Enabled = false;
                输出时间ToolStripMenuItem.Checked = false;
            }
            else
            {
                nudOutTime.Enabled = true;
                nudContOut.Enabled = true;
                输出时间ToolStripMenuItem.Checked = true;

            }
        }

        private void rOI设置ToolStripMenuItem_Click(object sender, EventArgs e)
        {

            if (rOI设置ToolStripMenuItem.CheckState == CheckState.Checked)
            {
                pma = null;
                SetRoiMenuEditSlot(-1);
                if (cra != null)   // 未设置过 ROI 时 cra 为 null，避免空引用
                {
                    cra.Interactive = false;
                    cra = null;
                }
                rOI设置ToolStripMenuItem.Checked = false;
            }
            else
            {
                // ★第73轮：修闪退——CogToolCollection 用字符串索引取工具时，名字不存在会抛
                //   IndexOutOfRangeException（现场 2026-12-10 18:08 的崩溃栈就是这里：
                //   CogToolCollection.get_Item → rOI设置ToolStripMenuItem_Click）。
                //   原实现用 try/catch 兜第二个名字，两个名字都不存在时 catch 里再抛就直接闪退。
                //   现改为逐个名字安全取（每次单独兜异常），取不到/类型不符都只提示，不再崩溃。
                if (_jobs.myjob1 == null || _jobs.myjob1.block == null)
                {
                    MessageBox.Show("当前方案未加载，无法设置 ROI");
                    rOI设置ToolStripMenuItem.Checked = false;
                    SetRoiMenuEditSlot(-1);
                    return;
                }
                pma = TryGetPMAlignTool(_jobs.myjob1.block, "CogPMAlignTool1")
                    ?? TryGetPMAlignTool(_jobs.myjob1.block, "模版匹配");
                if (pma == null)
                {
                    MessageBox.Show("当前方案中未找到模板匹配工具（CogPMAlignTool1/模版匹配），请确认方案内容");
                    rOI设置ToolStripMenuItem.Checked = false;
                    SetRoiMenuEditSlot(-1);
                    return;
                }
                var roi = pma.SearchRegion as CogRectangleAffine;
                if (roi == null)
                {
                    MessageBox.Show("模板匹配工具的搜索区域不是矩形（CogRectangleAffine），无法交互调整");
                    rOI设置ToolStripMenuItem.Checked = false;
                    SetRoiMenuEditSlot(-1);
                    return;
                }
                SetRoiMenuEditSlot(0);
                rOI设置ToolStripMenuItem.Checked = true;
                cra = roi;
                cra.Interactive = true;
                cra.SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                cra.SelectedSpaceName = "#";//设置形状的坐标空间
                cra.GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                if (cogRecordDisplay1 != null)
                    cogRecordDisplay1.InteractiveGraphics.Add(cra, "roi", false);
            }
        }

        /// <summary>★第73轮：按名字安全取模板匹配工具——工具不存在时 VisionPro 抛 IndexOutOfRangeException，
        /// 这里单次兜住返回 null，绝不让“方案里没有该工具”变成闪退。</summary>
        private static CogPMAlignTool TryGetPMAlignTool(CogToolBlock block, string name)
        {
            if (block == null || block.Tools == null || string.IsNullOrEmpty(name)) return null;
            try
            {
                return block.Tools[name] as CogPMAlignTool;
            }
            catch
            {
                return null;
            }
        }
        private void roiset2(CogToolBlock blocktool, ICogTool tool, bool check, CogRecordDisplay record)
        {
            if (record == null || tool == null) return;   // 显示目标或工具为空时跳过
            CogPMAlignTool Pmatemp1;
            CogBlobTool Blobtemp1;
            CogPMAlignMultiTool multipm;
            Dictionary<string, ICogRegion> cra2 = new Dictionary<string, ICogRegion>();
            cra2.Add("Cognex.VisionPro.CogRectangleAffine", new CogRectangleAffine());
            cra2.Add("Cognex.VisionPro.CogPolygon", new CogPolygon());
            cra2.Add("Cognex.VisionPro.CogRectangle", new CogRectangle());
            cra2.Add("Cognex.VisionPro.CogCircle", new CogCircle());
            if (check == true)
            {
                if (tool is CogPMAlignTool)
                {
                    Pmatemp1 = tool as CogPMAlignTool;
                    if (Pmatemp1.SearchRegion == null || Pmatemp1.InputImage == null)
                    {
                        MessageBox.Show("该工具未设置搜索区域或未运行检测，无法显示ROI");
                        return;
                    }
                    switch (Pmatemp1.SearchRegion.GetType().ToString())

                    {
                        case "Cognex.VisionPro.CogRectangleAffine":
                            cra2[Pmatemp1.SearchRegion.GetType().ToString()] = (CogRectangleAffine)Pmatemp1.SearchRegion;
                            ((CogRectangleAffine)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogRectangleAffine)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangleAffine)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedSpaceName = Pmatemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogRectangleAffine)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangleAffine)cra2[Pmatemp1.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogPolygon":
                            cra2[Pmatemp1.SearchRegion.GetType().ToString()] = (CogPolygon)Pmatemp1.SearchRegion;
                            ((CogPolygon)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogPolygon)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogPolygon)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedSpaceName = Pmatemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogPolygon)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogPolygonDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogPolygon)cra2[Pmatemp1.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogRectangle":
                            cra2[Pmatemp1.SearchRegion.GetType().ToString()] = (CogRectangle)Pmatemp1.SearchRegion;
                            ((CogRectangle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogRectangle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedSpaceName = Pmatemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogRectangle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogRectangleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogCircle":
                            cra2[Pmatemp1.SearchRegion.GetType().ToString()] = (CogCircle)Pmatemp1.SearchRegion;
                            ((CogCircle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogCircle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogCircle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).SelectedSpaceName = Pmatemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogCircle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogCircleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogCircle)cra2[Pmatemp1.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        default:
                            break;
                    };

                }
                else if (tool is CogBlobTool)
                {
                    Blobtemp1 = tool as CogBlobTool;
                    if (Blobtemp1.Region == null || Blobtemp1.InputImage == null)
                    {
                        MessageBox.Show("该工具未设置区域或未运行检测，无法显示ROI");
                        return;
                    }
                    switch (Blobtemp1.Region.GetType().ToString())

                    {
                        case "Cognex.VisionPro.CogRectangleAffine":
                            cra2[Blobtemp1.Region.GetType().ToString()] = (CogRectangleAffine)Blobtemp1.Region;
                            ((CogRectangleAffine)cra2[Blobtemp1.Region.GetType().ToString()]).Interactive = true;
                            ((CogRectangleAffine)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangleAffine)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedSpaceName = Blobtemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogRectangleAffine)cra2[Blobtemp1.Region.GetType().ToString()]).GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangleAffine)cra2[Blobtemp1.Region.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogPolygon":
                            cra2[Blobtemp1.Region.GetType().ToString()] = (CogPolygon)Blobtemp1.Region;
                            ((CogPolygon)cra2[Blobtemp1.Region.GetType().ToString()]).Interactive = true;
                            ((CogPolygon)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogPolygon)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedSpaceName = Blobtemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogPolygon)cra2[Blobtemp1.Region.GetType().ToString()]).GraphicDOFEnable = CogPolygonDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogPolygon)cra2[Blobtemp1.Region.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogRectangle":
                            cra2[Blobtemp1.Region.GetType().ToString()] = (CogRectangle)Blobtemp1.Region;
                            ((CogRectangle)cra2[Blobtemp1.Region.GetType().ToString()]).Interactive = true;
                            ((CogRectangle)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangle)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedSpaceName = Blobtemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogRectangle)cra2[Blobtemp1.Region.GetType().ToString()]).GraphicDOFEnable = CogRectangleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangle)cra2[Blobtemp1.Region.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogCircle":
                            cra2[Blobtemp1.Region.GetType().ToString()] = (CogCircle)Blobtemp1.Region;
                            ((CogCircle)cra2[Blobtemp1.Region.GetType().ToString()]).Interactive = true;
                            ((CogCircle)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogCircle)cra2[Blobtemp1.Region.GetType().ToString()]).SelectedSpaceName = Blobtemp1.InputImage.SelectedSpaceName;//设置形状的坐标空间
                            ((CogCircle)cra2[Blobtemp1.Region.GetType().ToString()]).GraphicDOFEnable = CogCircleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogCircle)cra2[Blobtemp1.Region.GetType().ToString()]), "roi", false);
                            break;
                        default:
                            break;
                    };
                }
                else if (tool is CogPMAlignMultiTool)
                {
                    multipm = tool as CogPMAlignMultiTool;
                    if (multipm.SearchRegion == null)
                    {
                        MessageBox.Show("该工具未设置搜索区域，无法显示ROI");
                        return;
                    }
                    switch (multipm.SearchRegion.GetType().ToString())

                    {
                        case "Cognex.VisionPro.CogRectangleAffine":
                            cra2[multipm.SearchRegion.GetType().ToString()] = (CogRectangleAffine)multipm.SearchRegion;
                            ((CogRectangleAffine)cra2[multipm.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogRectangleAffine)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangleAffine)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedSpaceName = ".";//设置形状的坐标空间
                            ((CogRectangleAffine)cra2[multipm.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangleAffine)cra2[multipm.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogPolygon":
                            cra2[multipm.SearchRegion.GetType().ToString()] = (CogPolygon)multipm.SearchRegion;
                            ((CogPolygon)cra2[multipm.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogPolygon)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogPolygon)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedSpaceName = ".";//设置形状的坐标空间
                            ((CogPolygon)cra2[multipm.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogPolygonDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogPolygon)cra2[multipm.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogRectangle":
                            cra2[multipm.SearchRegion.GetType().ToString()] = (CogRectangle)multipm.SearchRegion;
                            ((CogRectangle)cra2[multipm.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogRectangle)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogRectangle)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedSpaceName = ".";//设置形状的坐标空间
                            ((CogRectangle)cra2[multipm.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogRectangleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogRectangle)cra2[multipm.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        case "Cognex.VisionPro.CogCircle":
                            cra2[multipm.SearchRegion.GetType().ToString()] = (CogCircle)multipm.SearchRegion;
                            ((CogCircle)cra2[multipm.SearchRegion.GetType().ToString()]).Interactive = true;
                            ((CogCircle)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                            ((CogCircle)cra2[multipm.SearchRegion.GetType().ToString()]).SelectedSpaceName = ".";//设置形状的坐标空间
                            ((CogCircle)cra2[multipm.SearchRegion.GetType().ToString()]).GraphicDOFEnable = CogCircleDOFConstants.All;
                            record.InteractiveGraphics.Add(((CogCircle)cra2[multipm.SearchRegion.GetType().ToString()]), "roi", false);
                            break;
                        default:
                            break;
                    };
                }
            }
        }
        private void roiset1(CogToolBlock blocktool, string name, bool check)
        {
            CogPMAlignTool Pmatemp1;
            CogBlobTool Blobtemp1;
            if (check == true)
            {
                if (name.Contains("CogPMAlignTool") || name.Contains("定位") || name.Contains("模板"))
                {
                    if (!blocktool.Tools.Cast<ICogTool>().Any(t => t.Name == name)) return;
                    Pmatemp1 = blocktool.Tools[name] as CogPMAlignTool;
                    if (Pmatemp1 == null || Pmatemp1.SearchRegion == null) return;   // 未设置搜索区域时跳过
                    cra = Pmatemp1.SearchRegion as CogRectangleAffine;
                    if (cra == null) return;   // 非矩形搜索区域暂不在此界面显示
                    cra.Interactive = true;
                    cra.SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                    cra.SelectedSpaceName = "#";//设置形状的坐标空间
                    cra.GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                    cogRecordDisplay1.InteractiveGraphics.Add(cra, "roi", false);
                }
                if (name.Contains("CogBlobTool") || name.Contains("斑点"))
                {
                    if (!blocktool.Tools.Cast<ICogTool>().Any(t => t.Name == name)) return;
                    Blobtemp1 = blocktool.Tools[name] as CogBlobTool;
                    if (Blobtemp1 == null || Blobtemp1.Region == null) return;   // 未设置区域时跳过
                    cra = Blobtemp1.Region as CogRectangleAffine;
                    if (cra == null) return;   // 非矩形区域暂不在此界面显示
                    cra.Interactive = true;
                    cra.SelectedColor = CogColorConstants.Yellow;//选中时图形的颜色
                    cra.SelectedSpaceName = "#";//设置形状的坐标空间
                    cra.GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
                    cogRecordDisplay1.InteractiveGraphics.Add(cra, "roi", false);
                }
            }
            else
            {
                if (cra != null)
                {
                    cra.Interactive = false;
                    cra = null;
                }
            }
        }
        private void 注销ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frm5.mark = 0;
            this.Invoke(new Action(() =>
            {
                设置ToolStripMenuItem.Enabled = false;
                numericUpDown22.Enabled = false;
                button31.Enabled = false;
                nudOutTime.Enabled = false;
                nudContOut.Enabled = false;
                comboBox1.Enabled = false;
                comboBox4.Enabled = false;
                comboBox5.Enabled = false;
                comboBox8.Enabled = false;
                触发设置ToolStripMenuItem.Checked = false;
                输出时间ToolStripMenuItem.Checked = false;
                存图测试1ToolStripMenuItem.Checked = false;

                rOI设置ToolStripMenuItem.Checked = false;
                foreach (Control item in this.panel1.Controls)
                {
                    if (item is Form)
                    {
                        ((Form)item).Close();
                    }
                }

                groupBox1.Visible = true;
                groupBox5.Visible = true;
                groupBox7.Visible = true;
                groupBox8.Visible = true;
                groupBox18.Visible = true;
                groupBox19.Visible = true;
                groupBox20.Visible = true;
                groupBox21.Visible = true;
                groupBox22.Visible = true;
                groupBox27.Visible = true;
                groupBox28.Visible = true;
                groupBox29.Visible = true;
            }));
        }

        private void 用户登录ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (frm5.Visible == false)
                frm5.Visible = true;
            else
                frm5.Visible = false;
        }

        private void timer6_Tick(object sender, EventArgs e)
        {
            if (button1.Text == "运行中")
                frm5.monitor = 1;
            else
                frm5.monitor = 0;
            //this.Invoke(new Action(() =>
            // {

            // }));
        }

        private void button5_Click_1(object sender, EventArgs e)
        {
            // ★第30轮：整个解码流程只用这一个"今天"快照（原实现门槛与 [1]/4、[1]/3 三次写入各读一次
            //   DateTime.Now，跨午夜或恰好落在联网校时中间时会写出互相矛盾的起始日/上次运行日）
            int nowOa = (int)DateTime.Now.ToOADate();
            if (nowOa > 44460 && textBox4.Text.Trim().Length > 10)
            {
                try
                {
                    if (textBox7.Text.Trim().Length > 2)
                    {
                        string inputCode = textBox4.Text.Trim();

                        // ★ 安全解析到期日期
                        int time111 = 0;
                        string last2 = inputCode.Substring(inputCode.Length - 2);
                        if (!int.TryParse(last2, out time111) || time111 < 0 || time111 + 5 > inputCode.Length)
                        {
                            MessageBox.Show("解码失败：加密码格式不正确！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        string dateStr = inputCode.Substring(time111, 5);
                        int expiryDate = 0;
                        if (!int.TryParse(dateStr, out expiryDate) || expiryDate <= 0)
                        {
                            MessageBox.Show("解码失败：加密码中的日期无效！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        // ★第30轮：时钟不可信时拒绝写盘——本方法把"今天"直写 [1]/4(上次运行日) 和 [1]/3(起始日)，
                        //   BIOS 时钟跑到未来时手动解锁会把未来日期钉进 test.ini，之后时钟纠正就恒有 v3>now：
                        //   判定式永远不通过，而 6 秒重判和 5 分钟自愈都在等一个不会再来的校时，只能再次手动解锁。
                        //   这正是④要消灭的锁死模式，只是从"手动解码"这条路径漏进来。
                        if (!AuthSystemDateLooksSane(nowOa))
                        {
                            _logger.WriteLog("解码: 系统日期不可信(年份窗口外)，已拒绝写入授权数据");
                            MessageBox.Show("解码失败：系统日期异常（" + DateTime.Now.ToString("yyyy-MM-dd")
                                + "），请先联网校准系统时间后再解码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        // ★ 确保 duini 已初始化（与启动读取同一路径，见 AuthIniPath）
                        string authIniPath = AuthIniPath();
                        try
                        {
                            if (string.IsNullOrEmpty(duini.FileName))
                                duini.ReadINIFile(authIniPath);
                        }
                        catch { }

                        // ★ 先写 test.ini（授权数据），再写 code.ini（加密码）
                        bool testIniOk = false;
                        try
                        {
                            duini.WriteString("1", "4", nowOa.ToString());
                            duini.WriteString("1", "3", nowOa.ToString());
                            duini.WriteString("1", "2", expiryDate.ToString());
                            duini.WriteString("1", "1", textBox7.Text.Trim());
                            testIniOk = true;
                            _logger.WriteLog("解码: 授权数据已写入 到期日期=" + AuthDateText(expiryDate)
                                + " 起始日/上次运行日=" + AuthDateText(nowOa));
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog("解码: 写test.ini失败(" + authIniPath + "): " + ex.Message);
                        }

                        // ★ 再写 code.ini（加密码）
                        bool codeIniOk = false;
                        try
                        {
                            _config.WriteString("code1", "code2", inputCode);
                            codeIniOk = true;
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog("解码: 写code.ini失败: " + ex.Message);
                        }

                        if (testIniOk && codeIniOk)
                        {
                            MessageBox.Show("解码结束，请重启软件!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else if (testIniOk && !codeIniOk)
                        {
                            MessageBox.Show("授权数据已写入，但加密码写入失败，请重试!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        else
                        {
                            MessageBox.Show("授权数据写入失败，请以管理员身份运行权限开通工具后重试！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    else
                    {
                        MessageBox.Show("解码失败，请填写备注!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("解码按钮异常: " + ex.Message);
                    MessageBox.Show("解码异常: " + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                // ★第31轮 S1：外层门槛原先静默——系统日期慢过门槛线（时钟掉回出厂年份）或加密码没填够时，
                //   点"解码"没有任何反应，与"年份窗口外会弹框"体验不一致，现场只能反复空点按钮。
                if (textBox4.Text.Trim().Length <= 10)
                {
                    _logger.WriteLog("解码: 加密码长度不足，未执行解码");
                    MessageBox.Show("解码失败：请先输入完整的加密码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    _logger.WriteLog("解码: 系统日期过早(门槛外)，已拒绝执行解码");
                    MessageBox.Show("解码失败：系统日期异常（" + DateTime.Now.ToString("yyyy-MM-dd")
                        + "），请先联网校准系统时间后再解码！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        CogRectangleAffine cra;

        private void rOIToolStripMenuItem_Click(object sender, EventArgs e)
        {
            cra = new CogRectangleAffine();
            cra = (CogRectangleAffine)pma.SearchRegion;
            // cra.SetCenterLengthsRotationSkew(50, 50, 100, 100, 0, 0);
            cra.Interactive = true;
            cra.GraphicDOFEnable = CogRectangleAffineDOFConstants.All;
            cogRecordDisplay1.InteractiveGraphics.Add(cra, "roi", false);
        }

        private void 存图测试2ToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void 另存为ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // ★R5 修复（2026-09-23 第24轮）：同"保存"——切换在途/manager1 非 Loaded 时不得序列化。
            if (SchemeSwitchInProgressForSave())
            {
                MessageBox.Show("方案正在切换或尚未加载完成，不能另存为。请等待切换结束后重试。", "提示");
                return;
            }
            // ★R4 修复②（第24轮复审）：快照共享字段——文件框(消息泵)返回后若闸2 拒绝，
            //   path_1/label/wenjianjia 已被改成新文件 C，必须回滚，否则在途切换完成时
            //   配置/界面会把 C 记成已加载方案（错位）。
            string _saOldPath = path_1, _saOldDir = wenjianjia;
            string _saOldL75 = label75.Text, _saOldL173 = label173.Text;
            SaveFileDialog openFileDialog = new SaveFileDialog();
            openFileDialog.RestoreDirectory = true;
            openFileDialog.Filter = "VP vpp File|*.vpp*";
            DialogResult openFileRes = openFileDialog.ShowDialog();
            if (DialogResult.OK == openFileRes)
            {
                if (openFileDialog.FileName != "")
                {
                    if (!openFileDialog.FileName.Contains(".vpp"))
                    {
                        openFileDialog.FileName = openFileDialog.FileName + ".vpp";
                        path_1 = openFileDialog.FileName;
                    }
                    else
                        path_1 = openFileDialog.FileName;
                }
                if (label75.Text != openFileDialog.FileName.Split('\\').Last())
                {
                    label75.Text = openFileDialog.FileName.Split('\\').Last();
                    label173.Text = openFileDialog.FileName;
                }
                try
                {
                    wenjianjia = Path.GetDirectoryName(path_1);
                    _logger.WriteLog("方案文件夹:" + wenjianjia);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog(ex.Message);
                }
            }
            else
                return;
            // ★R5：ShowDialog 是消息泵——等待期间 PLC 触发的切型可能已启动（且 path_1 刚被改成新文件），
            //   此处再判一次，绝不在切换在途时序列化 manager1。
            if (SchemeSwitchInProgressForSave())
            {
                // ★R4 修复②：拒绝即回滚对话框期间被改写的共享字段，界面/配置与切换前一致。
                path_1 = _saOldPath;
                wenjianjia = _saOldDir;
                label75.Text = _saOldL75;
                label173.Text = _saOldL173;
                _logger.WriteLog("另存为中止：文件框打开期间方案切换启动，未序列化，path_1/界面已回滚为切换前状态");
                MessageBox.Show("方案切换已开始，另存为已取消。请在切换完成后重新另存。", "提示");
                return;
            }
            try
            {
                // ★G4 修复（2026-09-23）：同"保存"菜单——序列化前排空在途检测，防止与 block.Run 并发损坏方案
                bool saveNeedResume = !_inspectionLifecycle.IsPaused;
                if (saveNeedResume) _inspectionLifecycle.StopAccepting();
                try
                {
                    // ★R5 修复②（第24轮复审）：超时 throw 移入内层 try——原写法跳过 finally 的 Resume，
                    //   一次静止等待超时即永久停检（同"保存"处，已一并修正）。
                    if (saveNeedResume && !_inspectionLifecycle.WaitForIdle(5000))
                        throw new TimeoutException("另存为中止：等待在途检测静止超时(5s)，检测仍在运行，此时序列化可能写坏方案");
                    // ★第49轮：同"保存"菜单——取消保存前清洗（够不到 Multi 深层模板训练图）。
                    // ★第51轮：训练图存活改由"退役帧不 Dispose、交给 GC"保证（见 RetireInputImage），
                    //   不存在"编辑会话/启动检测"这类时机问题（第51.2轮已清理该陈旧措辞）。
                    // ★第47轮：原子写——先写 .saving 临时文件，全部成功才替换目标（旧文件滚动 .bak）。
                    //   现场"一保存就把好方案写成残文件"即因直写目标、序列化中途异常留半截所致。
                    AtomicFileSave.Write(path_1, tmp => CogSerializer.SaveObjectToFile(manager1, tmp));
                    _config.WriteString("path", "path_1", path_1);
                }
                finally
                {
                    if (saveNeedResume) ResumeInspectionAfterPurge();
                }
            }
            catch (Exception ex)
            {
                // ★第26轮#13：序列化失败（磁盘满/无权限/路径非法）时，新文件其实不存在或内容不完整，
                //   但 path_1/label75/label173/wenjianjia 已指向它——界面声称"当前方案=新文件"，
                //   此后点【保存】会把内存里仍存活的旧 manager1 静默写进该文件（覆盖用户方案），
                //   且 WriteString 被跳过导致 ini 与内存不一致。一律回滚为另存为之前的快照。
                path_1 = _saOldPath;
                wenjianjia = _saOldDir;
                label75.Text = _saOldL75;
                label173.Text = _saOldL173;
                // ★第47轮：原子写保证目标文件未被改动；此处回滚的是内存/界面状态。
                // ★第48轮复审：同"保存"——IntegrityLost 文案改口（目标文件旧内容需按 .bak 恢复，
                //   "未改动任何文件"此时不成立）；死图像判断顺 InnerException 找三层。
                bool lost = ex is AtomicFileSave.IntegrityLostException;
                bool deadImage = !lost && AtomicFileSave.IsDeadImageException(ex);
                if (deadImage) DiagnoseDeadImages("另存为");   // ★第51轮：同"保存"，只诊断不修改
                _logger.WriteLog("另存为方案失败（path_1/界面已回滚为原方案，未影响在跑的旧方案）"
                    + (lost ? "，目标文件旧内容需按提示用 .bak 核对恢复"
                        : deadImage ? "，方案中仍有已释放的图像引用" : "") + ": " + ex.Message);
                MessageBox.Show(lost
                    ? "另存为失败！已恢复显示原方案，内存未受影响；但目标文件旧内容状态异常，请按消息中的 .bak 备份核对恢复：\r\n" + ex.Message
                    : deadImage
                        ? "另存为失败！已恢复显示原方案，未改动任何文件。\r\n方案中仍有已释放的图像引用（多为模板训练图或工具运行图）。\r\n处理：把用到这些图的模板重新训练一次 → 立刻另存为；若仍失败，把日志里【另存为】已释放图像诊断 的几行原样发给我们——它会列出死引用的确切路径。\r\n" + ex.Message
                        : "另存为失败！已恢复显示原方案，未改动任何文件。若反复失败，请先重启软件后再保存。\r\n" + ex.Message);
            }
        }

        private void 打开ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ManualSchemeSwitchBlockedIfBusy()) return;   // ★R3：在途切换时拒绝，path_1 不动
            string _swOldPath = null, _swTarget = null;      // ★第24轮复审建议②：回滚快照（OK 分支赋值）
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "VP vpp File|*.vpp*";
            DialogResult openFileRes = openFileDialog.ShowDialog();
            if (DialogResult.OK == openFileRes)
            {
                // ★R3 修复②（第24轮复审）：第二道闸——ShowDialog 是消息泵，文件框开着的任意时刻
                //   PLC 可能已切型启动（qiehuanzhong=1）。原入口闸只挡对话框打开前，返回后不复查：
                //   path_1 照改 → 末尾 xinghao_qiehuan 被 CAS 拒绝且不回滚 → 下次"保存"把旧方案
                //   写进用户刚选的文件。与另存为闸2 同法补齐。
                if (ManualSchemeSwitchBlockedIfBusy()) return;
                // ★第24轮复审建议②：改写字段前抓快照，CAS 拒绝分支据此回滚
                _swOldPath = path_1; _swTarget = openFileDialog.FileName;
                label75.Text = openFileDialog.FileName.Split('\\').Last();
                label173.Text = openFileDialog.FileName;
                path_1 = openFileDialog.FileName;
                try
                {
                    wenjianjia = Path.GetDirectoryName(path_1);
                    _logger.WriteLog("方案文件夹:" + wenjianjia);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog(ex.Message);
                }
            }
            else
                return;
            StreamReader sr = null;
            // ★第26轮#12：本段在 path_1 已更新之后、xinghao_qiehuan 之前，原实现整段裸露：
            //   菜单历史文件读/写（只读盘、无权限、盘符不存在）或 DropDownItems 索引一旦抛，
            //   既是 UI 线程未捕获异常（弹 minidump），又让本次切换根本不执行——
            //   留下"path_1 已指向新方案、系统仍在跑旧方案"的错位状态。历史仅为便利功能，
            //   失败只记日志，绝不拦住切换。（原实现另有两处自伤：sr.Dispose() 后再 Close() 必抛，
            //   截断失败的 catch 又对可能为 null 的 stream 二次 Flush/Close。）
            try
            {
                string menuIni = (Path.GetDirectoryName(path_1) ?? "") + "\\Menu.ini";
                try
                {
                    int i = 0;
                    using (sr = new StreamReader(menuIni))
                    {
                        while (sr.Peek() >= 0) { i++; sr.ReadLine(); }
                    }
                    sr = null;
                    if (i > 5)
                    {
                        using (FileStream stream = File.Open(menuIni, FileMode.OpenOrCreate, FileAccess.Write))
                        {
                            stream.Seek(0, SeekOrigin.Begin);
                            stream.SetLength(0);
                            stream.Flush();
                        }
                    }
                }
                catch (Exception exRead)
                {
                    _logger.WriteLog("Menu.ini 历史读取/截断失败（忽略，不影响切换）: " + exRead.Message);
                }
                var historyItems = this.设置ToolStripMenuItem.DropDownItems;
                bool needAppend = historyItems.Count == 0
                    || historyItems[historyItems.Count - 1].Text != path_1;
                if (needAppend)
                {
                    using (StreamWriter s = new StreamWriter(menuIni, true))
                    {
                        s.WriteLine(path_1);
                        s.Flush();
                    }
                }
            }
            catch (Exception exMenu)
            {
                _logger.WriteLog("Menu.ini 历史记录写入失败（已忽略，不影响切换）: " + exMenu.Message);
            }
            // ★M4：手动切换不产生通讯回执（来源参数默认 0，无全局状态需清零）
            // ★第24轮复审建议②：附目标+旧路径快照，拒绝时在 xinghao_qiehuan 一处回滚
            xinghao_qiehuan("", 0, 1, _swTarget, _swOldPath);
        }
        private volatile int qiehuanzhong = 1;
        /// <summary>
        /// ★R3 修复（2026-09-23 第24轮）：手动切型入口（menuitem_Click / 打开ToolStripMenuItem_Click）
        /// 原实现"先改 path_1/label75/label173、再调 xinghao_qiehuan("")"——切换在途时 CAS 拒绝分支只记日志，
        /// 不会把已被改写的 path_1 还原；此后点"保存"(9007 一带)会把仍存活的旧 manager1 序列化进新 path_1，
        /// 静默覆盖用户刚选方案的 vpp 文件。现入口统一先判在途：命中即拒绝，path_1/label 一律不动。
        /// </summary>
        private bool ManualSchemeSwitchBlockedIfBusy()
        {
            if (qiehuanzhong != 0)
            {
                _logger.WriteLog("手动切换方案被拒绝：已有切换在途（qiehuanzhong!=0），path_1 保持不变（防被覆盖写坏方案文件）");
                MessageBox.Show("方案正在切换中，请等待当前切换完成后重试。", "提示");
                return true;
            }
            return false;
        }
        /// <summary>
        /// ★R5 修复（2026-09-23 第24轮）：保存/另存为序列化的是 manager1 对象图——切换在途（Shutdown 窗口、
        /// manager1 正被替换）或 manager1 尚未 Loaded 时序列化 = 存出损坏/半改写方案，或干脆 NRE。
        /// </summary>
        private bool SchemeSwitchInProgressForSave()
        {
            return qiehuanzhong != 0 || _switchingScheme || manager1 == null || managerState != ManagerState.Loaded;
        }
        /// <summary>
        /// ★R6 修复（2026-09-23 第24轮）：单路"分流程"覆盖——与启动侧(1362-1415)同语义：
        /// 读 cameraN/fen → 含 .vpp 则加载 wenjianjia\N\文件 覆盖基块（加载失败回退基块并记日志）
        /// → 在最终块上重算 Color/output3/biaotou/zidongbaoguang → 刷新本路分流程下拉框。
        /// 启动侧 tishi 同样只在基块上算（覆盖后不重算），此处保持一致口径。可在后台线程调用，
        /// 仅"刷新下拉"一步经 SafeBeginInvoke 回 UI。
        /// </summary>
        private void ApplySubFlowOverlayOneJob(int slot, Myjob job, ComboBox fenCombo)
        {
            if (job == null || job.block == null) return;
            string baseFen = "";
            try
            {
                baseFen = _config.ReadString("camera" + (slot + 1), "fen", "").Replace("\0", "");
                if (baseFen.Contains("vpp"))
                {
                    CogToolBlock baseBlock = job.block;
                    try
                    {
                        job.block = (CogToolBlock)CogSerializer.LoadObjectFromFile(wenjianjia + "\\" + (slot + 1) + "\\" + baseFen);
                    }
                    catch (Exception exFen)
                    {
                        job.block = baseBlock;   // 同启动侧 catch：回退基块
                        _logger.WriteLog("分流程(切换)" + exFen.Message);
                    }
                }
                if (job.block == null) return;
                if ((job.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                    job.Color = false;
                else
                    job.Color = true;
                job.output3 = "空";
                job.biaotou = "";
                job.zidongbaoguang = false;
                for (int i = 0; i < job.block.Outputs.Count; i++)
                {
                    string on = job.block.Outputs[i].Name;
                    if (on.Contains("ji")) job.biaotou += on + ",";
                    if (on.Contains("buchang")) job.zidongbaoguang = true;
                    if (on.Contains("Output3")) job.output3 = "有";
                }
            }
            catch (Exception exOv)
            {
                _logger.WriteLog("分流程覆盖异常(相机" + (slot + 1) + ")：" + exOv.Message);
            }
            // 刷新本路分流程下拉显示（与启动侧 comboBoxN.Text = pppp 同口径），回 UI 线程
            string show = baseFen;
            try { SafeBeginInvoke(new Action(() => { try { if (fenCombo != null) fenCombo.Text = show; } catch { } })); } catch { }
        }

        /// <summary>★R6：切换收尾统一给全部已绑定流程补"分流程"覆盖（与启动加载行为对齐）。</summary>
        private void ApplySubFlowOverlaysAfterSwitch()
        {
            ComboBox[] fenCombos = { comboBox7, comboBox9, comboBox10, comboBox11, comboBox12, comboBox13,
                                     comboBox14, comboBox15, comboBox42, comboBox46, comboBox50, comboBox54 };
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    Myjob j = _jobs.Myjobs[i];
                    if (j == null || j.job == null || j.block == null) continue;   // 该路未绑定则跳过（与启动一致）
                    ApplySubFlowOverlayOneJob(i, j, i < fenCombos.Length ? fenCombos[i] : null);
                }
                catch (Exception exOne)
                {
                    _logger.WriteLog("分流程覆盖异常(相机" + (i + 1) + "，不影响其它路)：" + exOne.Message);
                }
            }
        }
        // ===== 方案切换回执（相机13）：由哪条通讯链路发起 → 随 xinghao_qiehuan/SendSchemeSwitchAck
        //   参数显式传递（★M4：原全局单槽 回执协议号/连接号 在两条连接同时切型时后写覆盖先写，
        //   会丢回执/把回执发到另一条连接；传参后每条切型自带来源，互不覆盖、无残留）=====
        #endregion
        #region 方案加载与切换
        /// <summary>
        /// 方案切换：停止→丢帧→关相机→卸载旧方案→加载新方案→重开相机→恢复参数→自动运行
        /// </summary>
        /// <summary>
        /// ★P0：切型中止 / 提前退出时统一回滚切换门控。
        ///   不回滚会永久卡死：_switchingScheme=true → EnqueueInspectFrame/InspectWorker 丢弃所有帧（全系统停检）；
        ///   qiehuanzhong=1 → 后续切型被永久拒绝。
        /// </summary>
        private void RollbackSchemeSwitch()
        {
            _switchingScheme = false;
            // ★第89轮 P0-2：放门前清 pending + 排空，避免切型中止后旧触发/旧帧进入恢复后的检测
            ResumeInspectionAfterPurge();
            Interlocked.Exchange(ref qiehuanzhong, 0);
            // ★M4：来源随参数传递，无全局状态需清零
            // 恢复切换开始时被隐藏的按钮，否则中止后用户点不到【运行】、无法继续生产；
            // 本方法可能在后台线程调用 → 走 SafeBeginInvoke（关闭流程中 _disposingFlag=true 时会被安全丢弃）
            try { SafeBeginInvoke(new Action(() => { try { button1.Visible = true; } catch { } })); } catch { }
        }

        /// <summary>★C5：切方案前言——隐藏运行按钮 →（停运行）→ 停检测/解触发/排空帧 → 弹切换进度窗。
        /// 原实现直接在 xinghao_qiehuan 里裸执行且无 try：任一处抛异常（控件访问/事件回调/Show 窗体）
        /// 会让本次切换死在半途——qiehuanzhong 永久 1（后续切型被永久拒绝）+ button1 永久隐藏
        /// + _switchingScheme 永久 true（全系统停止检测）。返回 false 表示前言失败、调用方须回滚。
        /// （本方法由 UI 线程调用，可安全访问控件。）</summary>
        private bool SchemeSwitchPreface(string a)
        {
            try
            {
                button1.Visible = false;
                if (a.Contains(".vpp"))
                {
                    label75.Text = a.Split('\\').Last();
                    label173.Text = a;
                    path_1 = a;
                    try
                    {
                        wenjianjia = Path.GetDirectoryName(path_1);
                        _logger.WriteLog("方案文件夹:" + wenjianjia);
                    }
                    catch (Exception ex)
                    {
                        _logger.WriteLog(ex.Message);
                    }
                }
                if (_jobs.yunxing == true)
                    button11_Click_1(null, null);
                _jobs.yunxing = false;

                // ★ 切换开始：丢弃回调帧 + 解除通讯触发，防止旧帧/旧触发打到新方案
                _switchingScheme = true;
                AdvanceExecutionEpoch();   // ★第90轮 P1-2：切型开始即作废旧方案的跨帧异步任务（结果/IO/存图/自动曝光）
                _inspectionLifecycle.StopAccepting();
                DisarmCommTrigger();
                DrainPendingFrames();

                if (_comm.Omron.qiehuanzhong == 0)
                {
                    Frm2 = new Frm2();
                    Frm2.Show();
                    Frm2.start = 0;
                    UpdateSplashProgress(5, "正在准备切换方案...");
                }
                // DeviceListAcq();
                // bnClose_Click(null, null);
                return true;
            }
            catch (Exception exPre)
            {
                _logger.WriteLog("切方案前言异常，将回滚切换门控（未卸载方案）：" + exPre.Message);
                return false;
            }
        }

        /// <param name="manualTarget">★（第24轮复审建议②）手动预改写路径的入口（menuitem_Click/打开菜单）传入本次目标；
        /// CAS 拒绝分支据此判断"字段仍停在本次改写上"才回滚。PLC/frm3 路径不预改字段，保持默认 null。</param>
        /// <param name="manualOldPath">同上入口改写字段前抓的旧 path_1 快照，回滚目标。</param>
        private void xinghao_qiehuan(string a, int ackProto = 0, int ackLinkId = 1, string manualTarget = null, string manualOldPath = null)
        {
            // ★修复（低项复审）：关闭流程中拒绝新的切方案——FormClosing 置 _disposingFlag 后，可能有
            //   轮询线程在"停轮询"之前就排好的 Task，其 Invoke 恰好在这 2 秒泵消息期间落到界面线程。
            //   若不拦住，SchemeSwitchPreface 会先停检测/弹进度窗，再与随后的相机拆除叠加。
            //   本判断放在切换锁 CAS 之前：不占用 qiehuanzhong、也不改写 path_1/label，无副作用。
            if (_disposingFlag)
            {
                _logger.WriteLog("切方案请求被忽略：软件正在关闭（目标：" + (string.IsNullOrEmpty(a) ? path_1 : a) + "）");
                return;
            }
            if (Interlocked.CompareExchange(ref qiehuanzhong, 1, 0) == 0)
            {
                qiehuanzhong = 1;
                // ★C6 修复：入参校验——路径必须含 .vpp（VisionPro 方案文件）。
                //   原实现把"设置 path_1"放在 if 里、不含 .vpp 时跳过设置却继续切换：
                //   会完整卸载/重载旧方案（几十秒）并照样回执"切换成功"，PLC 以为换型完成实际没换（质量逃逸）。
                // ★修复（2026-09-20）：手动切换入口（menuitem_Click 8494/9972 等）在调用前已把目标路径写入 path_1，
                //   并以空参数调用本方法；而 C6 校验会直接拒绝空参数 → 手动切换整体失效
                //   （现场日志："切方案请求被拒绝：路径参数无效（不含 .vpp）："）。此处把空参数归一化为 path_1 再校验。
                if (string.IsNullOrWhiteSpace(a)) a = path_1;
                if (string.IsNullOrWhiteSpace(a) || !a.Contains(".vpp"))
                {
                    _logger.WriteLog("切方案请求被拒绝：路径参数无效（不含 .vpp）：" + a);
                    // ★第32轮 W4：原先只回滚切换门控，不还原手动入口（menuitem_Click/打开）在调用前
                    //   已写入的 path_1/label75/label173/wenjianjia —— 请求虽被拒，界面与配置却指向
                    //   这个非法方案，下次保存把错路径写进 code.ini。与在途拒绝分支同口径还原。
                    RollbackManualPathPrewrite(manualTarget, manualOldPath, "路径非法被拒");
                    try { RollbackSchemeSwitch(); } catch { }
                    return;
                }
                // ★C1：旧路径快照——两段式切型在"新方案加载失败回退"时用它在还原 path_1/label，
                //   避免把无效新路径写进配置与界面（加载成功时用新路径，本快照弃用）。
                string oldPathSnapshot = path_1;
                // ★C5 修复：前言移入 SchemeSwitchPreface 并整体包 try——失败即回滚门控并退出本次切换，
                //   不再出现"切换死在半途导致切型永久拒绝 + 运行按钮永久隐藏 + 全系统停止检测"。
                if (!SchemeSwitchPreface(a))
                {
                    // ★③修复：SchemeSwitchPreface 已把 label75/label173/path_1 改成新方案，
                    //   前言失败回滚时必须恢复为切型前的旧方案，否则界面方案名与实际不符（纯显示，重启自愈）。
                    try
                    {
                        if (!string.IsNullOrEmpty(oldPathSnapshot))
                        {
                            label75.Text = oldPathSnapshot.Split('\\').Last();
                            label173.Text = oldPathSnapshot;
                            path_1 = oldPathSnapshot;
                        }
                    }
                    catch { }
                    try { RollbackSchemeSwitch(); } catch { }
                    return;
                }
                Task.Run(() =>
                {
                    // ★ 排空：等待正在执行的检测帧结束（最长 10 秒）。
                    //   避免 block.Run 未结束就 Shutdown manager1，造成切方案线程与检测线程
                    //   并发操作同一批 VisionPro block/CogJobManager（COM 冲突/卡死）。
                    if (!_inspectionLifecycle.WaitForIdle(10000))
                    {
                        // ★ 2026-09-13 修复：等待 10 秒后仍有检测帧未结束，说明该帧耗时异常甚至卡死。
                        //   原实现只记一条警告就继续 manager1.Shutdown()，会与仍在执行的 block.Run 并发操作
                        //   同一批 VisionPro block/CogJobManager（COM 冲突/卡死风险）。
                        //   改为「中止本次切换」：不卸载方案、不并发 Shutdown，fail-stop 并提示用户重启，
                        //   避免把系统拖入不可恢复的卡死状态。
                        _logger.WriteLog("切方案中止：等待 10 秒后仍有检测帧未结束，已中止切换（未卸载方案、未并发 Shutdown），请检查方案单帧耗时或重启软件。");
                        // ★P0 修复：中止路径必须回滚切换门控，否则系统被永久卡死：
                        //   ① _switchingScheme 永久为 true → EnqueueInspectFrame/InspectWorker 丢弃所有帧（全系统停止检测）；
                        //   ② qiehuanzhong 永久为 1 → 之后任何切型都被永久拒绝；
                        //   ③ 不发"切换成功"假回执（中止路径不调用 SendSchemeSwitchAck），PLC 侧靠超时判 NG。
                        RollbackSchemeSwitch();
                        try
                        {
                            SafeBeginInvoke(new Action(() =>
                            {
                                try { if (Frm2 != null && !Frm2.IsDisposed) Frm2.Close(); } catch { }
                                try { button1.Visible = true; } catch { }
                                try { display(); } catch { }
                                try { MessageBox.Show("方案切换已中止：检测线程长时间未结束，本次未卸载方案（仍在用原方案）。请点击【运行】继续生产，或重启软件后重试切换。", "切换中止", MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { }
                            }));
                        }
                        catch { }
                        return;   // 不再执行 Shutdown / 加载新方案
                    }
                    // Callbacks are drained; the close handler also updates WinForms controls.
                    // ★P0 修复：这两条提前退出路径同样必须回滚切换门控，否则 _switchingScheme 永久为 true
                    //   → 全系统停止检测、后续切型被永久拒绝。关闭流程被取消时尤其致命：
                    //   _disposingFlag 已被复位，而本方法早已 return，无人再复位这些标志。
                    if (_disposingFlag)
                    {
                        RollbackSchemeSwitch();
                        return;
                    }
                    _cameraCloseHadFailure = false;   // ★本次关闭结果由 bnClose 重新置位
                    try { Invoke(new Action(() => bnClose_Click(null, null))); }
                    catch (Exception exClose)
                    {
                        _logger.WriteLog("切方案中止：关闭相机失败 " + exClose.Message);
                        RollbackSchemeSwitch();
                        return;
                    }
                    // ★修复（回归分析 #1）：bnClose 在"等待回调静止超时"时会中止本次拆除并直接返回（相机仍开着）。
                    //   切方案链路不能把"调用返回"当成"已关相机"——仍有槽位未释放就中止本次切换，并在收尾
                    //   把门控/按钮恢复；否则会在相机仍推流时卸载旧方案，随后收尾又拆一次、多一次停检窗口。
                    // ★修复（回归复审）：Close/Destroy 返回异常时 bnClose 仍会把槽位置空——这里同时检查失败标志，
                    //   避免"槽位已空但设备未优雅释放"时继续卸载方案。
                    bool cameraStillOpen = false;
                    for (int slot = 0; slot < 12; slot++)
                    {
                        if (_cameraCtrl.Cameras[slot] != null) { cameraStillOpen = true; break; }
                    }
                    if (cameraStillOpen || _cameraCloseHadFailure)
                    {
                        _logger.WriteLog(cameraStillOpen
                            ? "切方案中止：关闭相机未完成（仍有槽位未释放，bnClose 已中止本次拆除），已回滚门控并继续使用原方案"
                            : "切方案中止：关闭相机失败（Close/Destroy 返回异常，设备可能未优雅释放），已回滚门控并继续使用原方案");
                        RollbackSchemeSwitch();
                        try { Frm2.start = 1; } catch { }
                        SafeBeginInvoke(new Action(() =>
                        {
                            try { label133.Text = "切方案中止：关相机未完成，已继续使用原方案"; } catch { }
                        }));
                        return;
                    }
                    UpdateSplashProgress(10, "正在停止检测...");
                    _jobs.myjob1.baoguang = 0;
                    _jobs.myjob2.baoguang = 0;
                    _jobs.myjob3.baoguang = 0;
                    _jobs.myjob4.baoguang = 0;
                    _jobs.myjob5.baoguang = 0;
                    _jobs.myjob6.baoguang = 0;
                    _jobs.myjob7.baoguang = 0;
                    _jobs.myjob8.baoguang = 0;
                    int bbtemp = 7368;
                    try
                    {
                        // ★第26轮#8：本方法体在 Task.Run 后台线程执行，listBox2 属 UI 控件——Debug 版
                        //   （跨线程校验开启）此处第一句即抛，整次切换被打断却仍回"切换成功"。收口 UI 线程。
                        this.Invoke(new Action(() =>
                        {
                            listBox2.Visible = false;
                            listBox2.Items.Clear();
                        }));
                        // ★C1 修复：两段式切换——先独立加载新方案（旧 manager1 及其 job/block 引用在此期间保持可用），
                        //   加载成功后【才】Shutdown 旧方案并替换。原实现"先 Shutdown 再加载"：加载失败时旧方案
                        //   已被拆、新方案又没有（manager1=null）→ 相机已关、系统停在无方案状态，只能重启软件。
                        //   加载失败现走完整回退：还原 path_1 + 重开相机 + 恢复运行，继续用原方案生产。
                        try
                        {
                            UpdateSplashProgress(20, "正在加载新方案...");
                            CogJobManager newMgr = null;
                            Exception loadEx = null;
                            try
                            {
                                // ★ 加载是耗时点：期间进度条缓慢爬升（20%→40%）
                                System.Threading.CancellationTokenSource switchCts = new System.Threading.CancellationTokenSource();
                                System.Threading.Tasks.Task switchTask = System.Threading.Tasks.Task.Run(() =>
                                {
                                    int v = 20;
                                    while (!switchCts.IsCancellationRequested && v < 40)
                                    {
                                        System.Threading.Thread.Sleep(250);
                                        v++;
                                        UpdateSplashProgress(v, "正在加载新方案...");
                                    }
                                });
                                managerState = ManagerState.Loading; // ★ 切换方案时重置状态
                                try
                                {
                                    // ★R4 修复（2026-09-23 第24轮）：原从共享字段 path_1 加载——非模态 Frm2 期间
                                    //   若 path_1 被并发改写会加载错方案并把错路径写入配置，且失败回退仍拿 oldPathSnapshot，
                                    //   界面/配置彻底错位。改从不可变闭包参数 a（本次校验通过的目标路径）加载。
                                    newMgr = (CogJobManager)CogSerializer.LoadObjectFromFile(a);
                                }
                                finally
                                {
                                    switchCts.Cancel();   // 停止爬升动画
                                }
                            }
                            catch (Exception exLoad)
                            {
                                loadEx = exLoad;
                            }
                            if (newMgr == null)
                            {
                                // ── 加载失败：旧方案从未被卸载 → 完整回退，重开相机继续用原方案 ──
                                managerState = ManagerState.Loaded;   // 旧 manager1 仍是可用状态
                                string _oldP = string.IsNullOrEmpty(oldPathSnapshot) ? path_1 : oldPathSnapshot;
                                path_1 = _oldP;
                                try { wenjianjia = Path.GetDirectoryName(path_1); } catch { }
                                _logger.WriteLog("切方案失败（新方案加载异常），已回退继续使用原方案：" + (loadEx == null ? "加载返回空" : loadEx.Message));
                                // 先复位门控（不阻塞）；回退不发"切换成功"回执（PLC 靠超时判 NG）
                                _switchingScheme = false;
                                ResumeInspectionAfterPurge();
                                Interlocked.Exchange(ref qiehuanzhong, 0);
                                this.Invoke(new Action(() =>
                                {
                                    try { label75.Text = _oldP.Split('\\').Last(); } catch { }
                                    try { label173.Text = _oldP; } catch { }
                                    try { label133.Text = "切方案失败，已继续使用原方案"; } catch { }
                                    try { if (Frm2 != null && !Frm2.IsDisposed) Frm2.start = 1; } catch { }
                                    try { button1.Visible = true; } catch { }
                                    // 重开相机并恢复运行（复用成功收尾同一套动作；此时 block 引用仍是旧方案的）
                                    try { bnOpen_Click(null, null); } catch (Exception exOp) { _logger.WriteLog("切方案回退重开相机失败：" + exOp.Message); }
                                    try { display(); } catch { }
                                    try { trriger_set(); } catch { }
                                    try { bnSetParam_Click(null, null); bnGetParam_Click(null, null); } catch { }
                                    try { comboBox38_TextChanged(null, null); } catch { }
                                    try { button1_Click(null, null); } catch { }
                                    try { MessageBox.Show("方案切换失败：新方案无法加载，已回退继续使用原方案（相机已重新打开、运行已恢复）。请检查方案文件后重试。\n\n" + (loadEx == null ? "" : loadEx.Message), "切换失败", MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { }
                                }));
                                return;   // 结束本次切换（不执行新方案绑定/收尾）
                            }
                            // ── 加载成功：现在才拆旧、换新 ──
                            UpdateSplashProgress(35, "正在卸载旧方案...");
                            try
                            {
                                try { manager1.Shutdown(); }
                                catch (Exception exSh) { _logger.WriteLog("关闭旧方案失败!--" + exSh.Message); }
                                // ★ F14: Shutdown 后立即释放各相机持有的旧 block/job/newrecod 等 VisionPro 对象，
                                // 强制 GC 回收 RCW，避免频繁切方案导致 COM 句柄/内存累积
                                ReleaseAllMyjobVisionObjects();
                                Thread.Sleep(500);
                            }
                            catch (Exception exRc)
                            {
                                _logger.WriteLog("卸载旧方案收尾异常（已忽略，继续使用新方案）：" + exRc.Message);
                            }
                            manager1 = newMgr;
                            try { _jobs.JobManager = manager1; } catch { }
                            managerState = ManagerState.Loaded; // ★ 标记加载成功
                            // ★R4 修复②（第24轮复审）：配置写回与 path_1 钉回必须用不可变目标路径 a——
                            //   path_1 在加载期间可能已被"另存为/打开"并发改写成别的文件，写 path_1 会记成
                            //   "加载的是 a、配置记的是 C" 的错位；不钉回则下次保存把新方案写进 C。
                            path_1 = a;
                            try { wenjianjia = Path.GetDirectoryName(a); } catch { }
                            try { this.Invoke(new Action(() => { try { label75.Text = a.Split('\\').Last(); label173.Text = a; } catch { } })); } catch { }
                            try { _config.WriteString("path", "path_1", a); }
                            catch (Exception exCfg) { _logger.WriteLog("保存方案路径失败：" + exCfg.Message); }
                            UpdateSplashProgress(45, "方案加载完成，正在绑定作业...");
                        }
                        catch (Exception ex)
                        {
                            // ★C1：守卫——若方案实际已可用（新方案已换上，或旧方案仍在用），收尾异常不应把
                            //   系统判为"无方案"（置 Failed/null 会丢弃已加载的 manager，只能重启软件）。
                            if (manager1 != null && managerState == ManagerState.Loaded)
                            {
                                _logger.WriteLog("切方案收尾异常（方案已可用，忽略不影响生产）：" + ex.Message);
                            }
                            else
                            {
                                managerState = ManagerState.Failed;
                                manager1 = null;
                                _jobs.JobManager = null;
                                // ★第26轮#8：本 catch 在后台线程执行，裸写 label75/label173 在 Debug 版
                                //   会再抛一次，把"方案已损坏"提示与下面的异常日志一起丢掉。
                                string _damagedPath = path_1;
                                try { this.Invoke(new Action(() =>
                                {
                                    try { label75.Text = label75.Text + "方案已损坏"; } catch { }
                                    try { label173.Text = _damagedPath; } catch { }
                                })); }
                                catch (Exception exUi) { _logger.WriteLog("方案损坏提示刷新失败：" + exUi.Message); }
                                _logger.WriteLog(ex.ToString() + "加载方案失败");
                            }
                        }
                        if (manager1 != null && managerState == ManagerState.Loaded)
                        {
                        try
                        {
                        // ★第26轮#8：本段在 Task.Run 后台线程执行，其中对 listBox2（12 路 ×6 项 + Visible/Clear）
                        //   与 cogRecordDisplay1.Refresh() 是裸控件访问。Debug 版构造函数开着
                        //   CheckForIllegalCrossThreadCalls=true，于是第一句 listBox2 访问即抛
                        //   InvalidOperationException → 被下面的 catch 整体吞掉 → 新方案从未加载、
                        //   却照常走"成功收尾"（重开相机 + 回 PLC"切换成功"）= PLC 以为换型完成，质量逃逸。
                        //   整段收口到 UI 线程执行（与下方成功收尾块同法；启动时的同段绑定本就在 UI 线程）。
                        this.Invoke(new Action(() =>
                        {
                            // 第27轮②：12 路流程绑定改为逐路独立捕获。原实现整段共用一个 try/catch，任一路
                            //   中途抛（块内缺 CogToolBlock1、VisionTool 不是 ToolGroup 等）就连带跳过其后所有路
                            //   的绑定，而下游 flowBindOk 只看结果不看过程，现场只能从末段各路全为 null 倒推第一
                            //   个异常点。逐路捕获后其余路照常绑定，失败路汇总记日志。
                            // 第28轮②：但"后续路全空"原本是隐式 fail-safe——逐路捕获后它只对"block 赋值之前"抛的
                            //   路成立；在 block 赋值之后抛（如 Inputs["Input"] 键不存在）该路 job/block 仍非空、
                            //   Color/tishi/biaotou/output3 却停在上一方案值上，flowBindOk 判通过并回 PLC"切换成功"。
                            //   故各路 catch 内显式 InvalidateRouteBinding：把失败路打回未绑定空态，让抑制回执重新必然成立。
                            var bindFail = new System.Collections.Generic.List<string>();
                            // ★第30轮④：本方案的各组 ×6 项按路号一次性定序预填。原来每组 6 项写在各自
                            //   的逐路 try 内：某路在 Add 之后抛 → 条目残留而该路 job/block 已被②打回空态；
                            //   在 Add 之前抛 → 整组缺失、其后各路在列表里整体前移。下游统计刷新按
                            //   6*路号 的绝对索引改写各项，两种错位都会让相机 n 显示相机 n±1 的计数。
                            for (int _lg = 0; _lg < manager1.JobCount && _lg < 12; _lg++)
                            {
                                listBox2.Items.Add("产品类型:相机" + (_lg + 1));
                                listBox2.Items.Add("检测数:");
                                listBox2.Items.Add("OK数:");
                                listBox2.Items.Add("NG数:");
                                listBox2.Items.Add("合格率:");
                                listBox2.Items.Add("~~~~~~~~~");
                            }
                            try
                            {
                            manager1.UserQueueFlush();
                            manager1.FailureQueueFlush();
                            _jobs.myjob1.job = manager1.Job(0);
                            myIndependentJob = _jobs.myjob1.job.OwnedIndependent;
                            _jobs.myjob1.job.ImageQueueFlush();
                            _jobs.myjob1.Cogbmp = new CogImageFileBMP();
                            myIndependentJob.RealTimeQueueFlush();

                            group_1 = _jobs.myjob1.job.VisionTool as CogToolGroup;
                            block_1 = group_1.Tools["CogToolBlock1"] as CogToolBlock;
                            _jobs.myjob1.block = block_1.Tools["CogToolBlock1"] as CogToolBlock;
                            // path_1 = @".\test.vpp";
                            cogRecordDisplay1.Refresh();
                            if ((_jobs.myjob1.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                _jobs.myjob1.Color = false;
                            else
                                _jobs.myjob1.Color = true;
                            try
                            {
                                string aatemp = _jobs.myjob1.block.Outputs["tishi"].Value.ToString();
                                _jobs.myjob1.tishi = true;
                            }
                            catch
                            {
                                _jobs.myjob1.tishi = false;
                            }
                            _jobs.myjob1.output3 = "空";
                            _jobs.myjob1.zidongbaoguang = false;
                            _jobs.myjob1.biaotou = "";
                            for (int i = 0; i < _jobs.myjob1.block.Outputs.Count; i++)
                            {
                                if (_jobs.myjob1.block.Outputs[i].Name.Contains("ji"))
                                {
                                    _jobs.myjob1.biaotou += _jobs.myjob1.block.Outputs[i].Name + ",";
                                }
                                if (_jobs.myjob1.block.Outputs[i].Name.Contains("buchang"))
                                {
                                    _jobs.myjob1.zidongbaoguang = true;
                                }
                                if (_jobs.myjob1.block.Outputs[i].Name.Contains("Output3"))
                                {
                                    _jobs.myjob1.output3 = "有";
                                }
                            }
                            }
                            catch (Exception exB1) { bindFail.Add("相机1: " + exB1.Message); InvalidateRouteBinding(_jobs.myjob1); }
                            if (manager1.JobCount > 1)
                            {
                            try
                            {
                                _jobs.myjob2.job = manager1.Job(1);
                                myIndependentJob = _jobs.myjob2.job.OwnedIndependent;
                                _jobs.myjob2.job.ImageQueueFlush();
                                _jobs.myjob2.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();

                                group_2 = _jobs.myjob2.job.VisionTool as CogToolGroup;
                                block_2 = group_2.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob2.block = block_2.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob2.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob2.Color = false;
                                else
                                    _jobs.myjob2.Color = true;
                                //  _jobs.myjob2.CogFifo = block_2.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                //td2 = new Thread(new ThreadStart(getrecord_2));
                                //td2.Start();
                                // dataGridView2.ReadOnly = true;
                                // dataGridView2.AllowUserToAddRows = false;
                                //  dataGridView2.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
                                try
                                {
                                    string aatemp = _jobs.myjob2.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob2.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob2.tishi = false;
                                }
                                _jobs.myjob2.output3 = "空";
                                _jobs.myjob2.zidongbaoguang = false;
                                _jobs.myjob2.biaotou = "";
                                for (int i = 0; i < _jobs.myjob2.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob2.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob2.biaotou += _jobs.myjob2.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob2.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob2.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob2.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob2.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB2) { bindFail.Add("相机2: " + exB2.Message); InvalidateRouteBinding(_jobs.myjob2); }
                            }
                            if (manager1.JobCount > 2)
                            {
                            try
                            {
                                _jobs.myjob3.job = manager1.Job(2);
                                myIndependentJob = _jobs.myjob3.job.OwnedIndependent;
                                _jobs.myjob3.job.ImageQueueFlush();
                                _jobs.myjob3.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_3 = _jobs.myjob3.job.VisionTool as CogToolGroup;
                                bbtemp = 7462;
                                block_3 = group_3.Tools["CogToolBlock1"] as CogToolBlock;
                                bbtemp = 7464;
                                //  _jobs.myjob3.CogFifo = block_3.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob3.block = block_3.Tools["CogToolBlock1"] as CogToolBlock;
                                bbtemp = 7467;
                                if ((_jobs.myjob3.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob3.Color = false;
                                else
                                    _jobs.myjob3.Color = true;
                                bbtemp = 7472;
                                //td3 = new Thread(new ThreadStart(getrecord_3));
                                //td3.Start();
                                bbtemp = 7475;
                                try
                                {
                                    string aatemp = _jobs.myjob3.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob3.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob3.tishi = false;
                                }
                                _jobs.myjob3.output3 = "空";
                                _jobs.myjob3.zidongbaoguang = false;
                                _jobs.myjob3.biaotou = "";
                                for (int i = 0; i < _jobs.myjob3.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob3.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob3.biaotou += _jobs.myjob3.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob3.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob3.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob3.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob3.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB3) { bindFail.Add("相机3: " + exB3.Message); InvalidateRouteBinding(_jobs.myjob3); }
                            }
                            if (manager1.JobCount > 3)
                            {
                            try
                            {
                                _jobs.myjob4.job = manager1.Job(3);
                                myIndependentJob = _jobs.myjob4.job.OwnedIndependent;
                                _jobs.myjob4.job.ImageQueueFlush();
                                _jobs.myjob4.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_4 = _jobs.myjob4.job.VisionTool as CogToolGroup;
                                block_4 = group_4.Tools["CogToolBlock1"] as CogToolBlock;

                                // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob4.block = block_4.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob4.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob4.Color = false;
                                else
                                    _jobs.myjob4.Color = true;
                                // td4 = new Thread(new ThreadStart(getrecord_4));
                                // td4.Start();
                                try
                                {
                                    string aatemp = _jobs.myjob4.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob4.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob4.tishi = false;
                                }
                                _jobs.myjob4.output3 = "空";
                                _jobs.myjob4.zidongbaoguang = false;
                                _jobs.myjob4.biaotou = "";
                                for (int i = 0; i < _jobs.myjob4.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob4.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob4.biaotou += _jobs.myjob4.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob4.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob4.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob4.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob4.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB4) { bindFail.Add("相机4: " + exB4.Message); InvalidateRouteBinding(_jobs.myjob4); }
                            }
                            if (manager1.JobCount > 4)
                            {
                            try
                            {
                                _jobs.myjob5.job = manager1.Job(4);
                                myIndependentJob = _jobs.myjob5.job.OwnedIndependent;
                                _jobs.myjob5.job.ImageQueueFlush();
                                _jobs.myjob5.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                //listBox14.Items.Add("record");
                                //listBox14.Items.Add("record");
                                //listBox14.Items.Add("record");
                                //listBox14.Items.Add("record");
                                //listBox14.Items.Add("record");
                                group_5 = _jobs.myjob5.job.VisionTool as CogToolGroup;
                                block_5 = group_5.Tools["CogToolBlock1"] as CogToolBlock;

                                // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob5.block = block_5.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob5.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob5.Color = false;
                                else
                                    _jobs.myjob5.Color = true;
                                // td5 = new Thread(new ThreadStart(getrecord_5));
                                // td5.Start();
                                try
                                {
                                    string aatemp = _jobs.myjob5.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob5.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob5.tishi = false;
                                }
                                _jobs.myjob5.output3 = "空";
                                _jobs.myjob5.zidongbaoguang = false;
                                _jobs.myjob5.biaotou = "";
                                for (int i = 0; i < _jobs.myjob5.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob5.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob5.biaotou += _jobs.myjob5.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob5.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob5.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob5.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob5.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB5) { bindFail.Add("相机5: " + exB5.Message); InvalidateRouteBinding(_jobs.myjob5); }
                            }
                            if (manager1.JobCount > 5)
                            {
                            try
                            {
                                _jobs.myjob6.job = manager1.Job(5);
                                myIndependentJob = _jobs.myjob6.job.OwnedIndependent;
                                _jobs.myjob6.job.ImageQueueFlush();
                                _jobs.myjob6.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                //listBox15.Items.Add("record");
                                //listBox15.Items.Add("record");
                                //listBox15.Items.Add("record");
                                //listBox15.Items.Add("record");
                                //listBox15.Items.Add("record");
                                group_6 = _jobs.myjob6.job.VisionTool as CogToolGroup;
                                block_6 = group_6.Tools["CogToolBlock1"] as CogToolBlock;

                                // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob6.block = block_6.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob6.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob6.Color = false;
                                else
                                    _jobs.myjob6.Color = true;
                                // td6 = new Thread(new ThreadStart(getrecord_6));
                                // td6.Start();
                                try
                                {
                                    string aatemp = _jobs.myjob6.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob6.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob6.tishi = false;
                                }
                                _jobs.myjob6.output3 = "空";
                                _jobs.myjob6.zidongbaoguang = false;
                                _jobs.myjob6.biaotou = "";
                                for (int i = 0; i < _jobs.myjob6.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob6.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob6.biaotou += _jobs.myjob6.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob6.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob6.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob6.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob6.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB6) { bindFail.Add("相机6: " + exB6.Message); InvalidateRouteBinding(_jobs.myjob6); }
                            }
                            if (manager1.JobCount > 6)
                            {
                            try
                            {
                                _jobs.myjob7.job = manager1.Job(6);
                                myIndependentJob = _jobs.myjob7.job.OwnedIndependent;
                                _jobs.myjob7.job.ImageQueueFlush();
                                _jobs.myjob7.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                //listBox18.Items.Add("record");
                                //listBox18.Items.Add("record");
                                //listBox18.Items.Add("record");
                                //listBox18.Items.Add("record");
                                //listBox18.Items.Add("record");
                                group_7 = _jobs.myjob7.job.VisionTool as CogToolGroup;
                                block_7 = group_7.Tools["CogToolBlock1"] as CogToolBlock;

                                // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob7.block = block_7.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob7.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob7.Color = false;
                                else
                                    _jobs.myjob7.Color = true;
                                // td7 = new Thread(new ThreadStart(getrecord_7));
                                // td7.Start();
                                try
                                {
                                    string aatemp = _jobs.myjob7.block.Outputs["tishi"].Value.ToString();
                                    _jobs.myjob7.tishi = true;
                                }
                                catch
                                {
                                    _jobs.myjob7.tishi = false;
                                }
                                _jobs.myjob7.output3 = "空";
                                _jobs.myjob7.zidongbaoguang = false;
                                _jobs.myjob7.biaotou = "";
                                for (int i = 0; i < _jobs.myjob7.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob7.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob7.biaotou += _jobs.myjob7.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob7.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob7.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob7.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob7.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB7) { bindFail.Add("相机7: " + exB7.Message); InvalidateRouteBinding(_jobs.myjob7); }
                            }
                            if (manager1.JobCount > 7)
                            {
                            try
                            {
                                _jobs.myjob8.job = manager1.Job(7);
                                myIndependentJob = _jobs.myjob8.job.OwnedIndependent;
                                _jobs.myjob8.job.ImageQueueFlush();
                                _jobs.myjob8.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                //listBox17.Items.Add("record");
                                //listBox17.Items.Add("record");
                                //listBox17.Items.Add("record");
                                //listBox17.Items.Add("record");
                                //listBox17.Items.Add("record");
                                group_8 = _jobs.myjob8.job.VisionTool as CogToolGroup;
                                block_8 = group_8.Tools["CogToolBlock1"] as CogToolBlock;

                                // _jobs.myjob4.CogFifo = block_4.Tools["CogAcqFifoTool1"] as CogAcqFifoTool;
                                _jobs.myjob8.block = block_8.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob8.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob8.Color = false;
                                else
                                    _jobs.myjob8.Color = true;
                                // td8 = new Thread(new ThreadStart(getrecord_8));
                                // td8.Start();
                                _jobs.myjob8.output3 = "空";
                                _jobs.myjob8.zidongbaoguang = false;
                                _jobs.myjob8.biaotou = "";
                                for (int i = 0; i < _jobs.myjob8.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob8.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob8.biaotou += _jobs.myjob8.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob8.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob8.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob8.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob8.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB8) { bindFail.Add("相机8: " + exB8.Message); InvalidateRouteBinding(_jobs.myjob8); }
                            }
                            if (manager1.JobCount > 8)
                            {
                            try
                            {
                                _jobs.myjob9.job = manager1.Job(8);
                                myIndependentJob = _jobs.myjob9.job.OwnedIndependent;
                                _jobs.myjob9.job.ImageQueueFlush();
                                _jobs.myjob9.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_9 = _jobs.myjob9.job.VisionTool as CogToolGroup;
                                block_9 = group_9.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob9.block = block_9.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob9.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob9.Color = false;
                                else
                                    _jobs.myjob9.Color = true;
                                _jobs.myjob9.output3 = "空";
                                _jobs.myjob9.zidongbaoguang = false;
                                _jobs.myjob9.biaotou = "";
                                for (int i = 0; i < _jobs.myjob9.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob9.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob9.biaotou += _jobs.myjob9.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob9.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob9.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob9.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob9.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB9) { bindFail.Add("相机9: " + exB9.Message); InvalidateRouteBinding(_jobs.myjob9); }
                            }
                            if (manager1.JobCount > 9)
                            {
                            try
                            {
                                _jobs.myjob10.job = manager1.Job(9);
                                myIndependentJob = _jobs.myjob10.job.OwnedIndependent;
                                _jobs.myjob10.job.ImageQueueFlush();
                                _jobs.myjob10.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_10 = _jobs.myjob10.job.VisionTool as CogToolGroup;
                                block_10 = group_10.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob10.block = block_10.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob10.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob10.Color = false;
                                else
                                    _jobs.myjob10.Color = true;
                                _jobs.myjob10.output3 = "空";
                                _jobs.myjob10.zidongbaoguang = false;
                                _jobs.myjob10.biaotou = "";
                                for (int i = 0; i < _jobs.myjob10.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob10.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob10.biaotou += _jobs.myjob10.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob10.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob10.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob10.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob10.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB10) { bindFail.Add("相机10: " + exB10.Message); InvalidateRouteBinding(_jobs.myjob10); }
                            }
                            if (manager1.JobCount > 10)
                            {
                            try
                            {
                                _jobs.myjob11.job = manager1.Job(10);
                                myIndependentJob = _jobs.myjob11.job.OwnedIndependent;
                                _jobs.myjob11.job.ImageQueueFlush();
                                _jobs.myjob11.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_11 = _jobs.myjob11.job.VisionTool as CogToolGroup;
                                block_11 = group_11.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob11.block = block_11.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob11.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob11.Color = false;
                                else
                                    _jobs.myjob11.Color = true;
                                _jobs.myjob11.output3 = "空";
                                _jobs.myjob11.zidongbaoguang = false;
                                _jobs.myjob11.biaotou = "";
                                for (int i = 0; i < _jobs.myjob11.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob11.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob11.biaotou += _jobs.myjob11.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob11.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob11.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob11.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob11.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB11) { bindFail.Add("相机11: " + exB11.Message); InvalidateRouteBinding(_jobs.myjob11); }
                            }
                            if (manager1.JobCount > 11)
                            {
                            try
                            {
                                _jobs.myjob12.job = manager1.Job(11);
                                myIndependentJob = _jobs.myjob12.job.OwnedIndependent;
                                _jobs.myjob12.job.ImageQueueFlush();
                                _jobs.myjob12.Cogbmp = new CogImageFileBMP();
                                myIndependentJob.RealTimeQueueFlush();
                                group_12 = _jobs.myjob12.job.VisionTool as CogToolGroup;
                                block_12 = group_12.Tools["CogToolBlock1"] as CogToolBlock;
                                _jobs.myjob12.block = block_12.Tools["CogToolBlock1"] as CogToolBlock;
                                if ((_jobs.myjob12.block.Inputs["Input"]).ValueType.ToString().Contains("8"))
                                    _jobs.myjob12.Color = false;
                                else
                                    _jobs.myjob12.Color = true;
                                _jobs.myjob12.output3 = "空";
                                _jobs.myjob12.zidongbaoguang = false;
                                _jobs.myjob12.biaotou = "";
                                for (int i = 0; i < _jobs.myjob12.block.Outputs.Count; i++)
                                {
                                    if (_jobs.myjob12.block.Outputs[i].Name.Contains("ji"))
                                    {
                                        _jobs.myjob12.biaotou += _jobs.myjob12.block.Outputs[i].Name + ",";
                                    }
                                    if (_jobs.myjob12.block.Outputs[i].Name.Contains("buchang"))
                                    {
                                        _jobs.myjob12.zidongbaoguang = true;
                                    }
                                    if (_jobs.myjob12.block.Outputs[i].Name.Contains("Output3"))
                                    {
                                        _jobs.myjob12.output3 = "有";
                                    }
                                }
                            }
                            catch (Exception exB12) { bindFail.Add("相机12: " + exB12.Message); InvalidateRouteBinding(_jobs.myjob12); }
                            }
                            

                            for (int _ms = 0; _ms < manager1.JobCount && _ms < 12; _ms++)
                            {
                                var _mj = _jobs.Myjobs[_ms];
                                if (_mj == null || _mj.job == null || _mj.block == null)
                                    MarkRouteListSlotUnbound(_ms + 1);
                            }

                            for (int _bf = 0; _bf < bindFail.Count; _bf++)
                                _logger.WriteLog("切换方案: 流程绑定异常（该路已打回未绑定，其余路继续）" + bindFail[_bf]);
                            if (bindFail.Count > 0)
                                _logger.WriteLog("切换方案: 本次共 " + bindFail.Count + " 路绑定异常，这些路已置空 job/block，下方绑定校验将判不完整并抑制 PLC 回执");
                        }));
                        }
                        catch (Exception exBind)
                        {
                            // ★第26轮#11（连同#9 可见性）：原实现只写常量"无流程4"，异常文本被丢弃——
                            //   现场无从判断是第几路、哪一步失败。绑定不完整的后果由下方 flowBindOk 抑制回执兜住。
                            _logger.WriteLog("切换方案: 绑定段在逐路 try 之外整体中断（队列刷新/列表预填/窗体正在关闭等），已绑定的路保留、其后各路本次未执行，回执由绑定校验抑制：" + exBind.Message);
                        }
                        }
                        else
                        {
                            _logger.WriteLog("切换方案: 加载失败，跳过流程初始化");
                            this.Invoke(new Action(() =>
                            {
                                label133.Text = "方案加载失败，请检查方案文件";
                            }));
                        }
                        // ★诊断（2026-09-20）：记录方案流程数与各相机流程块绑定情况——
                        //   现场若出现"运行结果组数少于预期 / 点 Form6 为空 / Form9 枚举工具崩溃"，
                        //   查这条日志即可区分是 JobCount 不足还是某相机 block 绑定失败
                        //   （与现有"无流程N / 流程N初始化失败 / 分流程"日志配合定位）。
                        try
                        {
                            int _diagJc = (manager1 != null) ? manager1.JobCount : -1;
                            string _diagBind = "";
                            for (int _bi = 0; _bi < 12; _bi++)
                            {
                                bool _okBind = _bi < _diagJc && _jobs.Myjobs[_bi] != null
                                    && _jobs.Myjobs[_bi].job != null && _jobs.Myjobs[_bi].block != null;
                                _diagBind += "相机" + (_bi + 1) + "=" + (_okBind ? "OK" : "null") + (_bi == 11 ? "" : " ");
                            }
                            _logger.WriteLog("方案绑定诊断: JobCount=" + _diagJc + " | block: " + _diagBind);
                        }
                        catch { }
                        // ★R6 修复②（第24轮复审）：接线——ApplySubFlowOverlaysAfterSwitch 上轮只有定义没有调用点，
                        //   R6"切换与启动行为不一致"实际未修复。12 路绑定已完成（含上面诊断），
                        //   在恢复相机/发 ACK 之前统一给各已绑定流程补"分流程"覆盖，与启动加载同口径。
                        try { ApplySubFlowOverlaysAfterSwitch(); }
                        catch (Exception exSf) { _logger.WriteLog("切换收尾分流程覆盖异常：" + exSf.Message); }
                        // ★第26轮#8：后台线程裸访问 listBox2 → 收口 UI 线程
                        try { this.Invoke(new Action(() => { listBox2.Visible = true; })); }
                        catch (Exception exLb) { _logger.WriteLog("统计列表显示异常：" + exLb.Message); }
                        UpdateSplashProgress(80, "正在恢复相机与参数...");

                    }
                    catch (Exception ex)
                    {
                        _logger.WriteLog(ex.ToString() + "切换方案1:" + bbtemp);
                    };
                    try
                    {
                        if (manager1 == null || managerState != ManagerState.Loaded)
                        {
                            // ★第26轮#11：门控三件套必须先于任何 UI 访问、且在 Invoke 之外释放。
                            //   原来写在 this.Invoke 体内——Invoke 本身或前面的控件赋值一旦抛，
                            //   qiehuanzhong 永久停在 1，全系统永久停检（本条警告里最重的一项）。
                            _switchingScheme = false;
                            ResumeInspectionAfterPurge();
                            Interlocked.Exchange(ref qiehuanzhong, 0);
                            if (_comm.Omron.qiehuanzhong == 0)
                                Frm2.start = 1;
                            try
                            {
                                this.Invoke(new Action(() =>
                                {
                                    label133.Text = "方案加载失败，请检查方案文件";
                                    checkedListBox1.Enabled = false;
                                    button1.Visible = true;
                                }));
                            }
                            catch (Exception exUiFail)
                            {
                                _logger.WriteLog("切换方案失败提示刷新异常（门控已释放）：" + exUiFail.Message);
                            }
                        }
                        else
                        {
                        // ★ 成功块整体迁回 UI 线程执行：原代码在 Task.Run 后台线程里直接改大量控件
                        //   （Enabled/Visible/ComboBox/按钮方法），仅靠全局关闭跨线程检查掩盖，属数据竞争。
                        //   Invoke 统一串行到 UI 线程，行为与“按钮手动执行”一致。
                        this.Invoke(new Action(() =>
                        {
                        checkedListBox1.Enabled = false;
                        if (_comm.Omron.qiehuanzhong == 0)
                        {
                            Frm2.start = 1;
                        }
                        //  Frm2.Close();
                        // ★ 重新打开相机（已先关闭）
                        bnOpen_Click(null, null);
                        UpdateSplashProgress(85, "正在打开相机...");
                        this.Invoke(new Action(() => { display(); }));

                        //this.FormBorderStyle = FormBorderStyle.FixedSingle;
                        UpdateSplashProgress(90, "正在恢复参数...");
                        trriger_set();
                        _jobs.myjob1.baoguang = 0;
                        _jobs.myjob2.baoguang = 0;
                        _jobs.myjob3.baoguang = 0;
                        _jobs.myjob4.baoguang = 0;
                        _jobs.myjob5.baoguang = 0;
                        _jobs.myjob6.baoguang = 0;
                        _jobs.myjob7.baoguang = 0;
                        _jobs.myjob8.baoguang = 0;
                        _jobs.myjob9.baoguang = 0;
                        _jobs.myjob10.baoguang = 0;
                        _jobs.myjob11.baoguang = 0;
                        _jobs.myjob12.baoguang = 0;
                        baoguang_set();
                        Thread.Sleep(100);
                        // ★第89轮 P0-1：切型收尾也不能把运行中的“关闭相机”重新点亮
                        bnClose.Enabled = !_jobs.yunxing;

                        bnSetParam_Click(null, null);
                        bnGetParam_Click(null, null);// ch:获取参数 | en:Get parameters
                        bnStartGrab1.Enabled = false;
                        bnStopGrab1.Enabled = true;
                        if (manager1.JobCount > 1)
                        {
                            bnStartGrab2.Enabled = false;
                            bnStopGrab2.Enabled = true;
                            bnSetParam2_Click(null, null);
                            bnGetParam2_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 2)
                        {
                            bnStartGrab3.Enabled = false;
                            bnStopGrab3.Enabled = true;
                            bnSetParam3_Click(null, null);
                            bnGetParam3_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 3)
                        {
                            bnStartGrab4.Enabled = false;
                            bnStopGrab4.Enabled = true;
                            bnSetParam4_Click(null, null);
                            bnGetParam4_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 4)
                        {
                            bnStartGrab5.Enabled = false;
                            bnStopGrab5.Enabled = true;
                            bnSetParam5_Click(null, null);
                            bnGetParam5_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 5)
                        {
                            bnStartGrab6.Enabled = false;
                            bnStopGrab6.Enabled = true;
                            bnSetParam6_Click(null, null);
                            bnGetParam6_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 6)
                        {
                            bnStartGrab7.Enabled = false;
                            bnStopGrab7.Enabled = true;
                            bnSetParam7_Click(null, null);
                            bnGetParam7_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 7)
                        {
                            bnStartGrab8.Enabled = false;
                            bnStopGrab8.Enabled = true;
                            bnSetParam8_Click(null, null);
                            bnGetParam8_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 8)
                        {
                            bnStartGrab9.Enabled = false;
                            bnStopGrab9.Enabled = true;
                            bnSetParam9_Click(null, null);
                            bnGetParam9_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 9)
                        {
                            bnStartGrab10.Enabled = false;
                            bnStopGrab10.Enabled = true;
                            bnSetParam10_Click(null, null);
                            bnGetParam10_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 10)
                        {
                            bnStartGrab11.Enabled = false;
                            bnStopGrab11.Enabled = true;
                            bnSetParam11_Click(null, null);
                            bnGetParam11_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        if (manager1.JobCount > 11)
                        {
                            bnStartGrab12.Enabled = false;
                            bnStopGrab12.Enabled = true;
                            bnSetParam12_Click(null, null);
                            bnGetParam12_Click(null, null);// ch:获取参数 | en:Get parameters
                        }
                        comboBox38_TextChanged(null, null);

                        button1_Click(null, null);
                        // ★C3 修复：放门控与"切换完成"回执下移到检测真正 Arm（_jobs.CommTriggerArmed=true）之后——
                        //   原实现 button1_Click 只是把 run 排成 Task 就立即发 ACK：PLC 收到"完成"后立刻发的
                        //   第一件产品触发会被 CommTriggerArmed 门控静默丢弃（SendSoftwareTrigger 直接 return -1）。
                        //   此处异步等待（不阻塞 UI 线程），Arm 完成或超时后再放门控+回执。
                        Task.Run(() =>
                        {
                            for (int _w = 0; _w < 100 && !_jobs.CommTriggerArmed; _w++) Thread.Sleep(100);   // 最多等 10 秒
                            bool _armed = _jobs.CommTriggerArmed;
                            // ★第26轮#11：门控释放移出 UI 线程并无条件先做——三者本就是 volatile 写 /
                            //   Interlocked / Resume，不需要 UI 线程；原先放在下面的 this.Invoke 委托体内，
                            //   而外层是空 catch：只要 Invoke 抛（窗体释放中、句柄已毁）或委托体内 display()/
                            //   回执抛，_switchingScheme 就永久 true（全系统停止检测）、qiehuanzhong 永久 1
                            //   （后续一切型被拒），且异常被空 catch 吞掉无人知晓。
                            _switchingScheme = false;
                            ResumeInspectionAfterPurge();
                            Interlocked.Exchange(ref qiehuanzhong, 0);
                            try
                            {
                                this.Invoke(new Action(() =>
                                {
                                    button1.Visible = true;
                                    display();
                                    // ★C2 修复：ACK 前逐路校验 job/block 绑定完整性——某路绑定异常（如缺 CogToolBlock1）时
                                    //   该路 block 为 null，但原实现照发"切换完成"回执 → PLC 开始触发而后段相机静默不检测
                                    //   （质量逃逸）。任一应加载路未绑定成功即抑制回执（PLC 靠超时判 NG）。
                                    //   ★第28轮②：绑定段第27轮起已改逐路 try（不再是"该路及其后各路全空"的隐式兜底），
                                    //   失败路由各路 catch 里的 InvalidateRouteBinding 显式置空 job/block，本校验照样拦得住。
                                    bool flowBindOk = true;
                                    int _jc = (manager1 != null) ? manager1.JobCount : 0;
                                    // ★第26轮#10：空方案（JobCount<=0）原来零次循环 → flowBindOk 恒 true，
                                    //   一路都没绑定也照样回 PLC"切换成功"（质量逃逸）。判为不完整。
                                    if (_jc <= 0)
                                    {
                                        flowBindOk = false;
                                        _logger.WriteLog("切换方案: 方案流程数为 " + _jc + "（没有任何流程），本次切换判失败");
                                    }
                                    for (int _bi = 0; _bi < _jc && _bi < 12; _bi++)
                                    {
                                        if (_jobs.Myjobs[_bi] == null || _jobs.Myjobs[_bi].job == null || _jobs.Myjobs[_bi].block == null)
                                        {
                                            flowBindOk = false;
                                            _logger.WriteLog("切换方案: 相机" + (_bi + 1) + " 流程/block 绑定不完整，本次切换判失败");
                                        }
                                    }
                                    if (!_armed)
                                        _logger.WriteLog("切换方案: 等待检测 Arm 超时(10s)，回执已抑制（PLC 靠超时判 NG）");
                                    else if (flowBindOk)
                                        SendSchemeSwitchAck(ackProto, ackLinkId);   // ★ 切换成功回执：把相机13 配置的“返回值”写回 PLC 切换通道（若已配置）
                                    else
                                        _logger.WriteLog("切换方案: 回执已抑制（流程绑定不完整），PLC 靠超时判 NG");
                                    // ★第26轮#9 + 建议7：抑制回执原先只落在日志里，界面照旧显示"运行中"，
                                    //   操作工无从察觉"有几路相机根本没绑上流程、静默不检测"。判定结果同步刷到状态标签。
                                    try
                                    {
                                        if (_armed && flowBindOk)
                                            label133.Text = "方案切换完成";
                                        else
                                            label133.Text = "方案切换异常：回执已抑制（"
                                                + (_armed ? "部分相机流程未绑定" : "检测未就绪/Arm 超时") + "），请立即检查，详见日志";
                                    }
                                    catch { }
                                    // ★第27轮③ + 第28轮③：切方案收尾必须关掉仍钉着上一方案块的辅助窗体。
                                    //   button1_Click（重运行）路径已有同样的 frm6/f9 关闭段，但 PLC 切方案路径没有：
                                    //   旧 Form6/Form9 继续开着 → 写回打到 ReleaseAllMyjobVisionObjects 已 Shutdown 的块
                                    //   却提示"已写回"；参数调整界面 f1 的 block_1..8 只在"当前不可见"时才重新取
                                    //   （Camera18Events:916 的 Visible 守卫），切完仍开着就是全套死引用。
                                    //   第28轮③：两处合并为 CloseStaleAuxWindows——Close() 抛异常的窗体保留引用待下次重试，
                                    //   不再无条件 Clear()/置 null 而留下无人可关的孤儿窗口。
                                    CloseStaleAuxWindows("切换方案收尾:");
                                }));
                            }
                            catch (Exception exArm)
                            {
                                // ★第26轮#11：门控已在上面释放，这里只可能丢 UI 刷新/回执——如实记录
                                _logger.WriteLog("切换方案收尾刷新异常（门控已释放，回执可能未发出）：" + exArm.Message);
                            }
                        });
                        }));
                        }
                    }
                    catch (Exception ex)
                    {
                        // ★第26轮#11：门控释放提到最前且脱离 Invoke —— 原来整个收尾（含
                        //   _switchingScheme/_inspectionLifecycle.Resume/qiehuanzhong）都写在一个
                        //   未包 try 的 this.Invoke 里，运行在 Task.Run 后台线程；该 Invoke 一旦抛
                        //   （UI 线程已死/控件赋值抛），异常被 Task 静默吞掉，门控永久不释放。
                        _switchingScheme = false;
                        ResumeInspectionAfterPurge();
                        Interlocked.Exchange(ref qiehuanzhong, 0);
                        if (_comm.Omron.qiehuanzhong == 0)
                        {
                            Frm2.start = 1;
                        }
                        Thread.Sleep(2000);
                        try
                        {
                            this.Invoke(new Action(() =>
                            {
                                // ★M4：切换失败不发回执（仅成功收尾调用 SendSchemeSwitchAck，来源参数默认 0）
                                button1.Visible = true;
                                display();
                            }));
                        }
                        catch (Exception exUi2)
                        {
                            _logger.WriteLog("切换方案异常收尾刷新失败（门控已释放）：" + exUi2.Message);
                        }
                        _logger.WriteLog(ex.ToString() + "切换方案2");
                    };
                });
            }
            else
            {
                // ★ 已在途：后到的切方案请求被原子门控拒绝，记录日志便于排查"PLC 发了切型但没反应"
                _logger.WriteLog("切方案请求被忽略：已有切换在途：" + a);
                // ★第24轮复审建议②（R3 方案B收口）：三道入口闸已把"入口闸→此处 CAS"窗口压到无消息泵的
                //   文件 IO 级，但 PLC 切型由后台线程 CAS，理论窗口仍在——手动入口（menuitem_Click/打开）
                //   已提前改写 path_1/label/wenjianjia，被拒后悬空→下次保存把在途切换完成的方案写进用户刚选的文件。
                //   仅当 path_1 仍等于本次入口刚写入的目标才回滚（在途切换前言若后写则不动，绝不踩赢家的值）。
                RollbackManualPathPrewrite(manualTarget, manualOldPath, "被在途切换拒绝");
            }
        }
        /// <summary>
        /// ★第32轮 W4：手动切换入口（menuitem_Click/打开菜单）在调用 xinghao_qiehuan 前已把目标写进
        /// path_1/label75/label173/wenjianjia。本次请求被拒（在途切换占用、或路径不含 .vpp）时必须把
        /// 这 4 个字段还原回入口前的快照，否则界面与下次保存的配置都指向一个没有真正加载的方案。
        /// 判据沿用第24轮 R3 收口口径：仅当 path_1 仍等于本次入口写入的目标才回滚，绝不踩别人的值。
        /// </summary>
        private void RollbackManualPathPrewrite(string manualTarget, string manualOldPath, string where)
        {
            if (string.IsNullOrEmpty(manualTarget) || string.IsNullOrEmpty(manualOldPath)) return;
            if (!string.Equals(path_1, manualTarget, StringComparison.OrdinalIgnoreCase)) return;
            path_1 = manualOldPath;
            try { wenjianjia = Path.GetDirectoryName(path_1); } catch { }
            string _rb = manualOldPath;
            try { SafeBeginInvoke(new Action(() => { try { label75.Text = _rb.Split('\\').Last(); label173.Text = _rb; } catch { } })); } catch { }
            _logger.WriteLog("手动切方案" + where + "，path_1/界面已回滚为入口前方案：" + _rb);
        }

        private void 配置工具ToolStripMenuItem_Click(object sender, EventArgs e)
        {

            ShowForm6For(_jobs.myjob1);
            frm6[frm6.Count - 1].Show();
        }

        private void 配置相机2ToolStripMenuItem_Click(object sender, EventArgs e)
        {

            ShowForm6For(_jobs.myjob2);
            frm6[frm6.Count - 1].Show();

        }


        private void 设置ToolStripMenuItem_DropDownOpening(object sender, EventArgs e)
        {
            //pma = _jobs.myjob2.block.Tools["CogPMAlignTool1"] as CogPMAlignTool;
            //rect= new CogRectangle();
            StreamReader sr = null;
            try
            {
                // ★第26轮#19：裁剪改为"按 Tag 从后往前删动态历史项"。原实现按 item_sum 下标
                //   RemoveAt(item_sum)——item_sum 只在启动装载段成功执行时才被赋值，该段一旦跳过
                //   （窗体句柄未创建）它恒为 0，于是每开一次菜单就从索引 0 反复删除，
                //   把"配置工具/配置相机2…"等静态菜单项一并删光（现象：菜单越点越少）。
                for (int j = this.设置ToolStripMenuItem.DropDownItems.Count - 1; j >= 0; j--)
                {
                    if (this.设置ToolStripMenuItem.DropDownItems[j].Tag as string == SchemeHistoryMenuTag)
                        this.设置ToolStripMenuItem.DropDownItems.RemoveAt(j);
                }
                // Thread.Sleep(10);
                sr = new StreamReader(Path.GetDirectoryName(path_1) + "\\Menu.ini");
                int i = this.设置ToolStripMenuItem.DropDownItems.Count;
                while (sr.Peek() >= 0)
                {
                    string line = sr.ReadLine();
                    if (string.IsNullOrEmpty(line)) continue;
                    ToolStripMenuItem history = new ToolStripMenuItem(line);
                    history.Tag = SchemeHistoryMenuTag;
                    this.设置ToolStripMenuItem.DropDownItems.Insert(i, history);
                    i++;
                    history.Click += new EventHandler(menuitem_Click);
                }
                sr.Dispose();
            }
            catch
            {
                try { if (sr != null) sr.Dispose(); } catch { }
            }
        }


        private void button13_Click(object sender, EventArgs e)
        {
            trriger1_temp = 0;
            timer7.Enabled = false;
        }

        private void textBox6_TextChanged(object sender, EventArgs e)
        {
            try
            {
                timer7.Interval = int.Parse(textBox6.Text);
            }
            catch { }
        }

        private void timer7_Tick(object sender, EventArgs e)
        {
            if (_jobs.myjob1.trriger == 0)
            {
                if (trriger1_temp == 1)
                {
                    int count = listBox4.Items.Count;
                    int select = listBox4.SelectedIndex;
                    this.Invoke(new Action(() =>
                    {
                        if (select < count - 1)
                        {
                            listBox4.SelectedIndex = select + 1;
                        }
                        else
                            listBox4.SelectedIndex = 0;
                    }));
                }

            }
        }


        private void timer8_Tick(object sender, EventArgs e)
        {
            if (_jobs.myjob2.trriger == 0)
            {
                if (trriger2_temp == 1)
                {
                    int count = listBox5.Items.Count;
                    int select = listBox5.SelectedIndex;
                    this.Invoke(new Action(() =>
                    {
                        if (select < count - 1)
                        {
                            listBox5.SelectedIndex = select + 1;
                        }
                        else
                            listBox5.SelectedIndex = 0;
                    }));
                }

            }
        }

        private void button7_Click_3(object sender, EventArgs e)
        {
            trriger2_temp = 0;
            timer8.Enabled = false;
        }


        private void timer9_Tick(object sender, EventArgs e)
        {
            // 相机9 定时翻图（原为空方法，与 button90/91 翻图按钮配套；此前按钮误用 timer17 导致功能失效）
            if (_jobs.myjob9.trriger == 0)
            {
                if (trriger9_temp == 1)
                {
                    int count = listBox19.Items.Count;
                    int select = listBox19.SelectedIndex;
                    this.Invoke(new Action(() =>
                    {
                        if (select < count - 1)
                        {
                            listBox19.SelectedIndex = select + 1;
                        }
                        else
                            listBox19.SelectedIndex = 0;
                    }));
                }

            }
        }
        private void timer10_Tick(object sender, EventArgs e)
        {
            try
            {
                // ★修复（全代码复审）：先原子取走并清空，再切型——原实现是"读→切→无条件清空"，
                //   切型耗时期间串口线程写入的新路径会被随后的清空静默吞掉（换型不执行且无日志）。
                string pendingScheme = Interlocked.Exchange(ref frm3.lujing, "");
                if (!string.IsNullOrEmpty(pendingScheme) && pendingScheme.Length >= 3)
                {
                    frm3.zifu = "";
                    // ★M4：Form3（无协议串口/TCP）切换不产生通讯回执（来源参数默认 0）
                    xinghao_qiehuan(pendingScheme);
                }
            }
            catch { }
        }

        private void timer11_Tick(object sender, EventArgs e)
        {
            if (_jobs.myjob3.trriger == 0)
            {
                if (trriger3_temp == 1)
                {
                    int count = listBox8.Items.Count;
                    int select = listBox8.SelectedIndex;
                    this.Invoke(new Action(() =>
                    {
                        if (select < count - 1)
                        {
                            listBox8.SelectedIndex = select + 1;
                        }
                        else
                            listBox8.SelectedIndex = 0;
                    }));
                }

            }
        }
        #endregion
        #region 相机控制（枚举/打开/取流/回调）
        /// <summary>
        /// 枚举相机设备列表
        /// </summary>
        private void bnEnum_Click(object sender, EventArgs e)
        {
            DeviceListAcq();
        }
        int diyici = 0;
        // ★低风险加固：开相机标志在 UI 线程写、后台重连/监控线程读（timer2_Tick、daoqi_jiankong 等），
        //   与同用途的 chonglianzhong 一样声明 volatile，避免读到旧值导致重连判断滞后一拍。
        private volatile bool dakaizhong = false;
        // ★ 2026-09-06 授权过期门控（④）：替代局部 dayz，供 initialize_FormSet 自动开相机前判断。
        // ★ 2026-09-07：后台监控线程（daoqi_jiankong）也会写它，故声明 volatile。
        private volatile bool _authExpired = false;
        /// <summary>
        /// ★第32轮 A1：授权判定未通过（界面显示"加密中"）但按 fail-open 设计放行时的诊断标志。
        /// 只用于把"未确认授权却自动开相机/自动运行"这条隐式取舍写进日志，不参与任何判定。
        /// </summary>
        private volatile bool _authNotVerifiedFailOpen = false;
        // ★借鉴正泰版：开相机遇 0x80000203 时的可中断重试 + GigE 抢占 + 网段诊断。
        //   两种常见根因：相机 IP 与网卡跨网段（GVCP 控制通道不通）、上次异常退出的 GigE 会话残留/被占用。
        //   用户已确认"只要是要连的相机，抢占无妨"，故独占重试仍失败时对 GigE 启用抢占模式(2,0)。
        // ★第64轮 P2-1：整轮开相机的重试总预算（Stopwatch ticks）。bnOpenCore 在进入循环前设定
        //   （10s）。原实现每台被拒相机最长 7s 且都在 UI 线程持 _cameraLock，12 台全被占用最坏 ≈84s
        //   界面冻结；而 _disposingFlag/_switchingScheme 在 UI 冻结期间没有任何线程能置位，
        //   "可中断"在 bnOpen 这条 UI 路径上实际不生效。总预算是唯一真正能封顶的闸。
        private long _openRetryDeadline = long.MaxValue;

        private bool WaitCameraOpenInterruptible(int ms)
        {
            int waited = 0;
            while (waited < ms)
            {
                if (_disposingFlag || _switchingScheme) return true;   // 关闭/切方案中：提前放弃，别拖住界面
                if (System.Diagnostics.Stopwatch.GetTimestamp() >= _openRetryDeadline) return true;  // 总预算用尽
                Thread.Sleep(50);
                waited += 50;
            }
            return _disposingFlag || _switchingScheme
                || System.Diagnostics.Stopwatch.GetTimestamp() >= _openRetryDeadline;
        }

        // 判断相机 IP 是否与本地任一启用网卡同网段（跨网段时 GVCP 单播不通）。
        // ★第64轮 P3-4：返回 bool?——true 同网段 / false 查过且无同网段网卡 / null 检查本身异常。
        //   原实现异常时返回 false，调用方会误断言"跨网段(GVCP不通)"，把"没查成"说成"查出了结论"。
        private bool? IsSameSubnetWithLocal(string camIpStr)
        {
            try
            {
                System.Net.IPAddress camIp = System.Net.IPAddress.Parse(camIpStr);
                foreach (System.Net.NetworkInformation.NetworkInterface ni in
                    System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                    foreach (System.Net.NetworkInformation.UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                        if (ua.IPv4Mask == null) continue;
                        byte[] cam = camIp.GetAddressBytes();
                        byte[] loc = ua.Address.GetAddressBytes();
                        byte[] mask = ua.IPv4Mask.GetAddressBytes();
                        bool same = true;
                        for (int i = 0; i < 4; i++)
                            if ((cam[i] & mask[i]) != (loc[i] & mask[i])) { same = false; break; }
                        if (same) return true;
                    }
                }
                return false;   // 查完了，没有任何启用网卡与相机同网段
            }
            catch (Exception ex) { _logger.WriteLog("网段检查异常:" + ex.Message); return null; }
        }

        // 返回 SDK 打开结果；内部完成 CreateDevice + 可中断重试 + GigE 抢占 + 失败网段诊断。
        // 调用点仍持有 _cameraLock。单台重试上限 7s（3×2s + 1s），但★第64轮 P2-1 起整轮另有
        //   _openRetryDeadline 总预算（bnOpenCore 设 10s）：预算用尽后剩余被拒相机不再重试/抢占，
        //   直接记日志返回，避免 12 台全被占用时 UI 冻结叠加到 ≈84s。
        private int OpenDeviceWithRetry(int slot, int devIdx)
        {
            var cam = _cameraCtrl.Cameras[slot];
            var dev = device1[devIdx];
            int nRet = cam.MV_CC_CreateDevice_NET(ref dev);
            if (nRet != MyCamera.MV_OK)
            {
                _logger.WriteLog("相机" + (slot + 1) + "CreateDevice失败:" + HkRet(nRet));
                return nRet;
            }
            nRet = cam.MV_CC_OpenDevice_NET();
            if (nRet == MyCamera.MV_E_ACCESS_DENIED
                && System.Diagnostics.Stopwatch.GetTimestamp() >= _openRetryDeadline)
            {
                _logger.WriteLog("相机" + (slot + 1) + "打开被拒且整轮重试总预算已用尽，跳过重试与抢占");
            }
            else if (nRet == MyCamera.MV_E_ACCESS_DENIED)
            {
                for (int retry = 0; retry < 3 && nRet == MyCamera.MV_E_ACCESS_DENIED; retry++)
                {
                    if (WaitCameraOpenInterruptible(2000))
                    {
                        _logger.WriteLog("相机" + (slot + 1) + "打开重试中止（退出/切方案/总预算用尽）");
                        break;
                    }
                    // CreateDevice 内部会先销毁旧句柄再重建，清掉残留会话
                    int cr = cam.MV_CC_CreateDevice_NET(ref dev);
                    if (cr != MyCamera.MV_OK) { nRet = cr; break; }
                    nRet = cam.MV_CC_OpenDevice_NET();
                    _logger.WriteLog("相机" + (slot + 1) + "打开重试#" + (retry + 1) + ":" + HkRet(nRet));
                }
                // 独占重试仍被拒 → GigE 抢占模式接管残留会话（用户已确认可抢占）
                if (nRet == MyCamera.MV_E_ACCESS_DENIED && dev.nTLayerType == MyCamera.MV_GIGE_DEVICE)
                {
                    if (!WaitCameraOpenInterruptible(1000))
                    {
                        nRet = cam.MV_CC_OpenDevice_NET(2, 0);
                        _logger.WriteLog("相机" + (slot + 1) + "抢占模式打开:" + HkRet(nRet));
                    }
                }
            }
            if (nRet != MyCamera.MV_OK && dev.nTLayerType == MyCamera.MV_GIGE_DEVICE)
            {
                // 网段诊断：跨网段导致 GVCP 不通是 0x80000203 最常见根因，日志直接给可操作结论
                try
                {
                    MyCamera.MV_GIGE_DEVICE_INFO g = (MyCamera.MV_GIGE_DEVICE_INFO)
                        MyCamera.ByteToStruct(dev.SpecialInfo.stGigEInfo, typeof(MyCamera.MV_GIGE_DEVICE_INFO));
                    UInt32 ip = g.nCurrentIp;
                    string ipStr = ((ip >> 24) & 0xFF) + "." + ((ip >> 16) & 0xFF) + "."
                                 + ((ip >> 8) & 0xFF) + "." + (ip & 0xFF);
                    bool? sameSubnet = IsSameSubnetWithLocal(ipStr);
                    string subnetVerdict = sameSubnet == null ? "网段未知（检查异常，见上条日志）"
                        : sameSubnet.Value ? "与网卡同网段，失败多为会话残留/被占用"
                        : "与网卡跨网段(GVCP不通)，请配置同网段 IP";
                    _logger.WriteLog("相机" + (slot + 1) + "网络检查:IP[" + ipStr + "]" + subnetVerdict);
                }
                catch (Exception ex) { _logger.WriteLog("相机" + (slot + 1) + "网络检查异常:" + ex.Message); }
            }
            return nRet;
        }

        private void bnOpen_Click(object sender, EventArgs e)
        {
            // ★M10 修复：原实现 dakaizhong=true 后仅在"参数错误"与"正常结尾"两处复位，
            //   中途任何异常（枚举/开相机等）都会让标志永久为 true → 重连线程永久停摆。
            //   改为包装方法：无论本体如何退出（提前 return / 异常）都由 finally 复位。
            try { bnOpenCore(); }
            finally { dakaizhong = false; }
        }

        private void bnOpenCore()
        {
            if (manager1 == null || manager1.JobCount <= 0)
            {
                // ★2026-11-23：方案未加载时点"打开设备"原本静默 return、界面毫无反应；补日志 + 状态栏提示
                _logger.WriteLog("打开设备中止：方案未加载或 JobCount=0（请先加载方案）");
                try { if (!IsDisposed && IsHandleCreated) label133.Text = "方案未加载，无法开相机"; } catch { }
                return;
            }

            dakaizhong = true;
            // ★第64轮 P2-1：整轮开相机（含枚举+逐台重试/抢占）的 UI 占用总预算 10s。
            //   用 Stopwatch 单调时钟，不受系统时间跳变影响；预算用尽后 OpenDeviceWithRetry
            //   对剩余被拒相机跳过重试/抢占，保证界面冻结有上限。
            _openRetryDeadline = System.Diagnostics.Stopwatch.GetTimestamp()
                + 10 * System.Diagnostics.Stopwatch.Frequency;

            // ★修复"设备重新上电首次启动误报 Please enter correct format!"：
            //   tbUseNum 是 Enabled=false 的 UI 显示框，值来自启动时/重连后的设备枚举。设备刚上电、
            //   相机尚未就绪时，构造函数里的 DeviceListAcq() 枚举到 0 台 → tbUseNum 为空/"0"。
            //   旧逻辑据此弹窗并 return，直接跳过自动开相机；而真正的设备数以 13877 行的
            //   HikCameraEnumerator.Enumerate() 为准（其结果在 13892 行回写 tbUseNum）。
            //   且 nCameraUsingNum 解析后除 >12 钳位外全程未使用——这个守卫是无效的死校验。
            //   2026-11-23 复审清理：原这里还残留一段解析 tbUseNum.Text 到 nCameraUsingNum 的死代码
            //   （解析后除 >12 钳位外全程未用、每次启动还打一条无意义日志），已删除——
            //   tbUseNum 只是 UI 显示框，真实设备数以下方 HikCameraEnumerator.Enumerate() 为准。

            // 枚举设备并按 UserDefinedName 映射到槽位（取代 12 段复制 if）
            List<CameraDeviceInfo> devices = HikCameraEnumerator.Enumerate();
            Dictionary<int, CameraDeviceInfo> slotMap = HikCameraEnumerator.MapToSlots(devices, camera_name);
            if (devices.Count == 0 || slotMap.Count == 0)
            {
                if (diyici == 0)
                {
                    diyici = 1;
                    // ★可自动恢复：枚举不到设备（相机未就绪），timer2 重连线程会兜底 → 只记日志不弹窗
                    ShowAutoRecoverableMsg("No device, please select（相机尚未就绪，等待重连）", 0);
                }
                dakaizhong = false;
                EnableCameraReconnect();   // 0 设备/0 匹配也不能绕过发现重连，随后由 bnOpen_Click 的 finally 放开 dakaizhong
                return;
            }

            m_nDevNum = devices.Count;
            tbDevNum.Text = m_nDevNum.ToString("d");
            tbUseNum.Text = slotMap.Count.ToString("d");

            int[] temp = new int[12];
            int deviceArrayIndex = 0;
            int nRet = -1;
            int packetSizeFailed = 0;   // ★A3：包大小设置失败计数（锁内不弹窗，收尾汇总一次）

            lock (_cameraLock)
            {
                for (int slot = 0; slot < 12; slot++)
                {
                    CameraDeviceInfo devInfo;
                    if (!slotMap.TryGetValue(slot, out devInfo))
                    {
                        // ★A1 修复：名不匹配的槽若仍有上次残留的活设备，必须先完整销毁再丢弃——
                        //   原实现直接置 null 丢句柄：GigE 独占控制下该设备被卡死，
                        //   后续打开恒返回 0x80000007（只能重启软件或给相机断电）。
                        if (_cameraCtrl.Cameras[slot] != null)
                        {
                            _logger.WriteLog("相机" + (slot + 1) + "本次未匹配到设备，销毁残留句柄后跳过");
                            ClearCameraSlotOnOpenFailed(slot.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                        }
                        continue;
                    }

                    _jobs.Myjobs[slot].index = deviceArrayIndex;
                    device1[deviceArrayIndex] = devInfo.NativeInfo;
                    m_pDeviceInfo[deviceArrayIndex] = devInfo.NativeInfo;
                    m_slotTLayerType[slot] = devInfo.NativeInfo.nTLayerType;   // ★第26轮建议1：按槽位记传输层

                    try
                    {
                        // ★A1 修复：槽位若已有残留活对象（上次打开未清理），先完整销毁再创建——
                        //   原实现在仍打开的设备上直接 CreateDevice，会失败/冲突。
                        if (_cameraCtrl.Cameras[slot] != null)
                            ClearCameraSlotOnOpenFailed(slot.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                        if (_cameraCtrl.Cameras[slot] == null)
                            _cameraCtrl.Cameras[slot] = new MyCamera();

                        // ★借鉴正泰版：含 0x80000203 可中断重试 + GigE 抢占 + 网段诊断的统一入口
                        nRet = OpenDeviceWithRetry(slot, deviceArrayIndex);
                        if (MyCamera.MV_OK != nRet)
                        {
                            _logger.WriteLog("相机" + (slot + 1) + "打开失败:" + HkRet(nRet));
                            ClearCameraSlotOnOpenFailed(slot.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                            continue;
                        }

                        m_nCanOpenDeviceNum++;
                        temp[slot] = slot + 1;

                        if (device1[deviceArrayIndex].nTLayerType == MyCamera.MV_GIGE_DEVICE)
                        {
                            int nPacketSize = _cameraCtrl.Cameras[slot].MV_CC_GetOptimalPacketSize_NET();
                            if (nPacketSize > 0)
                            {
                                nRet = _cameraCtrl.Cameras[slot].MV_CC_SetIntValue_NET("GevSCPSPacketSize", (uint)nPacketSize);
                                if (nRet != MyCamera.MV_OK)
                                    packetSizeFailed++;   // ★A3：锁内禁弹 modal（会泵消息让排队中的重连 Invoke 插进半开状态执行），改计数+收尾汇总
                            }
                            else
                            {
                                packetSizeFailed++;
                            }
                        }

                        _cameraCtrl.Cameras[slot].MV_CC_RegisterExceptionCallBack_NET(cbException, (IntPtr)slot);   // 2026-09-06：注册 SDK 异常回调（★P0：传字段持有委托，防 GC）
                        nRet = _cameraCtrl.Cameras[slot].MV_CC_RegisterImageCallBackEx_NET(cbImage, (IntPtr)slot);
                        if (nRet != MyCamera.MV_OK)
                        {
                            _logger.WriteLog("相机" + (slot + 1) + "注册回调失败:" + HkRet(nRet));
                            ClearCameraSlotOnOpenFailed(slot.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                            continue;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.WriteLog("相机" + (slot + 1) + "打开异常:" + ex.Message);
                        ClearCameraSlotOnOpenFailed(slot.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                        continue;   // ★A5：原异常分支缺 continue——会误执行下方 deviceArrayIndex++ 造成后续槽编号错位（与其它失败路径语义不一致）
                    }

                    _logger.WriteLog("相机" + deviceArrayIndex + "名称:" + devInfo.UserDefinedName + " 槽位=" + slot + " 打开中=" + dakaizhong.ToString());
                    deviceArrayIndex++;
                }
            }

            // ★A1 修复：未成功槽的清理统一走 ClearCameraSlotOnOpenFailed（Stop→Close→Destroy→清 pending），
            //   原实现在锁外直接置 null：若槽内仍有残留活对象会丢句柄（GigE 独占下后续打开恒失败），
            //   且锁外访问与重连线程存在竞态。
            lock (_cameraLock)
            {
                for (int i = 0; i < 12; i++)
                {
                    if (temp[i] == 0 && _cameraCtrl.Cameras[i] != null)
                        ClearCameraSlotOnOpenFailed(i.ToString(), ref temp[0], ref temp[1], ref temp[2], ref temp[3], ref temp[4], ref temp[5], ref temp[6], ref temp[7], ref temp[8], ref temp[9], ref temp[10], ref temp[11]);
                }
            }

            // ★A4 修复：按实际打开成功数决定按钮态——原实现无条件禁用"打开设备"（Designer 默认也是 false）：
            //   相机上电慢导致 0 台成功时，用户连"打开设备"都点不了，只能重启软件。
            //   与既有 EnableAllConnectedCameraControls 同口径（在线数 > 0 才切换按钮态）。
            if (CountOpenedCameras() > 0)
            {
                bnOpen.Enabled = false;
                bnClose.Enabled = true;
            }
            else
            {
                bnOpen.Enabled = true;     // 保持可点，允许直接重试
                bnClose.Enabled = false;
                _logger.WriteLog("本次未打开任何相机（可能上电慢/被占用），保持“打开设备”可点以便重试");
                try { label133.Text = "未打开任何相机，请检查相机上电后重试"; } catch { }
            }
            for (int i = 0; i < 12; i++)
            {
                // ★ 2026-09-11：修复相机1启停按钮名。Designer 中 12 个按钮均为 bnStartGrab1..12，
                //   原 i==0 用无后缀 "bnStartGrab"（不存在）导致相机1按钮永不启用。
                string name = "bnStartGrab" + (i + 1);
                Control[] arr = Controls.Find(name, true);
                if (arr.Length > 0)
                    arr[0].Enabled = (_cameraCtrl.Cameras[i] != null);
            }

            ApplyTriggerModesForOpenedCameras();
            dakaizhong = false;
            // ★2026-11-23 修复"0 台相机时永久卡死"：原 A4 逻辑仅 CountOpenedCameras()>0 才启用重连，
            //   设备重上电首次启动若一台都没连上（相机未就绪），重连定时器永不启动，
            //   RecoverStaleTriggers 也在 timer2 内一并失效 → 软件永久停在"无相机"态，须手动点打开设备。
            //   改为无条件启用：timer2 内部对"0 台发现枚举"另有 3s 节流（见 _lastDiscoveryTick），
            //   不会每 400ms 全网广播；有相机时行为与原来一致。
            EnableCameraReconnect();
            // ★A3：包大小设置失败收尾汇总（锁内不再弹 modal，避免让排队中的重连 Invoke 插进半开状态）
            if (packetSizeFailed > 0)
                _logger.WriteLog("有 " + packetSizeFailed + " 台相机包大小设置失败（不影响继续运行，请检查网卡巨帧/网络设置）");
        }


        private TextBox GetParamTextBox(string name)
        {
            Control[] arr = Controls.Find(name, true);
            return (arr.Length > 0) ? (arr[0] as TextBox) : null;
        }

        private string ParamBoxName(string prefix, int index)
        {
            return prefix + ((index == 0) ? "1" : (index + 1).ToString());
        }

        // 读取指定相机的曝光/增益/帧率并显示到文本框（取代 12 段 bnGetParamN）
        private void GetParamFor(int index)
        {
            if (_cameraCtrl.Cameras[index] == null) return;

            TextBox tbExp = GetParamTextBox(ParamBoxName("tbExposure", index));
            TextBox tbGain = GetParamTextBox(ParamBoxName("tbGain", index));
            TextBox tbRate = GetParamTextBox(ParamBoxName("tbFrameRate", index));
            string startName = ParamBoxName("bnStartGrab", index);

            try
            {
                MyCamera.MVCC_FLOATVALUE stParam = new MyCamera.MVCC_FLOATVALUE();

                int nRet = _cameraCtrl.Cameras[index].MV_CC_GetFloatValue_NET("ExposureTime", ref stParam);
                if (MyCamera.MV_OK == nRet && tbExp != null)
                    tbExp.Text = stParam.fCurValue.ToString("F1");

                nRet = _cameraCtrl.Cameras[index].MV_CC_GetFloatValue_NET("Gain", ref stParam);
                if (MyCamera.MV_OK == nRet && tbGain != null)
                    tbGain.Text = stParam.fCurValue.ToString("F1");

                nRet = _cameraCtrl.Cameras[index].MV_CC_GetFloatValue_NET("ResultingFrameRate", ref stParam);
                if (MyCamera.MV_OK == nRet && tbRate != null)
                    tbRate.Text = stParam.fCurValue.ToString("F1");
            }
            catch
            {
                Control[] startArr = Controls.Find(startName, true);
                if (startArr.Length > 0) startArr[0].Enabled = false;
            }
        }

        // 设置指定相机的曝光/增益/帧率，并回写 Vision 流程输入（取代 12 段 bnSetParamN）
        private void SetParamFor(int index)
        {
            // ★修复（2026-09-20）：未连接的相机（Cameras[index]==null，含 code.ini 中"屏蔽中"未接入的相机）
            //   直接跳过——原实现继续走 _cameraCtrl.Cameras[index].MV_CC_SetXxx → NullReferenceException，
            //   日志刷"设置参数异常/参数解析失败"误导现场（现场日志：相机1-4 设置参数异常、
            //   相机5 参数解析失败，实为未连接/屏蔽中，非软件故障）。已连接相机参数框为空时仍会提示解析失败（保留）。
            if (_cameraCtrl.Cameras[index] == null) return;
            TextBox tbExp = GetParamTextBox(ParamBoxName("tbExposure", index));
            TextBox tbGain = GetParamTextBox(ParamBoxName("tbGain", index));
            TextBox tbRate = GetParamTextBox(ParamBoxName("tbFrameRate", index));

            _logger.WriteLog("bnSetParam: 相机" + (index + 1) + " 进入设置 tbExp=[" + (tbExp == null ? "" : tbExp.Text) + "] tbGain=[" + (tbGain == null ? "" : tbGain.Text) + "] tbRate=[" + (tbRate == null ? "" : tbRate.Text) + "] _cameraCtrl.Cameras=" + (_cameraCtrl.Cameras[index] == null ? "null" : "OK"));

            try
            {
                float.Parse(tbExp.Text);
                float.Parse(tbGain.Text);
                float.Parse(tbRate.Text);
            }
            catch (Exception ex)
            {
                _logger.WriteLog("bnSetParam: 相机" + (index + 1) + " 参数解析失败: " + ex.Message + " exp=[" + (tbExp == null ? "" : tbExp.Text) + "] gain=[" + (tbGain == null ? "" : tbGain.Text) + "] rate=[" + (tbRate == null ? "" : tbRate.Text) + "]");
                return;
            }

            try
            {
                _logger.WriteLog("bnSetParam: 相机" + (index + 1) + " 设置曝光=" + tbExp.Text + " 增益=" + tbGain.Text + " 帧率=" + tbRate.Text);

                _cameraCtrl.Cameras[index].MV_CC_SetEnumValue_NET("ExposureAuto", 0);
                float baoguang_temp = float.Parse(tbExp.Text);
                // ★借鉴正泰版：读到相机曝光范围就夹住，block 里的 baoguang 参考值同步用夹后的值，
                //   避免"脚本拿请求值、相机实际是另一个值"的不一致。
                MyCamera.MVCC_FLOATVALUE expRange = new MyCamera.MVCC_FLOATVALUE();
                if (_cameraCtrl.Cameras[index].MV_CC_GetFloatValue_NET("ExposureTime", ref expRange) == MyCamera.MV_OK)
                {
                    if (baoguang_temp < expRange.fMin) baoguang_temp = expRange.fMin;
                    if (baoguang_temp > expRange.fMax) baoguang_temp = expRange.fMax;
                }
                // ★第64轮 P3-2：夹住后把生效值回写文本框，界面显示=相机实际=block 参考值，
                //   三者一致（沿用 R7/S5"非法/越界时框内重置为生效值"口径）。
                tbExp.Text = baoguang_temp.ToString();
                Myjob job = _jobs.Myjobs[index];
                if (job != null && job.baoguang != 0 && job.block != null && job.block.Inputs.Contains("baoguang"))
                {
                    job.block.Inputs["baoguang"].Value = baoguang_temp;
                }
                int nRet = _cameraCtrl.Cameras[index].MV_CC_SetFloatValue_NET("ExposureTime", baoguang_temp);
                if (nRet != MyCamera.MV_OK)
                    _logger.WriteLog("Set Exposure Time Fail!" + nRet);

                _cameraCtrl.Cameras[index].MV_CC_SetEnumValue_NET("GainAuto", 0);
                nRet = _cameraCtrl.Cameras[index].MV_CC_SetFloatValue_NET("Gain", float.Parse(tbGain.Text));
                if (nRet != MyCamera.MV_OK)
                    _logger.WriteLog("Set Gain Fail!" + nRet);

                nRet = _cameraCtrl.Cameras[index].MV_CC_SetFloatValue_NET("AcquisitionFrameRate", float.Parse(tbRate.Text));
                if (nRet != MyCamera.MV_OK)
                    _logger.WriteLog("Set Frame Rate Fail!" + nRet);
            }
            catch (Exception ex)
            {
                _logger.WriteLog("bnSetParam: 相机" + (index + 1) + " 设置参数异常: " + ex.Message);
            }
        }

        private void bnGetParam_Click(object sender, EventArgs e)
        {
            GetParamFor(0);

        }

        private void bnSetParam_Click(object sender, EventArgs e)
        {
            SetParamFor(0);

        }

        private void StartGrabFor(int index)
        {
            try
            {
                // ★M12 修复：幂等——对已采集的相机误点"开始采集"时，原实现仍会再 StartGrabbing：
                //   设备已采集会返回失败，随后 SetCameraGrabbing(false) 把"正在采集"标志误清
                //   （实际仍在采集）→ 触发/停采/重连判定错乱。已在采集则只同步按钮态后返回。
                if (IsCameraGrabbing(index))
                {
                    // ★第89轮 P0-3：人工再次确认开始采集（当前本就在采集）也清掉人工停采标志
                    System.Threading.Volatile.Write(ref _manualGrabStopped[index], 0);
                    SetStartGrabButtonState(index, false);
                    return;
                }
                int nRet;
                // ★第26轮#1：取句柄 + StartGrabbing 收进 _cameraLock —— 与自动重连/关闭路径里的
                //   StopGrabbing/CloseDevice/DestroyDevice 互斥，避免对已销毁句柄下发指令。
                //   失败提示（ShowErrorMsg 会弹框）与按钮态刷新留在锁外：锁内绝不弹框的既有约定。
                lock (_cameraLock)
                {
                    var cam = _cameraCtrl.Cameras[index];
                    if (cam == null)
                    {
                        _logger.WriteLog("相机" + (index + 1) + "未打开，跳过开始采集");
                        return;
                    }
                    SetCameraGrabbing(index, true);
                    m_stFrameInfo[index].nFrameLen = 0;
                    m_stFrameInfo[index].enPixelType = MyCamera.MvGvspPixelType.PixelType_Gvsp_Undefined;
                    nRet = cam.MV_CC_StartGrabbing_NET();
                    if (MyCamera.MV_OK != nRet)
                    {
                        SetCameraGrabbing(index, false);
                    }
                }
                if (MyCamera.MV_OK != nRet)
                {
                    ShowErrorMsg("Start Grabbing Fail!", nRet);
                    return;
                }
                // ★第89轮 P0-3：手动开始采集成功，清除人工停采标记
                System.Threading.Volatile.Write(ref _manualGrabStopped[index], 0);
                SetStartGrabButtonState(index, false);
            }
            catch
            {
                SetCameraGrabbing(index, false);
                _logger.WriteLog("相机" + (index + 1) + "开始采集异常");
            }
        }

        /// <summary>★第89轮 P0-3：全局停止运行统一停流——逐路持 _cameraLock、先置采集标志 false、
        /// 再调 SDK StopGrabbing；失败只记日志不弹模态框；单路异常不影响其它路。</summary>
        private void StopAllGrabsForRunStop()
        {
            for (int index = 0; index < 12; index++)
            {
                try
                {
                    bool wasGrabbing = IsCameraGrabbing(index);
                    lock (_cameraLock)
                    {
                        SetCameraGrabbing(index, false);
                        var cam = _cameraCtrl != null && _cameraCtrl.Cameras != null
                            ? _cameraCtrl.Cameras[index] : null;
                        if (cam != null && wasGrabbing)
                        {
                            int nRet = cam.MV_CC_StopGrabbing_NET();
                            if (nRet != MyCamera.MV_OK)
                                _logger.WriteLog("相机" + (index + 1) + "停止采集失败，返回码 " + nRet);
                        }
                    }
                    try { _jobs.ClearCommTriggerPending(index); } catch { }
                    DrainPendingFramesForSlot(index);
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("相机" + (index + 1) + "全局停止采集异常: " + ex.Message);
                }
            }
        }

        private void StopGrabFor(int index)
        {
            if (index < 0 || index >= 12) return;
            // ★第89轮 P0-3：人工停采必须先置“禁止自动重建”并清该路在途触发/旧待检帧；
            //   原实现只停流不清 pending、不置标记，3秒后被触发超时看门狗自动 PrepareCameraGrab 重新开流。
            try { System.Threading.Volatile.Write(ref _manualGrabStopped[index], 1); } catch { }
            try { _jobs.ClearCommTriggerPending(index); } catch { }
            DrainPendingFramesForSlot(index);
            try
            {
                int nRet = MyCamera.MV_OK;
                bool hasCam = false;
                // ★第26轮#1：停采也须在 _cameraLock 内取句柄并下发，避免与重连/关闭并发打在死句柄上。
                lock (_cameraLock)
                {
                    SetCameraGrabbing(index, false);
                    var cam = _cameraCtrl.Cameras[index];
                    if (cam != null)
                    {
                        hasCam = true;
                        nRet = cam.MV_CC_StopGrabbing_NET();
                    }
                }
                if (!hasCam)
                {
                    _logger.WriteLog("相机" + (index + 1) + "未打开，跳过停止采集");
                    return;
                }
                // ★第89轮 P0-3：停采失败只写日志，不在 UI 线程弹模态框（防止泵消息重入）
                if (nRet != MyCamera.MV_OK)
                    _logger.WriteLog("相机" + (index + 1) + "停止采集失败，返回码 " + nRet);
                SetStartGrabButtonState(index, true);
            }
            catch (Exception ex)
            {
                _logger.WriteLog("相机" + (index + 1) + "停止采集异常: " + ex.Message);
            }
        }

        private void TriggerExecFor(int index)
        {
            if (index < 0 || index >= 12) return;
            if (!IsCameraGrabbing(index))
            {
                _logger.WriteLog("相机" + (index + 1) + "未采集，无法触发");
                return;
            }
            int nRet = TriggerSoftwareCamera(index);
            if (MyCamera.MV_OK != nRet)
            {
                // ★第91轮 P1：-1 是软件门控拒绝（RejectSoftTrigger 已限流写清原因），不是海康 SDK 错误码；
                //   原样传给 ShowErrorMsg 会弹出 "Error =0xFFFFFFFF..." 模态框并卡住调试操作。
                if (nRet == -1)
                {
                    _logger.WriteLog("相机" + (index + 1) + " 手动触发被门控拒绝（原因见上一条“触发被拒绝”日志）");
                }
                else
                {
                    ShowErrorMsg("Trigger Software Fail!", nRet);
                }
                return;
            }

            // ★第53轮（问题1 根修：手动软触发成功后软件一句话都不说）：
            //   相机实实在在拍了一张，但"会不会计入检测数"取决于总门——原先既无日志也无界面反馈，
            //   现场只能把"没计数"理解成"漏计数"。这里把判据原样说清楚，并且只记次数、不改 sum
            //   （停止态下单击软触发是调试动作，不是生产件，计入会污染合格率）。
            try
            {
                _frameAcct.Note(index, FrameAccounting.Reason.ManualTrigger);
                Myjob job = _jobs != null && _jobs.Myjobs != null && index < _jobs.Myjobs.Length
                    ? _jobs.Myjobs[index] : null;
                bool willCount = job != null && _jobs.yunxing && job.yun == 1 && job.en == 1;
                if (!willCount)
                    _frameAcct.Note(index, FrameAccounting.Reason.ManualTriggerStopped);
                // ★2026-11-23：正常触发(willCount=true)每次都记日志会刷屏（拍得越多垃圾越多），
                //   正常路径静默；只有异常路径（停止态/未启动/未使能，本帧不计入检测数）才记，
                //   那才是需要诊断"为什么没计数"的场景，且这类操作不频繁。
                if (!willCount)
                {
                    _logger.WriteLog("相机" + (index + 1) + " 手动软触发未计入检测数（模式="
                        + (job != null ? (NormalizeTriggerMode(job.triggerMode) == "" ? "未设置" : NormalizeTriggerMode(job.triggerMode)) : "未知")
                        + "，" + (_jobs.yunxing ? "运行中" : "停止态")
                        + "，该路启动=" + (job != null ? job.yun : -1) + "，该路使能=" + (job != null ? job.en : -1) + "）——"
                        + "本帧只采图不计入，累计次数见 设置→帧计数归因（只读）。");
                }
            }
            catch { }
        }

        private void SetStartGrabButtonState(int index, bool startEnabled)
        {
            // Designer 中 12 个启停按钮均命名为 bnStartGrab1..12 / bnStopGrab1..12（无无后缀版本），
            // 相机1(index==0) 同样要用带后缀名，否则 Controls.Find 找不到、按钮状态永不更新
            string startName = "bnStartGrab" + (index + 1);
            string stopName = "bnStopGrab" + (index + 1);
            Control[] arr = Controls.Find(startName, true);
            if (arr.Length > 0) arr[0].Enabled = startEnabled;
            arr = Controls.Find(stopName, true);
            if (arr.Length > 0) arr[0].Enabled = !startEnabled;
        }

        private void bnStartGrab_Click(object sender, EventArgs e)
        {
            StartGrabFor(0);

        }
        #region 图像采集
        UInt32 nPayloadSize1;
        UInt32 nPayloadSize2;
        UInt32 nPayloadSize3;
        UInt32 nPayloadSize4;
        UInt32 nPayloadSize5;
        UInt32 nPayloadSize6;
        UInt32 nPayloadSize7;
        UInt32 nPayloadSize8;
        UInt32 nPayloadSize9;
        UInt32 nPayloadSize10;
        UInt32 nPayloadSize11;
        UInt32 nPayloadSize12;
        Bitmap[] bmp = new Bitmap[12];

        /// <summary>
        /// 2026-09-06：SDK 异常回调（掉线/带宽不足等），每个相机独立 pUser=slot。
        /// </summary>
        private void ExceptionCallBack(UInt32 nMsgType, IntPtr pUser)
        {
            int camIndex = (int)pUser;
            if (camIndex < 0 || camIndex >= 12) return;
            _logger.WriteLog(String.Format("相机{0} SDK 异常：0x{1:X8}", camIndex + 1, nMsgType));
            // ★B7 修复：设备断连异常主动置"待重连"标志——原实现只记日志。
            //   盲区：某些断连场景 IsDeviceConnected_NET() 仍返回 true（SDK 未及时更新），
            //   设备级重连（CheckAndReconnectCameraCore 以其为判据）永不触发，该路静默停摆。
            //   本回调在 SDK 线程：只置 volatile 标志（不碰句柄/控件），由 timer2 重连线程消费。
            try
            {
                if ((int)nMsgType == MyCamera.MV_EXCEPTION_DEV_DISCONNECT)
                {
                    System.Threading.Volatile.Write(ref _cameraSdkFault[camIndex], 1);
                    _logger.WriteLog("相机" + (camIndex + 1) + " SDK 报告设备断连，已标记待重连");
                }
            }
            catch { }
        }

        // ch:取流回调函数 | en:Aquisition Callback Function
        /// <summary>
        /// 相机帧回调（SDK 线程）：只做格式转换与像素拷贝入队，检测在独立线程执行
        /// </summary>
        // 静态灰度调色板：所有 Mono8 帧复用同一份，避免每帧 256 次 Color.FromArgb 构造（性能优化）
        private static readonly ColorPalette _grayPalette = CreateGrayPalette();
        private static ColorPalette CreateGrayPalette()
        {
            using (var tmp = new Bitmap(1, 1, PixelFormat.Format8bppIndexed))
            {
                ColorPalette cp = tmp.Palette;
                for (int i = 0; i < 256; i++)
                    cp.Entries[i] = Color.FromArgb(i, i, i);
                return cp; // ColorPalette 为值拷贝，与 tmp 解耦，Dispose 后依然有效
            }
        }

        private void ImageCallBack(IntPtr pData, ref MyCamera.MV_FRAME_OUT_INFO_EX pFrameInfo, IntPtr pUser)
        {
            // ★第53轮：暂停（保存方案/切方案/停采/逐路停止）期间回调直接返回，且这一下发生在
            //   m_nFrames 自增之前——机台实实在在拍了一张，界面「漏帧」却一分不涨。必须记账 + 留痕，
            //   现场才可能把「机台触发数」和「我们的检测数」对上。
            if (!_inspectionLifecycle.TryEnter())
            {
                int pausedSlot = (int)pUser;
                NoteBeforeReceiveDrop(pausedSlot, FrameAccounting.Reason.CallbackPaused,
                    "检测暂停中（保存/切方案/停采），本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                return;
            }
            try { ProcessImageCallback(pData, ref pFrameInfo, pUser); }
            finally { _inspectionLifecycle.Exit(); }
        }

        /// <summary>
        /// ★第53轮：回调层「接收计数之前」丢弃的限流留痕（每路 5 秒一行）。
        /// 本方法跑在 SDK 回调线程上，整段吞异常——记账工具绝不能反过来把取流线程搞崩。
        /// </summary>
        private void NoteBeforeReceiveDrop(int slot, FrameAccounting.Reason reason, string what)
        {
            try
            {
                if (slot < 0 || slot >= 12) return;
                _frameAcct.Note(slot, reason);
                int now = Environment.TickCount;
                if (now - _lastAcctLogTick[slot] <= 5000) return;
                _lastAcctLogTick[slot] = now;
                _logger.WriteLog("相机" + (slot + 1) + " " + what + "（该类累计"
                    + _frameAcct.Get(slot, reason) + "）");
            }
            catch { }
        }

        private void ProcessImageCallback(IntPtr pData, ref MyCamera.MV_FRAME_OUT_INFO_EX pFrameInfo, IntPtr pUser)
        {
            int nIndex = (int)pUser;
            if (_disposingFlag || _switchingScheme || _inspectStop)
            {
                NoteBeforeReceiveDrop(nIndex, FrameAccounting.Reason.CallbackStopping,
                    "停采/切方案/关窗中，本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                return;
            }

            if (nIndex < 0 || nIndex >= _jobs.Myjobs.Length || _jobs.Myjobs[nIndex] == null)
            {
                NoteBeforeReceiveDrop(nIndex, FrameAccounting.Reason.CallbackSlotInvalid,
                    "回调槽位非法（越界或该路流程不存在），本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                return;
            }

            // ★修复（全代码复审）：该路正在拆除/重建设备——在途回调不得再使用即将销毁的句柄。
            if (Volatile.Read(ref _slotClosing[nIndex]) != 0)
            {
                NoteBeforeReceiveDrop(nIndex, FrameAccounting.Reason.CallbackStopping,
                    "该路相机正在拆除/重连，本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                return;
            }

            if (!ShouldProcessImageCallback(nIndex))
            {
                // 模式门按触发模式分两类记账：通讯触发是"没有在途触发/未布防"，
                // 其它（模式串为空或不认识）是"该模式本就不收图"——两者现场处置完全不同。
                bool commMode = NormalizeTriggerMode(_jobs.Myjobs[nIndex].triggerMode) == "通讯触发";
                NoteBeforeReceiveDrop(nIndex,
                    commMode ? FrameAccounting.Reason.CommNoTrigger : FrameAccounting.Reason.ModeGate,
                    commMode
                        ? "通讯触发模式下未布防或无在途触发，本帧在进入接收计数之前被丢弃，不计入「漏帧」"
                        : "触发模式不是连续运行/触发拍照/通讯触发（为空或不认识），本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                return;
            }

            // ★修复（低项复审）：接收计数已挪到"确定要收这一帧"之后（见锁内），
            //   此处仅声明；counted 标志同时阻止"未收帧"的早退在 finally 里补账/补空帧。
            CameraTriggerRecord trigger = null;
            bool counted = false;
            bool frameQueued = false;
            Bitmap owned = null;
            // ★第86轮：本帧回帧时刻/曝光随帧携带，替代多帧排队时会被下一帧覆盖的 job.timewatch/cameraAcqTicks。
            long callbackTimestamp = 0;
            float callbackExposureUs = 0f;
            bool displayOnlyManual = false;
            try
            {
                callbackTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                callbackExposureUs = pFrameInfo.fExposureTime;
                // 2026-09-06：更新帧信息，供相机设置页手动保存按钮使用
                m_stFrameInfo[nIndex] = pFrameInfo;

                CameraPixelFormat srcFmt = CameraPixelFormatHelper.FromHik(pFrameInfo.enPixelType);
                // ★第26轮#22：EnsureConvertBuffer 内部对共享转换缓冲做 FreeHGlobal+AllocHGlobal，
                //   停采/关窗清理路径也会释放同一指针，原来三方都无同步——最坏情况"回调正往已释放的
                //   非托管内存里写像素"（随机崩溃/坏图）。现整段（格式转换 → 复制成独立位图）
                //   持该槽位的 m_BufForSaveImageLock，释放路径同持此锁。
                lock (m_BufForSaveImageLock[nIndex])
                {
                // ★修复（全代码复审）：已在等锁的回调在拿到锁后再复查一次——拆除方可能在这段等待期间
                //   已置位并完成 Destroy，此时绝不能再碰 Cameras[nIndex]。
                if (Volatile.Read(ref _slotClosing[nIndex]) != 0) return;
                // Consume the trigger even when conversion fails, so its metadata cannot shift to the next frame.
                trigger = _jobs.TakeTrigger(nIndex);
                if (IsCommTriggerMode(_jobs.Myjobs[nIndex].triggerMode) && trigger == null)
                {
                    NoteBeforeReceiveDrop(nIndex, FrameAccounting.Reason.CommNoTrigger,
                        "通讯触发模式的在途触发记录已被取走（重复帧/超时清理），本帧在进入接收计数之前被丢弃，不计入「漏帧」");
                    return;
                }
                // ★修复（低项复审）：确定要收这一帧后才计入接收数——原实现把计数放在触发检查之前，
                //   没有在途触发的多余帧会先加"接收"再记"接收前丢弃"，界面漏帧(接收−已检)被抬高。
                // ★第91轮 P1：停止态手动软触发（调机）帧不抬接收数、不进帧账本，只送显示。
                displayOnlyManual = trigger != null && trigger.IsManual
                    && !(_jobs.yunxing && _jobs.Myjobs[nIndex].yun == 1 && _jobs.Myjobs[nIndex].en == 1);
                if (!displayOnlyManual)
                {
                    Interlocked.Increment(ref m_nFrames[nIndex]);
                    counted = true;
                }
                if (srcFmt == CameraPixelFormat.Unknown)
                {
                    if (pFrameInfo.nFrameLen == 0)
                        return;
                    if (_cameraCtrl.Cameras[nIndex] == null) return;
                    if (CameraPixelFormatHelper.IsHikMonoData(pFrameInfo.enPixelType))
                    {
                        uint need = (uint)pFrameInfo.nWidth * pFrameInfo.nHeight;
                        EnsureConvertBuffer(nIndex, need);
                        int convRet = CameraPixelFormatHelper.ConvertToMono8(_cameraCtrl.Cameras[nIndex], pData, m_pSaveImageBuf[nIndex],
                            pFrameInfo.nHeight, pFrameInfo.nWidth, pFrameInfo.enPixelType,
                            pFrameInfo.nFrameLen, m_nSaveImageBufSize[nIndex]);
                        if (convRet != MyCamera.MV_OK)
                        {
                            _logger.WriteLog("相机" + (nIndex + 1) + " 转 Mono8 失败: " + convRet);
                            return;
                        }
                        pData = m_pSaveImageBuf[nIndex];
                        srcFmt = CameraPixelFormat.Mono8;
                    }
                    else if (CameraPixelFormatHelper.IsHikColorData(pFrameInfo.enPixelType))
                    {
                        uint need = (uint)pFrameInfo.nWidth * pFrameInfo.nHeight * 3;
                        EnsureConvertBuffer(nIndex, need);
                        int convRet = CameraPixelFormatHelper.ConvertToRGB(_cameraCtrl.Cameras[nIndex], pData,
                            pFrameInfo.nHeight, pFrameInfo.nWidth, pFrameInfo.enPixelType,
                            m_pSaveImageBuf[nIndex], pFrameInfo.nFrameLen, m_nSaveImageBufSize[nIndex]);
                        if (convRet != MyCamera.MV_OK)
                        {
                            _logger.WriteLog("相机" + (nIndex + 1) + " 转 BGR 失败: " + convRet);
                            return;
                        }
                        pData = m_pSaveImageBuf[nIndex];
                        srcFmt = CameraPixelFormat.Bgr8;   // ★第89轮 P0-4：SDK 直接输出 BGR8_Packed，与 GDI+ 24bpp 一致，无需逐像素交换 R/B
                    }
                    else
                    {
                        _logger.WriteLog("相机" + (nIndex + 1) + " 不支持的像素格式");
                        return;
                    }
                }

                // 直接从原始缓冲构造独立位图：内部逐行复制，一次性解决
                // ① stride 未做 4 字节对齐（原实现宽度非 4 倍数时会取图失败）
                // ② 彩色把 RGB 序数据按 Format24bppRgb（内存实为 B,G,R）解释导致红蓝颠倒
                // ③ 不再用 pData 零拷贝包装中间 Bitmap，省掉每帧一次 Bitmap 分配
                owned = CameraPixelFormatHelper.BuildOwnedBitmap(
                    pData, pFrameInfo.nWidth, pFrameInfo.nHeight, srcFmt, _grayPalette);
                }
                if (owned == null)
                {
                    _logger.WriteLog("相机" + (nIndex + 1) + " 构造图像失败");
                    return;
                }

                // ★第86轮：耗时已改为随帧携带 callbackTimestamp/exposureUs 计算（见 InspectionFrame），
                //   不再向共享的 Myjob.cameraAcqTicks/timewatch 写入，避免下一帧回调覆盖上一帧的在途数据。
                _jobs.Myjobs[nIndex].jieshouZifu = "null";
                EnqueueInspectFrame(nIndex, owned, trigger, callbackTimestamp, callbackExposureUs, displayOnlyManual);
                frameQueued = true;
            }
            catch (Exception ex)
            {
                _logger.WriteLog("相机" + (nIndex + 1) + " 取图回调异常: " + ex.Message);
            }
            finally
            {
                if (!frameQueued)
                {
                    // ★修复（低项复审）：只有"已确定为收帧"的失败才补一条空帧（判 NG / 记取图失败）；
                    //   "拆除中/无在途触发"这类未收帧早退不得补账，否则会凭空多出一条 NG。
                    if (counted)
                    {
                        _frameAcct.Note(nIndex, FrameAccounting.Reason.AcquireFailed);
                        owned?.Dispose();
                        EnqueueInspectFrame(nIndex, null, trigger, callbackTimestamp, callbackExposureUs);
                    }
                    else
                    {
                        owned?.Dispose();
                    }
                }
            }
        }
        /// <summary>
        /// 其他黑白格式转为Mono8
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="pInData">输出图片数据</param>
        /// <param name="pOutData">输出图片数据</param>
        /// <param name="nHeight">高</param>
        /// <param name="nWidth">宽</param>
        /// <param name="nPixelType">像素格式</param>
        /// <returns></returns>

        /// <summary>
        /// 其他彩色格式转为RGB8
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="pSrc"></param>
        /// <param name="nHeight"></param>
        /// <param name="nWidth"></param>
        /// <param name="nPixelType"></param>
        /// <param name="pDst"></param>
        /// <returns></returns>

        // ch:获取丢帧数 | en:Get Throw Frame Number
        /// <summary>★P2-2：后台采样 12 路丢帧数写 _lostFrameCache（每 3 圈一次降频）。UI_monitor（后台线程）调用。</summary>
        private void SampleLostFrames()
        {




            _lostFrameSampleCounter++;
            if (_lostFrameSampleCounter % 3 != 0) return;   // 降频：每 3 圈（~105ms）采一次
            for (int i = 0; i < 12; i++)
            {
                try { _lostFrameCache[i] = GetLostFrame(i); } catch { }
            }
        }
        
        private string GetLostFrame(int nIndex)
        {
            // ★第26轮建议1：传输层类型按槽位读（原来读 m_pDeviceInfo[nIndex]，而该数组按枚举序号写入，
            //   槽位稀疏/乱序时判错分支 → 丢帧恒 0）
            UInt32 tLayer = m_slotTLayerType[nIndex];
            if (tLayer != MyCamera.MV_GIGE_DEVICE && tLayer != MyCamera.MV_USB_DEVICE)
                return "0";
            // ★第26轮#1：全程持 _cameraLock（与开/关/重连互斥，防打在已销毁句柄上）。
            //   本方法由后台丢帧采样线程每 ~105ms 调一次，用 TryEnter(50ms)：重连持锁可达数秒，
            //   拿不到锁就沿用上次缓存值，采样线程绝不被阻塞。
            bool lockTaken = false;
            Monitor.TryEnter(_cameraLock, 50, ref lockTaken);
            if (!lockTaken) return _lostFrameCache[nIndex];
            MyCamera camera = _cameraCtrl.Cameras[nIndex];
            if (camera == null)
            {
                Monitor.Exit(_cameraLock);
                return "0";
            }

            MyCamera.MV_ALL_MATCH_INFO pstInfo = new MyCamera.MV_ALL_MATCH_INFO();
            IntPtr allocated = IntPtr.Zero;   // 记录实际分配，finally 中统一释放，避免中途异常泄漏
            try
            {
                if (tLayer == MyCamera.MV_GIGE_DEVICE)
                {
                    MyCamera.MV_MATCH_INFO_NET_DETECT MV_NetInfo = new MyCamera.MV_MATCH_INFO_NET_DETECT();
                    pstInfo.nInfoSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MyCamera.MV_MATCH_INFO_NET_DETECT));
                    pstInfo.nType = MyCamera.MV_MATCH_TYPE_NET_DETECT;
                    int size = Marshal.SizeOf(MV_NetInfo);
                    pstInfo.pInfo = Marshal.AllocHGlobal(size);
                    allocated = pstInfo.pInfo;
                    Marshal.StructureToPtr(MV_NetInfo, pstInfo.pInfo, false);

                    camera.MV_CC_GetAllMatchInfo_NET(ref pstInfo);
                    MV_NetInfo = (MyCamera.MV_MATCH_INFO_NET_DETECT)Marshal.PtrToStructure(pstInfo.pInfo, typeof(MyCamera.MV_MATCH_INFO_NET_DETECT));

                    return MV_NetInfo.nLostFrameCount.ToString();
                }
                else
                {
                    MyCamera.MV_MATCH_INFO_USB_DETECT MV_NetInfo = new MyCamera.MV_MATCH_INFO_USB_DETECT();
                    pstInfo.nInfoSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MyCamera.MV_MATCH_INFO_USB_DETECT));
                    pstInfo.nType = MyCamera.MV_MATCH_TYPE_USB_DETECT;
                    int size = Marshal.SizeOf(MV_NetInfo);
                    pstInfo.pInfo = Marshal.AllocHGlobal(size);
                    allocated = pstInfo.pInfo;
                    Marshal.StructureToPtr(MV_NetInfo, pstInfo.pInfo, false);

                    camera.MV_CC_GetAllMatchInfo_NET(ref pstInfo);
                    MV_NetInfo = (MyCamera.MV_MATCH_INFO_USB_DETECT)Marshal.PtrToStructure(pstInfo.pInfo, typeof(MyCamera.MV_MATCH_INFO_USB_DETECT));

                    return MV_NetInfo.nErrorFrameCount.ToString();
                }
            }
            finally
            {
                if (allocated != IntPtr.Zero)
                    Marshal.FreeHGlobal(allocated);
                Monitor.Exit(_cameraLock);
            }
        }
        // ch:去除自定义的像素格式 | en:Remove custom pixel formats
        private bool RemoveCustomPixelFormats(MyCamera.MvGvspPixelType enPixelFormat)
        {
            Int32 nResult = ((int)enPixelFormat) & (unchecked((Int32)0x80000000));
            if (0x80000000 == nResult)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        #endregion

        private void bnStopGrab_Click(object sender, EventArgs e)
        {
            StopGrabFor(0);

        }

        private void bnClose_Click(object sender, EventArgs e)
        {
            // ★第89轮 P0-1：运行态禁止直接关闭相机（UI 已置灰按钮，这里再兜一层防程序化调用/重入）。
            //   原实现运行中可拆相机，拆完不 reset yunxing/myjob.yun，再点运行会跳过开流假报成功。
            if (_jobs != null && (_jobs.yunxing || AnyJobYunSet()))
            {
                try { _logger.WriteLog("关闭相机请求被忽略：系统正在运行，请先点击停止运行"); } catch { }
                try { if (!IsDisposed && IsHandleCreated) label133.Text = "运行中，请先停止运行再关闭相机"; } catch { }
                return;
            }
            // ★B1 修复：关闭前先停用自动重连、停 timer2，并有限等待在途重连 Task 落——
            //   原实现把"停用重连"放在所有关闭动作 + ResetMember 之后：在途 Task 可能拿旧 device1 缓存
            //   把刚关掉的槽重新打开（幽灵相机继续进帧），且 ResetMember 重赋 cbImage 后旧委托失去
            //   字段 root，GC 回收 thunk → 原生回调打空指针的崩溃窗口。
            // ★修复（回审）：快照进入前状态——超时中止本次拆除时要原样复原，否则界面会停在
            //   "关闭按钮灰着、自动重连与 timer2 都关着"的半状态，弹窗那句"请稍后重试"落不了地。
            // ★修复（回归复审）：每次拆除先清零失败标志，由本轮 Close/Destroy 结果重新置位。
            _cameraCloseHadFailure = false;
            bool prevReconnectEnabled = _cameraReconnectEnabled;
            bool prevTimer2Enabled = false;
            try { prevTimer2Enabled = timer2.Enabled; } catch { }
            _cameraReconnectEnabled = false;
            try { timer2.Enabled = false; } catch { }
            // ★R2 修复（2026-09-23 第24轮）：原 `for(w<40 && chonglianzhong) Thread.Sleep(50)` 完全不泵 UI 消息，
            //   在途重连 Task 的 this.Invoke(ApplyCameraUiAfterConnect/按钮态刷新) 永远排不上→Task 卡 Invoke
            //   进不到 finally→chonglianzhong 恒 true→本循环空等满 2 秒后照样拆设备=拆除与建链并发。
            //   现改"等待+泵消息"：每 50ms 切片泵一次 DoEvents，让在途 Invoke 得以执行、Task 落地置信号。
            //   泵会引入重入，故先禁用 bnClose 防连点（bnOpen 重开时会恢复 bnClose.Enabled）。仍保留 2 秒上限。
            try { bnClose.Enabled = false; } catch { }
            // ★R2 修复②（第24轮复审）：泵窗口只禁 bnClose 不够——DoEvents 期间用户仍可点 bnOpen 重开相机、
            //   打开/保存/另存为弹文件框改 path_1、设置菜单发起切型，与拆除等待交错。等待期一并禁用，
            //   拆除段 finally 统一恢复（防异常残留死入口）。
            try
            {
                bnOpen.Enabled = false;
                打开ToolStripMenuItem.Enabled = false;
                保存ToolStripMenuItem.Enabled = false;
                另存为ToolStripMenuItem.Enabled = false;
                设置ToolStripMenuItem.Enabled = false;
            }
            catch { }
            for (int w = 0; w < 40 && !_reconnectSettled.Wait(50); w++)
            {
                try { System.Windows.Forms.Application.DoEvents(); } catch { }
            }
            if (chonglianzhong)
                _logger.WriteLog("bnClose：等待在途重连 2 秒超时仍未落地（已泵消息，极端卡死时继续拆除，窗口已极小）");
            // ★G2 修复：原 WaitForIdle(2000) 放在 Close/Destroy 循环之后——拆除期间 TryEnter 仍放行新帧，
            //   在途回调与 MV_CC_CloseDevice/DestroyDevice 并发=回调访问已销毁句柄（A2 只保护了 FreeHGlobal，
            //   没保护设备销毁本身）。现先 StopAccepting 关门（新回调直接拒收）→ WaitForIdle 排空在途回调，
            //   再执行设备拆除；清理完毕在方法尾 Resume 放门（bnOpen 重开相机后需恢复进帧）。
            _inspectionLifecycle.StopAccepting();
            // ★修复（回审）：中止标记——超时中止时相机仍开着，"打开设备"须保持不可点；正常拆除才恢复。
            bool abortTearDown = false;
            // ★W1 修复（2026-09-23 第23轮）：原实现 StopAccepting 与尾段 Resume 是裸直线代码——
            //   中间拆除段（等待静止/关设备/释缓冲/重置成员）任何一步抛异常，门就永久关闭：
            //   之后 bnOpen 重开相机，回调全部被拒收，"能连不能检"直到重启。现拆除段包 try，Resume 进 finally。
            try
            {
                if (!_inspectionLifecycle.WaitForIdle(2000))
                {
                    // ★修复（回审）：超时不再继续销毁。在途回调尚未退场时关设备/销毁句柄，
                    //   回调访问已销毁句柄即崩；改为中止本次拆除（不关相机、不释放缓冲），
                    //   恢复入口让现场稍后重试。return 会走 finally 的 Resume + 按钮恢复。
                    _logger.WriteLog("bnClose：拆除前等待回调静止超时(2s)，已中止本次拆除（未关相机、未释放缓冲），请稍后重试或重启软件");
                    // ★修复（回审）：中止 = 什么都没关，必须把进入时禁用的项原样复原——
                    //   否则 bnClose 一直灰着点不了、自动重连与 timer2 也一直关着。
                    //   bnOpen 与各菜单由下方 finally 恢复；但中止时相机仍开着，"打开设备"须保持不可点
                    //   （点它会先拆现有句柄再创建），故置标记让 finally 跳过 bnOpen 的恢复。
                    abortTearDown = true;
                    // ★第89轮 P0-2：模态弹窗不能在 finally Resume 之前弹（弹窗期间检测门一直关着，
                    //   相机/PLC 仍在抓图触发 → 回调被拒、pending 积压错位）。改为投递到消息队列，
                    //   当前事件处理先经 finally 完成清 pending/排空/Resume，再由 UI 消息循环弹窗。
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            try
                            {
                                MessageBox.Show("关相机未完成：仍有检测回调在执行（等待 2 秒未静止）。\r\n已中止本次关闭、未断开相机，请稍后重试；若反复出现请重启软件。",
                                    "关相机未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            catch { }
                        }));
                    }
                    catch { }
                    _cameraReconnectEnabled = prevReconnectEnabled;
                    try { timer2.Enabled = prevTimer2Enabled; } catch { }
                    try { bnClose.Enabled = true; } catch { }
                    return;
                }
                // ★第89轮 P0-1：正常拆除确定执行 → 按“停止运行”收口：清 yunxing / 12路 yun / 布防 / 在途帧队列，
                //   防止关相机后 yun 残留导致再点运行跳过 PrepareCameraGrab，界面假报“启动运行成功”。
                ResetRunStateForCameraClose();
                // ★第93轮 P2-1：ResetRunStateForCameraClose 内 AdvanceExecutionEpoch 触发的 IO 复位是异步的；
                //   必须在销毁相机句柄之前同步等待物理输出拉低完成（最多 1500ms），否则控制器在句柄置空后
                //   才写低会失败并长期空转重试（每 5s 告警日志，期间再点运行还会等满超时）。
                try { ResetMyJobOutputs(true); } catch { }
                // ★修复（全代码复审）：拆除已确定执行 → 清空 12 路在途通讯触发记录。原实现关/开相机都不清，
                //   关闭前"命令成功但不回帧"的记录会活到重开后第一帧，配旧 payload/旧来源连接回写。
                try { _jobs.ClearAllCommTriggerPending(); } catch { }
                for (int i = 0; i < 12; ++i)
                {
                    bool closingMarked = false;

                    try
                    {
                        // ★H4 修复：原实现只在 JobCount 以内的槽位真正关设备，却无条件把 12 个槽全置 null——
                        //   槽位 ≥ JobCount 的已开设备（例如此前方案数量调小过）句柄被丢弃但设备未关：
                        //   设备资源被占用直到进程退出、回调仍推帧，且旧委托失去 rooting 有打到已回收委托的崩溃窗口。
                        //   现改为按"槽位是否真有相机对象"无条件关闭全部 12 槽。
                        if (_cameraCtrl.Cameras[i] != null)
                        {
                            // ★P0-1：先置"拆除中"，再停流/销毁。回调入口与像素转换段都会复查该标志。
                            Interlocked.Exchange(ref _slotClosing[i], 1);
                            closingMarked = true;

                            // ★ 关键修复：先停止抓流，再关闭设备（防止回调线程冲突）
                            // ★修复（回审）：原 Thread.Sleep(30) 在 lock(_cameraLock) 内，等于把锁按住 30ms/路。
                            //   改为"停流(持锁) → 30ms 等 SDK 回调线程退场(锁外) → 关设备/销毁(持锁)"，
                            //   睡眠不再占锁；拆除期间本方法已 StopAccepting+WaitForIdle，重连/开相机入口均被禁，窗口安全。
                            bool needSettle = false;
                            lock (_cameraLock)
                            {
                            var camToStop = _cameraCtrl.Cameras[i];
                            if (camToStop != null)
                            {
                            if (IsCameraGrabbing(i))
                            {
                                camToStop.MV_CC_StopGrabbing_NET();
                                needSettle = true;
                            }
                            // ★必须在锁内、销毁前清软件采集标志：软触发线程先看它再决定是否发令，
                            //   否则锁释放后、m_bGrabbingN 清零前的窗口里仍会对已销毁句柄发 TriggerSoftware。
                            SetCameraGrabbing(i, false);
                            }
                            }
                            if (needSettle) Thread.Sleep(30);

                            lock (_cameraLock)
                            {
                            var camToClose = _cameraCtrl.Cameras[i];
                            if (camToClose != null)
                            {
                            int nRet = camToClose.MV_CC_CloseDevice_NET();
                            int nRetDestroy = camToClose.MV_CC_DestroyDevice_NET();
                            // ★P0-1：Destroy 成功返回后立即在同一把锁内置 null，再记日志。
                            //   原实现在锁外置空，等锁的触发/取流线程可能在“锁已释放、引用未清空”的间隙
                            //   拿到已销毁的句柄继续调用 SDK；先置空也避免日志异常导致 finally 二次 Destroy。
                            _cameraCtrl.Cameras[i] = null;
                            // ★修复（全代码复审）：原实现丢弃返回码 + catch{} 空吞 → 关设备失败无痕、
                            //   句柄又被无条件置空，设备未优雅释放（下次开机 0x80000007 绑不回）。
                            if (nRet != MyCamera.MV_OK || nRetDestroy != MyCamera.MV_OK)
                            {
                                _cameraCloseHadFailure = true;   // ★切方案据此中止，不再"槽位已空就继续卸载"
                                _logger.WriteLog("相机" + (i + 1) + " 关闭/销毁返回异常: Close=" + nRet
                                    + " Destroy=" + nRetDestroy + "（设备可能未优雅释放；下次开机若绑不回请断电重启相机）");
                            }
                            }
                            else
                            {
                                _cameraCtrl.Cameras[i] = null;
                            }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _cameraCloseHadFailure = true;   // ★同上：拆除异常同样视为本次关相机失败
                        _logger.WriteLog("相机" + (i + 1) + " 拆除异常: " + ex.Message);
                    }
                    finally
                    {
                        // ★异常路径也要保证句柄不泄漏：正常路径已在锁内置 null；只有在 StopGrabbing
                        //   或 Close/Destroy 中途抛异常、槽位仍非空时才补一次 Close/Destroy。
                        try
                        {
                            lock (_cameraLock)
                            {
                                var camLeft = _cameraCtrl.Cameras[i];
                                if (camLeft != null)
                                {
                                    try { camLeft.MV_CC_CloseDevice_NET(); } catch { }
                                    try { camLeft.MV_CC_DestroyDevice_NET(); } catch { }
                                    _cameraCloseHadFailure = true;
                                }
                            }
                        }
                        catch { }
                        // 置空必须在相机锁内，避免其它线程拿到“已销毁但未置空”的句柄。
                        try
                        {
                            lock (_cameraLock) { _cameraCtrl.Cameras[i] = null; }
                        }
                        catch { }
                        SetCameraGrabbing(i, false);
                        m_slotTLayerType[i] = 0;
                        _lostFrameCache[i] = "0";
                        if (closingMarked)
                            Interlocked.Exchange(ref _slotClosing[i], 0);
                    }
                }
                // ★ 修复（关设备顺序）：所有相机已停止取流并关闭后，再释放非托管缓冲，
                //   避免海康 SDK 回调线程仍在用 m_pSaveImageBuf 做像素转换时被 FreeHGlobal 导致崩溃
                // ★A2 修复：仅"设备都已关"还不够——最后几帧可能仍在回调线程里做像素转换（毫秒级）。
                //   回调全程被 _inspectionLifecycle 包着（ImageCallBack TryEnter/Exit），
                //   此处等它归零即证明"无回调正在使用缓冲"，再做 Free/Destroy
                //   （原先 FreeHGlobal 与 EnsureConvertBuffer 的无锁 free+realloc 存在 use-after-free/双重释放）。
                if (!_inspectionLifecycle.WaitForIdle(2000))
                    _logger.WriteLog("bnClose：等待回调静止超时(2s)，仍继续释放缓冲（设备已关、无新回调，窗口已极小）");
                for (int i = 0; i < 12; i++)
                {
                    lock (m_BufForSaveImageLock[i])   // ★#22：与回调侧"转换+复制"同锁，防释放中仍有回调往该缓冲写像素
                    {
                        if (m_pSaveImageBuf[i] != IntPtr.Zero)
                        {
                            try { Marshal.FreeHGlobal(m_pSaveImageBuf[i]); } catch { }
                            m_pSaveImageBuf[i] = IntPtr.Zero;
                        }
                    }
                }
                // ch:重置成员变量 | en:Reset member variable
                m_pDeviceList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
                m_bGrabbing1 = false;
                m_bGrabbing2 = false;
                m_bGrabbing3 = false;
                m_bGrabbing4 = false;
                m_bGrabbing5 = false;
                m_bGrabbing6 = false;
                m_bGrabbing7 = false;
                m_bGrabbing8 = false;
                m_bGrabbing9 = false;
                m_bGrabbing10 = false;
                m_bGrabbing11 = false;
                m_bGrabbing12 = false;
                m_nCanOpenDeviceNum = 0;
                m_nDevNum = 0;
            }
            finally
            {
                // ★G2 修复配套 + ★W1：无论拆除段是否抛异常，finally 统一放门——bnOpen 重开相机后回调需能进帧；
                //   若正在退出（_disposingFlag）回调/检测入口自有判断，放门无副作用。
                ResumeInspectionAfterPurge();
                // ★R2 修复②：恢复 bnClose 等待泵窗口期间禁用的入口。原恢复只在外层正常路径（12580 一带），
                //   拆除段抛异常（W1 认定的可幸存场景）时该块不执行，bnOpen 永久禁用而菜单已恢复=不一致，
                //   故 bnOpen 也放到 finally；但"中止拆除"（abortTearDown）时相机仍开着，bnOpen 须保持不可点。
                try
                {
                    // ★修复（回审）：正常拆除才恢复"打开设备"；中止（超时未拆）时相机仍开着，保持不可点——
                    //   弹窗让人重试的是"关闭"，点"打开"会先拆现有句柄再创建。菜单等非相机入口照常恢复。
                    if (!abortTearDown) bnOpen.Enabled = true;
                    打开ToolStripMenuItem.Enabled = true;
                    保存ToolStripMenuItem.Enabled = true;
                    另存为ToolStripMenuItem.Enabled = true;
                    设置ToolStripMenuItem.Enabled = true;
                }
                catch { }
            }

            //try
            //{
            //    // ch:取流标志位清零 | en:Reset flow flag bit
            //if (m_bGrabbing1 == true)
            //{
            //    m_bGrabbing1 = false;
            //    m_hReceiveThread.Join();
            //}
            //}
            //catch { }


            try
            {

                bnOpen.Enabled = true;
                bnClose.Enabled = false;
                bnTriggerExec1.Enabled = false;
                bnStartGrab1.Enabled = false;
                bnStopGrab1.Enabled = false;
                bnTriggerExec2.Enabled = false;
                bnStartGrab2.Enabled = false;
                bnTriggerExec3.Enabled = false;
                bnStartGrab3.Enabled = false;
                bnTriggerExec4.Enabled = false;
                bnStartGrab4.Enabled = false;
                bnTriggerExec5.Enabled = false;
                bnStartGrab5.Enabled = false;
                bnTriggerExec6.Enabled = false;
                bnStartGrab6.Enabled = false;
                bnTriggerExec7.Enabled = false;
                bnStartGrab7.Enabled = false;
                bnTriggerExec8.Enabled = false;
                bnStartGrab8.Enabled = false;
                bnTriggerExec9.Enabled = false;
                bnStartGrab9.Enabled = false;
                bnStopGrab9.Enabled = false;
                bnTriggerExec10.Enabled = false;
                bnStartGrab10.Enabled = false;
                bnStopGrab10.Enabled = false;
                bnTriggerExec11.Enabled = false;
                bnStartGrab11.Enabled = false;
                bnStopGrab11.Enabled = false;
                bnTriggerExec12.Enabled = false;
                bnStartGrab12.Enabled = false;
                bnStopGrab12.Enabled = false;
                ResetMember();
                _cameraReconnectEnabled = false;
                try { timer2.Enabled = false; } catch { }
            }
            catch { }
        }
        public void ResetMember()
        {
            m_pDeviceList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
            // m_bGrabbing = false;
            m_nCanOpenDeviceNum = 0;
            m_nDevNum = 0;
            DeviceListAcq();
            m_nFrames = new int[12];
            m_bSaveImg = new bool[12];
            // ★R2 修复（2026-09-23 第24轮）：cbImage 是注册给 SDK 的图像回调委托的唯一字段 root。
            //   仍有相机句柄存活时重赋 = 旧委托失去 rooting，GC 回收 thunk → 原生回调打空指针崩溃窗口。
            //   正常 bnClose 已把 12 槽全部 Close/Destroy/置 null（Count==0）才走到这里；异常残留则跳过重赋、保留旧委托。
            if (_cameraCtrl.Count != 0)
                _logger.WriteLog("ResetMember：仍有 " + _cameraCtrl.Count + " 路相机句柄未释放，跳过 cbImage 重赋(保留旧委托防回调打空)，请排查幽灵相机");
            else
                cbImage = new MyCamera.cbOutputExdelegate(ImageCallBack);
            //   m_bTimerFlag = false;
            m_hDisplayHandle = new IntPtr[12];
            m_pDeviceInfo = new MyCamera.MV_CC_DEVICE_INFO[12];
            Array.Clear(m_slotTLayerType, 0, m_slotTLayerType.Length);   // ★第26轮建议1：按槽位传输层同步复位
        }

        // 各相机“通讯触发”下拉框编号（设计器命名非连续）；相机9-12 无通讯触发项为 -1
        private static readonly int[] SoftTriggerCommComboBox = { 1, 4, 5, 8, 25, 28, 31, 34, -1, -1, -1, -1 };

        // 软触发 CheckBox 切换：设置 TriggerSource 并联动触发执行按钮（取代 12 段 cbSoftTriggerN_CheckedChanged）
        private void SoftTriggerChangedFor(int index)
        {
            // ★修复（回归分析 #2）：勾选变化时刷新后台 Arm 链使用的快照（本方法在 UI 线程）。
            RefreshSoftTriggerSnapshot();
            if (_cameraCtrl.Cameras[index] == null) return;
            try
            {
                CheckBox cb = Controls.Find(ParamBoxName("cbSoftTrigger", index), true).FirstOrDefault() as CheckBox;
                bool comm = false;
                if (index < SoftTriggerCommComboBox.Length && SoftTriggerCommComboBox[index] >= 0)
                {
                    ComboBox combo = Controls.Find("comboBox" + SoftTriggerCommComboBox[index], true).FirstOrDefault() as ComboBox;
                    comm = (combo != null && combo.Text == "通讯触发");
                }
                if (cb != null && (cb.Checked || comm))
                {
                    _cameraCtrl.Cameras[index].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                    if (IsCameraGrabbing(index))
                        SetTriggerExecEnabled(index, true);
                }
                else
                {
                    _cameraCtrl.Cameras[index].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                    SetTriggerExecEnabled(index, false);
                }
            }
            catch { }
        }

        private void cbSoftTrigger_CheckedChanged(object sender, EventArgs e)
        {
            SoftTriggerChangedFor(0);

        }

        private void bnTriggerExec_Click(object sender, EventArgs e)
        {
            TriggerExecFor(0);

        }

        #endregion

        private void UpdateFlowTabNavBounds()
        {
            if (flowTabNav == null || tabControl1 == null) return;
            flowTabNav.Width = tabControl1.Width;
            flowTabNav.Location = new Point(
                tabControl1.Left,
                tabControl1.Top - flowTabNav.Height - TabNavExtraLift);
        }

        private void CreateTabNav()
        {
            flowTabNav = new FlowLayoutPanel();
            flowTabNav.FlowDirection = FlowDirection.LeftToRight;
            flowTabNav.WrapContents = false;
            flowTabNav.AutoScroll = true;
            flowTabNav.AutoSize = false;
            flowTabNav.Height = 34 + TabNavScrollBarGap + 6;
            flowTabNav.Width = tabControl1.Width;
            flowTabNav.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            flowTabNav.BackColor = UiBgNav;
            flowTabNav.Padding = new Padding(4, 3, 4, TabNavScrollBarGap);
            flowTabNav.Name = "flowTabNav";
            UpdateFlowTabNavBounds();

            tabNavButtons = new Button[12];
            _tabNavCameraBaseColors = new Color[12];
            tabNavPages = new TabPage[] { tabPage1, tabPage2, tabPage3, tabPage4, tabPage7, tabPage8, tabPage9, tabPage10, tabPage11, tabPage12, tabPage13, tabPage14 };
            string[] labels = { "相机1", "相机2", "相机3", "相机4", "相机5", "相机6", "相机7", "相机8", "相机9", "相机10", "相机11", "相机12" };

            _btnNavConfig = StyleTabNavButton("配置窗", _p.TabNavUtility, 76);
            _btnNavConfig.Tag = tabPage5;
            _btnNavConfig.Click += (s, e) => { tabControl1.SelectedTab = tabPage5; };
            flowTabNav.Controls.Add(_btnNavConfig);

            _btnNavMonitor = StyleTabNavButton("监控画面", _p.TabNavUtility, 88);
            _btnNavMonitor.Tag = tabPage6;
            _btnNavMonitor.Click += (s, e) => { tabControl1.SelectedTab = tabPage6; };
            flowTabNav.Controls.Add(_btnNavMonitor);

            Label sep = new Label();
            sep.Text = "|";
            sep.ForeColor = UiBorder;
            sep.AutoSize = true;
            sep.TextAlign = ContentAlignment.MiddleCenter;
            sep.Height = 28;
            sep.Margin = new Padding(6, 8, 6, 0);
            sep.Font = UiFont;
            flowTabNav.Controls.Add(sep);

            Color[] colors = {
                Color.FromArgb(58, 118, 178), Color.FromArgb(52, 152, 120), Color.FromArgb(196, 148, 48),
                Color.FromArgb(178, 72, 72),  Color.FromArgb(108, 92, 190), Color.FromArgb(178, 118, 58),
                Color.FromArgb(48, 138, 88),  Color.FromArgb(88, 138, 210), Color.FromArgb(188, 108, 48),
                Color.FromArgb(138, 102, 198), Color.FromArgb(48, 148, 148), Color.FromArgb(168, 118, 118)
            };

            for (int i = 0; i < 12; i++)
            {
                _tabNavCameraBaseColors[i] = colors[i];
                Button btn = StyleTabNavButton(labels[i], colors[i], 72);
                btn.Tag = tabNavPages[i];
                btn.Click += (s, e) =>
                {
                    tabControl1.SelectedTab = (TabPage)btn.Tag;
                };
                flowTabNav.Controls.Add(btn);
                tabNavButtons[i] = btn;
            }
            tabControl1.SelectedIndexChanged += (s, e) => RefreshTabNavSelection();
            RefreshTabNavSelection();
            // 隐藏原生Tab headers（1像素高，看不见）
            tabControl1.ItemSize = new Size(0, 1);
            tabControl1.SizeMode = TabSizeMode.Fixed;
            tabControl1.Padding = new Point(0, 0);
            // 把tabControl1往下移，腾出导航栏空间
            tabControl1.Top += 1;

            this.Controls.Add(flowTabNav);
            this.Controls.SetChildIndex(flowTabNav, 0);
            // 默认跟随tabControl1的可见性（设计器默认tabControl1.Visible=false）
            flowTabNav.Visible = tabControl1.Visible;
            // 当tabControl1位置/大小变化时同步导航栏
            tabControl1.Resize += (s, e) => UpdateFlowTabNavBounds();
            tabControl1.LocationChanged += (s, e) => UpdateFlowTabNavBounds();
        }

        private void cogRecordDisplay10_Enter(object sender, EventArgs e)
        {

        }

        private void label150_Click(object sender, EventArgs e)
        {

        }
    }
}
