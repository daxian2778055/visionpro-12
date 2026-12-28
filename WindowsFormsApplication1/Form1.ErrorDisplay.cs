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


namespace WindowsFormsApplication1
{
    // Form1 partial class: camera error message display helpers.
    // Moved verbatim from Form1.cs - organizational split only, no logic change.
    public partial class Form1 : Form
    {
        #region 显示错误信息
        private void ShowErrorMsg(string csMessage, int nErrorNum)
        {
            string errorMsg;
            if (nErrorNum == 0)
            {
                errorMsg = csMessage;
            }
            else
            {
                // ★第31轮 S5：与日志同口径走 HkRet（原 {0:X} 不补零，0x57 打成 "57"，位数随错误值变化）
                errorMsg = csMessage + ": Error =0x" + HkRet(nErrorNum);
            }

            switch (nErrorNum)
            {
                case MyCamera.MV_E_HANDLE: errorMsg += " Error or invalid handle "; break;
                case MyCamera.MV_E_SUPPORT: errorMsg += " Not supported function "; break;
                case MyCamera.MV_E_BUFOVER: errorMsg += " Cache is full "; break;
                case MyCamera.MV_E_CALLORDER: errorMsg += " Function calling order error "; break;
                case MyCamera.MV_E_PARAMETER: errorMsg += " Incorrect parameter "; break;
                case MyCamera.MV_E_RESOURCE: errorMsg += " Applying resource failed "; break;
                case MyCamera.MV_E_NODATA: errorMsg += " No data "; break;
                case MyCamera.MV_E_PRECONDITION: errorMsg += " Precondition error, or running environment changed "; break;
                case MyCamera.MV_E_VERSION: errorMsg += " Version mismatches "; break;
                case MyCamera.MV_E_NOENOUGH_BUF: errorMsg += " Insufficient memory "; break;
                case MyCamera.MV_E_UNKNOW: errorMsg += " Unknown error "; break;
                case MyCamera.MV_E_GC_GENERIC: errorMsg += " General error "; break;
                case MyCamera.MV_E_GC_ACCESS: errorMsg += " Node accessing condition error "; break;
                case MyCamera.MV_E_ACCESS_DENIED: errorMsg += " No permission "; break;
                case MyCamera.MV_E_BUSY: errorMsg += " Device is busy, or network disconnected "; break;
                case MyCamera.MV_E_NETER: errorMsg += " Network error "; break;
            }

            if (InvokeRequired)
            {
                _logger.WriteLog(errorMsg);
                return;
            }
            MessageBox.Show(errorMsg, "PROMPT");
        }

        /// <summary>
        /// ★2026-11-23：可自动恢复的相机瞬态错误（枚举不到设备 PayloadSize 失败等）专用通道——
        /// 只记日志、不弹窗。设备重上电/半就绪时的这类失败会被 timer2 重连 + RecoverStaleTriggers
        /// 重建取流兜底恢复，弹窗只会阻塞 UI 并打扰操作员；真正无法恢复的严重错误仍走 ShowErrorMsg 弹窗。
        /// 带【可恢复】前缀便于现场从日志里分辨"这是会自动好的瞬态错误"。
        /// </summary>
        private void ShowAutoRecoverableMsg(string csMessage, int nErrorNum)
        {
            string suffix = nErrorNum == 0 ? "" : " (0x" + HkRet(nErrorNum) + ")";
            _logger.WriteLog("【可恢复】" + csMessage + suffix + "（重连/重建取流将自动尝试恢复，无需人工干预）");
        }

        private bool IsCameraGrabbing(int camIndex)
        {
            switch (camIndex)
            {
                case 0: return m_bGrabbing1;
                case 1: return m_bGrabbing2;
                case 2: return m_bGrabbing3;
                case 3: return m_bGrabbing4;
                case 4: return m_bGrabbing5;
                case 5: return m_bGrabbing6;
                case 6: return m_bGrabbing7;
                case 7: return m_bGrabbing8;
                case 8: return m_bGrabbing9;
                case 9: return m_bGrabbing10;
                case 10: return m_bGrabbing11;
                case 11: return m_bGrabbing12;
                default: return false;
            }
        }

        private void SetCameraGrabbing(int camIndex, bool grabbing)
        {
            switch (camIndex)
            {
                case 0: m_bGrabbing1 = grabbing; break;
                case 1: m_bGrabbing2 = grabbing; break;
                case 2: m_bGrabbing3 = grabbing; break;
                case 3: m_bGrabbing4 = grabbing; break;
                case 4: m_bGrabbing5 = grabbing; break;
                case 5: m_bGrabbing6 = grabbing; break;
                case 6: m_bGrabbing7 = grabbing; break;
                case 7: m_bGrabbing8 = grabbing; break;
                case 8: m_bGrabbing9 = grabbing; break;
                case 9: m_bGrabbing10 = grabbing; break;
                case 10: m_bGrabbing11 = grabbing; break;
                case 11: m_bGrabbing12 = grabbing; break;
            }
        }

        // ★第26轮#23：原 GetDriverBuffer / EnsureDriverBuffer / FreeDriverBuffer 三个方法已删除。
        //   EnsureDriverBuffer 每次按 PayloadSize Marshal.AllocHGlobal 一块缓冲，但取帧走 SDK
        //   回调 / GetImageBuffer 路径，指针全仓从未被读用（12 路 × 5~25MB 纯占非托管内存，
        //   还要在关窗/停采路径配套 FreeDriverBuffer）。现只保留这条链路的真实用途：记录当前
        //   PayloadSize（m_nBufSizeForDriver 仍有读取方），不再分配/释放任何非托管内存。
        private void NoteDriverPayloadSize(int camIndex, uint payloadSize)
        {
            if (camIndex < 0 || camIndex >= m_nBufSizeForDriver.Length) return;
            m_nBufSizeForDriver[camIndex] = payloadSize;
        }

        /// <summary>
        /// 触发模式串归一化：去掉残留 '\0' 与首尾空白后再比较。
        /// ★第55轮：实现收口到 FrameAccounting.NormalizeMode，全项目只留一处归一化逻辑，
        ///   口径由 FrameAccountingTests 钉住，不再靠注释维持"两边同口径"。
        /// </summary>
        private static string NormalizeTriggerMode(string mode) => FrameAccounting.NormalizeMode(mode);

        /// <summary>★单次拍照出结果后的 IO 输出总时长(ms)：连续运行走单独设置(timespaceContinuous)，
        /// 触发拍照与通讯触发共用同一个(timespace)；两值都非法时兜底 100ms。</summary>
        private static int IOOutputMs(Myjob job)
        {
            if (job == null) return 100;
            int shared = job.timespace >= 1 ? job.timespace : 100;
            try
            {
                if (FrameAccounting.IsContinuousMode(NormalizeTriggerMode(job.triggerMode)))
                    return job.timespaceContinuous >= 1 ? job.timespaceContinuous : shared;
            }
            catch { }
            return shared;
        }

        private bool IsCommTriggerMode(string mode)
        {
            return NormalizeTriggerMode(mode) == "通讯触发";
        }

        private void DisarmCommTrigger()
        {
            _jobs.CommTriggerArmed = false;
            _jobs.ClearAllCommTriggerPending();
        }

        private void ArmCommTriggerAfterRunReady()
        {
            ApplyTriggerModesForOpenedCameras();
            _jobs.ClearAllCommTriggerPending();
            Thread.Sleep(80);
            _jobs.CommTriggerArmed = true;
        }





        /// <summary>软触发并标记通讯触发待处理帧（仅通讯触发模式下回调会跑检测）。</summary>
        private int TriggerSoftwareCamera(int cameraIndex)
        {
            return _jobs.RequestTrigger(cameraIndex,
                default(System.Collections.Generic.KeyValuePair<string, string>), null, true);
        }

        /// <summary>★第72轮：软触发被拒原因按路限流（5s/路）。原实现多条 -1 路径完全静默，
        /// 现场只看得到 "Trigger Software Fail!---1"，无法区分未武装/未打开/恢复中/未取流。</summary>
        private readonly int[] _triggerRejectLogTick = new int[12];

        /// <summary>★第72轮：无协议触发失败日志必须带相机号——原实现 12 路共用一句且无相机号，
        /// 现场看到一串 "Trigger Software Fail!---1" 无法判断是相机1 被拒、还是字符为空的 3~12 路在空转。
        /// 按路限流 5s。</summary>
        private void LogNoProtoTriggerFail(int camNo, int ret)
        {
            int slot = camNo - 1;
            if (slot < 0 || slot >= _noProtoTriggerFailLogTick.Length) return;
            int now = Environment.TickCount;
            if (unchecked(now - _noProtoTriggerFailLogTick[slot]) < 5000) return;
            _noProtoTriggerFailLogTick[slot] = now;
            if (ret == -1)
                _logger.WriteLog("相机" + camNo + " 无协议触发失败：触发被拒绝，原因见本路上一条“触发被拒绝/队列已满”日志（5 秒内不重复）");
            else
                _logger.WriteLog("相机" + camNo + " 无协议触发失败：0x" + ret.ToString("X8") + "（5 秒内不重复）");
        }

        /// <summary>★第72轮：无协议触发失败日志限流时戳（按路）。</summary>
        private readonly int[] _noProtoTriggerFailLogTick = new int[12];

        /// <summary>记录一次软触发被拒原因并返回 -1（供 SendSoftwareTrigger 各门控统一使用）。</summary>
        private int RejectSoftTrigger(int cameraIndex, string reason)        {
            if (cameraIndex >= 0 && cameraIndex < _triggerRejectLogTick.Length)
            {
                int now = Environment.TickCount;
                if (unchecked(now - _triggerRejectLogTick[cameraIndex]) >= 5000)
                {
                    _triggerRejectLogTick[cameraIndex] = now;
                    _logger.WriteLog("相机" + (cameraIndex + 1) + " 触发被拒绝：" + reason + "（同原因 5 秒内不重复）");
                }
            }
            return -1;
        }

        private int SendSoftwareTrigger(int cameraIndex, bool isManual = false)
        {
            if (cameraIndex < 0 || cameraIndex >= 12)
                return -1;
            // ★第89轮 P0-2：无条件拒绝门（不依赖 CommTriggerArmed）：暂停/切型期间绝不允许真实下发软触发，
            //   避免回帧被暂停回调丢弃、pending 却继续登记导致后续触发与图像 FIFO 错配。
            if (_switchingScheme)
                return RejectSoftTrigger(cameraIndex, "方案切换中，禁止触发");
            if (_inspectionLifecycle.IsPaused)
                return RejectSoftTrigger(cameraIndex, "检测暂停中（保存/切型/停采），禁止触发");
            if (_cameraCtrl.Cameras[cameraIndex] == null)
                return RejectSoftTrigger(cameraIndex, "相机未打开/未连接（相机对象为空）");
            // ★ 2026-09-13：触发回帧恢复进行中(含"恢复未完成待重试")禁止该路新触发。
            //   否则新记录会先登记成功、随后被恢复流程的 ClearCommTriggerPending 清掉，再次破坏配对；
            //   也会与"未完成重试"再次停采/清记录相互打架。
            if (_triggerRecovering[cameraIndex] != 0 || _grabRecoveryPending[cameraIndex] != 0)
                return RejectSoftTrigger(cameraIndex, "触发回帧恢复进行中（等恢复完成或重启相机）");
            // ★ 仅"通讯触发"模式需要 _jobs.CommTriggerArmed 门控；触发拍照模式直接发软触发（修复软触发被静默忽略）
            string trigMode = NormalizeTriggerMode(_jobs.Myjobs[cameraIndex].triggerMode);
            if (IsCommTriggerMode(trigMode))
            {
                // ★第91轮 P1：区分界面手动触发(isManual=true)与 PLC/协议通讯触发。
                //   手动触发用于停止态调机：相机已取流即放行，回调按“仅画面显示”处理（不计生产统计/IO/PLC）；
                //   协议通讯触发在停止态仍直接拒绝，不抬高接收/漏帧计数。
                if (!_jobs.yunxing)
                {
                    if (!isManual)
                        return RejectSoftTrigger(cameraIndex, "停止态（未点运行）不支持通讯触发；请先运行，或手动回图查看历史图");
                }
                else if (!_jobs.CommTriggerArmed)
                {
                    return RejectSoftTrigger(cameraIndex, "检测未武装：仍在启动运行或方案切换中");
                }
            }
            // ★ 相机未开始采集时不能发 TriggerSoftware，否则返回 80000106
            if (!IsCameraGrabbing(cameraIndex))
                return RejectSoftTrigger(cameraIndex, "相机未取流（未开始采集）");
            // ★第26轮#1：硬件写入收进 _cameraLock（与打开/关闭/重连的 Close/Destroy 互斥）。
            //   用 TryEnter(200ms) 而非 lock：重连持锁可达数秒，触发线程绝不能排在它后面——
            //   拿不到锁即判本次触发失败（该路本就在恢复中，上层会按未收帧处理）。
            bool lockTaken = false;
            try
            {
                Monitor.TryEnter(_cameraLock, 200, ref lockTaken);
                if (!lockTaken)
                    return RejectSoftTrigger(cameraIndex, "相机域忙（正在开/关/重连）");
                var cam = _cameraCtrl.Cameras[cameraIndex];
                if (cam == null) return -1;
                int ret = cam.MV_CC_SetCommandValue_NET("TriggerSoftware");
                if (ret != MyCamera.MV_OK)
                    LogTriggerSdkFail(cameraIndex, ret);
                return ret;
            }
            finally
            {
                if (lockTaken) Monitor.Exit(_cameraLock);
            }
        }

        /// <summary>★第72轮：软触发命令被相机 SDK 拒绝（非被上层门控拒绝）时的可诊断日志，按路限流 5s。</summary>
        private void LogTriggerSdkFail(int cameraIndex, int ret)
        {
            int now = Environment.TickCount;
            if (unchecked(now - _triggerSdkFailLogTick[cameraIndex]) < 5000) return;
            _triggerSdkFailLogTick[cameraIndex] = now;
            string why;
            switch (ret)
            {
                case MyCamera.MV_E_GC_ACCESS:
                    why = "节点访问条件错误：相机未处于软触发模式（TriggerMode/Source 不匹配）或未取流";
                    break;
                case MyCamera.MV_E_BUSY:
                    why = "相机忙（上一帧未取完或正被其他操作占用）";
                    break;
                case MyCamera.MV_E_NETER:
                    why = "网络错误（断链/丢包）";
                    break;
                case MyCamera.MV_E_HANDLE:
                    why = "句柄无效（相机已掉线，句柄被释放）";
                    break;
                default:
                    why = "相机返回错误";
                    break;
            }
            _logger.WriteLog("相机" + (cameraIndex + 1) + " 软触发命令失败：0x" + ret.ToString("X8")
                + "（" + why + "）（同码 5 秒内不重复）");
        }

        private readonly int[] _triggerSdkFailLogTick = new int[12];

        // ★2026-11-23：空触发模式兜底的限流日志 tick（按槽位，10s 一条），避免每帧刷屏
        private readonly int[] _emptyModeLogTick = new int[12];

        private bool ShouldProcessImageCallback(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            string mode = NormalizeTriggerMode(_jobs.Myjobs[slot].triggerMode);
            if (mode == "连续运行")
                return true;
            if (mode == "触发拍照")
            {
                // ★第91轮 P1：停止态仅放行界面手动触发（调机显示用），硬件触发的停止态帧不再
                //   计入接收数后又被总门丢成漏帧。
                return _jobs.yunxing || _jobs.HasPendingManualTrigger(slot);
            }
            if (mode == "通讯触发")
            {
                // ★第91轮 P1：停止态界面手动触发放行（仅显示，由回调/GetRecordCore 识别 IsManual 后跳过生产计数）；
                //   协议通讯触发仍要求运行中+已武装，切型中一律拒收。
                if (_switchingScheme) return false;
                if (!_jobs.HasPendingTrigger(slot)) return false;
                if (_jobs.HasPendingManualTrigger(slot)) return true;
                if (!_jobs.yunxing) return false;
                if (!_jobs.CommTriggerArmed) return false;
                return true;
            }
            // ★2026-11-23 根因修复：触发模式内部值为空时，从 ini 读取并合法化后回填。
            //   空值/非法值必须回退"通讯触发"并走通讯触发门控；上一版在非法分支直接 return true，
            //   日志声称按通讯触发处理，实际却放行全部帧，重新造成无触发逐帧检测与过载。
            if (mode == "")
            {
                string rawIniMode = _config.ReadString("camera" + (slot + 1), "triggermode", "通讯触发");
                bool known = FrameAccounting.IsKnownTriggerMode(rawIniMode);
                string iniMode = FrameAccounting.ResolveTriggerMode(rawIniMode);
                _jobs.Myjobs[slot].triggerMode = iniMode;
                if (!known)
                {
                    int now = Environment.TickCount;
                    if (now - _emptyModeLogTick[slot] > 10000)
                    {
                        _emptyModeLogTick[slot] = now;
                        _logger.WriteLog("相机" + (slot + 1) + " 触发模式内部值为空，ini 值为空/非法，已回退「通讯触发」；"
                            + "请检查 ini [camera" + (slot + 1) + "] triggermode 配置（10s 限流）");
                    }
                }
                else
                {
                    _logger.WriteLog("相机" + (slot + 1) + " 触发模式内部值为空，已从 ini 回填 [" + iniMode + "]");
                }
                if (iniMode == "连续运行") return true;
                if (iniMode == "触发拍照")
                    return _jobs.yunxing || _jobs.HasPendingManualTrigger(slot);
                if (_switchingScheme) return false;
                if (!_jobs.HasPendingTrigger(slot)) return false;
                if (_jobs.HasPendingManualTrigger(slot)) return true;
                if (!_jobs.yunxing) return false;
                if (!_jobs.CommTriggerArmed) return false;
                return true;
            }
            // 非空的未知模式（如拼写变体）保持原行为：不处理该帧，但限流记日志便于发现
            int tick2 = Environment.TickCount;
            if (tick2 - _emptyModeLogTick[slot] > 10000)
            {
                _emptyModeLogTick[slot] = tick2;
                _logger.WriteLog("相机" + (slot + 1) + " 触发模式未识别=[" + mode + "]，本帧不处理（10s 限流）");
            }
            return false;
        }

        // ★修复（回归分析 #2）：软触发勾选快照——Arm 链在后台线程（button1_Click 的 Task.Run）调用
        //   本组方法，原实现直读 cbSoftTriggerN.Checked、直写 .Enabled：Debug 版
        //   （CheckForIllegalCrossThreadCalls=true）必抛"线程间操作无效"，整段 Arm 被外层 catch 吞掉
        //   （CommTriggerArmed 永不置 true，通讯触发全哑）；Release 版则是无同步的数据竞争。
        //   现 UI 线程在启动与勾选变化时刷新快照，后台只读快照；控件写入统一经 TryBeginInvoke 投递。
        private volatile bool[] _softTriggerSnapshot;

        /// <summary>由 UI 线程调用：把 12 路"软触发"勾选状态发布为快照（可在任意线程调用，内部自动转 UI）。</summary>
        private void RefreshSoftTriggerSnapshot()
        {
            if (InvokeRequired) { TryBeginInvoke(new Action(RefreshSoftTriggerSnapshot)); return; }
            // 初始化/销毁期不发布（设计器初始化时个别复选框可能尚未创建）。
            if (!IsHandleCreated || IsDisposed) return;
            _softTriggerSnapshot = new[]
            {
                cbSoftTrigger1.Checked, cbSoftTrigger2.Checked, cbSoftTrigger3.Checked, cbSoftTrigger4.Checked,
                cbSoftTrigger5.Checked, cbSoftTrigger6.Checked, cbSoftTrigger7.Checked, cbSoftTrigger8.Checked,
                cbSoftTrigger9.Checked, cbSoftTrigger10.Checked, cbSoftTrigger11.Checked, cbSoftTrigger12.Checked
            };
        }

        private bool GetSoftTriggerChecked(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            // UI 线程读实时值；后台线程只读快照，绝不跨线程访问控件。
            if (!InvokeRequired)
            {
                switch (slot)
                {
                    case 0: return cbSoftTrigger1.Checked;
                    case 1: return cbSoftTrigger2.Checked;
                    case 2: return cbSoftTrigger3.Checked;
                    case 3: return cbSoftTrigger4.Checked;
                    case 4: return cbSoftTrigger5.Checked;
                    case 5: return cbSoftTrigger6.Checked;
                    case 6: return cbSoftTrigger7.Checked;
                    case 7: return cbSoftTrigger8.Checked;
                    case 8: return cbSoftTrigger9.Checked;
                    case 9: return cbSoftTrigger10.Checked;
                    case 10: return cbSoftTrigger11.Checked;
                    case 11: return cbSoftTrigger12.Checked;
                    default: return false;
                }
            }
            bool[] snap = _softTriggerSnapshot;
            return snap != null && slot < snap.Length && snap[slot];
        }

        private void SetSoftTriggerEnabled(int slot, bool enabled)
        {
            Action apply = () =>
            {
                switch (slot)
                {
                    case 0: cbSoftTrigger1.Enabled = enabled; break;
                    case 1: cbSoftTrigger2.Enabled = enabled; break;
                    case 2: cbSoftTrigger3.Enabled = enabled; break;
                    case 3: cbSoftTrigger4.Enabled = enabled; break;
                    case 4: cbSoftTrigger5.Enabled = enabled; break;
                    case 5: cbSoftTrigger6.Enabled = enabled; break;
                    case 6: cbSoftTrigger7.Enabled = enabled; break;
                    case 7: cbSoftTrigger8.Enabled = enabled; break;
                    case 8: cbSoftTrigger9.Enabled = enabled; break;
                    case 9: cbSoftTrigger10.Enabled = enabled; break;
                    case 10: cbSoftTrigger11.Enabled = enabled; break;
                    case 11: cbSoftTrigger12.Enabled = enabled; break;
                }
            };
            if (InvokeRequired) { TryBeginInvoke(apply); return; }
            apply();
        }

        private void SetTriggerExecEnabled(int slot, bool enabled)
        {
            Action apply = () =>
            {
                switch (slot)
                {
                    case 0: bnTriggerExec1.Enabled = enabled; break;
                    case 1: bnTriggerExec2.Enabled = enabled; break;
                    case 2: bnTriggerExec3.Enabled = enabled; break;
                    case 3: bnTriggerExec4.Enabled = enabled; break;
                    case 4: bnTriggerExec5.Enabled = enabled; break;
                    case 5: bnTriggerExec6.Enabled = enabled; break;
                    case 6: bnTriggerExec7.Enabled = enabled; break;
                    case 7: bnTriggerExec8.Enabled = enabled; break;
                    case 8: bnTriggerExec9.Enabled = enabled; break;
                    case 9: bnTriggerExec10.Enabled = enabled; break;
                    case 10: bnTriggerExec11.Enabled = enabled; break;
                    case 11: bnTriggerExec12.Enabled = enabled; break;
                }
            };
            if (InvokeRequired) { TryBeginInvoke(apply); return; }
            apply();
        }

        /// <summary>
        /// 将 UI/ini 中的触发模式写入相机硬件（不依赖 frm5.mark）。
        /// ★第27轮①：返回 true = 本次下发全部 MV_OK。原先返回码被整个丢弃，SDK 写失败时
        ///   "下拉框新模式 + 硬件旧模式"的背离与未授权分支同样存在，只是无人回滚也无提示。
        ///   失败时由调用方把 job.triggerMode 与下拉框退回旧模式后再次调用本方法回写硬件。
        /// </summary>
        private bool ApplyTriggerModeToCameraHardware(int slot)
        {
            if (slot < 0 || slot >= 12 || _cameraCtrl.Cameras[slot] == null) return true;
            Myjob job = _jobs.Myjobs[slot];
            // ★修复（回归分析 #3）：清待处理记录需取 _sendLock，不能放在 _cameraLock 内（见方法尾部）。
            bool clearCommPending = false;
            // 与打开/关闭/重连互斥，防止半开半关时写触发参数
            lock (_cameraLock)
            {
            try
            {
                bool softChecked = GetSoftTriggerChecked(slot);
                // ★第28轮①：模式串来自 vpp 输入或 ini，可能带空格/残留 \0。写侧本轮已补齐 DisplaySettings 里
                //   漏去 \0 的 6 处（相机4/8/9/10/11/12），这里再统一 NormalizeTriggerMode 兜底（Trim + 历史 ini 值）。
                //   原先用裸 == 比较，"连续运行 "这类值两个分支都不命中 → 一个参数都没下发、nRet 恒 MV_OK、
                //   方法返回 true 假报"已下发"，回滚路径据此宣称"硬件已回滚"而硬件其实停在半套新参数上。
                //   现未命中任何分支明确返回 false，由调用方按下发失败处理。
                string mode = NormalizeTriggerMode(job.triggerMode);
                bool isComm = IsCommTriggerMode(mode);
                int nRet = MyCamera.MV_OK;
                if (mode == "连续运行")
                {
                    job.trrigerEn = false;
                    nRet = _cameraCtrl.Cameras[slot].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                    SetSoftTriggerEnabled(slot, false);
                    SetTriggerExecEnabled(slot, false);
                }
                else if (mode == "触发拍照" || isComm)
                {
                    job.trrigerEn = true;
                    nRet = _cameraCtrl.Cameras[slot].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);
                    if (nRet == MyCamera.MV_OK)
                    {
                        if (softChecked || isComm)
                        {
                            nRet = _cameraCtrl.Cameras[slot].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                            // ★第28轮①(b)：写失败时不该把"手动触发"按钮放行（软件触发实际不会生效）。
                            SetTriggerExecEnabled(slot, nRet == MyCamera.MV_OK && IsCameraGrabbing(slot));
                            // ★第27轮⑧：软触发勾选把该路的"触发拍照"从 Line0 硬触发改成了 SOFTWARE。统一 12 路口径是
                            //   有意的（原 9~12 路 handler 强制 Line0 并禁用勾选框），但现场若按 Line0 接线必须能看出来：
                            //   只在"勾选框改变了结果"时记一条（通讯触发本来就恒 SOFTWARE，不打）。
                            // ★第28轮①(a)：挪进 nRet==MV_OK —— 原先写失败也先打"触发源下发 SOFTWARE"，紧接着再打失败行，
                            //   现场翻日志先被误导一行。
                            if (softChecked && !isComm && nRet == MyCamera.MV_OK)
                                _logger.WriteLog("相机" + (slot + 1) + "「触发拍照」已勾选软触发 → 触发源下发 SOFTWARE（非 Line0），外部硬触发信号将不起作用");
                        }
                        else
                        {
                            nRet = _cameraCtrl.Cameras[slot].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                        }
                    }
                    SetSoftTriggerEnabled(slot, true);
                    // ★第28轮①(c)：清待处理记录也等本次下发真成功——否则本次失败回滚到旧的通讯触发模式时，
                    //   旧模式下该收的触发回执已被清掉。
                    // ★修复（回归分析 #3）：这里只记标记，实际清理由锁外执行（避免 _cameraLock → _sendLock 反序）。
                    if (isComm && nRet == MyCamera.MV_OK)
                        clearCommPending = true;
                }
                else
                {
                    // 空模式是启动期"连接早于 trriger_set 载入"的常见中间态，逐路连接会 12 行刷屏 → 只静默返回 false；
                    // 非空却不认识（vpp 里写了别的字串、ini 手改错）是真配置错误，记日志。
                    if (mode.Length > 0)
                        _logger.WriteLog("相机" + (slot + 1) + "触发模式「" + job.triggerMode + "」无法识别，未向硬件下发任何触发参数");
                    return false;
                }
                if (nRet != MyCamera.MV_OK)
                {
                    _logger.WriteLog("相机" + (slot + 1) + "触发模式下发失败 ret=0x" + HkRet(nRet) + "（目标「" + job.triggerMode + "」）");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.Message + "触发切换" + (slot + 1));
                return false;
            }
            }
            // ★修复（回归分析 #3）：锁外清理——发送侧持 _sendLock 时最多 TryEnter(_cameraLock, 200ms)，
            //   若此处仍在锁内清记录（→ _sendLock），会形成"持相机锁等发送锁"的反向等待，
            //   高负载下把软触发整批拖到 200ms 超时丢弃。
            if (clearCommPending)
            {
                try { _jobs.ClearCommTriggerPending(slot); }
                catch (Exception exP) { _logger.WriteLog("相机" + (slot + 1) + "清理通讯触发待处理异常：" + exP.Message); }
            }
            return true;
        }

        // ★第26轮#2/#4：12 路触发模式下拉框的统一入口（原来每个 handler 各自内联一份绕锁硬件写入）。
        private bool _triggerModeRollbackBusy;
        // ★启动初始化期：trriger_set 给下拉框赋值会触发 SelectedIndexChanged→ApplyTriggerModeSelection，
        //   此时未登录授权 → 被误判为"用户未授权修改"而回滚成空（现场设备重上电首启日志刷这行）。
        //   程序自己赋的值不应被授权保护拦截，故初始化期置 true，让入口直接跳过。
        internal static volatile bool InitializingTriggerMode;

        /// <summary>
        /// 触发模式下拉框统一入口。原实现的整段守卫是 `frm5.mark == 1 || job.state.Contains("相")`，
        /// 登录 30s 超时后 mark 归 0 → 操作工改模式被静默整段跳过：下拉框显示新模式、硬件仍是旧模式、
        /// job.triggerMode 也不更新（UI 与硬件背离且无任何提示）。现在未授权一律把下拉框回滚到
        /// 硬件实际生效模式并记日志；授权则统一走持 _cameraLock 的 ApplyTriggerModeToCameraHardware。
        /// 另：任何一次模式变化都清该路通讯触发待处理记录（原来只在切进"通讯触发"时清，
        /// 切出/平级切换时残留记录会串接旧的 CommTriggerSource，导致回执发错连接）。
        /// </summary>
        private void ApplyTriggerModeSelection(int slot, ComboBox cb)
        {
            if (slot < 0 || slot >= 12 || cb == null) return;
            if (_triggerModeRollbackBusy) return;   // 回滚赋值自身引发的重入
            if (InitializingTriggerMode) return;    // 程序初始化赋值，不是用户操作，跳过授权回滚
            Myjob job = _jobs.Myjobs[slot];
            if (job == null) return;
            string oldMode = job.triggerMode ?? "";
            string newMode = cb.Text;
            bool authorized = frm5 != null && (frm5.mark == 1 || (job.state ?? "").Contains("相"));
            if (!authorized)
            {
                if (newMode == oldMode) return;
                _triggerModeRollbackBusy = true;
                try { cb.Text = oldMode; }
                finally { _triggerModeRollbackBusy = false; }
                _logger.WriteLog("相机" + (slot + 1) + "触发模式修改未生效（未登录授权），下拉框已回滚为「" + oldMode + "」");
                return;
            }
            if (newMode == oldMode) return;   // 同一模式重复选择：不重复下发
            job.triggerMode = newMode;
            if (ApplyTriggerModeToCameraHardware(slot))
            {
                // ★第56轮 P1：换触发模式=换帧率量级（连续运行 30fps ↔ 通讯/软触发 1~3fps）。
                //   显示分摊按**实测帧率**记账，留着旧模式的周期估计会让这路按 30fps 白占封顶，
                //   把邻居挤掉一半显示量——所以真生效的那一刻清账重采（只在成功分支，失败已回滚旧模式）。
                _renderBudget.ResetPathAccounting(slot);
                // ★第26轮：任何一次成功的模式变化都清该路通讯触发待处理记录（原来只在切进"通讯触发"时清，
                //   切出/平级切换时残留记录会串接旧的 CommTriggerSource，导致回执发错连接）。
                // ★第28轮①：挪进成功分支——本次下发失败时模式已回滚，旧模式下待收的触发记录不该一起清掉。
                try { _jobs.ClearCommTriggerPending(slot); }
                catch (Exception exP) { _logger.WriteLog("相机" + (slot + 1) + "清理通讯触发待处理异常：" + exP.Message); }
            }
            else
            {
                // ★第27轮①：SDK 写失败——回退 job.triggerMode 并把硬件按旧模式回写一次，
                //   再回滚下拉框，避免"显示新模式、硬件仍是旧模式"。回退本身也可能失败（只记日志）。
                job.triggerMode = oldMode;
                bool hwRestored = ApplyTriggerModeToCameraHardware(slot);
                _triggerModeRollbackBusy = true;
                try { cb.Text = oldMode; }
                finally { _triggerModeRollbackBusy = false; }
                _logger.WriteLog("相机" + (slot + 1) + "触发模式「" + newMode + "」下发失败，界面与硬件已回滚为「" + oldMode + "」"
                    + (hwRestored ? "" : "（硬件回写同样失败，请检查相机连接后手动重设）"));
            }
        }

        private void ApplyTriggerModesForOpenedCameras()
        {
            if (manager1 == null) return;
            int max = Math.Min(12, manager1.JobCount);
            for (int i = 0; i < max; i++)
            {
                if (_cameraCtrl.Cameras[i] != null)
                {
                    // ★第56轮 P1：这里覆盖启动/切方案/重连三种"整批重设模式"的场合——
                    //   帧率账必须跟着清，否则上一套方案（或上一台相机）的周期估计会带进新的一轮分摊。
                    _renderBudget.ResetPathAccounting(i);
                    ApplyTriggerModeToCameraHardware(i);
                }
            }
        }

        private void ClearCameraSlotOnOpenFailed(string nnn, ref int t1, ref int t2, ref int t3, ref int t4, ref int t5, ref int t6, ref int t7, ref int t8, ref int t9, ref int t10, ref int t11, ref int t12)
        {
            int slot = int.Parse(nnn);
            if (_cameraCtrl.Cameras[slot] != null)
            {
                // ★修复（全代码复审）：置"拆除中"标志后再停流/销毁，回调入口与转换段均复查，
                //   避免 Destroy 与在途像素转换并发（用已销毁句柄）。
                Interlocked.Exchange(ref _slotClosing[slot], 1);
                try
                {
                    try { _cameraCtrl.Cameras[slot].MV_CC_StopGrabbing_NET(); } catch { }
                    SetCameraGrabbing(slot, false);
                    // 与 bnClose 同口径：先让 SDK 回调线程退场，再在"转换段专用锁"内拆设备。
                    Thread.Sleep(30);
                    lock (m_BufForSaveImageLock[slot])
                    {
                        try { _cameraCtrl.Cameras[slot].MV_CC_CloseDevice_NET(); } catch { }
                        try { _cameraCtrl.Cameras[slot].MV_CC_DestroyDevice_NET(); } catch { }
                        _cameraCtrl.Cameras[slot] = null;
                    }
                }
                finally
                {
                    // 槽位已置 null：此后的残留回调会走 null 检查，标志可以复位。
                    Interlocked.Exchange(ref _slotClosing[slot], 0);
                }
                m_slotTLayerType[slot] = 0;   // ★第26轮建议1：句柄已销毁 → 槽位传输层与丢帧缓存一并复位
                _lostFrameCache[slot] = "0";
            }
            _jobs.ClearCommTriggerPending(slot);
            switch (nnn)
            {
                case "0": t1 = 0; break;
                case "1": t2 = 0; break;
                case "2": t3 = 0; break;
                case "3": t4 = 0; break;
                case "4": t5 = 0; break;
                case "5": t6 = 0; break;
                case "6": t7 = 0; break;
                case "7": t8 = 0; break;
                case "8": t9 = 0; break;
                case "9": t10 = 0; break;
                case "10": t11 = 0; break;
                case "11": t12 = 0; break;
            }
        }

        private void ApplyGigePacketSizeAfterOpen(int slot, int deviceArrayIndex)
        {
            try
            {
                if (slot < 0 || slot >= 12 || _cameraCtrl.Cameras[slot] == null) return;
                if (deviceArrayIndex < 0 || deviceArrayIndex >= device1.Length) return;
                if (device1[deviceArrayIndex].nTLayerType != MyCamera.MV_GIGE_DEVICE) return;
                int nPacketSize = _cameraCtrl.Cameras[slot].MV_CC_GetOptimalPacketSize_NET();
                if (nPacketSize > 0)
                    _cameraCtrl.Cameras[slot].MV_CC_SetIntValue_NET("GevSCPSPacketSize", (uint)nPacketSize);
            }
            catch { }
        }

        private bool ReconnectCameraSlot(int slot, int deviceArrayIndex, out int nRet)
        {
            nRet = -1;
            if (slot < 0 || slot >= 12 || deviceArrayIndex < 0 || deviceArrayIndex >= device1.Length) return false;
            // ★B1 修复：入口复查中止标志——重连 Task 可能在关闭/切型/停机开始后才执行到这里，
            //   原实现不复查，会拿旧 device1 缓存把刚关掉的槽重新打开（幽灵相机）。
            if (!_cameraReconnectEnabled || _disposingFlag || _switchingScheme || dakaizhong) return false;
            MyCamera camRef;
            lock (_cameraLock)
            {
                if (_cameraCtrl.Cameras[slot] == null)
                    _cameraCtrl.Cameras[slot] = new MyCamera();
                camRef = _cameraCtrl.Cameras[slot];
                // ★修复（全代码复审）：置"拆除中"标志后再停流/销毁，回调入口与转换段均复查，
                //   避免 Destroy 与在途像素转换并发（用已销毁句柄）。
                Interlocked.Exchange(ref _slotClosing[slot], 1);
                try { camRef.MV_CC_StopGrabbing_NET(); } catch { }
                SetCameraGrabbing(slot, false);
            }
            // ★修复（低项复审）：30ms 等待移出 _cameraLock——原实现持全局相机锁睡眠，
            //   其它相机的建链/拆除都被迫排队。锁外期间由下方"对象引用 + 是否在取流"双重校验兜底。
            Thread.Sleep(30);
            lock (_cameraLock)
            {
                try
                {
                // 等待期间该槽可能已被别的路径关闭/重开/重新取流；一旦变化，放弃本次重连。
                if (!ReferenceEquals(_cameraCtrl.Cameras[slot], camRef) || IsCameraGrabbing(slot))
                    return false;
                lock (m_BufForSaveImageLock[slot])
                {
                    try { camRef.MV_CC_CloseDevice_NET(); } catch { }
                    try { camRef.MV_CC_DestroyDevice_NET(); } catch { }
                }
                nRet = _cameraCtrl.Cameras[slot].MV_CC_CreateDevice_NET(ref device1[deviceArrayIndex]);
                if (nRet != MyCamera.MV_OK)
                {
                    // ★B4 修复：失败置 null，让主窗"存在 null 槽才重扫"分支接管——
                    //   原实现只销毁句柄不清元素，12 路全非空时名称重扫永不触发，相机换 IP（DHCP）回归绑不回。
                    _cameraCtrl.Cameras[slot] = null;
                    return false;
                }
                nRet = _cameraCtrl.Cameras[slot].MV_CC_OpenDevice_NET();
                if (nRet != MyCamera.MV_OK)
                {
                    // 打开失败时销毁已创建的设备句柄，防止句柄泄漏
                    try { _cameraCtrl.Cameras[slot].MV_CC_DestroyDevice_NET(); } catch { }
                    _cameraCtrl.Cameras[slot] = null;   // ★B4：同上，交给按名重扫接管
                    return false;
                }
                ApplyGigePacketSizeAfterOpen(slot, deviceArrayIndex);
                nRet = _cameraCtrl.Cameras[slot].MV_CC_RegisterImageCallBackEx_NET(cbImage, (IntPtr)slot);
                if (nRet != MyCamera.MV_OK)
                {
                    // ★B4 残留修复：到此设备已 Create+Open 成功，若仅置 null 不 Destroy，
                    //   已打开的 GigE 句柄仍被 SDK 持有→后续按名重扫 CreateDevice/OpenDevice
                    //   返回 0x80000007(资源占用)，相机换 IP/DHCP 回归后绑不回。
                    //   照 OpenDevice 失败分支补 Close+Destroy 释放句柄，再交给按名重扫接管。
                    try { _cameraCtrl.Cameras[slot].MV_CC_CloseDevice_NET(); } catch { }
                    try { _cameraCtrl.Cameras[slot].MV_CC_DestroyDevice_NET(); } catch { }
                    _cameraCtrl.Cameras[slot] = null;
                    return false;
                }
                // ★M11 修复：原重连路径只注册图像回调、漏了异常回调——重连后该路 SDK 异常不再上报；
                //   与首次打开路径（Form1.cs:7179/11044）保持一致注册异常回调
                //   （cbException 为常驻字段，已防 GC）。
                try { _cameraCtrl.Cameras[slot].MV_CC_RegisterExceptionCallBack_NET(cbException, (IntPtr)slot); } catch { }
                return true;
                }
                finally
                {
                    // 成功：新设备已建/已开/回调已注册，可放行回调；
                    // 失败：对应分支已把槽位置 null，残留回调会走 null 检查，同样可复位。
                    Interlocked.Exchange(ref _slotClosing[slot], 0);
                }
            }
        }

        /// <summary>
        /// ★2026-11-23 S1 修复：取流准备(PrepareCameraGrab)失败后的统一收口。
        /// 首次运行路径原本只置 yun=0、相机句柄仍在(非 null)，导致四条恢复路径全部失效：
        /// timer2 按名重扫只在 Cameras[i]==null 时枚举 / 设备级重连要求 IsDeviceConnected=false /
        /// 两个看门狗要求 yun==1 或有 pending → 相机永久"在但永不取流/永不检测"的僵尸槽。
        /// 这里复用重连路径已有的"完整销毁 + 置 null"口径，交给 timer2 按名重扫自愈（修复1已无条件启用重连）。
        /// expectedCamera 是 PrepareCameraGrab 实际操作的对象；槽位已被其它路径换上新相机时必须放弃收口。
        /// </summary>
        private void ReleaseFailedCameraSlot(int slot, int nRet, string phase, MyCamera expectedCamera)
        {
            if (slot < 0 || slot >= 12) return;
            MyCamera cam = null;
            try
            {
                lock (_cameraLock)
                {
                    cam = _cameraCtrl.Cameras[slot];
                    if (!ReferenceEquals(cam, expectedCamera))
                    {
                        _logger.WriteLog("相机" + (slot + 1) + phase + "失败后对象已被替换/释放，放弃本次收口（不拆当前槽位）");
                        return;
                    }
                    if (cam == null)
                    {
                        if (_jobs.Myjobs[slot] != null) _jobs.Myjobs[slot].yun = 0;
                        _logger.WriteLog("相机" + (slot + 1) + phase + "失败(nRet=0x" + HkRet(nRet) + ")，槽位已空，无需释放");
                        return;
                    }
                    if (Interlocked.CompareExchange(ref _slotClosing[slot], 1, 0) != 0)
                    {
                        _logger.WriteLog("相机" + (slot + 1) + phase + "失败但槽位已在拆除中，放弃本次释放");
                        return;
                    }
                    try
                    {
                        if (_jobs.Myjobs[slot] != null) _jobs.Myjobs[slot].yun = 0;
                        try { cam.MV_CC_StopGrabbing_NET(); } catch { }
                        SetCameraGrabbing(slot, false);
                        // 失败收口必须让“停流→销毁”之间不被其它相机路径换对象；这 30ms 只在失败路径付出。
                        Thread.Sleep(30);
                        lock (m_BufForSaveImageLock[slot])
                        {
                            int closeRet = -1;
                            int destroyRet = -1;
                            try { closeRet = cam.MV_CC_CloseDevice_NET(); } catch { }
                            try { destroyRet = cam.MV_CC_DestroyDevice_NET(); } catch { }
                            _cameraCtrl.Cameras[slot] = null;
                            if (closeRet != MyCamera.MV_OK || destroyRet != MyCamera.MV_OK)
                                _logger.WriteLog("相机" + (slot + 1) + "取流失败释放返回异常: Close=" + closeRet + " Destroy=" + destroyRet);
                        }
                    }
                    finally
                    {
                        Interlocked.Exchange(ref _slotClosing[slot], 0);
                    }
                }
                m_slotTLayerType[slot] = 0;
                _lostFrameCache[slot] = "0";
                _jobs.ClearCommTriggerPending(slot);
                _logger.WriteLog("相机" + (slot + 1) + phase + "失败(nRet=0x" + HkRet(nRet)
                    + ")，已执行释放收口并置 null，交给 timer2 按名重扫自愈");
            }
            catch (Exception ex)
            {
                _logger.WriteLog("相机" + (slot + 1) + "取流失败收口异常: " + ex.Message);
            }
        }

        private bool PrepareCameraGrab(int camIndex, out int nRet)
        {
            MyCamera ignored;
            return PrepareCameraGrab(camIndex, out nRet, out ignored);
        }

        private bool PrepareCameraGrab(int camIndex, out int nRet, out MyCamera attemptedCamera)
        {
            nRet = -1;
            attemptedCamera = null;
            if (camIndex < 0 || camIndex >= 12 || _cameraCtrl.Cameras[camIndex] == null)
            {
                _logger.WriteLog("相机" + (camIndex + 1) + "未连接，无法启动取流");
                return false;
            }
            // ★修复（回归分析 #3）：清待处理记录要取 _sendLock，不能在 _cameraLock 内做（见方法尾部）。
            bool clearCommPending = false;
            // ★修复（回归复审）：若已在采集，先停流；50ms 等待移出 _cameraLock（原持全局相机锁睡眠）。
            bool needSettle = false;
            MyCamera camRef = null;
            lock (_cameraLock)
            {
                var cam = _cameraCtrl.Cameras[camIndex];
                if (cam == null)
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + "未连接，无法启动取流");
                    return false;
                }
                camRef = cam;   // ★出锁复查用：必须是停流前那一台，不能只看槽位非空
                attemptedCamera = cam;   // 失败收口只允许释放这一台，不能拆等待期间换上的新对象
                try
                {
                    if (!cam.MV_CC_IsDeviceConnected_NET())
                    {
                        _logger.WriteLog("相机" + (camIndex + 1) + "设备未连接(IsDeviceConnected=false)");
                        return false;
                    }
                }
                catch
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + "连接状态检查失败");
                    return false;
                }
                if (IsCameraGrabbing(camIndex))
                {
                    cam.MV_CC_StopGrabbing_NET();
                    SetCameraGrabbing(camIndex, false);
                    needSettle = true;
                }
            }
            if (needSettle)
            {
                try { Thread.Sleep(50); } catch { }
            }
            lock (_cameraLock)
            {
                // ★第91轮 P1：启动过程中被取消（停止按钮/关闭）时，锁内复查取消标志——
                //   防止“Prepare 已通过前置检查 → 停止先执行完 → 这里又把取流开起来”的竞态。
                if (System.Threading.Volatile.Read(ref _cancelRunStart) != 0 && !_jobs.yunxing)
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + " 启动已被取消，放弃本次取流启动");
                    return false;
                }
                // 等待期间该槽可能被关闭/重连/替换成另一台相机：必须比对"停流前那一台"的对象引用
                // （与 ReconnectCameraSlot 同口径）。只查空/取流会让本次 StartGrabbing 作用到 50ms 内换上的新对象。
                if (!ReferenceEquals(_cameraCtrl.Cameras[camIndex], camRef))
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + "启动取流前相机对象已被替换/释放，放弃本次启动");
                    return false;
                }
                if (IsCameraGrabbing(camIndex))
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + "启动取流前已被其它路径开启，放弃本次重复启动");
                    attemptedCamera = null;   // 同一对象已由其它路径成功开采，本次失败不得触发释放
                    return false;
                }
                MyCamera.MVCC_INTVALUE stParam = new MyCamera.MVCC_INTVALUE();
                nRet = camRef.MV_CC_GetIntValue_NET("PayloadSize", ref stParam);
                if (MyCamera.MV_OK != nRet)
                {
                    _logger.WriteLog("相机" + (camIndex + 1) + " Get PayloadSize failed:" + nRet);
                    return false;
                }
                NoteDriverPayloadSize(camIndex, stParam.nCurValue);   // ★#23：仅记录 PayloadSize，不再分配非托管缓冲
                m_stFrameInfo[camIndex].nFrameLen = 0;
                m_stFrameInfo[camIndex].enPixelType = MyCamera.MvGvspPixelType.PixelType_Gvsp_Undefined;
                SetCameraGrabbing(camIndex, true);
                nRet = camRef.MV_CC_StartGrabbing_NET();
                if (MyCamera.MV_OK != nRet)
                {
                    SetCameraGrabbing(camIndex, false);
                    _logger.WriteLog("相机" + (camIndex + 1) + " Start Grabbing Fail:" + nRet);
                    return false;
                }
                // ★修复（回归分析 #3）：只记标记，实际清理由 _cameraLock 之外执行（避免锁内再取 _sendLock）。
                clearCommPending = IsCommTriggerMode(_jobs.Myjobs[camIndex].triggerMode);
                // ★ 2026-09-13：只要采集成功启动（设备重连恢复、或本恢复流程最终成功），就清除"恢复未完成"标志，
                //   避免下一轮定时器再按旧标志停采、清掉刚接收的触发。
                System.Threading.Volatile.Write(ref _grabRecoveryPending[camIndex], 0);
                // ★2026-11-23 S2 修复：取流刚启动时主动建立"连续运行零帧看门狗"基线。
                //   原基线只在收到第一帧后才写(_contFrameLastMs)，若相机从上电起一帧都不回，
                //   基线永远为 0 → 15s 停摆判据一直把 0 当"未建立" → 永久静默停摆。
                //   这里以"启动取流时刻"为基线并显式置 _contFrameBaselineSet，此后 15s 无帧即可触发自愈。
                System.Threading.Volatile.Write(ref _contFrameLastMs[camIndex], Environment.TickCount);
                System.Threading.Volatile.Write(ref _contFrameBaselineSet[camIndex], 1);   // 0 只是合法 tick，不再兼任“未建立基线”哨兵
                // ★第89轮 P0-3：任何成功开流（运行启动/手动开始采集/自动恢复）都清除人工停采标志
                System.Threading.Volatile.Write(ref _manualGrabStopped[camIndex], 0);
            }
            if (clearCommPending)
            {
                try { _jobs.ClearCommTriggerPending(camIndex); }
                catch (Exception exP) { _logger.WriteLog("相机" + (camIndex + 1) + "清理通讯触发待处理异常：" + exP.Message); }
            }
            return true;
        }
        #endregion
    }
}
