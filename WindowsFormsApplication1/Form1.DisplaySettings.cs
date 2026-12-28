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
using WindowsFormsApplication1.Core.Storage;


namespace WindowsFormsApplication1
{
    // Form1 partial class: display and parameter settings UI handlers.
    // Moved verbatim from Form1.cs - organizational split only, no logic change.
    public partial class Form1 : Form
    {
        #region 界面显示与参数设置
        private void display()
        {
            this.Invoke(new Action(() =>
            {
                int jobCount = (manager1 != null) ? manager1.JobCount : 0;
                TableLayoutPanel[] panels = { null, tableLayoutPanel2, tableLayoutPanel3, tableLayoutPanel5, tableLayoutPanel7, tableLayoutPanel9, tableLayoutPanel12, tableLayoutPanel14, tableLayoutPanel16, tableLayoutPanel18, tableLayoutPanel20, tableLayoutPanel22, tableLayoutPanel24 };
                CogRecordDisplay[] displays = { null, cogRecordDisplay1, cogRecordDisplay2, cogRecordDisplay3, cogRecordDisplay4, cogRecordDisplay5, cogRecordDisplay6, cogRecordDisplay7, cogRecordDisplay8, cogRecordDisplay9, cogRecordDisplay10, cogRecordDisplay11, cogRecordDisplay12 };
                for (int i = 1; i <= 12; i++)
                {
                    bool enabled = (i <= jobCount);
                    _jobs.Myjobs[i - 1].en = enabled ? 1 : 0;
                    _jobs.Myjobs[i - 1].records = 0;  // 切换布局时清除占屏态，避免上一种布局的放大样式残留
                    if (panels[i] != null)
                        panels[i].Visible = enabled;
                    if (displays[i] != null)
                        displays[i].Visible = enabled;
                    if (_rawBox[i - 1] != null)
                    {
                        bool rawVisible = enabled && ShouldShowRawHost(i - 1);
                        if (rawVisible && !_rawBox[i - 1].Visible) _rawBox[i - 1].BringToFront();
                        _rawBox[i - 1].Visible = rawVisible;
                    }
                }
                UpdateTabNavVisibility();
                if (_layoutMode == "Row")
                {
                    ApplyRowLayout(jobCount, panels, displays);
                    this.tableLayoutPanel1.PerformLayout();
                    return;
                }
                // 从行布局切回方格布局时，先恢复设计时的默认行列结构与样式数量
                tableLayoutPanel1.ColumnCount = 3;
                tableLayoutPanel1.RowCount = 4;
                tableLayoutPanel1.ColumnStyles.Clear();
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
                tableLayoutPanel1.RowStyles.Clear();
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 24.5F));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 24.5F));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 24.5F));
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 24.5F));
                // 切换布局时，先统一把所有相机窗复位到方格默认位置(3列×4行 row-major)，避免从行布局切回时错位
                for (int i = 1; i < panels.Length; i++)
                {
                    if (panels[i] != null)
                    {
                        tableLayoutPanel1.SetColumnSpan(panels[i], 1);
                        tableLayoutPanel1.SetRowSpan(panels[i], 1);
                        tableLayoutPanel1.SetCellPosition(panels[i], new TableLayoutPanelCellPosition((i - 1) % 3, (i - 1) / 3));
                    }
                }
                // 先重置到默认位置/跨行列，避免切换方案时残留
                tableLayoutPanel1.SetRowSpan(tableLayoutPanel2, 1);
                tableLayoutPanel1.SetColumnSpan(tableLayoutPanel2, 1);
                tableLayoutPanel1.SetCellPosition(tableLayoutPanel5, new TableLayoutPanelCellPosition(2, 0));
                tableLayoutPanel1.SetCellPosition(tableLayoutPanel7, new TableLayoutPanelCellPosition(0, 1));
                if (jobCount < 2)
                {
                    tableLayoutPanel1.SetRowSpan(tableLayoutPanel2, 4);
                    tableLayoutPanel1.SetColumnSpan(tableLayoutPanel2, 3);
                    _jobs.myjob1.record[0] = 1;
                    _jobs.myjob1.record[1] = 1;
                    _jobs.myjob1.record[2] = 1;
                    _jobs.myjob2.record[3] = 0f;
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Absolute, 0F));
                }
                else if (jobCount < 3)
                {
                    this.tableLayoutPanel1.ColumnStyles[0] = (new ColumnStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.ColumnStyles[1] = (new ColumnStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.ColumnStyles[2] = (new ColumnStyle(SizeType.Percent, 1F));
                    this.tableLayoutPanel1.RowStyles[0] = (new RowStyle(SizeType.Percent, 99F));
                    this.tableLayoutPanel1.RowStyles[1] = (new RowStyle(SizeType.Percent, 0.5F));
                    this.tableLayoutPanel1.RowStyles[2] = (new RowStyle(SizeType.Percent, 0.5F));
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Absolute, 0F));
                    _jobs.myjob1.record[0] = 49.5f;
                    _jobs.myjob1.record[1] = 49.5f;
                    _jobs.myjob1.record[2] = 1f;
                    _jobs.myjob2.record[0] = 99f;
                    _jobs.myjob2.record[1] = 0.5f;
                    _jobs.myjob2.record[2] = 0.5f;
                    _jobs.myjob2.record[3] = 0f;
                }
                else if (jobCount < 5)
                {
                    // 2×2布局：panel5(Cam3)移到(0,1), panel7(Cam4)移到(1,1)
                    tableLayoutPanel1.SetCellPosition(tableLayoutPanel5, new TableLayoutPanelCellPosition(0, 1));
                    tableLayoutPanel1.SetCellPosition(tableLayoutPanel7, new TableLayoutPanelCellPosition(1, 1));
                    this.tableLayoutPanel1.ColumnStyles[0] = (new ColumnStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.ColumnStyles[1] = (new ColumnStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.ColumnStyles[2] = (new ColumnStyle(SizeType.Percent, 1F));
                    this.tableLayoutPanel1.RowStyles[0] = (new RowStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.RowStyles[1] = (new RowStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.RowStyles[2] = (new RowStyle(SizeType.Percent, 1F));
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Absolute, 0F));
                    _jobs.myjob1.record[0] = 49.5f;
                    _jobs.myjob1.record[1] = 49.5f;
                    _jobs.myjob1.record[2] = 1f;
                    _jobs.myjob2.record[0] = 49.5f;
                    _jobs.myjob2.record[1] = 49.5f;
                    _jobs.myjob2.record[2] = 1f;
                    _jobs.myjob2.record[3] = 0f;

                }
                else if (jobCount < 7)
                {
                    this.tableLayoutPanel1.ColumnStyles[0] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[1] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[2] = (new ColumnStyle(SizeType.Percent, 34F));
                    this.tableLayoutPanel1.RowStyles[0] = (new RowStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.RowStyles[1] = (new RowStyle(SizeType.Percent, 49.5F));
                    this.tableLayoutPanel1.RowStyles[2] = (new RowStyle(SizeType.Percent, 1F));
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Absolute, 0F));
                    _jobs.myjob1.record[0] = 33f;
                    _jobs.myjob1.record[1] = 33f;
                    _jobs.myjob1.record[2] = 34f;
                    _jobs.myjob2.record[0] = 49.5f;
                    _jobs.myjob2.record[1] = 49.5f;
                    _jobs.myjob2.record[2] = 1f;
                    _jobs.myjob2.record[3] = 0f;
                }
                else if (jobCount < 10)
                {
                    this.tableLayoutPanel1.ColumnStyles[0] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[1] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[2] = (new ColumnStyle(SizeType.Percent, 34F));
                    this.tableLayoutPanel1.RowStyles[0] = (new RowStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.RowStyles[1] = (new RowStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.RowStyles[2] = (new RowStyle(SizeType.Percent, 34F));
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Absolute, 0F));
                    _jobs.myjob1.record[0] = 33f;
                    _jobs.myjob1.record[1] = 33f;
                    _jobs.myjob1.record[2] = 34f;
                    _jobs.myjob2.record[0] = 33f;
                    _jobs.myjob2.record[1] = 33f;
                    _jobs.myjob2.record[2] = 34f;
                    _jobs.myjob2.record[3] = 0f;
                }
                else
                {
                    this.tableLayoutPanel1.ColumnStyles[0] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[1] = (new ColumnStyle(SizeType.Percent, 33F));
                    this.tableLayoutPanel1.ColumnStyles[2] = (new ColumnStyle(SizeType.Percent, 34F));
                    this.tableLayoutPanel1.RowStyles[0] = (new RowStyle(SizeType.Percent, 24.5F));
                    this.tableLayoutPanel1.RowStyles[1] = (new RowStyle(SizeType.Percent, 24.5F));
                    this.tableLayoutPanel1.RowStyles[2] = (new RowStyle(SizeType.Percent, 24.5F));
                    this.tableLayoutPanel1.RowStyles[3] = (new RowStyle(SizeType.Percent, 24.5F));
                    _jobs.myjob1.record[0] = 33f;
                    _jobs.myjob1.record[1] = 33f;
                    _jobs.myjob1.record[2] = 34f;
                    _jobs.myjob2.record[0] = 33f;
                    _jobs.myjob2.record[1] = 33f;
                    _jobs.myjob2.record[2] = 34f;
                    _jobs.myjob2.record[3] = 24.5f;
                }
                this.tableLayoutPanel1.PerformLayout();
            }));
        }
        private void UpdateTabNavVisibility()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(UpdateTabNavVisibility));
                return;
            }
            int jobCount = (manager1 != null) ? manager1.JobCount : 0;
            for (int i = 0; i < 12; i++)
            {
                tabNavButtons[i].Visible = (i < jobCount);
            }
        }
        private bool WaitForManagerLoaded()
        {
            _logger.WriteLog("等待方案加载... 当前状态=" + managerState);
            int waitCount = 0;
            while (managerState == ManagerState.Loading && waitCount < 100)
            {
                Thread.Sleep(100);
                waitCount++;
            }
            if (managerState == ManagerState.Loaded)
            {
                _logger.WriteLog("方案加载成功，等待了" + (waitCount * 100) + "ms，JobCount=" + manager1.JobCount);
                return true;
            }
            else if (managerState == ManagerState.Failed)
            {
                _logger.WriteLog("方案已确定加载失败，等待了" + (waitCount * 100) + "ms");
                return false;
            }
            else
            {
                _logger.WriteLog("方案加载超时，等待了" + (waitCount * 100) + "ms后仍在加载中");
                return false;
            }
        }

        private void ApplyRowLayout(int jobCount, TableLayoutPanel[] panels, CogRecordDisplay[] displays)
        {
            // 行布局：每个相机独占一行（单列），相机数 = 行数
            const int cols = 1;
            int rows = jobCount;
            if (rows < 1) rows = 1;

            tableLayoutPanel1.ColumnCount = cols;
            tableLayoutPanel1.RowCount = rows;

            tableLayoutPanel1.ColumnStyles.Clear();
            for (int c = 0; c < cols; c++)
                tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));

            tableLayoutPanel1.RowStyles.Clear();
            for (int r = 0; r < rows; r++)
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));

            for (int i = 1; i < panels.Length; i++)
            {
                bool enabled = (i <= jobCount);
                if (panels[i] != null)
                {
                    panels[i].Visible = enabled;
                    if (enabled)
                    {
                        int row = (i - 1) / cols;
                        int col = (i - 1) % cols;
                        tableLayoutPanel1.SetCellPosition(panels[i], new TableLayoutPanelCellPosition(col, row));
                    }
                }
                if (displays[i] != null)
                    displays[i].Visible = enabled;
                if (_rawBox[i - 1] != null)
                {
                    bool rawVisible = enabled && ShouldShowRawHost(i - 1);
                    if (rawVisible && !_rawBox[i - 1].Visible) _rawBox[i - 1].BringToFront();
                    _rawBox[i - 1].Visible = rawVisible;
                }
            }

            _jobs.myjob1.record[0] = 100f / cols;
            _jobs.myjob1.record[1] = 100f / cols;
            _jobs.myjob1.record[2] = 100f / cols;
            _jobs.myjob2.record[0] = 100f / rows;
            _jobs.myjob2.record[1] = 100f / rows;
            _jobs.myjob2.record[2] = 100f / rows;
            _jobs.myjob2.record[3] = 0f;
        }

        private void comboBoxLayoutMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selected = comboBoxLayoutMode.SelectedItem as string;
            _layoutMode = (selected == "行布局") ? "Row" : "Grid";
            _config.WriteString("Display", "LayoutMode", _layoutMode);
            display();
        }

        // ★第84轮：统计限制时图像区右侧留白（设计器原始值，含 DPI 缩放后的像素）。
        //   -1 表示尚未抓取；首次 Apply 时按“窗体客户区宽 - 图像区右边界”记录，
        //   切回统计释放时按该留白恢复，不写死像素值以兼容 DPI 缩放与窗体大小变化。
        private int _statPanelReservedRight = -1;

        /// <summary>
        /// ★第84轮：按统计开关（tongji）刷新右侧栏显隐与图像区宽度（仅 UI 线程调用）。
        /// 统计释放（tongji==1）/连续显示（tongji==2）：显示 groupBox13（清零/运行结果/存OK图/存NG图）与日期戳 label148，
        ///   图像区右侧恢复原留白；
        /// 统计限制（tongji==0）：这些内容不再刷新，整列隐藏，图像区 tableLayoutPanel1 向右占满客户区。
        /// </summary>
        private void ApplyStatisticsPanelLayout()
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action(ApplyStatisticsPanelLayout));
                    return;
                }
                if (groupBox13 == null || label148 == null || tableLayoutPanel1 == null) return;
                bool showStatPanel = tongji != 0;
                // 首次调用先抓取设计器原始右留白（此时控件仍处于设计器布局，未改动过）
                if (_statPanelReservedRight < 0)
                {
                    int rightMargin = this.ClientSize.Width - tableLayoutPanel1.Right;
                    _statPanelReservedRight = rightMargin > 0 ? rightMargin : 0;
                }
                groupBox13.Visible = showStatPanel;
                label148.Visible = showStatPanel;
                int targetWidth = showStatPanel
                    ? this.ClientSize.Width - _statPanelReservedRight - tableLayoutPanel1.Left
                    : this.ClientSize.Width - tableLayoutPanel1.Left;
                if (targetWidth > 0 && tableLayoutPanel1.Width != targetWidth)
                {
                    tableLayoutPanel1.Width = targetWidth;
                    tableLayoutPanel1.PerformLayout();
                }
            }
            catch (Exception ex)
            {
                // 布局失败不应影响生产流程，仅记日志
                try { _logger.WriteLog("统计栏显隐布局失败: " + ex.Message); } catch { }
            }
        }

        /// <summary>
        /// ★第56轮 P2：显示降频参数的**唯一生效入口**（启动读 code.ini 与配置窗点"应用"都走这里）。
        /// 三条纪律：
        ///  ① 生效值与界面值分开——控件里填的是"想要的"，回显的是 Normalize 之后**真正生效**的；
        ///     越界项当场体现在回显里（本项目反复出现的"参数改了没反应"就靠这句收口）。
        ///  ② 只有 persist=true 才写 code.ini：启动读回时反写盘会把脏值/默认值固化进文件。
        ///  ③ 参数整份换引用交给调度器（RenderBudget.ApplyConfig 只换一个 volatile 引用），
        ///     检测线程要么看到整套旧参数、要么整套新参数，不会看到"阈值已改、权重还没改"。
        /// 全局最小间隔是限速**总量**的旋钮，不属于 DisplayThrottleSettings，由调用方先写进字段、
        /// 本方法负责落盘与回显——所以"应用"不需要重启即生效。
        /// ★第57轮：现场只剩四个框（全局间隔/阈值/权重/最大降幅）；交互期间隔、中带降幅、高频带分界
        /// 三项改为派生，**派生出来的值一律写进回显与日志**——少掉的框不是消失了，而是被算出来了，
        /// 现场必须能看见是多少、按什么规则算的。
        /// </summary>
        private void ApplyDisplayThrottle(DisplayThrottleSettings settings, bool persist)
        {
            if (settings == null) return;
            _displayThrottle = settings;
            _renderBudget.ApplyConfig(settings);
            if (persist)
            {
                _config.WriteString("Display", "RenderProtectHz", settings.ProtectHz.ToString());
                _config.WriteString("Display", "RenderWeight", settings.Weight.ToString());
                _config.WriteString("Display", "RenderMaxCutPercent", settings.MaxCutPercent.ToString());
                _config.WriteString("Display", "RenderMinIntervalMs", _renderMinIntervalMs.ToString());
            }
            SyncRenderThrottleControls(settings);
            _logger.WriteLog("显示降频生效：全局间隔=" + _renderMinIntervalMs + "ms（交互期自动 "
                + _renderInteractiveIntervalMs + "ms＝一半、地板 " + DisplayThrottleSettings.InteractiveFloorMs
                + "ms；不小于全局时不放宽）｜阈值=" + settings.ProtectHz + "Hz 权重=" + settings.Weight
                + " 最大降幅=" + settings.MaxCutPercent + "%（中带降幅自动取一半 ≤"
                + settings.MidMaxCutPercent + "%，高频带分界固定 " + settings.HighBandHz + "Hz）"
                + "｜降幅只减不加（预算有余也主动压快路）"
                + (settings.IsLegacy ? "｜口径=第54轮回退基线" : "")
                + (persist ? "（已写入 code.ini）" : "（启动读回，未写盘）"));
        }

        /// <summary>生效值回填配置窗控件与回显 label（Normalize 后的真值，不是控件原样）。</summary>
        private void SyncRenderThrottleControls(DisplayThrottleSettings s)
        {
            nudRenderMinIntervalMs.Value = RenderNudValue(nudRenderMinIntervalMs, _renderMinIntervalMs);
            nudRenderProtectHz.Value = RenderNudValue(nudRenderProtectHz, s.ProtectHz);
            nudRenderWeight.Value = RenderNudValue(nudRenderWeight, s.Weight);
            nudRenderMaxCutPercent.Value = RenderNudValue(nudRenderMaxCutPercent, s.MaxCutPercent);
            labelRenderEffective.Text = "生效值：全局间隔 " + _renderMinIntervalMs + "ms｜阈值 " + s.ProtectHz
                + "Hz｜权重 " + s.Weight + "｜最大降幅 " + s.MaxCutPercent + "%"
                + "｜自动推导：中带降幅 ≤" + s.MidMaxCutPercent + "%（一半）、高频带分界 " + s.HighBandHz
                + "Hz（固定）、交互期 " + _renderInteractiveIntervalMs + "ms（全局的一半、地板 "
                + DisplayThrottleSettings.InteractiveFloorMs + "ms，不小于全局时不放宽）"
                + "｜只减不加：预算有余也主动压快路（各路应得速率合计不超封顶，启动估计期一次性临时超出）"
                + "｜阈值与降幅都从快路那份封顶里出，不是免费的"
                + (s.IsLegacy ? "｜口径=第54轮回退基线" : "");
        }

        /// <summary>
        /// 显式钳位后返回：NumericUpDown 的 setter 自身只会钳到 Min/Max（已在本项目实测确认），
        /// 这里再钳一次是为了让"回显值=生效值"在界面上成立，而不是被控件悄悄改数。
        /// </summary>
        private static decimal RenderNudValue(NumericUpDown nud, int value)
        {
            decimal v = value;
            if (v < nud.Minimum) return nud.Minimum;
            if (v > nud.Maximum) return nud.Maximum;
            return v;
        }

        /// <summary>
        /// 配置窗「应用显示降频」：读控件 → Normalize 兜脏值 → 生效 + 落盘 → 日志与回显。
        /// 只挂在按钮上（不挂 ValueChanged）：检测线程正在按当前参数裁决，逐字段即时下发会让它
        /// 看到半套组合；同时给"改了一半不想应用"留出反悔余地。
        /// </summary>
        private void buttonRenderApply_Click(object sender, EventArgs e)
        {
            _renderMinIntervalMs = (int)nudRenderMinIntervalMs.Value;
            // 交互期间隔不读控件：全局间隔一改就得跟着重算（第57轮，规则见 AutoInteractiveIntervalMs）
            _renderInteractiveIntervalMs =
                DisplayThrottleSettings.AutoInteractiveIntervalMs(_renderMinIntervalMs);
            DisplayThrottleSettings s;
            int fixedCount = DisplayThrottleSettings.Normalize((int)nudRenderProtectHz.Value,
                (int)nudRenderWeight.Value, (int)nudRenderMaxCutPercent.Value, out s);
            ApplyDisplayThrottle(s, true);
            if (fixedCount > 0)
                _logger.WriteLog("显示降频参数有 " + fixedCount + " 项越界，已回默认后生效（以回显行为准）");
        }

        private void baoguang_set()
        {
            if (!WaitForManagerLoaded())
            {
                _logger.WriteLog("baoguang_set: managerState=" + managerState + "，跳过曝光设置");
                return;
            }
            this.Invoke(new Action(() =>
            {
                for (int i = 0; i < 12 && i < manager1.JobCount; i++)
                {
                    string camSection = "camera" + (i + 1);
                    bool fromVpp = false;
                    // ★ 优先从VPP block读取曝光值
                    try
                    {
                        if (_jobs.Myjobs[i].block != null && _jobs.Myjobs[i].block.Inputs.Contains("baoguang"))
                        {
                            _jobs.Myjobs[i].baoguang = float.Parse(_jobs.Myjobs[i].block.Inputs["baoguang"].Value.ToString());
                            tbExposure[i].Text = _jobs.Myjobs[i].baoguang.ToString();
                            fromVpp = true;
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从VPP block读取曝光=" + _jobs.Myjobs[i].baoguang);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 读取VPP曝光失败: " + ex.Message);
                    }
                    // ★ VPP block无baoguang输入时，从code.ini读取曝光值
                    if (!fromVpp)
                    {
                        try
                        {
                            string iniExp = _config.ReadString(camSection, "exposure", "1000");
                            float expVal = float.Parse(iniExp);
                            _jobs.Myjobs[i].baoguang = expVal;
                            tbExposure[i].Text = expVal.ToString();
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从code.ini读取曝光=" + expVal);
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从code.ini读取曝光失败: " + ex.Message);
                        }
                    }
                    // ★ 从VPP block读取增益值（如果block有此输入）
                    bool gainFromVpp = false;
                    try
                    {
                        if (_jobs.Myjobs[i].block != null && _jobs.Myjobs[i].block.Inputs.Contains("zengyi"))
                        {
                            float gainVal = float.Parse(_jobs.Myjobs[i].block.Inputs["zengyi"].Value.ToString());
                            switch (i)
                            {
                                case 0: tbGain1.Text = gainVal.ToString(); break;
                                case 1: tbGain2.Text = gainVal.ToString(); break;
                                case 2: tbGain3.Text = gainVal.ToString(); break;
                                case 3: tbGain4.Text = gainVal.ToString(); break;
                                case 4: tbGain5.Text = gainVal.ToString(); break;
                                case 5: tbGain6.Text = gainVal.ToString(); break;
                                case 6: tbGain7.Text = gainVal.ToString(); break;
                                case 7: tbGain8.Text = gainVal.ToString(); break;
                                case 8: tbGain9.Text = gainVal.ToString(); break;
                                case 9: tbGain10.Text = gainVal.ToString(); break;
                                case 10: tbGain11.Text = gainVal.ToString(); break;
                                case 11: tbGain12.Text = gainVal.ToString(); break;
                            }
                            gainFromVpp = true;
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从VPP block读取增益=" + gainVal);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 读取VPP增益失败: " + ex.Message);
                    }
                    // ★ VPP block无增益输入时，从code.ini读取增益值
                    if (!gainFromVpp)
                    {
                        try
                        {
                            string iniGain = _config.ReadString(camSection, "gain", "1");
                            float gainVal = float.Parse(iniGain);
                            switch (i)
                            {
                                case 0: tbGain1.Text = gainVal.ToString(); break;
                                case 1: tbGain2.Text = gainVal.ToString(); break;
                                case 2: tbGain3.Text = gainVal.ToString(); break;
                                case 3: tbGain4.Text = gainVal.ToString(); break;
                                case 4: tbGain5.Text = gainVal.ToString(); break;
                                case 5: tbGain6.Text = gainVal.ToString(); break;
                                case 6: tbGain7.Text = gainVal.ToString(); break;
                                case 7: tbGain8.Text = gainVal.ToString(); break;
                                case 8: tbGain9.Text = gainVal.ToString(); break;
                                case 9: tbGain10.Text = gainVal.ToString(); break;
                                case 10: tbGain11.Text = gainVal.ToString(); break;
                                case 11: tbGain12.Text = gainVal.ToString(); break;
                            }
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从code.ini读取增益=" + gainVal);
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog("baoguang_set: 相机" + (i + 1) + " 从code.ini读取增益失败: " + ex.Message);
                        }
                    }
                    // ★ 从code.ini读取帧率（确保bnSetParam_Click不会因空值而跳过）
                    try
                    {
                        string iniRate = _config.ReadString(camSection, "rate", "500");
                        switch (i)
                        {
                            case 0: tbFrameRate1.Text = iniRate; break;
                            case 1: tbFrameRate2.Text = iniRate; break;
                            case 2: tbFrameRate3.Text = iniRate; break;
                            case 3: tbFrameRate4.Text = iniRate; break;
                            case 4: tbFrameRate5.Text = iniRate; break;
                            case 5: tbFrameRate6.Text = iniRate; break;
                            case 6: tbFrameRate7.Text = iniRate; break;
                            case 7: tbFrameRate8.Text = iniRate; break;
                            case 8: tbFrameRate9.Text = iniRate; break;
                            case 9: tbFrameRate10.Text = iniRate; break;
                            case 10: tbFrameRate11.Text = iniRate; break;
                            case 11: tbFrameRate12.Text = iniRate; break;
                        }
                    }
                    catch { }
                }

                try
                {
                    decimal datatemp = 1;
                    decimal.TryParse(_jobs.myjob1.block.Inputs["jiajuhao"].Value.ToString(), out datatemp);
                    numericUpDown3.Value = datatemp;
                    zhuanpanEn = true;
                    numericUpDown3.Visible = true;
                    label73.Visible = true;
                }
                catch
                {
                    zhuanpanEn = false;
                    numericUpDown3.Visible = false;
                    label73.Visible = false;
                }
            }));
        }
        // ★2026-11-23：读触发模式配置——GetPrivateProfileString 对"键存在但值为空"返回空串、默认值不生效，
        //   导致 ini 里 triggermode= 时读到空、内部状态空 → 运行期被误判为连续运行、每帧检测过载。
        //   空值统一回退"通讯触发"：与设计器 comboBox 默认值一致，也符合现场绝大多数相机(11/12)用通讯触发的实际。
        //   从源头保证 triggerMode 不为空，且与 UI 显示一致。
        private string ReadCfgTriggerMode(string section)
        {
            return FrameAccounting.ResolveTriggerMode(
                _config.ReadString(section, "triggermode", "通讯触发"));
        }

        private void trriger_set()
        {
            if (!WaitForManagerLoaded())
            {
                return;
            }
            this.Invoke(new Action(() =>
            {
                // ★启动初始化期置位：下面 12 路 comboBox.Text 赋值触发的 SelectedIndexChanged 一律跳过
                //   （程序自己赋值不是用户操作）；Invoke 是同步的，末尾 finally 复位，覆盖整段赋值。
                InitializingTriggerMode = true;
                try
                {
                if (!dahua)
                {
                    try
                    {
                        if (_jobs.myjob1.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob1.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob1.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                        {
                            comboBox1.Text = _jobs.myjob1.block.Inputs["triggermode"].Value.ToString();
                            _jobs.myjob1.triggerMode = _jobs.myjob1.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                        }
                        else
                        {
                            comboBox1.Text = ReadCfgTriggerMode("camera1");
                            _jobs.myjob1.triggerMode = ReadCfgTriggerMode("camera1");
                        }
                    }
                    catch
                    {
                        comboBox1.Text = ReadCfgTriggerMode("camera1");
                        _jobs.myjob1.triggerMode = ReadCfgTriggerMode("camera1");
                    }
                    try
                    {
                        if (manager1.JobCount > 1)
                        {
                            if (_jobs.myjob2.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob2.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob2.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox4.Text = _jobs.myjob2.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                                _jobs.myjob2.triggerMode = _jobs.myjob2.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox4.Text = ReadCfgTriggerMode("camera2");
                                _jobs.myjob2.triggerMode = ReadCfgTriggerMode("camera2");
                            }
                        }
                    }
                    catch
                    {
                        comboBox4.Text = ReadCfgTriggerMode("camera2");
                        _jobs.myjob2.triggerMode = ReadCfgTriggerMode("camera2");
                    }
                    try
                    {
                        if (manager1.JobCount > 2)
                        {
                            if (_jobs.myjob3.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob3.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob3.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox5.Text = _jobs.myjob3.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                                _jobs.myjob3.triggerMode = _jobs.myjob3.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox5.Text = ReadCfgTriggerMode("camera3");
                                _jobs.myjob3.triggerMode = ReadCfgTriggerMode("camera3");
                            }
                        }
                    }
                    catch
                    {
                        comboBox5.Text = ReadCfgTriggerMode("camera3");
                        _jobs.myjob3.triggerMode = ReadCfgTriggerMode("camera3");
                    }
                    try
                    {
                        if (manager1.JobCount > 3)
                        {
                            if (_jobs.myjob4.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob4.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob4.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox8.Text = _jobs.myjob4.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob4.triggerMode = _jobs.myjob4.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox8.Text = ReadCfgTriggerMode("camera4");
                                _jobs.myjob4.triggerMode = ReadCfgTriggerMode("camera4");
                            }
                        }
                    }
                    catch
                    {
                        comboBox8.Text = ReadCfgTriggerMode("camera4");
                        _jobs.myjob4.triggerMode = ReadCfgTriggerMode("camera4");
                    }
                    try
                    {
                        if (manager1.JobCount > 4)
                        {
                            if (_jobs.myjob5.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob5.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob5.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox25.Text = _jobs.myjob5.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob5.triggerMode = _jobs.myjob5.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox25.Text = ReadCfgTriggerMode("camera5");
                                _jobs.myjob5.triggerMode = ReadCfgTriggerMode("camera5");
                            }
                        }
                    }
                    catch
                    {
                        comboBox25.Text = ReadCfgTriggerMode("camera5");
                        _jobs.myjob5.triggerMode = ReadCfgTriggerMode("camera5");
                    }
                    try
                    {
                        if (manager1.JobCount > 5)
                        {
                            if (_jobs.myjob6.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob6.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob6.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox28.Text = _jobs.myjob6.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                                _jobs.myjob6.triggerMode = _jobs.myjob6.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox28.Text = ReadCfgTriggerMode("camera6");
                                _jobs.myjob6.triggerMode = ReadCfgTriggerMode("camera6");
                            }
                        }
                    }
                    catch
                    {
                        comboBox28.Text = ReadCfgTriggerMode("camera6");
                        _jobs.myjob6.triggerMode = ReadCfgTriggerMode("camera6");
                    }
                    try
                    {
                        if (manager1.JobCount > 6)
                        {
                            if (_jobs.myjob7.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob7.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob7.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox31.Text = _jobs.myjob7.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                                _jobs.myjob7.triggerMode = _jobs.myjob7.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox31.Text = ReadCfgTriggerMode("camera7");
                                _jobs.myjob7.triggerMode = ReadCfgTriggerMode("camera7");
                            }
                        }
                    }
                    catch
                    {
                        comboBox31.Text = ReadCfgTriggerMode("camera7");
                        _jobs.myjob7.triggerMode = ReadCfgTriggerMode("camera7");
                    }
                    try
                    {
                        if (manager1.JobCount > 7)
                        {
                            if (_jobs.myjob8.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob8.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob8.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox34.Text = _jobs.myjob8.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob8.triggerMode = _jobs.myjob8.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox34.Text = ReadCfgTriggerMode("camera8");
                                _jobs.myjob8.triggerMode = ReadCfgTriggerMode("camera8");
                            }
                        }
                    }
                    catch
                    {
                        comboBox34.Text = ReadCfgTriggerMode("camera8");
                        _jobs.myjob8.triggerMode = ReadCfgTriggerMode("camera8");
                    }
                    try
                    {
                        if (manager1.JobCount > 8)
                        {
                            if (_jobs.myjob9.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob9.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob9.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox43.Text = _jobs.myjob9.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob9.triggerMode = _jobs.myjob9.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox43.Text = ReadCfgTriggerMode("camera9");
                                _jobs.myjob9.triggerMode = ReadCfgTriggerMode("camera9");
                            }
                        }
                    }
                    catch
                    {
                        comboBox43.Text = ReadCfgTriggerMode("camera9");
                        _jobs.myjob9.triggerMode = ReadCfgTriggerMode("camera9");
                    }
                    try
                    {
                        if (manager1.JobCount > 9)
                        {
                            if (_jobs.myjob10.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob10.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob10.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox47.Text = _jobs.myjob10.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob10.triggerMode = _jobs.myjob10.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox47.Text = ReadCfgTriggerMode("camera10");
                                _jobs.myjob10.triggerMode = ReadCfgTriggerMode("camera10");
                            }
                        }
                    }
                    catch
                    {
                        comboBox47.Text = ReadCfgTriggerMode("camera10");
                        _jobs.myjob10.triggerMode = ReadCfgTriggerMode("camera10");
                    }
                    try
                    {
                        if (manager1.JobCount > 10)
                        {
                            if (_jobs.myjob11.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob11.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob11.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox51.Text = _jobs.myjob11.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob11.triggerMode = _jobs.myjob11.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox51.Text = ReadCfgTriggerMode("camera11");
                                _jobs.myjob11.triggerMode = ReadCfgTriggerMode("camera11");
                            }
                        }
                    }
                    catch
                    {
                        comboBox51.Text = ReadCfgTriggerMode("camera11");
                        _jobs.myjob11.triggerMode = ReadCfgTriggerMode("camera11");
                    }
                    try
                    {
                        if (manager1.JobCount > 11)
                        {
                            if (_jobs.myjob12.block.Inputs["triggermode"].Value.ToString() == "触发拍照" || _jobs.myjob12.block.Inputs["triggermode"].Value.ToString() == "连续运行" || _jobs.myjob12.block.Inputs["triggermode"].Value.ToString() == "通讯触发")
                            {
                                comboBox55.Text = _jobs.myjob12.block.Inputs["triggermode"].Value.ToString();
                                _jobs.myjob12.triggerMode = _jobs.myjob12.block.Inputs["triggermode"].Value.ToString().Replace("\0", "");
                            }
                            else
                            {
                                comboBox55.Text = ReadCfgTriggerMode("camera12");
                                _jobs.myjob12.triggerMode = ReadCfgTriggerMode("camera12");
                            }
                        }
                    }
                    catch
                    {
                        comboBox55.Text = ReadCfgTriggerMode("camera12");
                        _jobs.myjob12.triggerMode = ReadCfgTriggerMode("camera12");
                    }
                }
                }
                finally { InitializingTriggerMode = false; }   // 初始化赋值完毕，恢复正常的授权拦截
            }));
            // ★G4 修复（2026-09-23）：trriger_set 由启动后台线程调用（Form1.cs 启动线程 try{trriger_set();}），
            //   下面 12 路"SDK 触发参数写 + cbSoftTriggerN/bnTriggerExecN 控件"原是裸跨线程代码——
            //   Debug 版一触控件即抛并被逐路 catch 吞：TriggerMode 已写 ON、TriggerSource/按钮态却没执行，
            //   相机静默半瘫（等触发永不采图）。整段收口到 UI 线程执行（三个调用点语义不变，
            //   启动/切方案/bnOpen 均无与本线程并发的开关相机动作，SDK 写不加 _cameraLock 维持原样）。
            this.Invoke(new Action(() =>
            {
            if (!dahua)
            {
                if (manager1.JobCount > 0)
                {
                    try
                    {
                        // ★功能修复③（第41轮·DisplaySettings 首个改动点）：triggerMode 判定一律收口
                        //   NormalizeTriggerMode 归一化后再比较（原裸 == 对空白/大小写/变体漏判）。
                        if (NormalizeTriggerMode(_jobs.myjob1.triggerMode) == "连续运行")
                        {
                            _cameraCtrl.Cameras[0].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                            cbSoftTrigger1.Enabled = false;
                            bnTriggerExec1.Enabled = false;
                        }
                        else if (NormalizeTriggerMode(_jobs.myjob1.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob1.triggerMode) == "通讯触发")
                        {
                            _jobs.myjob1.trrigerEn = true;
                            _cameraCtrl.Cameras[0].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                            // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                            //           1 - Line1;
                            //           2 - Line2;
                            //           3 - Line3;
                            //           4 - Counter;
                            //           7 - Software;
                            if (cbSoftTrigger1.Checked || NormalizeTriggerMode(_jobs.myjob1.triggerMode) == "通讯触发")
                            {
                                _cameraCtrl.Cameras[0].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                if (m_bGrabbing1)
                                {
                                    bnTriggerExec1.Enabled = true;
                                }
                            }
                            else
                            {
                                _cameraCtrl.Cameras[0].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                            }
                            cbSoftTrigger1.Enabled = true;

                        }
                    }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换1" + _jobs.myjob1.index);
                    }
                }
         
                    if (manager1.JobCount > 1)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob2.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[1].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger2.Enabled = false;
                                bnTriggerExec2.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob2.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob2.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob2.trrigerEn = true;
                                _cameraCtrl.Cameras[1].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger2.Checked || NormalizeTriggerMode(_jobs.myjob2.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[1].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing2)
                                    {
                                        bnTriggerExec2.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[1].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger2.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换2" + _jobs.myjob2.index);
                        }
                    }
                    if (manager1.JobCount > 2)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob3.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[2].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger3.Enabled = false;
                                bnTriggerExec3.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob3.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob3.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob3.trrigerEn = true;
                                _cameraCtrl.Cameras[2].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger3.Checked || NormalizeTriggerMode(_jobs.myjob3.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[2].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing3)
                                    {
                                        bnTriggerExec3.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[2].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger3.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            string mcam3 = "null";
                            if (_cameraCtrl.Cameras != null) mcam3 = (_cameraCtrl.Cameras[2] == null ? "null" : "ok");
                            _logger.WriteLog(ex.Message + "触发切换3, 状态: mgr=" + (manager1 == null ? "null" : "ok") + " _jobs.myjob3=" + (_jobs.myjob3 == null ? "null" : "ok") + " m_MyCam[2]=" + mcam3 + " idx=" + _jobs.myjob3?.index);
                        }
                    }
                    if (manager1.JobCount > 3)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob4.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[3].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger4.Enabled = false;
                                bnTriggerExec4.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob4.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob4.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob4.trrigerEn = true;
                                _cameraCtrl.Cameras[3].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger4.Checked || NormalizeTriggerMode(_jobs.myjob4.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[3].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing4)
                                    {
                                        bnTriggerExec4.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[3].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger4.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换4" + _jobs.myjob4.index);
                        }
                    }
                    if (manager1.JobCount > 4)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob5.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[4].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger5.Enabled = false;
                                bnTriggerExec5.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob5.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob5.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob5.trrigerEn = true;
                                _cameraCtrl.Cameras[4].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger5.Checked || NormalizeTriggerMode(_jobs.myjob5.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[4].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing5)
                                    {
                                        bnTriggerExec5.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[4].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger5.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换5" + _jobs.myjob5.index);
                        }
                    }
                    if (manager1.JobCount > 5)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob6.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[5].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger6.Enabled = false;
                                bnTriggerExec6.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob6.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob6.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob6.trrigerEn = true;
                                _cameraCtrl.Cameras[5].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger6.Checked || NormalizeTriggerMode(_jobs.myjob6.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[5].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing6)
                                    {
                                        bnTriggerExec6.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[5].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger6.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换6" + _jobs.myjob6.index);
                        }
                    }
                    if (manager1.JobCount > 6)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob7.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[6].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger7.Enabled = false;
                                bnTriggerExec7.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob7.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob7.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob7.trrigerEn = true;
                                _cameraCtrl.Cameras[6].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger7.Checked || NormalizeTriggerMode(_jobs.myjob7.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[6].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing7)
                                    {
                                        bnTriggerExec7.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[6].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger7.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换7" + _jobs.myjob7.index);
                        }
                    }
                    if (manager1.JobCount > 7)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob8.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[7].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger8.Enabled = false;
                                bnTriggerExec8.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob8.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob8.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob8.trrigerEn = true;
                                _cameraCtrl.Cameras[7].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger8.Checked || NormalizeTriggerMode(_jobs.myjob8.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[7].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing8)
                                    {
                                        bnTriggerExec8.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[7].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger8.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换8" + _jobs.myjob8.index);
                        }
                    }
                    if (manager1.JobCount > 8)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob9.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[8].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger9.Enabled = false;
                                bnTriggerExec9.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob9.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob9.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob9.trrigerEn = true;
                                _cameraCtrl.Cameras[8].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger9.Checked || NormalizeTriggerMode(_jobs.myjob9.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[8].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing9)
                                    {
                                        bnTriggerExec9.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[8].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger9.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换9" + _jobs.myjob9.index);
                        }
                    }
                    if (manager1.JobCount > 9)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob10.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[9].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger10.Enabled = false;
                                bnTriggerExec10.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob10.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob10.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob10.trrigerEn = true;
                                _cameraCtrl.Cameras[9].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger10.Checked || NormalizeTriggerMode(_jobs.myjob10.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[9].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing10)
                                    {
                                        bnTriggerExec10.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[9].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger10.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换10" + _jobs.myjob10.index);
                        }
                    }
                    if (manager1.JobCount > 10)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob11.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[10].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger11.Enabled = false;
                                bnTriggerExec11.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob11.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob11.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob11.trrigerEn = true;
                                _cameraCtrl.Cameras[10].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger11.Checked || NormalizeTriggerMode(_jobs.myjob11.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[10].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing11)
                                    {
                                        bnTriggerExec11.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[10].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger11.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换11" + _jobs.myjob11.index);
                        }
                    }
                    if (manager1.JobCount > 11)
                    {
                        try
                        {
                            if (NormalizeTriggerMode(_jobs.myjob12.triggerMode) == "连续运行")
                            {
                                _cameraCtrl.Cameras[11].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_OFF);
                                cbSoftTrigger12.Enabled = false;
                                bnTriggerExec12.Enabled = false;
                            }
                            else if (NormalizeTriggerMode(_jobs.myjob12.triggerMode) == "触发拍照" || NormalizeTriggerMode(_jobs.myjob12.triggerMode) == "通讯触发")
                            {
                                _jobs.myjob12.trrigerEn = true;
                                _cameraCtrl.Cameras[11].MV_CC_SetEnumValue_NET("TriggerMode", (uint)MyCamera.MV_CAM_TRIGGER_MODE.MV_TRIGGER_MODE_ON);

                                // ch:触发源选择:0 - Line0; | en:Trigger source select:0 - Line0;
                                //           1 - Line1;
                                //           2 - Line2;
                                //           3 - Line3;
                                //           4 - Counter;
                                //           7 - Software;
                                if (cbSoftTrigger12.Checked || NormalizeTriggerMode(_jobs.myjob12.triggerMode) == "通讯触发")
                                {
                                    _cameraCtrl.Cameras[11].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_SOFTWARE);
                                    if (m_bGrabbing12)
                                    {
                                        bnTriggerExec12.Enabled = true;
                                    }
                                }
                                else
                                {
                                    _cameraCtrl.Cameras[11].MV_CC_SetEnumValue_NET("TriggerSource", (uint)MyCamera.MV_CAM_TRIGGER_SOURCE.MV_TRIGGER_SOURCE_LINE0);
                                }
                                cbSoftTrigger12.Enabled = true;

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.WriteLog(ex.Message + "触发切换12" + _jobs.myjob12.index);
                        }
                    }
            }
            }));   // ★G4：UI 线程收口 lambda 结尾（对应上面 this.Invoke(new Action(() => {）
            // ★C8 修复：原实现 12 路共用一个 try + 空 catch——任一路（如某路 block 缺 triggerZifu
            //   输入口）抛异常会让其后所有路都不再执行、静默沿用旧触发字符，通讯触发整链无声失配。
            //   改为逐路独立 try + 日志，单路异常不影响其它路；并先用 Inputs.Contains 做存在性检查。
            {
                var _mjArrTz = new Myjob[] { _jobs.myjob1, _jobs.myjob2, _jobs.myjob3, _jobs.myjob4, _jobs.myjob5, _jobs.myjob6, _jobs.myjob7, _jobs.myjob8, _jobs.myjob9, _jobs.myjob10, _jobs.myjob11, _jobs.myjob12 };
                for (int _ti = 0; _ti < _mjArrTz.Length; _ti++)
                {
                    var _mjTz = _mjArrTz[_ti];
                    if (_mjTz == null) continue;
                    try
                    {
                        if (NormalizeTriggerMode(_mjTz.triggerMode) == "通讯触发" && _mjTz.block != null && _mjTz.block.Inputs.Contains("triggerZifu"))
                            _mjTz.triggerZifu = _mjTz.block.Inputs["triggerZifu"].Value.ToString();
                    }
                    catch (Exception exTz)
                    {
                        _logger.WriteLog("相机" + (_ti + 1) + " triggerZifu 同步失败(不影响其它路): " + exTz.Message);
                    }
                }
            }


        }
        // ★第26轮#24：存图文件名消毒 + 同秒防覆盖。
        //   原名 = cuowuma + hhmmss + "#" + JobNumber，cuowuma 直接取 VisionPro
        //   block.Outputs["tishi"] 自由文本（Form1.cs:4714）。含 ':' '/' 换行等非法字符时
        //   CogImageFileBMP.Open 必抛，而整个方法只有一个大 try→写一行日志，NG 图从此永不落盘
        //   且界面毫无提示（质量追溯断链）。另外连续运行模式下 JobNumber(numberng) 不递增，
        //   同一秒内多帧文件名完全相同→后帧覆盖前帧，同样丢 NG 图。
        //   NG 原因统计表仍用原始 tishi 文本（Form1.cs:5014），此处只改文件名不改统计口径。
        private static readonly char[] _invalidNameChars = BuildInvalidNameChars();

        private static char[] BuildInvalidNameChars()
        {
            var cs = new List<char>(Path.GetInvalidFileNameChars());
            if (!cs.Contains('/')) cs.Add('/');
            return cs.ToArray();
        }

        // 写方与回构方（chatu_fangfa、相机2 列表打开）必须用同一规则，否则按名找不到图。
        internal static string SafeNamePart(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0) return "NG";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(c < 32 || Array.IndexOf(_invalidNameChars, c) >= 0 ? '_' : c);
            // Windows 会静默剥离文件名尾部的点和空格，不剥会让"写入名"与"回构名"不一致
            string r = sb.ToString().TrimEnd('.', ' ');
            if (r.Length == 0) return "NG";
            return r.Length > 50 ? r.Substring(0, 50) : r;
        }

        // ★第26轮#25：存图失败不再静默——累计计数 + 30 秒限流的日志与界面提示。
        //   原实现仅 _logger.WriteLog("存图方法"+msg)，磁盘满/共享路径断开时可连续数小时
        //   一张图都不落盘，操作员完全不知情。
        private long _cuntuFailTotal;
        private int _cuntuLastAlertTick;

        private void NoteSaveImageFailure(Exception ex, string Jobpath, string cuowuma)
        {
            long total = Interlocked.Increment(ref _cuntuFailTotal);
            int now = Environment.TickCount;
            int last = Volatile.Read(ref _cuntuLastAlertTick);
            if (last != 0 && unchecked(now - last) < 30000) return;
            // 并发多路只允许一路抢到本次告警窗口
            if (Interlocked.CompareExchange(ref _cuntuLastAlertTick, now, last) != last) return;
            string hint = SafeNamePart(cuowuma);
            _logger.WriteLog("存图失败(累计 " + total + " 张，请检查磁盘空间/路径可写性/文件名合法性) 目录="
                + Jobpath + " 名称前缀=" + hint + " 错误=" + ex.Message);
            string txt = "存图失败：图像未落盘(累计" + total + "张)，请检查磁盘空间与存图路径";
            try { SafeBeginInvoke(new Action(() => { try { label133.Text = txt; } catch { } })); } catch { }
        }

        // ★第90轮 P1-3：存图目录内存索引（替代每张图全目录枚举 + 逐文件取 LastWriteTime）。
        //   首次访问目录惰性扫描一次，之后只在队尾追加/队头淘汰；跨日由 Form1 统一 Clear。
        private readonly SaveDirectoryIndex _saveDirIndex = new SaveDirectoryIndex();

        private void cuntu_fangfa(int JobNumber, string Jobpath, string cuowuma,
            string temptime, ICogImage cogimage, bool unlimited, string dayFolder)
        {
            // 2026-09-06：写盘统一使用本地新建 CogImageFileBMP（原共享 myjob.Cogbmp 并发 Open/Append 冲突）。
            string dir = Jobpath + dayFolder;
            try
            {
                string[] time111 = temptime.Split(':');
                int ttt1 = int.Parse(time111[0] + time111[1] + time111[2]);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);   // 原目录缺失时枚举/Open 直接抛→整段被吞
                string stem = SafeNamePart(cuowuma) + ttt1 + "#" + JobNumber;
                string fullName = dir + "\\" + stem + ".bmp";
                for (int seq = 1; File.Exists(fullName) && seq <= 999; seq++)
                    fullName = dir + "\\" + stem + "+" + seq + ".bmp";
                if (!unlimited)
                {
                    // ★第90轮 P1-3：用内存索引判满与取最旧图，不再每张图全目录扫描。
                    //   阈值与原“FileLength < zhangshu”比较口径一致：int 文件数 < zhangshu 等价于
                    //   文件数 < ceil(zhangshu)；zhangshu<=0 时与原来一样每次都尝试淘汰最旧。
                    int maxFiles = (int)Math.Ceiling(zhangshu);
                    if (maxFiles < 0) maxFiles = 0;
                    string victim = _saveDirIndex.PickEvictionVictim(dir, maxFiles);
                    if (victim != null)
                    {
                        try { File.Delete(victim); }
                        catch (Exception exDel)
                        {
                            // ★第91轮：最旧图被看图软件占用删不掉时，只记限流日志并跳过淘汰继续写新图，
                            //   不能因旧图锁定就拒绝保存本张新图；索引失效，下次重扫仍会看到该文件。
                            WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                                "save-del-victim-" + dir, m => _logger.WriteLog(m),
                                "存图：最旧图删除失败（可能被占用），本次跳过淘汰继续写新图: " + victim
                                    + " " + exDel.Message, 10000);
                            _saveDirIndex.Invalidate(dir);
                        }
                    }
                }
                using (var writer = new CogImageFileBMP())
                {
                    writer.Open(fullName, CogImageFileModeConstants.Write);
                    writer.Append(cogimage);
                }
                _saveDirIndex.NotifyWritten(dir, fullName, unlimited);
            }
            catch (Exception ex)
            {
                // 写入/打开中途失败可能留下半成品或删除了旧图，索引与磁盘可能不一致→下次重扫一次。
                _saveDirIndex.Invalidate(dir);
                NoteSaveImageFailure(ex, Jobpath, cuowuma);
            }
        }
        private void chatu_fangfa(int jobhao, Myjob myjob, string list_time)
        {
            Task.Run(() =>
            {
                try
                {
                    string[] time111 = list_time.Split(':');
                    int ttt1 = int.Parse(time111[0] + time111[1] + time111[2]);
                    string ttt2 = time111[3];
                    int ttt3 = int.Parse(time111[4]);
                    // ★第60轮：改用窗体内预览，不再 Process.Start 图片再 Kill（单实例看图器会复用已开窗口，Kill 误伤）
                    string picPath = myjob.pathhead_ng + day1 + "\\" + SafeNamePart(ttt2) + ttt1 + "#" + ttt3 + ".bmp";
                    NgImagePreviewForm.ShowPreview(this, picPath, "第" + jobhao + "路 NG 图");
                }
                catch (Exception ex)
                { _logger.WriteLog(ex.Message + "图片显示" + jobhao); };
            });
        }
        // ★第90轮 P1-5：检测线程不直读 UI 控件——曝光文本框文本快照（UI 线程 TextChanged 维护）
        //   与转盘夹具号快照（UI/检测线程通过 Volatile 读写，UI 仅异步回显控件）。
        private readonly string[] _exposureTextSnapshot = new string[12];
        private int _zhuanpanJiajuValue = 1;
        /// <summary>★第91轮：检测线程异步回写 numericUpDown3 时置位，ValueChanged 不得把新快照倒灌回旧值
        /// （连续帧快于 UI 回显时会出现夹具号 2,3,2,3 非单调）。仅 UI 线程读写。</summary>
        private bool _zhuanpanEchoFromDetection;
        private void numericUpDown3_ValueChanged(object sender, EventArgs e)
        {
            try
            {
                // 只有用户手动改控件才反向同步快照；检测线程回显旧值时忽略，防止覆盖更新的夹具号。
                if (!_zhuanpanEchoFromDetection)
                    _zhuanpanJiajuValue = decimal.ToInt32(numericUpDown3.Value);
                if (_jobs.yunxing == false)
                    _jobs.myjob1.block.Inputs["jiajuhao"].Value = numericUpDown3.Value;
            }
            catch { }
        }
        private void jiankong_Huamian(Myjob myjob)
        {
            // ★G4 修复（2026-09-23）：ControlCollection 枚举器不做版本校验——循环内 Close() 会把窗体从
            //   panel1.Controls 移除，原 foreach 会静默跳过后一个元素（≥2 个嵌入式子窗时永远关不干净、
            //   旧 Form8 逐次堆积）。先快照收集再逐个关闭，并各自 try 防单窗关闭异常中断整轮。
            var formsToClose = new System.Collections.Generic.List<Form>();
            for (int ci = 0; ci < panel1.Controls.Count; ci++)
                if (panel1.Controls[ci] is Form) formsToClose.Add(panel1.Controls[ci] as Form);
            foreach (Form f in formsToClose)
            {
                try { f.Close(); } catch { }
            }
            Form8 frm8 = new Form8(myjob.block);
            frm8.TopLevel = false;
            frm8.FormBorderStyle = FormBorderStyle.None;
            frm8.Parent = this.panel1;
            frm8.Dock = DockStyle.Fill;
            frm8.Show();
            this.Invoke(new Action(() =>
            {
                groupBox1.Visible = false;
                groupBox5.Visible = false;
                groupBox7.Visible = false;
                groupBox8.Visible = false;
                groupBox18.Visible = false;
                groupBox19.Visible = false;
                groupBox20.Visible = false;
                groupBox21.Visible = false;
                groupBox22.Visible = false;
                groupBox27.Visible = false;
                groupBox28.Visible = false;
                groupBox29.Visible = false;
            }));
        }
        private void daoqi_jiankong()
        {
            int dayt = 0;
            int dayz = 0;
            int authV1 = 0;   // ★ 2026-09-07：授权到期日期（与 Form1_Load 同一门控口径）
            string zhongjian = "22";

            // ★第30轮（第31轮 W1 修正）：入口去抖。全仓唯一调用点是 timer2_Tick 的跨零点分支（Form1.cs:8530，
            //   正常每天一次），本方法每轮又要睡最多 6 秒重判并写 test.ini 同一键，所以只需挡住"时钟在两天
            //   之间来回摆"造成的连发。窗口必须以【上一次真正执行】为锚：原先写成 Exchange 先写后判，被跳过的
            //   调用同样把时间戳推到当下，窗口随调用滑动——调用间隔持续 <10s 时一次也进不去，跨零点那天的
            //   重判/门控同步/剩余天数告警全部丢失（要等下一次日期翻转，最坏 24 小时）。现改为先读判窗口、
            //   再用 CompareExchange 认领，认领失败即让位，跳过既不推时间戳也不写日志（连发时它本身就是刷屏源）。
            int thisTick = Environment.TickCount;
            int prevTick = Volatile.Read(ref _lastDaoqiTick);
            if (prevTick != 0 && unchecked(thisTick - prevTick) < 10000) return;
            if (System.Threading.Interlocked.CompareExchange(ref _lastDaoqiTick, thisTick, prevTick) != prevTick) return;

            string code = _config.ReadString("code1", "code2", "");
            // ★第29轮：与 Form1_Load 同口径，重试到 3 次（冷启动被杀软/索引占用可能读空）
            for (int codeAttempt = 0; codeAttempt < 2 && code == ""; codeAttempt++)
            {
                Thread.Sleep(100 * (codeAttempt + 1));
                code = _config.ReadString("code1", "code2", "");
            }
            if (code == "")
            {
                _logger.WriteLog("监控解码: 未读到加密码，配置文件可能损坏");
                return; // ★ 无code则直接返回，不再弹MessageBox（后台线程不能弹窗）
            }

            // ★第29轮：与 Form1_Load 同一套快照/重判助手——test.ini 三值与"今天"一次取，
            //   判为未通过且属于"时间可疑/数据未读到"时等 1s/2s/3s 重判，避免开机初期系统时间
            //   尚未联网校时就把正常授权判成到期。判定式未作任何改动。
            var auth = RejudgeUntilClockSettles("监控解码");
            _logger.WriteLog("监控解码: 授权信息 " + AuthDescribe(auth));
            string beizhu = duini.ReadString("1", "1", "");
            try { this.Invoke(new Action(() => { textBox7.Text = beizhu; })); } catch { }

            // ★ 过期警告：与解锁判定共用同一个 now 快照
            // ★第29轮：时间可疑或数据未读到不弹"剩余0天"（时钟被带到未来时 c1-today 会变负，属误报）
            try
            {
                if (auth.V1 > 0 && (auth.V1 - auth.Now) <= 1 && !auth.ClockUnreliable && !auth.DataMissing)
                {
                    int remain = Math.Max(0, auth.V1 - auth.Now);
                    daoqi = "软件剩余时间" + remain + "天，请联系厂家!";
                    _logger.WriteLog("监控解码: 过期警告触发, 剩余" + remain + "天");
                }
                else
                    daoqi = "";
            }
            catch (Exception ex)
            {
                _logger.WriteLog("监控解码: 过期警告异常: " + ex.Message);
            }

            // ★ 解码核心逻辑，全部用 TryParse + 防御性检查
            if (code != "" && code.Length >= 7)
            {
                try
                {
                    int offset = 0;
                    string last2 = code.Substring(code.Length - 2);
                    if (int.TryParse(last2, out offset) && offset >= 0 && offset + 5 <= code.Length)
                    {
                        string dateStr = code.Substring(offset, 5);
                        int parsedDate = 0;
                        if (int.TryParse(dateStr, out parsedDate))
                            dayt = parsedDate - auth.Now;
                        else
                            _logger.WriteLog("监控解码: 加密码日期段格式异常，无法解析");
                    }
                    else
                    {
                        _logger.WriteLog("监控解码: 加密码格式异常（偏移量无效）");
                        // 重试
                        code = _config.ReadString("code1", "code2", "");
                        if (code != "" && code.Length >= 7)
                        {
                            last2 = code.Substring(code.Length - 2);
                            if (int.TryParse(last2, out offset) && offset >= 0 && offset + 5 <= code.Length)
                            {
                                int parsedDate2 = 0;
                                int.TryParse(code.Substring(offset, 5), out parsedDate2);
                                dayt = parsedDate2 - auth.Now;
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
                        zhongjian = auth.Now.ToString();

                    // ★ 解锁判断（★第29轮：三值与 now 由同一个快照给出，判定式一字未改）
                    authV1 = auth.V1;
                    if (auth.Pass)
                        dayz = 1;
                    else
                    {
                        dayz = 0;
                        if (auth.ClockUnreliable)
                            _logger.WriteLog("监控解码: 本次未通过伴随[系统时间可疑]，判定式未放宽，仅记录");
                        if (auth.DataMissing)
                            _logger.WriteLog("监控解码: 本次未通过伴随[test.ini授权数据未读到]，判定式未放宽，仅记录");
                    }

                    // ★ 更新运行日期（★第29轮：限步前进，时钟被带到未来时不会把未来日期钉进 test.ini）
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
                                _logger.WriteLog("监控解码: 上次运行日限步回写为 " + AuthDateText(writtenDay)
                                    + "(系统日期=" + AuthDateText(auth.Now) + ")");
                            }
                        }
                        catch (Exception ex) { _logger.WriteLog("监控解码: 更新运行日期失败: " + ex.Message); }
                    }
                }
                catch (Exception ex)
                {
                    _logger.WriteLog("监控解码异常: " + ex.Message);
                }
            }
            try
            {
                day2 = GetCPUSerialnumber(zhongjian);
            }
            catch (Exception ex)
            {
                _logger.WriteLog(ex.Message + ":对比");
            };
            // ★ 2026-09-06 ④：同步授权过期门控，供 initialize_FormSet/bnOpen_Click 自动开相机前判断
            // ★ 2026-09-07：与 Form1_Load 同一口径 —— 授权数据读不到（authV1<=0）时不判为过期，
            //   避免把"读不到 test.ini"误判成"授权过期"而禁用功能。
            _authExpired = (authV1 > 0 && dayz == 0);
            _authNotVerifiedFailOpen = (dayz == 0 && !_authExpired);   // ★第32轮 A1：与启动侧同口径同步诊断标志
            if (dayz == 0)
            {
                // ★ 监控线程在后台运行，所有 UI 操作必须 Invoke 到 UI 线程。
                //   窗体正在关闭时 Invoke 会抛 ObjectDisposedException，必须捕获，避免后台任务异常。
                try
                {
                    this.Invoke(new Action(() =>
                    {
                    checkedListBox1.SetItemChecked(0, false);
                    checkedListBox1.SetItemChecked(1, false);
                    checkedListBox1.SetItemChecked(2, false);
                    checkedListBox1.SetItemChecked(3, false);
                    button2.Enabled = false;
                    button1.Enabled = false;
                    label12.Text = "加密中";
                    button5.Visible = true;
                    label172.Visible = true;
                    textBox7.Visible = true;
                    textBox4.Visible = true;
                    label172.Visible = true;
                    textBox7.Visible = true;
                    pictureBox1.Visible = true;
                    tableLayoutPanel1.Visible = false;
                    getCode();
                    _authEncryptedUiShown = true;
                    }));
                }
                catch (Exception exUi)
                {
                    _logger.WriteLog("监控解码: 刷新加密界面失败(窗体可能正在关闭): " + exUi.Message);
                }
            }
            else if (_authEncryptedUiShown)
            {
                // ★第29轮：判定通过但界面仍停在"加密中"（后台自愈重判通过 / 开机初期误判后已校时）
                //   则就地恢复，不需要重开软件。判定式未放宽：只有真正通过才走这里。
                _logger.WriteLog("监控解码: 判定通过且界面仍处于加密中，执行恢复");
                RestoreUiAfterAuthPass();
            }
        }
        #endregion

        #region 存图/统计根目录（单一设置，配置窗 tbRootDir）
        // ★上次写回 ini 的根目录：值没变就不重复写——防"失焦即无条件落盘"把现场曾经单独配过的
        //   statistics_root 一并改写成存图根（只点一下别处就可能静默覆盖）。
        private string _rootDirPersisted = null;
        /// <summary>存图/统计根目录文本框：双击弹出目录选择（与"可保存(天)"同属配置窗的存图设置）。</summary>
        private void tbRootDir_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            try
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "选择存图/统计的根目录：图片与统计 CSV 都放在它下面";
                    dlg.ShowNewFolderButton = true;
                    string cur = PathLayout.NormalizeRoot(tbRootDir.Text, PathLayout.DefaultImageRoot);
                    // ★修复（回审）：仅"本机盘符"路径才探测/预选——对已死的网络盘或 UNC，Directory.Exists
                    //   本身会长时间阻塞 UI 线程，以死链作浏览起点也会让对话框长时间无响应。非本机路径直接开默认位置。
                    if (IsLocalDrivePath(cur))
                    {
                        try { if (Directory.Exists(cur)) dlg.SelectedPath = cur; } catch { }
                    }
                    if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPath))
                    {
                        tbRootDir.Text = PathLayout.NormalizeRoot(dlg.SelectedPath, PathLayout.DefaultImageRoot);
                        // ★修复（全代码复审）：写回失败不再谎报"已保存"——原实现只记日志，
                        //   界面仍提示成功，现场重启后回落到旧值却以为生效。
                        if (PersistRootDir())
                        {
                            MessageBox.Show(this,
                                "已保存：" + tbRootDir.Text + "\r\n\r\n存图与统计 CSV 都改用这个根目录，重启软件后生效。",
                                "存图/统计根目录", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show(this,
                                "保存失败：配置文件无法写入（可能只读/被占用/磁盘满）。\r\n本次修改未生效，请检查后重试。",
                                "存图/统计根目录", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex) { _logger.WriteLog("选择存图根目录失败: " + ex.Message); }
        }

        /// <summary>文本框失去焦点时落盘（与"可保存(天)"在值变化时写 ini 同口径；不弹窗）。</summary>
        private void tbRootDir_Leave(object sender, EventArgs e)
        {
            PersistRootDir();
        }

        /// <summary>把文本框的根目录写回 ini：pathhead_root 与 statistics_root 写**同一值**——
        /// 现场只要一个根目录（设置越少越不易错）。
        /// ★修复（回审）：加"值没变就不写"守卫——原先失焦即无条件落盘，会把现场**曾经单独配过**的
        ///   statistics_root 一并改写成存图根；只点一下别处就可能被静默覆盖，故只在真正改了根目录时才写。
        /// 生效值在启动期一次性读取，故改后需重启。</summary>
        private bool PersistRootDir()
        {
            try
            {
                string raw = (tbRootDir.Text ?? "").Trim();
                if (raw.Length == 0)
                {
                    // 清空视为"改回默认"，避免写出空值让下次启动落到不可预期处
                    raw = PathLayout.DefaultImageRoot;
                    tbRootDir.Text = raw;
                }
                string norm = PathLayout.NormalizeRoot(raw, PathLayout.DefaultImageRoot);
                if (norm == _rootDirPersisted) return true;   // ★值没变：不写，避免失焦即覆盖原有统计根
                _config.WriteString("camera", "pathhead_root", norm);
                _config.WriteString("camera", "statistics_root", norm);
                _rootDirPersisted = norm;
                _logger.WriteLog("配置窗：存图/统计根目录已写为 " + norm + "（重启后生效）");
                return true;
            }
            catch (Exception ex)
            {
                _logger.WriteLog("写回存图根目录失败: " + ex.Message);
                return false;
            }
        }

        /// <summary>当前值是否"本机盘符"路径。用于避免对已死网络盘/UNC 做探测——Directory.Exists 对
        /// 死链会长时间阻塞 UI，浏览对话框以死链为起点同样会长时间无响应。</summary>
        private static bool IsLocalDrivePath(string p)
        {
            try
            {
                if (string.IsNullOrEmpty(p)) return false;
                if (p.StartsWith("\\\\")) return false;   // UNC
                string root = Path.GetPathRoot(p);
                return !string.IsNullOrEmpty(root) && root.Length >= 2 && root[1] == ':' && char.IsLetter(root[0]);
            }
            catch { return false; }
        }
        #endregion

        #region 第74轮：每相机显示模式（VisionPro 结果 / 原图+结果文字覆盖）

        private readonly bool[] _rawDisplayEnabled = new bool[12];
        private readonly Label[] _rawResultLabel = new Label[12];
        private readonly ContextMenuStrip[] _rawDisplayMenu = new ContextMenuStrip[12];
        private readonly string[] _rawResultText = new string[12];
        private readonly int[] _rawResultArgb = new int[12];
        private readonly Size[] _rawPreviewSize = new Size[12];
        private readonly bool[] _rawFirstFrameLogged = new bool[12];
        private readonly int[] _rawLastEnqueueTick = new int[12];
        // ★第88轮：原图结果文字刷新改为“脏标记 + UI_monitor 统一刷新”（约10Hz，每路最小间隔100ms），
        //   检测线程每帧只写快照并置脏，不再每帧 BeginInvoke 重绘标签，避免12路连续运行时UI线程CPU飙升。
        private readonly int[] _rawTextDirty = new int[12];
        private readonly int[] _rawLastLabelRefreshTick = new int[12];
        private readonly bool[] _rawFallbackActive = new bool[12];
        private readonly bool[] _rawHasFrame = new bool[12];
        // ch:第79轮：原图模式跳过了每帧 CreateLastRunRecord；切回结果时若没有新检测，ActiveX 里可能
        //   根本没有可显示的 Record。每路只保留最近一次成功创建的 record 引用，切回时先重新挂载。
        private readonly ICogRecord[] _lastResultRecord = new ICogRecord[12];
        private readonly CogToolBlock[] _lastResultBlock = new CogToolBlock[12];
        // ch:第81轮：block.Run 后，最近一次 CreateLastRunRecord 之前置 1。
        //   原图模式会跳过逐帧 record 创建；切回结果时若仍为 1，绝不能把进入原图前的旧 record 当最新结果复用。
        private readonly int[] _resultRecordDirty = new int[12];
        private readonly int[] _resultRecordVersion = new int[12];
        private readonly int[] _resultRestoreInFlight = new int[12];
        private readonly int[] _displayEpoch = new int[12];
        // ch:第78轮：LockBits 采样缓冲按路复用。每路 getrecord 由 recordBusy 串行，
        //   因此同一槽位不会并发进入 BuildRawPreviewBitmap；避免每帧在 LOH 上反复分配目标缓冲。
        private readonly byte[][] _rawSrcRowBuffers = new byte[12][];
        private readonly byte[][] _rawDstBuffers = new byte[12][];
        // ★第90轮 P1-5：原图缩放的“目标列 → 源列”映射表（按路复用，随预览宽度增长）。
        private readonly int[][] _rawXMapBuffers = new int[12][];
        private const int RawDisplayIntervalMs = 100; // 与正泰一致：每路最多 10fps 预览，首帧不受限
        private EventHandler[] _cameraDoubleClickHandlers;
        private volatile int _activeRoiEditSlot = -1;

        /// <summary>启动读取每相机显示模式。RawCameraN 缺省时继承旧全局键 RawImageMode，保证升级行为不变。</summary>
        private void LoadCameraDisplayModes()
        {
            bool legacyRaw = false;
            try
            {
                legacyRaw = (_config.ReadString("Display", "RawImageMode", "0") ?? "").Trim() == "1";
            }
            catch { }
            for (int i = 0; i < 12; i++)
            {
                bool defaultValue = legacyRaw;
                string value = "0";
                try
                {
                    value = (_config.ReadString("Display", "RawCamera" + (i + 1), defaultValue ? "1" : "0") ?? "").Trim();
                }
                catch { value = defaultValue ? "1" : "0"; }
                if (value != "0" && value != "1")
                {
                    _logger.WriteLog("显示配置 RawCamera" + (i + 1) + "=\"" + value + "\" 非法（仅允许 0/1），已回退 " + (defaultValue ? "1" : "0"));
                    value = defaultValue ? "1" : "0";
                }
                _rawDisplayEnabled[i] = value == "1";
                _rawResultArgb[i] = Color.Yellow.ToArgb();
            }

            _cameraDoubleClickHandlers = new EventHandler[]
            {
                cogRecordDisplay1_DoubleClick, cogRecordDisplay2_DoubleClick, cogRecordDisplay3_DoubleClick,
                cogRecordDisplay4_DoubleClick, cogRecordDisplay5_DoubleClick, cogRecordDisplay6_DoubleClick,
                cogRecordDisplay7_DoubleClick, cogRecordDisplay8_DoubleClick, cogRecordDisplay9_DoubleClick,
                cogRecordDisplay10_DoubleClick, cogRecordDisplay11_DoubleClick, cogRecordDisplay12_DoubleClick
            };

            // ROI 勾选后 myjob.roi 会阻止 record 渲染；这里在原勾选处理器之后追加显示模式切换，
            // 进入 ROI 立即露出 CogRecordDisplay，退出后恢复该路原先选择的显示方式。
            var roiBoxes = new KeyValuePair<int, CheckBox>[]
            {
                new KeyValuePair<int, CheckBox>(0, checkBox26),
                new KeyValuePair<int, CheckBox>(1, checkBox62),
                new KeyValuePair<int, CheckBox>(2, checkBox63),
                new KeyValuePair<int, CheckBox>(3, checkBox64),
                new KeyValuePair<int, CheckBox>(4, checkBox65),
                new KeyValuePair<int, CheckBox>(5, checkBox66),
                new KeyValuePair<int, CheckBox>(6, checkBox67),
                new KeyValuePair<int, CheckBox>(7, checkBox68),
                new KeyValuePair<int, CheckBox>(8, checkBox72),
                new KeyValuePair<int, CheckBox>(9, checkBox78),
                new KeyValuePair<int, CheckBox>(10, checkBox84),
                new KeyValuePair<int, CheckBox>(11, checkBox90)
            };
            foreach (var pair in roiBoxes)
            {
                int slot = pair.Key;
                pair.Value.CheckedChanged += delegate { ApplyCameraDisplayMode(slot); };
            }

            // ★复审修复：菜单 Checked 的程序化赋值（注销/权限刷新）不会触发 Click，
            //   必须监听 CheckedChanged 才能保证 _activeRoiEditSlot 与菜单实际状态一致。
            rOI设置ToolStripMenuItem.CheckedChanged += delegate
            {
                SetRoiMenuEditSlot(rOI设置ToolStripMenuItem.Checked ? 0 : -1);
            };

            for (int i = 0; i < 12; i++)
                ApplyCameraDisplayMode(i);
        }

        /// <summary>该路是否正在进行 ROI 交互。所有会重设 Record 的异步上屏都必须避让，
        /// 否则即使检测线程跳过了渲染，排队中的旧 record 或“补取 record”仍可能清掉刚添加的手柄。</summary>
        private bool IsRoiInteractionActive(int slot)
        {
            if (slot < 0 || slot >= 12) return false;
            if (slot == _activeRoiEditSlot) return true;
            try
            {
                var jobs = _jobs;
                return jobs != null && jobs.Myjobs != null && slot < jobs.Myjobs.Length
                    && jobs.Myjobs[slot] != null && jobs.Myjobs[slot].roi;
            }
            catch { return false; }
        }

        /// <summary>该路当前是否真正使用原图：用户选择原图，且没有正在进行的 ROI 交互。</summary>
        private bool IsRawDisplayActive(int slot)
        {
            if (slot < 0 || slot >= 12 || !Volatile.Read(ref _rawDisplayEnabled[slot])) return false;
            return !IsRoiInteractionActive(slot);
        }

        /// <summary>检测线程写入本帧结果快照；字符串赋值为原子引用，UI 只读取不可变文本。
        /// ★第86轮：耗时改为端到端“拍照触发→出结果”(latencyMs)，不再是仅算法 RunStatus.ProcessingTime。</summary>
        private void SetRawResultSnapshot(int slot, string output1, string output3, double latencyMs)
        {
            if (slot < 0 || slot >= 12 || !Volatile.Read(ref _rawDisplayEnabled[slot])) return;
            string result = output3;
            if (string.IsNullOrWhiteSpace(result) || result == "空") result = output1;
            if (string.IsNullOrWhiteSpace(result) || result == "空") result = "--";
            result = result.Trim();
            _rawResultText[slot] = "相机" + (slot + 1) + "    " + result
                + "    " + string.Format(CultureInfo.InvariantCulture, "{0:0.0} ms", latencyMs);
            string upper = result.ToUpperInvariant();
            Color color;
            if (upper == "ACCEPT" || upper == "OK")
                color = Color.LimeGreen;
            else if (upper == "REJECT" || upper == "NG")
                color = Color.Red;
            else
                color = Color.Yellow;
            Volatile.Write(ref _rawResultArgb[slot], color.ToArgb());
        }

        /// <summary>创建原图宿主、结果覆盖 Label 与两种显示模式共用的右键菜单（只在 UI 线程调用）。</summary>
        private void EnsureRawHost(int slot)
        {
            if (slot < 0 || slot >= 12 || _cogDisplay == null || _cogDisplay[slot] == null) return;
            var cd = _cogDisplay[slot];
            if (_rawDisplayMenu[slot] == null)
            {
                var menu = new ContextMenuStrip();
                menu.Opening += delegate { UpdateDisplayMenuChecks(slot); };

                var itemRecord = new ToolStripMenuItem("VisionPro 结果（ROI/叠加）");
                itemRecord.Tag = new DisplayMenuTag(slot, false, false);
                itemRecord.Click += DisplayModeMenuItem_Click;

                var itemRaw = new ToolStripMenuItem("原图 + 结果文字覆盖");
                itemRaw.Tag = new DisplayMenuTag(slot, true, false);
                itemRaw.Click += DisplayModeMenuItem_Click;

                var itemAllRaw = new ToolStripMenuItem("全部相机使用原图");
                itemAllRaw.Tag = new DisplayMenuTag(slot, true, true);
                itemAllRaw.Click += DisplayModeMenuItem_Click;

                var itemAllRecord = new ToolStripMenuItem("全部相机使用 VisionPro 结果");
                itemAllRecord.Tag = new DisplayMenuTag(slot, false, true);
                itemAllRecord.Click += DisplayModeMenuItem_Click;

                menu.Items.Add(itemRecord);
                menu.Items.Add(itemRaw);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(itemAllRaw);
                menu.Items.Add(itemAllRecord);
                _rawDisplayMenu[slot] = menu;
                cd.ContextMenuStrip = menu;
            }

            if (_rawBox[slot] != null) return;
            var pb = new PictureBox();
            pb.SizeMode = PictureBoxSizeMode.Zoom;
            pb.BackColor = Color.FromArgb(255, 60, 60, 60);
            _rawPreviewSize[slot] = cd.ClientSize;
            // ★第80轮（真机复现实锤）：TLP 同格放入 PictureBox 后，GetCellPosition 仍读 0,0，
            //   但 GetPositionFromControl/Bounds 已被布局到第 1 列。继续设置 Cell 无法解决。
            //   先在原单元格放唯一视口 Panel，再把 Cog 与 PB 都移入 Panel 并 Dock=Fill；
            //   外层 TLP 只看到一个图像控件，右侧按钮列保持原结构。
            var tlp = cd.Parent as TableLayoutPanel;
            if (tlp != null && _rawViewport[slot] == null)
            {
                var cell = tlp.GetCellPosition(cd);
                if (cell.Column < 0 || cell.Row < 0 || tlp.GetControlFromPosition(cell.Column, cell.Row) != cd)
                    cell = tlp.GetPositionFromControl(cd);
                if (cell.Column < 0 || cell.Row < 0 || tlp.GetControlFromPosition(cell.Column, cell.Row) != cd)
                    cell = new TableLayoutPanelCellPosition(0, 0);

                var viewport = new Panel();
                viewport.Dock = DockStyle.Fill;
                viewport.Margin = cd.Margin;
                viewport.Padding = Padding.Empty;
                viewport.BackColor = Color.FromArgb(255, 60, 60, 60);
                tlp.Controls.Add(viewport, cell.Column, cell.Row);
                tlp.SetCellPosition(viewport, cell);
                tlp.SetColumnSpan(viewport, tlp.GetColumnSpan(cd));
                tlp.SetRowSpan(viewport, tlp.GetRowSpan(cd));
                // 先加 viewport，再把 cd 移入，避免原单元格短暂无图像控件。
                viewport.Controls.Add(cd);
                cd.Dock = DockStyle.Fill;
                // 外边距已由 viewport 承担；Cog 在视口内不再重复留 2px，避免画面比迁移前再缩小一圈。
                cd.Margin = Padding.Empty;
                _rawViewport[slot] = viewport;
            }
            Control imageParent = _rawViewport[slot] ?? cd.Parent;
            pb.Parent = imageParent;
            pb.Dock = DockStyle.Fill;
            pb.Margin = Padding.Empty;
            if (_rawViewport[slot] == null && imageParent != null)
            {
                pb.Bounds = cd.Bounds;
                pb.Anchor = cd.Anchor;
            }
            var handler = _cameraDoubleClickHandlers != null && slot < _cameraDoubleClickHandlers.Length
                ? _cameraDoubleClickHandlers[slot] : null;
            if (handler != null) pb.DoubleClick += handler;
            pb.ContextMenuStrip = _rawDisplayMenu[slot];
            pb.Resize += delegate
            {
                Size client = pb.ClientSize;
                if (client.Width >= 32 && client.Height >= 32) _rawPreviewSize[slot] = client;
            };

            var label = new Label();
            label.Dock = DockStyle.Top;
            label.Height = 28;
            label.TextAlign = ContentAlignment.MiddleRight;
            Font labelFont = new Font("微软雅黑", 10F, FontStyle.Bold);
            label.Font = labelFont;
            // ★复审修复：字体由所属 Label 持有，并在 Label 自身 Dispose 时释放；
            //   不再由窗体在子控件销毁前提前释放共享字体。
            label.Disposed += delegate { try { labelFont.Dispose(); } catch { } };
            label.BackColor = Color.FromArgb(170, 0, 0, 0);
            label.ForeColor = Color.Yellow;
            label.Text = "相机" + (slot + 1);
            if (handler != null) label.DoubleClick += handler;
            label.ContextMenuStrip = _rawDisplayMenu[slot];
            pb.Controls.Add(label);
            _rawResultLabel[slot] = label;
            _rawBox[slot] = pb;
        }

        /// <summary>第78轮：与正泰 BuildPreviewBitmap 同口径的 LockBits 稀疏采样缩放。
        /// 只支持相机直出的 8bpp 灰度和 24bpp；其他格式返回 null，由调用方走 ICogImage 兜底。
        /// 源 Bitmap 仍归检测线程所有，本方法只读取；返回独立小图，调用方负责交接/Dispose。</summary>
        private Bitmap BuildRawPreviewBitmap(int slot, Bitmap src)
        {
            if (src == null || src.Width <= 0 || src.Height <= 0) return null;
            if (slot < 0 || slot >= 12) return null;
            int sw = src.Width, sh = src.Height;
            PixelFormat fmt = src.PixelFormat;
            bool mono = fmt == PixelFormat.Format8bppIndexed;
            bool color = fmt == PixelFormat.Format24bppRgb;
            if (!mono && !color) return null;

            Bitmap dst = null;
            try
            {
                Size box = _rawPreviewSize[slot];
                int boxW = box.Width >= 32 ? box.Width : 480;
                int boxH = box.Height >= 32 ? box.Height : 270;
                // ch:与 PictureBox.Zoom 一致：等比完整显示，不放大、不裁剪。
                double scale = Math.Min(boxW / (double)sw, boxH / (double)sh);
                if (scale > 1.0) scale = 1.0;
                int dw = Math.Max(1, (int)(sw * scale));
                int dh = Math.Max(1, (int)(sh * scale));

                // ch:小图/无需缩小时仍生成独立 24bpp 副本，避免把 8bpp 索引图直接交给 UI
                //   （UI 不共享源 Bitmap，源在 getrecord 返回后即释放）。
                dst = new Bitmap(dw, dh, PixelFormat.Format24bppRgb);
                BitmapData sd = null;
                BitmapData dd = null;
                try
                {
                    sd = src.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, fmt);
                    dd = dst.LockBits(new Rectangle(0, 0, dw, dh), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                    int srcStride = sd.Stride;
                    int srcRowBytes = Math.Abs(srcStride);
                    byte[] srcRow = _rawSrcRowBuffers[slot];
                    if (srcRow == null || srcRow.Length < srcRowBytes)
                    {
                        srcRow = new byte[srcRowBytes];
                        _rawSrcRowBuffers[slot] = srcRow;
                    }
                    int dstStride = dd.Stride;
                    int dstBytes = dstStride * dh;
                    byte[] dstBuf = _rawDstBuffers[slot];
                    if (dstBuf == null || dstBuf.Length < dstBytes)
                    {
                        dstBuf = new byte[dstBytes];
                        _rawDstBuffers[slot] = dstBuf;
                    }
                    // ★第90轮 P1-5：不再整图填背景色——每行有效像素（dw*3 字节）都会被覆盖，
                    //   只需在写每行时补齐行尾对齐 padding；同时预计算水平源坐标映射表，
                    //   避免逐像素浮点乘除与边界判断（高帧率 12 路时是主要 CPU 热点之一）。
                    int[] xMap = _rawXMapBuffers[slot];
                    if (xMap == null || xMap.Length < dw)
                    {
                        xMap = new int[dw];
                        _rawXMapBuffers[slot] = xMap;
                    }
                    double sx = sw / (double)dw;
                    for (int x = 0; x < dw; x++)
                    {
                        int srcX = (int)((x + 0.5) * sx);
                        if (srcX < 0) srcX = 0;
                        else if (srcX >= sw) srcX = sw - 1;
                        xMap[x] = srcX;
                    }
                    double sy = sh / (double)dh;
                    for (int y = 0; y < dh; y++)
                    {
                        int srcY = (int)((y + 0.5) * sy);
                        if (srcY < 0) srcY = 0;
                        else if (srcY >= sh) srcY = sh - 1;
                        IntPtr srcRowPtr = IntPtr.Add(sd.Scan0, srcY * srcStride);
                        Marshal.Copy(srcRowPtr, srcRow, 0, srcRowBytes);
                        int dstRow = y * dstStride;
                        for (int x = 0; x < dw; x++)
                        {
                            int srcX = xMap[x];
                            int di = dstRow + x * 3;
                            if (mono)
                            {
                                byte v = srcRow[srcX];
                                dstBuf[di] = v;
                                dstBuf[di + 1] = v;
                                dstBuf[di + 2] = v;
                            }
                            else
                            {
                                int si = srcX * 3;
                                dstBuf[di] = srcRow[si];
                                dstBuf[di + 1] = srcRow[si + 1];
                                dstBuf[di + 2] = srcRow[si + 2];
                            }
                        }
                        // 行尾对齐 padding 只写一次（有效像素区已全量覆盖）
                        for (int p = dstRow + dw * 3; p < dstRow + dstStride; p++)
                        {
                            dstBuf[p] = 60;
                        }
                    }
                    Marshal.Copy(dstBuf, 0, dd.Scan0, dstBytes);
                }
                finally
                {
                    if (dd != null) dst.UnlockBits(dd);
                    if (sd != null) src.UnlockBits(sd);
                }
                return dst;
            }
            catch (Exception ex)
            {
                if (dst != null) { try { dst.Dispose(); } catch { } }
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "raw-preview-build-" + slot,
                    m => _logger.WriteLog(m),
                    "相机" + (slot + 1) + " 原图预览生成失败: " + ex.Message, 10000);
                return null;
            }
        }

        /// <summary>★第86轮/第88轮：原图模式结果/耗时文字刷新彻底与图片渲染解耦。
        /// 检测线程每帧只更新快照并置脏标记；由 UI_monitor 在 UI 线程每路最多约10Hz（间隔100ms）刷新标签，
        /// 不依赖图片是否获准渲染/_renderBusy/原图10fps节拍，也不产生每帧BeginInvoke与重绘。</summary>
        private void UpdateRawResultText(int slot, string output1, string output3, double latencyMs)
        {
            if (slot < 0 || slot >= 12 || !Volatile.Read(ref _rawDisplayEnabled[slot])) return;
            // 先保存结果：首帧 ShowRawFrame 可能晚于检测结束才执行，上屏时直接读这份最新文本。
            SetRawResultSnapshot(slot, output1, output3, latencyMs);
            Volatile.Write(ref _rawTextDirty[slot], 1);
        }

        /// <summary>★第88轮：UI 线程（UI_monitor 标签相位）批量刷新所有脏标记的原图结果标签。
        /// 每路最小刷新间隔 100ms（约10Hz），与 1224 版 5fps 相比仍更流畅，但相比每检测帧刷新大幅降低CPU。</summary>
        private void RefreshDirtyRawResultLabels()
        {
            int now = Environment.TickCount;
            for (int slot = 0; slot < 12; slot++)
            {
                if (Volatile.Read(ref _rawTextDirty[slot]) == 0) continue;
                int last = _rawLastLabelRefreshTick[slot];
                if (last != 0 && unchecked(now - last) < 100) continue;   // 留脏，下一个 UI 周期再刷
                // ★第91轮：标签隐藏时不清脏标记也不更新时间戳，恢复可见后的首个周期会补刷最新快照。
                var label = _rawResultLabel[slot];
                if (label == null || label.IsDisposed || !label.Visible) continue;
                Volatile.Write(ref _rawTextDirty[slot], 0);
                _rawLastLabelRefreshTick[slot] = now;
                RefreshRawResultLabel(slot);
            }
        }

        private void RefreshRawResultLabel(int slot)
        {
            if (slot < 0 || slot >= 12) return;
            var label = _rawResultLabel[slot];
            if (label == null || label.IsDisposed || !label.Visible) return;
            string text = _rawResultText[slot];
            if (!string.IsNullOrEmpty(text) && !string.Equals(label.Text, text)) label.Text = text;
            Color color = Color.FromArgb(Volatile.Read(ref _rawResultArgb[slot]));
            if (label.ForeColor.ToArgb() != color.ToArgb()) label.ForeColor = color;
        }

        /// <summary>第78轮：在 block.Run() 之前把本帧原图投递到 UI。
        /// 返回 true 表示“本帧原图已处理”（未到节拍/上一帧仍在显示/已成功投递），
        /// 调用方据此跳过检测后的第二次取图；返回 false 表示预览生成失败或投递失败，保留检测后 record 兜底。
        /// ★第86轮：检测线程关键路径保护——只接受已就绪的在线源位图（不再为无源帧在 Run 前做 ToBitmap 全图转换），
        /// 且投递失败返回 false 让检测后路径兜底，绝不让“第一张图要等整套工具跑完”以外的问题影响检测。</summary>
        private bool TryQueueRawPreviewBeforeRun(int slot, Bitmap source)
        {
            if (slot < 0 || slot >= 12 || !IsRawDisplayActive(slot)) return false;
            if (source == null) return false;
            int epoch = CaptureDisplayEpoch(slot);
            int now = Environment.TickCount;
            if (_rawLastEnqueueTick[slot] != 0
                && unchecked(now - _rawLastEnqueueTick[slot]) < RawDisplayIntervalMs)
                return true; // 本帧按节拍丢弃，但检测后也不再重复生成
            if (System.Threading.Interlocked.CompareExchange(ref _renderBusy[slot], 1, 0) != 0)
                return true; // 上一帧还在 UI 单飞中，避免消息队列积压

            _rawLastEnqueueTick[slot] = now;
            Bitmap preview = BuildRawPreviewBitmap(slot, source);
            if (preview == null)
            {
                Volatile.Write(ref _renderBusy[slot], 0);
                return false;
            }
            if (!TryBeginInvoke(() => ShowRawFrame(slot, preview, epoch)))
            {
                preview.Dispose();
                Volatile.Write(ref _renderBusy[slot], 0);
                return false;
            }
            return true;
        }

        private int CaptureDisplayEpoch(int slot)
        {
            return Volatile.Read(ref _displayEpoch[slot]);
        }

        private void InvalidateDisplayEpoch(int slot)
        {
            if (slot < 0 || slot >= 12) return;
            System.Threading.Interlocked.Increment(ref _displayEpoch[slot]);
        }

        private sealed class DisplayMenuTag
        {
            public readonly int Slot;
            public readonly bool Raw;
            public readonly bool All;
            public DisplayMenuTag(int slot, bool raw, bool all) { Slot = slot; Raw = raw; All = all; }
        }

        private void DisplayModeMenuItem_Click(object sender, EventArgs e)
        {
            var item = sender as ToolStripMenuItem;
            var tag = item == null ? null : item.Tag as DisplayMenuTag;
            if (tag == null) return;
            if (tag.All)
            {
                for (int i = 0; i < 12; i++) SetCameraRawMode(i, tag.Raw, true);
                _logger.WriteLog("显示模式：全部相机切换为" + (tag.Raw ? "原图+结果文字" : "VisionPro 结果"));
            }
            else
            {
                SetCameraRawMode(tag.Slot, tag.Raw, true);
                _logger.WriteLog("相机" + (tag.Slot + 1) + " 显示模式切换为" + (tag.Raw ? "原图+结果文字" : "VisionPro 结果"));
            }
        }

        private void UpdateDisplayMenuChecks(int slot)
        {
            var menu = _rawDisplayMenu[slot];
            if (menu == null || menu.Items.Count < 2) return;
            menu.Items[0].Text = (!_rawDisplayEnabled[slot] ? "● " : "○ ") + "VisionPro 结果（ROI/叠加）";
            menu.Items[1].Text = (_rawDisplayEnabled[slot] ? "● " : "○ ") + "原图 + 结果文字覆盖";
        }

        /// <summary>切换某一路显示模式；persist=true 时立即写 code.ini，重启后保持。</summary>
        private void SetCameraRawMode(int slot, bool raw, bool persist)
        {
            if (slot < 0 || slot >= 12) return;
            _rawDisplayEnabled[slot] = raw;
            if (persist)
            {
                try { _config.WriteString("Display", "RawCamera" + (slot + 1), raw ? "1" : "0"); }
                catch (Exception ex) { _logger.WriteLog("保存 RawCamera" + (slot + 1) + " 失败: " + ex.Message); }
            }
            ApplyCameraDisplayMode(slot);
        }

        /// <summary>ROI 菜单（相机1 模板匹配 ROI）打开期间强制 VisionPro，关闭后恢复原选择。</summary>
        private void SetRoiMenuEditSlot(int slot)
        {
            int previous = _activeRoiEditSlot;
            _activeRoiEditSlot = slot;
            if (previous >= 0 && previous != slot) ApplyCameraDisplayMode(previous);
            if (slot >= 0) ApplyCameraDisplayMode(slot);
        }

        /// <summary>是否真正显示 PictureBox。切到原图但首帧尚未到达、或本帧显式回退 VisionPro 时为 false，
        /// 避免把已有画面隐藏成空白。UI 线程读取；Image 引用只在 UI 线程更换。</summary>
        private bool ShouldShowRawHost(int slot)
        {
            if (slot < 0 || slot >= 12 || !IsRawDisplayActive(slot) || _rawFallbackActive[slot]) return false;
            return Volatile.Read(ref _rawHasFrame[slot]);
        }

        /// <summary>按当前选择与 ROI 状态显示/隐藏原图宿主。可在任意线程调用，UI 工作统一封送。</summary>
        private void ApplyCameraDisplayMode(int slot)
        {
            if (slot < 0 || slot >= 12) return;
            if (IsDisposed || Disposing) return;
            try
            {
                if (InvokeRequired)
                {
                    try { BeginInvoke(new Action<int>(ApplyCameraDisplayMode), slot); } catch { }
                    return;
                }
                EnsureRawHost(slot);
                var pb = _rawBox[slot];
                var cd = _cogDisplay[slot];
                if (pb == null || cd == null) return;
                Size displaySize = pb.ClientSize;
                if (displaySize.Width >= 32 && displaySize.Height >= 32) _rawPreviewSize[slot] = displaySize;
                // ★第79轮（对照正泰）：CogRecordDisplay 是 ActiveX 宿主，反复 Visible=false/true 后在部分
                //   现场机器上会出现白底、不重绘、Z 序异常。显示模式切换不再改它的 Visible；
                //   它只由 display() 按“该相机流程是否启用”统一显隐。
                bool showRawHost = ShouldShowRawHost(slot);
                bool wasRawVisible = pb.Visible;
                pb.Visible = showRawHost;
                if (showRawHost)
                {
                    var label = _rawResultLabel[slot];
                    if (label != null)
                    {
                        string text = _rawResultText[slot];
                        if (!string.IsNullOrEmpty(text)) label.Text = text;
                        label.ForeColor = Color.FromArgb(Volatile.Read(ref _rawResultArgb[slot]));
                    }
                    // 仅在“从结果切到原图”的那一次调整 Z 序，绝不在每帧 ShowRawFrame 里 BringToFront。
                    if (!wasRawVisible) pb.BringToFront();
                }
                else
                {
                    // ROI 临时切回结果：原 CheckedChanged 处理器已经在 cd 上添加/移除交互图形，
                    // 这里绝不能重新设置 cd.Record，否则可能清掉刚创建的 ROI 手柄。
                    bool roiActive = slot == _activeRoiEditSlot;
                    try
                    {
                        var roiJob = _jobs != null && _jobs.Myjobs != null && slot < _jobs.Myjobs.Length
                            ? _jobs.Myjobs[slot] : null;
                        if (roiJob != null && roiJob.roi) roiActive = true;
                    }
                    catch { }
                    if (roiActive)
                    {
                        pb.Visible = false;
                        cd.Invalidate();
                        return;
                    }
                    bool rawRequested = Volatile.Read(ref _rawDisplayEnabled[slot]);
                    // 用户仍选择原图、只是首帧未到：保留当前 VisionPro 画面，不做结果恢复。
                    bool rawWaitingFirstFrame = rawRequested
                        && !Volatile.Read(ref _rawHasFrame[slot]) && !_rawFallbackActive[slot];
                    if (rawWaitingFirstFrame) return;
                    // 本帧原图生成失败后正临时显示 VisionPro 回退图。此时菜单/ROI 状态重入不能把它
                    // 当成“用户已切回结果”，否则会补取并挂载 record；等下一张原图到达后再盖回即可。
                    if (rawRequested && _rawFallbackActive[slot]) return;
                    _rawFallbackActive[slot] = false;
                    RestoreResultViewAfterRaw(slot, cd);
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("相机" + (slot + 1) + " 切换显示模式失败: " + ex.Message);
            }
        }

        /// <summary>当前是否允许把某一版 record 赋给 ActiveX。必须同时排除方案/流程切换与 ROI 交互。
        /// 连续检测时允许显示“最近一次已生成的 record”，不能因下一帧已开始就全部丢弃，否则会显示饥饿。
        /// 仅在 UI 线程调用。</summary>
        private bool CanApplyResultRecordOnUi(int slot, CogToolBlock expectedBlock, int epoch)
        {
            if (slot < 0 || slot >= 12 || epoch != CaptureDisplayEpoch(slot)) return false;
            if (IsRoiInteractionActive(slot)) return false;
            var jobs = _jobs;
            var job = jobs != null && jobs.Myjobs != null && slot < jobs.Myjobs.Length ? jobs.Myjobs[slot] : null;
            if (job == null) return false;
            if (expectedBlock != null && !object.ReferenceEquals(job.block, expectedBlock)) return false;
            return true;
        }

        /// <summary>第81轮：登记当前 block 刚创建的运行 record。先写 record/block，再清脏标记，
        /// UI 才能依据脏标记判断缓存是否仍对应当前 block 的最近一次 Run。</summary>
        private void RememberResultRecord(int slot, CogToolBlock block, ICogRecord record)
        {
            if (slot < 0 || slot >= 12) return;
            _lastResultRecord[slot] = record;
            _lastResultBlock[slot] = block;
            System.Threading.Interlocked.Increment(ref _resultRecordVersion[slot]);
            System.Threading.Volatile.Write(ref _resultRecordDirty[slot], 0);
        }

        /// <summary>第79轮：从原图切回结果时恢复 ActiveX 画面。
        /// 只有“当前 block 最近一次 Run 的 record 已生成”时才同步复用缓存；原图模式跳过了逐帧
        /// record 创建时，缓存已过期，必须在后台取得当前 block 的 LastRunRecord，不能回闪旧件。
        /// 后台取记录必须占 recordBusy，避免与 block.Run 并发；忙则跳过，下一次检测会正常刷新结果。</summary>
        private void RestoreResultViewAfterRaw(int slot, CogRecordDisplay cd)
        {
            var jobs = _jobs;
            var job = jobs != null && jobs.Myjobs != null && slot < jobs.Myjobs.Length ? jobs.Myjobs[slot] : null;
            var block = job == null ? null : job.block;
            int epoch = CaptureDisplayEpoch(slot);
            bool canReuse = false;
            try
            {
                var last = _lastResultRecord[slot];
                canReuse = last != null && block != null
                    && object.ReferenceEquals(_lastResultBlock[slot], block)
                    && Volatile.Read(ref _resultRecordDirty[slot]) == 0;
                if (canReuse && CanApplyResultRecordOnUi(slot, block, epoch))
                {
                    cd.DrawingEnabled = false;
                    cd.Record = last;
                    cd.BackColor = Color.FromArgb(255, 60, 60, 60);
                    cd.DrawingEnabled = true;
                    cd.Invalidate();
                }
                else if (!canReuse)
                {
                    // 不把旧 record 再挂一遍；保留当前画面作为临时背景，等最新 record 补取完成。
                    cd.Invalidate();
                }
            }
            catch (Exception ex)
            {
                _logger.WriteLog("相机" + (slot + 1) + " 切回结果重挂 record 失败: " + ex.Message);
                try { cd.Refresh(); } catch { }
            }

            if (job == null || block == null || canReuse) return;
            if (System.Threading.Interlocked.CompareExchange(ref _resultRestoreInFlight[slot], 1, 0) != 0) return;
            // 方案切换会替换 block；后台取记录前捕获本次引用，UI 上屏前再确认它仍是当前 block。
            System.Threading.Tasks.Task.Run(() =>
            {
                bool claimed = false;
                bool lifecycleEntered = false;
                try
                {
                    // 与 block.Run 同属检测事务：切方案/关闭的 WaitForIdle 必须等待本取记录动作结束，
                    // 否则 manager1.Shutdown 可能与 CreateLastRunRecord 并发访问旧 COM 对象。
                    lifecycleEntered = _inspectionLifecycle.TryEnter();
                    if (!lifecycleEntered) return;
                    // 切回结果可能恰逢检测占用令牌。有限等待，避免“这次没补取 + 下一帧又被限速丢弃”
                    // 导致停止后永远停在旧画面；等待期间方案切换/关闭会通过 lifecycle 与 epoch 让本任务退出。
                    for (int waitMs = 0; waitMs < 2000; waitMs += 20)
                    {
                        claimed = System.Threading.Interlocked.CompareExchange(ref job.recordBusy, 1, 0) == 0;
                        if (claimed) break;
                        if (_disposingFlag || epoch != CaptureDisplayEpoch(slot)
                            || !object.ReferenceEquals(job.block, block)) return;
                        System.Threading.Thread.Sleep(20);
                    }
                    if (!claimed || !object.ReferenceEquals(job.block, block) || epoch != CaptureDisplayEpoch(slot)) return;
                    ICogRecord rec;
                    // 等待令牌期间，检测可能已经生成了更新的 record；直接复用，避免再创建一版重复记录。
                    if (Volatile.Read(ref _resultRecordDirty[slot]) == 0
                        && object.ReferenceEquals(_lastResultBlock[slot], block)
                        && _lastResultRecord[slot] != null)
                        rec = _lastResultRecord[slot];
                    else
                    {
                        rec = CreateResultRecordByIndex(block, slot);
                        if (rec == null || !object.ReferenceEquals(job.block, block) || epoch != CaptureDisplayEpoch(slot)) return;
                        RememberResultRecord(slot, block, rec);
                    }
                    int recordVersion = Volatile.Read(ref _resultRecordVersion[slot]);
                    if (IsDisposed || Disposing || _disposingFlag) return;
                    TryBeginInvoke(() =>
                    {
                        try
                        {
                            if (IsRawDisplayActive(slot) || _rawBox[slot] == null || _rawBox[slot].Visible) return;
                            if (!CanApplyResultRecordOnUi(slot, block, epoch)) return;
                            // 补取期间若已有更新的逐帧 record 生成，本补取结果已过期，不能覆盖新画面。
                            if (recordVersion != Volatile.Read(ref _resultRecordVersion[slot])) return;
                            cd.DrawingEnabled = false;
                            cd.Record = rec;
                            cd.BackColor = Color.FromArgb(255, 60, 60, 60);
                            cd.DrawingEnabled = true;
                            // 仅新流程首次显示时 Fit；同一流程补取记录不重复改变用户已调整的缩放。
                            if (job.fit == 0)
                            {
                                cd.Fit(true);
                                job.fit = 1;
                            }
                            cd.Invalidate();
                        }
                        catch (Exception exUi)
                        {
                            _logger.WriteLog("相机" + (slot + 1) + " 切回结果补显 record 失败: " + exUi.Message);
                        }
                    });
                }
                catch (Exception ex)
                {
                    // 尚未 Run 过的 block 可能没有 LastRunRecord，属正常边界；下一帧检测会刷新。
                    WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                        "raw-restore-record-" + slot,
                        m => _logger.WriteLog(m),
                        "相机" + (slot + 1) + " 切回结果补取 record 失败（下次检测自动恢复）: " + ex.Message,
                        10000);
                }
                finally
                {
                    if (claimed) System.Threading.Volatile.Write(ref job.recordBusy, 0);
                    if (lifecycleEntered) _inspectionLifecycle.Exit();
                    System.Threading.Volatile.Write(ref _resultRestoreInFlight[slot], 0);
                }
            });
        }

        /// <summary>方案/流程卸载前清除旧显示引用。调用方必须已完成检测与补取事务排空，
        /// 且随后会替换 block；避免旧方案 record 被再次挂载，也避免字段强引用阻碍 COM 回收。</summary>
        private void ClearDisplayForSchemeChange()
        {
            for (int i = 0; i < 12; i++)
            {
                InvalidateDisplayEpoch(i);
                _lastResultRecord[i] = null;
                _lastResultBlock[i] = null;
                System.Threading.Interlocked.Increment(ref _resultRecordVersion[i]);
                System.Threading.Volatile.Write(ref _resultRecordDirty[i], 0);
                // 上一轮可能有已投递但尚未执行的显示委托；复位单飞门控，避免新方案首帧被永久挡住。
                System.Threading.Volatile.Write(ref _renderBusy[i], 0);
                _rawHasFrame[i] = false;
                _rawFallbackActive[i] = false;
                _rawResultText[i] = null;
                _rawLastEnqueueTick[i] = 0;
                _rawLastLabelRefreshTick[i] = 0;   // ★第91轮：切方案清刷新节拍，避免新方案首标签被旧节拍延迟
                System.Threading.Volatile.Write(ref _rawTextDirty[i], 0);
                _rawSrcRowBuffers[i] = null;
                _rawDstBuffers[i] = null;
                var pb = _rawBox[i];
                if (pb != null && !pb.IsDisposed)
                {
                    try
                    {
                        var old = pb.Image as Bitmap;
                        pb.Image = null;
                        if (old != null) old.Dispose();
                        pb.Visible = false;
                    }
                    catch { }
                }
                var label = _rawResultLabel[i];
                if (label != null && !label.IsDisposed)
                {
                    try
                    {
                        label.Text = "相机" + (i + 1);
                        label.ForeColor = Color.Yellow;
                    }
                    catch { }
                }
                var cd = _cogDisplay != null && i < _cogDisplay.Length ? _cogDisplay[i] : null;
                if (cd != null && !cd.IsDisposed)
                {
                    try { cd.Record = null; } catch { }
                }
            }
        }

        /// <summary>方案/作业初始化后，旧 record 不得在“切回结果”时重新挂到新 block 的画面上。</summary>
        private void ClearLastResultRecords()
        {
            Array.Clear(_lastResultRecord, 0, _lastResultRecord.Length);
            Array.Clear(_lastResultBlock, 0, _lastResultBlock.Length);
            for (int i = 0; i < 12; i++)
            {
                System.Threading.Interlocked.Increment(ref _resultRecordVersion[i]);
                System.Threading.Volatile.Write(ref _resultRecordDirty[i], 0);
            }
        }

        /// <summary>只使某一路的最近 record 失效（切换该路流程时使用，不影响其他相机）。</summary>
        private void ClearLastResultRecord(int slot)
        {
            if (slot < 0 || slot >= 12) return;
            _lastResultRecord[slot] = null;
            _lastResultBlock[slot] = null;
            System.Threading.Interlocked.Increment(ref _resultRecordVersion[slot]);
            System.Threading.Volatile.Write(ref _resultRecordDirty[slot], 0);
        }

        #endregion

        #region 第85轮：每相机结果图记录索引选择

        // ★第85轮：每路结果图显示使用 CreateLastRunRecord().SubRecords[index] 中的哪一个子记录。
        //   默认 0（与历史行为一致）；配置键 code.ini [cameraN] record_index，非法/越界统一回退 0。
        //   运行时还必须按每次 LastRunRecord 的实际 SubRecords.Count 校验，不能只在启动时校验一次。
        private readonly int[] _resultRecordIndex = new int[12];
        // 每路最近一次“索引越界回退 0”的提示键，避免每帧刷日志。
        private readonly string[] _resultIndexWarnKey = new string[12];
        private readonly NumericUpDown[] _recordIndexNud = new NumericUpDown[12];
        private const int ResultRecordIndexMax = 999;

        /// <summary>启动读取每路结果记录索引；缺失按 0，非整数或超出 0~999 按 0 并记日志。</summary>
        private void LoadResultRecordIndexes()
        {
            for (int slot = 0; slot < 12; slot++)
            {
                int index = 0;
                string raw = null;
                try { raw = _config.ReadString("camera" + (slot + 1), "record_index", "0"); }
                catch { raw = null; }
                string trimmed = (raw ?? "").Trim();
                if (!int.TryParse(trimmed, out index) || index < 0 || index > ResultRecordIndexMax)
                {
                    // 键缺失走默认 "0" 不提示；只有现场改坏/手改非法值才点名，避免正常启动刷日志。
                    if (trimmed.Length > 0 && trimmed != "0")
                    {
                        try
                        {
                            _logger.WriteLog("相机" + (slot + 1) + " 配置的结果图记录索引 \"" + raw
                                + "\" 非法（须 0~" + ResultRecordIndexMax + " 整数），已回退 0");
                        }
                        catch { }
                    }
                    index = 0;
                }
                System.Threading.Volatile.Write(ref _resultRecordIndex[slot], index);
            }
        }

        /// <summary>把当前 12 个索引控件值写入 code.ini（“保存参数”兜底落盘）。</summary>
        private void SaveResultRecordIndexes()
        {
            for (int slot = 0; slot < 12; slot++)
            {
                int index = System.Threading.Volatile.Read(ref _resultRecordIndex[slot]);
                var nud = _recordIndexNud[slot];
                if (nud != null && !nud.IsDisposed)
                {
                    try { index = decimal.ToInt32(nud.Value); }
                    catch { index = 0; }
                }
                if (index < 0 || index > ResultRecordIndexMax) index = 0;
                try { _config.WriteString("camera" + (slot + 1), "record_index", index.ToString()); }
                catch (Exception ex)
                {
                    try { _logger.WriteLog("相机" + (slot + 1) + " 保存结果图记录索引失败: " + ex.Message); } catch { }
                }
            }
        }

        /// <summary>在 12 个相机配置页底部各放一个索引控件（动态创建，避免改动巨大的 Designer 文件）。</summary>
        private void InitializeResultRecordIndexControls()
        {
            Control[] pages =
            {
                tabPage1, tabPage2, tabPage3, tabPage4, tabPage7, tabPage8,
                tabPage9, tabPage10, tabPage11, tabPage12, tabPage13, tabPage14
            };
            for (int slot = 0; slot < 12 && slot < pages.Length; slot++)
            {
                Control page = pages[slot];
                if (page == null || page.IsDisposed) continue;
                try
                {
                    // 各相机页都开了 AutoScroll，贴到现有内容最下方，确保不遮挡任何已有控件。
                    int bottom = 0;
                    foreach (Control child in page.Controls)
                    {
                        if (child == null) continue;
                        if (child.Bottom > bottom) bottom = child.Bottom;
                    }
                    int top = bottom + 6;

                    var label = new Label();
                    label.AutoSize = true;
                    label.Text = "结果图记录索引(0起，越界回退0):";
                    label.Location = new Point(12, top + 4);

                    var nud = new NumericUpDown();
                    nud.Minimum = 0;
                    nud.Maximum = ResultRecordIndexMax;
                    nud.Size = new Size(64, 21);
                    nud.Name = "nudResultRecordIndex" + (slot + 1);
                    nud.Tag = slot;

                    int initial = System.Threading.Volatile.Read(ref _resultRecordIndex[slot]);
                    if (initial < 0 || initial > ResultRecordIndexMax) initial = 0;
                    nud.Value = initial;

                    page.Controls.Add(label);
                    page.Controls.Add(nud);
                    // PreferredSize 立即按文本计算宽度，避免 AutoSize 尚未布局时 label.Right 偏小导致重叠。
                    nud.Location = new Point(12 + label.PreferredSize.Width + 8, top);
                    // 初始化完成后再挂事件，避免赋值触发写盘/刷新。
                    nud.ValueChanged += ResultRecordIndexNud_ValueChanged;
                    _recordIndexNud[slot] = nud;
                }
                catch (Exception ex)
                {
                    try { _logger.WriteLog("相机" + (slot + 1) + " 创建结果图记录索引控件失败: " + ex.Message); } catch { }
                }
            }
        }

        /// <summary>索引控件变化：立即更新内存值、落盘，并让结果画面按新索引刷新。</summary>
        private void ResultRecordIndexNud_ValueChanged(object sender, EventArgs e)
        {
            var nud = sender as NumericUpDown;
            if (nud == null || nud.IsDisposed) return;
            int slot = -1;
            try { if (nud.Tag != null) slot = Convert.ToInt32(nud.Tag); }
            catch { slot = -1; }
            if (slot < 0 || slot >= 12) return;

            int index;
            try { index = decimal.ToInt32(nud.Value); }
            catch { index = 0; }
            if (index < 0 || index > ResultRecordIndexMax) index = 0;
            System.Threading.Volatile.Write(ref _resultRecordIndex[slot], index);
            try { _config.WriteString("camera" + (slot + 1), "record_index", index.ToString()); }
            catch (Exception ex)
            {
                try { _logger.WriteLog("相机" + (slot + 1) + " 保存结果图记录索引失败: " + ex.Message); } catch { }
            }
            ApplyResultRecordIndexChange(slot, index);
        }

        /// <summary>索引变化后：清该路缓存；若结果模式且已有结果画面，立即后台补取一次新索引画面。</summary>
        private void ApplyResultRecordIndexChange(int slot, int index)
        {
            if (slot < 0 || slot >= 12) return;
            bool hadResult = _lastResultRecord[slot] != null;
            ClearLastResultRecord(slot);
            try { _logger.WriteLog("相机" + (slot + 1) + " 结果图记录索引改为 " + index + "（越界自动回退0）"); }
            catch { }
            // 原图模式下显示的是采集原图，不依赖结果记录；切回结果或下一帧检测会自然使用新索引。
            // 结果模式下若之前有结果画面，复用既有补取流程立即刷新；运行中若补取抢不到令牌，下一帧也会刷新。
            if (!hadResult || IsRawDisplayActive(slot)) return;
            var cd = _cogDisplay != null && slot < _cogDisplay.Length ? _cogDisplay[slot] : null;
            if (cd != null && !cd.IsDisposed) RestoreResultViewAfterRaw(slot, cd);
        }

        /// <summary>按每路配置的索引创建结果记录：越界/异常回退 0；SubRecords 为空返回 null（调用方保留上一帧）。</summary>
        private ICogRecord CreateResultRecordByIndex(CogToolBlock block, int slot)
        {
            if (slot < 0 || slot >= 12) return null;
            if (block == null)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "result-record-null-block-" + slot, m => _logger.WriteLog(m),
                    "相机" + (slot + 1) + " 结果记录创建失败：流程块为空", 10000);
                return null;
            }
            ICogRecord lastRun = block.CreateLastRunRecord();
            if (lastRun == null)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "result-record-null-lastrun-" + slot, m => _logger.WriteLog(m),
                    "相机" + (slot + 1) + " 结果记录为空（LastRunRecord 为 null），保留上一帧", 10000);
                return null;
            }
            var subRecords = lastRun.SubRecords;
            if (subRecords == null || subRecords.Count <= 0)
            {
                WindowsFormsApplication1.Core.Logging.RateLimitedLog.ThrottledMessage(
                    "result-record-empty-" + slot, m => _logger.WriteLog(m),
                    "相机" + (slot + 1) + " 当前 LastRun 记录无子记录，保留上一帧", 10000);
                return null;
            }
            int requested = System.Threading.Volatile.Read(ref _resultRecordIndex[slot]);
            int actualIndex = requested;
            if (actualIndex < 0 || actualIndex >= subRecords.Count)
            {
                actualIndex = 0;
                string warnKey = "record-index-" + slot + "-" + requested + "-" + subRecords.Count;
                if (!string.Equals(_resultIndexWarnKey[slot], warnKey, StringComparison.Ordinal))
                {
                    _resultIndexWarnKey[slot] = warnKey;
                    try
                    {
                        _logger.WriteLog("相机" + (slot + 1) + " 结果图记录索引 " + requested
                            + " 超出当前 LastRun 子记录范围（0~" + (subRecords.Count - 1) + "），已回退索引 0");
                    }
                    catch { }
                }
            }
            else
            {
                _resultIndexWarnKey[slot] = null;
            }
            return subRecords[actualIndex];
        }

        #endregion
    }
}
