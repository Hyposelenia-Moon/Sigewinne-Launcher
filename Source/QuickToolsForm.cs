using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Principal;
using System.Windows.Forms;

namespace MengxinLauncher
{
    /// <summary>「玩法与快捷」分区里的二级设置窗：快捷操作模式（预设帧率切换 / 加减帧率）与连点器。</summary>
    internal sealed class QuickToolsForm : Form
    {
        private const int W = 960;
        private const int H = 792;
        private readonly float _s = Theme.UiScale;

        private static readonly RectangleF CardA = new RectangleF(28f, 100f, 904f, 352f);
        private static readonly RectangleF CardB = new RectangleF(28f, 464f, 904f, 250f);

        private readonly QuickToolsConfig _cfg;
        private readonly Action<QuickToolsConfig> _onChanged;

        private ToggleSwitch _quickMaster;
        private ToggleSwitch _switchToggle;
        private ToggleSwitch _adjustToggle;
        private ToggleSwitch _autoMaster;
        private NumberStepper _stepStepper;
        private HotkeyBox _incBox;
        private HotkeyBox _decBox;
        private readonly NumberStepper[] _slotFps = new NumberStepper[QuickToolsConfig.SlotCount];
        private readonly HotkeyBox[] _slotKeys = new HotkeyBox[QuickToolsConfig.SlotCount];
        private readonly PillButton[] _modeButtons = new PillButton[3];
        private HotkeyBox _triggerBox;
        private HotkeyBox _clickBox;
        private HotkeyBox _stopBox;
        private IconButton _closeIcon;
        private PillButton _doneBtn;

        private string _statusText = null;
        private Color _statusColor = Theme.TextMuted;
        private bool _loading;

        public QuickToolsForm(QuickToolsConfig source, Action<QuickToolsConfig> onChanged)
        {
            _cfg = source != null ? source.Clone() : new QuickToolsConfig();
            _onChanged = onChanged;
            Text = "快捷操作与连点器";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size((int)Math.Round(W * _s), (int)Math.Round(H * _s));
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = Theme.WindowBg;
            Font = Theme.FontBody;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            BuildControls();
            Theme.ScaleControlTree(this, _s);
            LoadToUi();
        }

        private void BuildControls()
        {
            _closeIcon = new IconButton(true, Theme.WindowBg);
            _closeIcon.Location = new Point(W - 16 - _closeIcon.Width, 14);
            _closeIcon.Click += delegate { Close(); };
            Controls.Add(_closeIcon);

            // Card A：快捷操作模式
            _quickMaster = MakeToggle(856, 114);
            _quickMaster.CheckedChanged += delegate
            {
                if (_loading) return;
                _cfg.QuickFpsEnabled = _quickMaster.Checked;
                SetStatus(_cfg.QuickFpsEnabled ? "快捷操作模式已开启（游戏运行时响应快捷键）。" : "快捷操作模式已关闭。", _cfg.QuickFpsEnabled ? Theme.Success : Theme.TextMuted);
                PushConfig();
            };

            _switchToggle = MakeToggle(856, 194);
            _switchToggle.CheckedChanged += delegate
            {
                if (_loading) return;
                _cfg.SwitchPresetsEnabled = _switchToggle.Checked;
                PushConfig();
            };

            _adjustToggle = MakeToggle(856, 252);
            _adjustToggle.CheckedChanged += delegate
            {
                if (_loading) return;
                _cfg.AdjustEnabled = _adjustToggle.Checked;
                PushConfig();
            };

            _stepStepper = MakeStepper(1, 100, 428, 246, 108, _cfg.AdjustStep);
            _stepStepper.ValueChanged += delegate
            {
                if (_loading) return;
                _cfg.AdjustStep = _stepStepper.Value;
                PushConfig();
            };

            _incBox = MakeKeyBox(_cfg.IncreaseKey, false, 586, 246, 96);
            _incBox.KeyChanged += delegate
            {
                if (_loading) return;
                _cfg.IncreaseKey = _incBox.VirtualKey;
                SetStatus("增加帧率快捷键已设为：" + KeyText.Describe(_cfg.IncreaseKey), Theme.Success);
                PushConfig();
            };

            _decBox = MakeKeyBox(_cfg.DecreaseKey, false, 732, 246, 96);
            _decBox.KeyChanged += delegate
            {
                if (_loading) return;
                _cfg.DecreaseKey = _decBox.VirtualKey;
                SetStatus("减少帧率快捷键已设为：" + KeyText.Describe(_cfg.DecreaseKey), Theme.Success);
                PushConfig();
            };

            for (int i = 0; i < QuickToolsConfig.SlotCount; i++)
            {
                int index = i;
                int x = 52 + i * 286;
                _slotFps[i] = MakeStepper(QuickToolsConfig.MinSlotFps, QuickToolsConfig.MaxFps, x, 378, 122, _cfg.SlotFps[i]);
                _slotFps[i].ValueChanged += delegate
                {
                    if (_loading) return;
                    _cfg.SlotFps[index] = _slotFps[index].Value;
                    PushConfig();
                };

                _slotKeys[i] = MakeKeyBox(_cfg.SlotKeys[i], true, x + 136, 378, 122);
                _slotKeys[i].KeyChanged += delegate
                {
                    if (_loading) return;
                    _cfg.SlotKeys[index] = _slotKeys[index].VirtualKey;
                    SetStatus(_cfg.SlotKeys[index] > 0
                        ? string.Format("槽位 {0} 快捷键已设为：{1}", index + 1, KeyText.Describe(_cfg.SlotKeys[index]))
                        : string.Format("槽位 {0} 快捷键已清除（未绑定）", index + 1), Theme.Success);
                    PushConfig();
                };
            }

            // Card B：连点器
            _autoMaster = MakeToggle(856, 480);
            _autoMaster.CheckedChanged += OnAutoMasterChanged;

            string[] modeNames = new string[] { "键盘", "鼠标左键", "鼠标右键" };
            int[] modeX = new int[] { 52, 142, 252 };
            int[] modeW = new int[] { 82, 102, 102 };
            for (int i = 0; i < 3; i++)
            {
                int mode = i;
                PillButton btn = new PillButton(Theme.CardBg);
                btn.Text = modeNames[i];
                btn.Font = Theme.FontSmall;
                btn.Size = new Size(modeW[i], 30);
                btn.Location = new Point(modeX[i], 568);
                btn.FillColor = Color.White;
                btn.HoverColor = Color.FromArgb(255, 244, 241);
                btn.BorderColor = Color.FromArgb(239, 219, 213);
                btn.TextColor = Color.FromArgb(138, 113, 113);
                btn.SelectedFillColor = Theme.AccentPink;
                btn.SelectedTextColor = Color.White;
                btn.CornerRadius = 9f;
                btn.Click += delegate { OnModeClick(mode); };
                Controls.Add(btn);
                _modeButtons[i] = btn;
            }

            _triggerBox = MakeKeyBox(_cfg.TriggerKey, false, 52, 628, 270);
            _triggerBox.KeyChanged += delegate
            {
                if (_loading) return;
                _cfg.TriggerKey = _triggerBox.VirtualKey;
                SetStatus("连点器触发键已设为：" + KeyText.Describe(_cfg.TriggerKey), Theme.Success);
                PushConfig();
            };

            _stopBox = MakeKeyBox(_cfg.StopKey, true, 328, 628, 270);
            _stopBox.KeyChanged += delegate
            {
                if (_loading) return;
                _cfg.StopKey = _stopBox.VirtualKey;
                if (_cfg.StopKey == 0)
                {
                    if (_cfg.AutoClickerMode != 0 || _cfg.AutoClickerEnabled)
                    {
                        _cfg.AutoClickerMode = 0;
                        _cfg.AutoClickerEnabled = false;
                        _autoMaster.SetCheckedSilent(false);
                        UpdateModeUi();
                        SetStatus("停止快捷键已清除，鼠标连点已切回键盘模式并关闭连点器。", Theme.Warning);
                    }
                    else SetStatus("停止快捷键已清除（启用鼠标连点前必须先设置）。", Theme.TextMuted);
                }
                else SetStatus("连点器停止快捷键已设为：" + KeyText.Describe(_cfg.StopKey), Theme.Success);
                PushConfig();
            };

            _clickBox = MakeKeyBox(_cfg.ClickKey, false, 604, 628, 270);
            _clickBox.KeyChanged += delegate
            {
                if (_loading) return;
                _cfg.ClickKey = _clickBox.VirtualKey;
                SetStatus("键盘连点键已设为：" + KeyText.Describe(_cfg.ClickKey), Theme.Success);
                PushConfig();
            };

            _doneBtn = new PillButton(Theme.WindowBg);
            _doneBtn.Text = "完成";
            _doneBtn.Font = Theme.FontBodyBold;
            _doneBtn.Size = new Size(110, 38);
            _doneBtn.Location = new Point(W - 28 - 110, 728);
            _doneBtn.FillColor = Theme.AccentPink;
            _doneBtn.HoverColor = Color.FromArgb(242, 137, 154);
            _doneBtn.BorderColor = Color.Transparent;
            _doneBtn.DrawBorder = false;
            _doneBtn.TextColor = Color.White;
            _doneBtn.CornerRadius = 10f;
            _doneBtn.Click += delegate { Close(); };
            Controls.Add(_doneBtn);
        }

        private ToggleSwitch MakeToggle(int x, int y)
        {
            ToggleSwitch t = new ToggleSwitch();
            t.Size = new Size(52, 28);
            t.Location = new Point(x, y);
            t.BackColor = Theme.CardBg;
            Controls.Add(t);
            return t;
        }

        private NumberStepper MakeStepper(int min, int max, int x, int y, int width, int value)
        {
            NumberStepper s = new NumberStepper(min, max, 1, value);
            s.Size = new Size(width, 34);
            s.Location = new Point(x, y);
            s.BackColor = Theme.CardBg;
            Controls.Add(s);
            return s;
        }

        private HotkeyBox MakeKeyBox(int key, bool allowNone, int x, int y, int width)
        {
            HotkeyBox b = new HotkeyBox(key, allowNone);
            b.Size = new Size(width, 34);
            b.Location = new Point(x, y);
            b.BackColor = Theme.CardBg;
            Controls.Add(b);
            return b;
        }

        private void LoadToUi()
        {
            _loading = true;
            _quickMaster.SetCheckedSilent(_cfg.QuickFpsEnabled);
            _switchToggle.SetCheckedSilent(_cfg.SwitchPresetsEnabled);
            _adjustToggle.SetCheckedSilent(_cfg.AdjustEnabled);
            _stepStepper.SetValueSilent(_cfg.AdjustStep);
            _incBox.SetKeySilent(_cfg.IncreaseKey);
            _decBox.SetKeySilent(_cfg.DecreaseKey);
            for (int i = 0; i < QuickToolsConfig.SlotCount; i++)
            {
                _slotFps[i].SetValueSilent(_cfg.SlotFps[i]);
                _slotKeys[i].SetKeySilent(_cfg.SlotKeys[i]);
            }
            _autoMaster.SetCheckedSilent(_cfg.AutoClickerEnabled);
            _triggerBox.SetKeySilent(_cfg.TriggerKey);
            _stopBox.SetKeySilent(_cfg.StopKey);
            _clickBox.SetKeySilent(_cfg.ClickKey);
            UpdateModeUi();
            _loading = false;
        }

        private void UpdateModeUi()
        {
            for (int i = 0; i < _modeButtons.Length; i++) _modeButtons[i].Selected = (i == _cfg.AutoClickerMode);
            _clickBox.Enabled = (_cfg.AutoClickerMode == AutoClickerService.ModeKeyboard);
        }

        private static string ModeName(int mode)
        {
            if (mode == AutoClickerService.ModeMouseLeft) return "鼠标左键";
            if (mode == AutoClickerService.ModeMouseRight) return "鼠标右键";
            return "键盘";
        }

        private void OnAutoMasterChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            if (_autoMaster.Checked)
            {
                if (_cfg.AutoClickerMode != AutoClickerService.ModeKeyboard && _cfg.StopKey == 0)
                {
                    _autoMaster.SetCheckedSilent(false);
                    _cfg.AutoClickerEnabled = false;
                    SetStatus("鼠标连点模式必须先设置停止快捷键。", Theme.Danger);
                    return;
                }
                if (!IsAdministrator())
                {
                    DialogResult r = MessageBox.Show(this,
                        "连点器会模拟系统级鼠标 / 键盘输入。\r\n\r\n当前启动器未以管理员身份运行：如果游戏是以管理员权限启动的，Windows 可能会拦截连点输入，导致游戏内无效。\r\n\r\n仍要启用连点器吗？",
                        "连点器", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r != DialogResult.Yes)
                    {
                        _autoMaster.SetCheckedSilent(false);
                        _cfg.AutoClickerEnabled = false;
                        return;
                    }
                }
                _cfg.AutoClickerEnabled = true;
                SetStatus("连点器已启用 · 当前模式：" + ModeName(_cfg.AutoClickerMode), Theme.Success);
            }
            else
            {
                _cfg.AutoClickerEnabled = false;
                SetStatus("连点器已关闭。", Theme.TextMuted);
            }
            PushConfig();
        }

        private void OnModeClick(int mode)
        {
            if (_cfg.AutoClickerMode == mode) return;
            if (mode != AutoClickerService.ModeKeyboard && _cfg.StopKey == 0)
            {
                SetStatus("鼠标连点模式必须先设置停止快捷键。", Theme.Danger);
                return;
            }
            _cfg.AutoClickerMode = mode;
            UpdateModeUi();
            if (_cfg.AutoClickerEnabled) SetStatus("连点模式已切换为：" + ModeName(mode), Theme.Success);
            PushConfig();
        }

        private void PushConfig()
        {
            _cfg.Normalize();
            Action<QuickToolsConfig> h = _onChanged;
            if (h != null) h(_cfg.Clone());
        }

        private void SetStatus(string text, Color color)
        {
            _statusText = text;
            _statusColor = color;
            Invalidate(new Rectangle((int)Math.Round(28 * _s), (int)Math.Round(720 * _s),
                (int)Math.Round((W - 56) * _s), (int)Math.Round(52 * _s)));
        }

        /// <summary>由主窗体在连点器被停止快捷键关闭后调用（UI 线程）。</summary>
        public void NotifyStoppedByHotkey()
        {
            _cfg.AutoClickerEnabled = false;
            _autoMaster.SetCheckedSilent(false);
            SetStatus("连点器已通过停止快捷键关闭。", Theme.Warning);
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        private void UpdateWindowRegion()
        {
            Region old = Region;
            using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0, 0, Width, Height), 18f * _s))
            {
                Region = new Region(path);
            }
            if (old != null) old.Dispose();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateWindowRegion();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 56f * _s)
            {
                WindowNative.ReleaseCapture();
                WindowNative.SendMessage(Handle, WindowNative.WM_NCLBUTTONDOWN, (IntPtr)WindowNative.HTCAPTION, IntPtr.Zero);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.ScaleTransform(_s, _s);

            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.WindowBg, Theme.WindowBgBottom, 90f))
            {
                g.FillRectangle(bg, new Rectangle(0, 0, W, H));
            }

            using (GraphicsPath frame = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
            {
                GraphicsState state = g.Save();
                g.SetClip(frame, CombineMode.Intersect);
                using (SolidBrush blob = new SolidBrush(Color.FromArgb(38, 248, 191, 173)))
                {
                    g.FillEllipse(blob, W - 310f, -140f, 430f, 310f);
                }
                using (SolidBrush blob2 = new SolidBrush(Color.FromArgb(44, 247, 225, 202)))
                {
                    g.FillEllipse(blob2, W - 240f, H - 210f, 320f, 300f);
                }
                g.Restore(state);
            }

            // 头部
            SigewinneIcons.Draw(g, SigewinneIcons.RibbonBow, new RectangleF(34f, 26f, 38f, 38f));
            Theme.DrawText(g, "快捷操作与连点器", Theme.FontBrand, Theme.TextPrimary, 88f, 24f);
            Theme.DrawText(g, "属于「玩法与快捷」分区 · 设置即时保存", Theme.FontSmall, Theme.TextMuted, 90f, 62f);

            DrawCardA(g);
            DrawCardB(g);

            // 底部状态 / 提示
            Color footerColor = _statusText != null ? _statusColor : Theme.TextMuted;
            string footerText = _statusText != null ? _statusText : "改动即时保存 · 配置保存在 quick.ini";
            Theme.DrawText(g, footerText, Theme.FontSmall, footerColor,
                new RectangleF(34f, 728f, 750f, 38f), StringAlignment.Near, StringAlignment.Center, true);

            Theme.DrawRound(g, new RectangleF(0.5f, 0.5f, W - 1f, H - 1f), 18f, Color.FromArgb(235, 220, 214), 1f);
        }

        private void DrawCardA(Graphics g)
        {
            Theme.DrawCard(g, CardA, 16f);
            Theme.DrawText(g, "快捷操作模式", Theme.FontCardTitle, Theme.TextPrimary, 52f, 116f);
            Theme.DrawText(g, "用快捷键切换预设帧率或微调目标帧率（仅游戏运行时响应）", Theme.FontSmall, Theme.TextMuted, 52f, 145f);
            DrawEnableLabel(g, "启用", 808, 118);
            using (Pen line = new Pen(Theme.CardBorder, 1f)) g.DrawLine(line, 48f, 176f, W - 48f, 176f);

            Theme.DrawText(g, "切换帧数", Theme.FontLabel, Theme.TextPrimary, 52f, 190f);
            Theme.DrawText(g, "按预设槽位快捷键直接切换到对应目标帧率", Theme.FontSmall, Theme.TextMuted, 52f, 214f);

            Theme.DrawText(g, "加 / 减目标帧率", Theme.FontLabel, Theme.TextPrimary, 52f, 248f);
            Theme.DrawText(g, "单次按键调整一步，结果不会低于 60 FPS", Theme.FontSmall, Theme.TextMuted, 52f, 272f);
            Theme.DrawText(g, "幅度", Theme.FontSmall, Theme.TextSecondary, 392f, 255f);
            Theme.DrawText(g, "增加键", Theme.FontSmall, Theme.TextSecondary, 546f, 255f);
            Theme.DrawText(g, "减少键", Theme.FontSmall, Theme.TextSecondary, 692f, 255f);

            using (Pen line = new Pen(Theme.CardBorder, 1f)) g.DrawLine(line, 48f, 306f, W - 48f, 306f);

            Theme.DrawText(g, "预设槽位", Theme.FontLabel, Theme.TextPrimary, 52f, 316f);
            Theme.DrawText(g, "每个槽位可单独绑定快捷键；未绑定时不响应", Theme.FontTiny, Theme.TextMuted,
                new RectangleF(560f, 319f, 348f, 18f), StringAlignment.Far, StringAlignment.Center, false);

            Color heading = Color.FromArgb(213, 117, 132);
            for (int i = 0; i < QuickToolsConfig.SlotCount; i++)
            {
                int x = 52 + i * 286;
                Theme.DrawText(g, "槽位 " + (i + 1), Theme.FontSmallBold, heading, x, 340f);
                Theme.DrawText(g, "目标帧率", Theme.FontTiny, Theme.TextMuted, x + 2f, 358f);
                Theme.DrawText(g, "切换快捷键", Theme.FontTiny, Theme.TextMuted, x + 138f, 358f);
            }
            Theme.DrawText(g, "预设帧率可低于 60（最低 30）；快捷键加 / 减后的目标帧率不会低于 60。", Theme.FontTiny, Theme.TextMuted, 52f, 422f);
        }

        private void DrawCardB(Graphics g)
        {
            Theme.DrawCard(g, CardB, 16f);
            Theme.DrawText(g, "连点器", Theme.FontCardTitle, Theme.TextPrimary, 52f, 480f);
            Theme.DrawText(g, "按住触发键、鼠标左键或鼠标右键以模拟高频点击（间隔 50ms）", Theme.FontSmall, Theme.TextMuted, 52f, 509f);
            DrawEnableLabel(g, "启用", 808, 482);
            using (Pen line = new Pen(Theme.CardBorder, 1f)) g.DrawLine(line, 48f, 536f, W - 48f, 536f);

            Theme.DrawText(g, "连点模式", Theme.FontLabel, Theme.TextPrimary, 52f, 546f);
            Theme.DrawText(g, "鼠标左键和鼠标右键模式互斥，且必须先设置停止快捷键。", Theme.FontSmall, Theme.TextMuted, 372f, 574f);

            Theme.DrawText(g, "触发键（按住此键）", Theme.FontSmallBold, Theme.TextSecondary, 52f, 608f);
            Theme.DrawText(g, "停止快捷键（必须设置）", Theme.FontSmallBold, Theme.TextSecondary, 328f, 608f);
            Theme.DrawText(g, "键盘连点键（仅键盘模式）", Theme.FontSmallBold, Theme.TextSecondary, 604f, 608f);

            // 使用说明条
            RectangleF info = new RectangleF(52f, 672f, 832f, 28f);
            Theme.FillRound(g, info, 8f, Color.FromArgb(252, 245, 242));
            using (SolidBrush dot = new SolidBrush(Theme.AccentPink))
            {
                g.FillEllipse(dot, info.X + 10f, info.Y + 10f, 8f, 8f);
            }
            using (Pen ip = new Pen(Color.White, 1.2f))
            {
                ip.StartCap = LineCap.Round;
                ip.EndCap = LineCap.Round;
                g.DrawLine(ip, info.X + 14f, info.Y + 12f, info.X + 14f, info.Y + 17.5f);
                g.DrawEllipse(ip, info.X + 13.4f, info.Y + 8.4f, 1.2f, 1.2f);
            }
            Theme.DrawText(g, "使用说明：点击输入框后按下键盘上任意键即可录制（Esc 取消，右键可清除停止键）；设置即时保存。",
                Theme.FontTiny, Theme.TextSecondary, new RectangleF(info.X + 26f, info.Y, info.Width - 36f, info.Height), StringAlignment.Near, StringAlignment.Center, true);
        }

        private static void DrawEnableLabel(Graphics g, string text, float x, float y)
        {
            Theme.DrawText(g, text, Theme.FontSmall, Theme.TextMuted, new RectangleF(x, y, 40f, 20f), StringAlignment.Far, StringAlignment.Center, false);
        }
    }
}