using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal static class WindowNative
    {
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx; public int cy; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hdc, int index);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uMilliseconds);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uMilliseconds);
    }

    internal sealed class MainForm : Form
    {
        private const int W = 1309;
        private const int H = 871;
        private const int SidebarW = 298;
        private const int ContentX = 340;
        private const int ContentW = 932;
        private const int ContentRight = 1272;
        private const int StartCardY = 115;
        private const int StartCardH = 296;

        private sealed class PageDef
        {
            public string Nav;
            public string Title;
            public string Subtitle;
            public string[] Keys;
            public readonly List<SettingRow> Rows = new List<SettingRow>();
        }

        private sealed class CoverOverlayForm : Form
        {
            public CoverOverlayForm()
            {
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                TabStop = false;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                UpdateStyles();
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    // WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE：由 UpdateLayeredWindow 原子更新整幅画面，避免重绘闪烁。
                    cp.ExStyle |= 0x00080000 | 0x00000080 | 0x08000000;
                    return cp;
                }
            }

            protected override void OnPaintBackground(PaintEventArgs e) { }
            protected override void OnPaint(PaintEventArgs e) { }
        }

        private static readonly RectangleF PathFieldRect = new RectangleF(396f, 195f, 752f, 42f);
        private static readonly RectangleF ArgsFieldRect = new RectangleF(396f, 290f, 852f, 42f);
        private static readonly RectangleF AboutRect = new RectangleF(1173f, 16f, 46f, 26f);
        private static readonly RectangleF MinRect = new RectangleF(1227f, 14f, 32f, 30f);
        private static readonly RectangleF CloseRect = new RectangleF(1263f, 14f, 32f, 30f);
        private static readonly RectangleF CoverButtonRect = new RectangleF(1014f, 783f, 206f, 52f);

        private readonly ConfigStore _config;
        private readonly string _settingsPath;
        private readonly ToolTip _toolTip;
        private readonly List<PageDef> _pages = new List<PageDef>();
        private readonly List<SettingRow> _quickRows = new List<SettingRow>();
        private readonly List<SettingRow> _allRows = new List<SettingRow>();
        private readonly Dictionary<string, List<SettingRow>> _rowsByKey = new Dictionary<string, List<SettingRow>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, FunctionDef> _defsByKey = new Dictionary<string, FunctionDef>(StringComparer.OrdinalIgnoreCase);
        private readonly List<PillButton> _presetButtons = new List<PillButton>();

        private static readonly string[] PresetNames = new string[] { "全屏", "无边框", "1600×900", "1280×720", "默认" };
        private static readonly string[] PresetArgs = new string[] { "-screen-fullscreen 1", "-popupwindow", "-screen-width 1600 -screen-height 900", "-screen-width 1280 -screen-height 720", "" };
        private static readonly int[] PresetWidths = new int[] { 58, 70, 88, 88, 62 };

        private PillButton _resetBtn;
        private PillButton _browseBtn;
        private PillButton _endGameBtn;
        private PillButton _dirBtn;
        private GradientButton _launchBtn;
        private TextBox _argsBox;

        private readonly string _quickConfigPath;
        private QuickToolsConfig _quickCfg;
        private QuickFpsHotkeyService _quickFpsSvc;
        private AutoClickerService _autoClicker;
        private PillButton _quickOpenBtn;
        private QuickToolsForm _quickForm;
        private readonly string _appearancePath;
        private int _bgOpacity;
        private SliderBar _opacitySlider;
        private bool _closing;
        private bool _exitConfirmed;
        private bool _closePromptOpen;
        private bool _shownInitialized;
        private bool _trayHintShown;
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;

        private Timer _saveTimer;
        private Timer _processTimer;
        private Timer _launchTimer;
        private Timer _resetTimer;
        private Timer _coverFadeTimer;
        private Timer _coverWarmTimer;
        private Timer _startupBlurTimer;
        private List<Bitmap> _startupBlurLevels;
        private float _startupBlurPos;
        private DateTime _startupBlurStarted;
        private bool _startupBlurActive;
        private bool _highResTimerActive;
        private int _animFrameMs = 16;
        private const int StartupBlurMs = 650;
        private bool _coverPrewarming;
        private Form _coverOverlay;
        private Bitmap _coverSnapshot;
        private Bitmap _launchSnapshot;
        private Bitmap _coverFrame;
        private float _coverFadeAlpha;
        private DateTime _coverFadeStarted;
        private bool _coverTransitioning;
        private const int CoverFadeMs = 700;

        private string _gamePath;
        private string _loadError;
        private string _launchArgs = "-screen-fullscreen 1";
        private bool _savePending;
        private bool _wasRunning;
        private bool _injectedActive;
        private bool _launching;
        private bool _resetArmed;
        private bool _gameRunning;
        private bool _gameInjected;
        private int _gamePid;
        private DateTime _launchStartedAt;
        private long _heartbeatBeforeTicks;

        private string _statusText = "正在读取配置…";
        private Color _statusColor = Theme.Success;
        private bool _statusError;

        private int _pageIndex;
        private int _hoverNav = -1;
        private int _hoverTop = -1;
        private bool _coverVisible = true;
        private bool _hoverCover;
        private readonly float _s = Theme.UiScale;

        public MainForm()
        {
            Injector.BaseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            Text = "梦心启动器";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            int physicalW = (int)Math.Round(W * _s);
            int physicalH = (int)Math.Round(H * _s);
            ClientSize = new Size(physicalW, physicalH);
            MinimumSize = new Size(physicalW, physicalH);
            MaximumSize = new Size(physicalW, physicalH);
            MaximizeBox = false;
            MinimizeBox = true;
            DoubleBuffered = true;
            BackColor = Theme.WindowBg;
            Font = Theme.FontBody;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _config = new ConfigStore(Path.Combine(Injector.CoreDirectory, "config.ini"), Path.Combine(Injector.CoreDirectory, "config.default.ini"));
            try
            {
                _config.Load();
            }
            catch (Exception ex)
            {
                _loadError = ex.Message;
                _config.ResetDefaults();
                Injector.Log("[Config] 读取配置失败：" + ex);
            }
            foreach (FunctionDef def in _config.Definitions) _defsByKey[def.Key] = def;

            _settingsPath = Path.Combine(Injector.BaseDirectory, "settings.ini");
            string savedArgs = SettingsStore.LoadLaunchArgs(_settingsPath);
            _launchArgs = savedArgs != null ? savedArgs : PresetArgs[0];
            _gamePath = SettingsStore.LoadGamePath(_settingsPath);
            if (!IsValidGame(_gamePath))
            {
                _gamePath = GameLocator.FindGame();
                if (_gamePath != null) SettingsStore.SaveSettings(_settingsPath, _gamePath, _launchArgs);
            }

            _statusText = _loadError != null ? "配置读取失败，已临时使用默认值" : (_config.LoadedFromDefaults ? "首次运行 · 已载入默认配置" : "配置已加载 · 修改后自动保存");
            _statusColor = _loadError != null ? Theme.Danger : Theme.Success;
            _statusError = _loadError != null;

            _quickConfigPath = Path.Combine(Injector.BaseDirectory, "quick.ini");
            _quickCfg = QuickToolsConfig.Load(_quickConfigPath);
            _quickFpsSvc = new QuickFpsHotkeyService();
            _quickFpsSvc.SlotTriggered += OnQuickSlotTriggered;
            _quickFpsSvc.AdjustRequested += OnQuickAdjustRequested;
            _quickFpsSvc.ApplyConfig(_quickCfg);
            _autoClicker = new AutoClickerService();
            _autoClicker.StoppedByHotkey += OnAutoClickerStoppedByHotkey;

            _appearancePath = Path.Combine(Injector.BaseDirectory, "appearance.ini");
            _bgOpacity = AppearanceStore.LoadOpacity(_appearancePath);

            _toolTip = new ToolTip();
            _toolTip.AutoPopDelay = 12000;
            _toolTip.InitialDelay = 280;
            _toolTip.ReshowDelay = 100;
            _toolTip.ShowAlways = true;

            BuildHeader();
            BuildPages();
            BuildLaunchControls();
            BuildStatusControls();
            BuildQuickToolsControls();
            BuildAppearanceControls();
            ScaleControlTree(this, _s);
            if (_argsBox != null) _argsBox.Font = Theme.ScaleFont(Theme.FontBody, _s);

            _saveTimer = new Timer();
            _saveTimer.Interval = 220;
            _saveTimer.Tick += OnSaveTimerTick;

            _processTimer = new Timer();
            _processTimer.Interval = 1500;
            _processTimer.Tick += delegate { RefreshProcessState(); };

            _launchTimer = new Timer();
            _launchTimer.Interval = 400;
            _launchTimer.Tick += PollLaunchState;

            _resetTimer = new Timer();
            _resetTimer.Interval = 3000;
            _resetTimer.Tick += delegate
            {
                _resetTimer.Stop();
                _resetArmed = false;
                _resetBtn.Text = "恢复默认";
            };

            ApplyLoadedValues();
            SetActivePage(0);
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

        private void ScaleControlTree(Control parent, float s)
        {
            foreach (Control c in parent.Controls)
            {
                Rectangle b = c.Bounds;
                c.Bounds = new Rectangle(
                    (int)Math.Round(b.X * s),
                    (int)Math.Round(b.Y * s),
                    (int)Math.Round(b.Width * s),
                    (int)Math.Round(b.Height * s));
                NumberStepper stepper = c as NumberStepper;
                if (stepper != null) stepper.ApplyUiScale(s);
                if (c.HasChildren) ScaleControlTree(c, s);
            }
        }

        private Point ToLogical(Point p)
        {
            if (_s == 1f) return p;
            return new Point((int)Math.Round(p.X / _s), (int)Math.Round(p.Y / _s));
        }

        private Rectangle UiRect(int x, int y, int w, int h)
        {
            if (_s == 1f) return new Rectangle(x, y, w, h);
            return new Rectangle(
                (int)Math.Round(x * _s), (int)Math.Round(y * _s),
                (int)Math.Round(w * _s), (int)Math.Round(h * _s));
        }

        private void UpdateWindowRegion()
        {
            if (Width <= 0 || Height <= 0) return;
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

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateWindowRegion();
        }

        private void BuildHeader()
        {
            _resetBtn = new PillButton(Theme.WindowBg);
            _resetBtn.UseTransparentSurface();
            _resetBtn.Text = "恢复默认";
            _resetBtn.Font = Theme.FontSmall;
            _resetBtn.Size = new Size(88, 28);
            _resetBtn.Location = new Point(1096, 55);
            _resetBtn.FillColor = Color.FromArgb(255, 246, 243);
            _resetBtn.HoverColor = Theme.AccentPinkSoft;
            _resetBtn.BorderColor = Color.FromArgb(244, 218, 213);
            _resetBtn.TextColor = Color.FromArgb(188, 112, 124);
            _resetBtn.CornerRadius = 9f;
            _resetBtn.Click += OnResetClick;
            Controls.Add(_resetBtn);
            _toolTip.SetToolTip(_resetBtn, "将 25 项配置恢复为默认值；首次点击后需再点一次确认。");
        }

        private void RegisterRow(string key, SettingRow row)
        {
            List<SettingRow> list;
            if (!_rowsByKey.TryGetValue(key, out list))
            {
                list = new List<SettingRow>();
                _rowsByKey[key] = list;
            }
            list.Add(row);
            _allRows.Add(row);
        }

        private void BuildPages()
        {
            PageDef launch = new PageDef();
            launch.Nav = "启动";
            launch.Title = "启动";
            launch.Subtitle = "选好游戏路径，点「原神启动!」开始护理；全部功能在左侧分类里。";
            _pages.Add(launch);

            PageDef fps = new PageDef();
            fps.Nav = "帧率与画面";
            fps.Title = "帧率与画面";
            fps.Subtitle = "帧率、同步与画面表现相关功能。";
            fps.Keys = new string[] { "FpsUnlock", "TargetFps", "PreventDetectionPopup", "DisableFog", "VSync", "HideGrass", "HideGrassIndiscriminate" };
            _pages.Add(fps);

            PageDef view = new PageDef();
            view.Nav = "视角与镜头";
            view.Title = "视角与镜头";
            view.Subtitle = "广角、镜头控制、碰撞与特殊视角修正。";
            view.Keys = new string[] { "FovUnlock", "FovValue", "EnableCameraDistance", "CameraMaxDistance", "FovLimitCheck", "DisableCameraMove", "DisableCameraSmooth", "DisableCameraCollision" };
            _pages.Add(view);

            PageDef play = new PageDef();
            play.Nav = "玩法与快捷";
            play.Title = "玩法与快捷";
            play.Subtitle = "合成台、队伍界面与快捷操作。";
            play.Keys = new string[] { "RedirectCraft", "CraftKey", "RemoveTeamAnim", "EnablePaimonFollow", "ClockSpeedup" };
            _pages.Add(play);

            PageDef dev = new PageDef();
            dev.Nav = "高级 · DEV";
            dev.Title = "高级 · DEV";
            dev.Subtitle = "实验性与额外显示选项，请按需开启。";
            dev.Keys = new string[] { "EnableAntiCensor", "DisableCharFade", "DisableUnderwaterMask", "HideUID", "HideProfileUID" };
            _pages.Add(dev);

            // Category pages: all 25 functions, each appearing once across the four sections.
            for (int p = 1; p < _pages.Count; p++)
            {
                PageDef page = _pages[p];
                for (int i = 0; i < page.Keys.Length; i++)
                {
                    FunctionDef def;
                    if (!_defsByKey.TryGetValue(page.Keys[i], out def)) continue;
                    SettingRow row = new SettingRow(def, _toolTip, null, i < page.Keys.Length - 1);
                    row.Size = new Size(880, 52);
                    row.Location = new Point(ContentX + 30, 180 + i * 52);
                    row.ValueChanged += OnRowValueChanged;
                    row.Visible = false;
                    Controls.Add(row);
                    page.Rows.Add(row);
                    RegisterRow(def.Key, row);
                }
            }

            // Quick switches on the launch page (same config keys as their category rows).
            string[] quickKeys = new string[] { "FpsUnlock", "TargetFps", "FovUnlock", "FovValue", "RemoveTeamAnim" };
            string[] quickLabels = new string[] { "解锁帧率限制", "目标帧率", "启用广角修改", "自定义广角数值", "移除队伍打开加载条" };
            for (int i = 0; i < quickKeys.Length; i++)
            {
                FunctionDef def;
                if (!_defsByKey.TryGetValue(quickKeys[i], out def)) continue;
                SettingRow row = new SettingRow(def, _toolTip, quickLabels[i], i < quickKeys.Length - 1);
                row.Size = new Size(880, 52);
                row.Location = new Point(ContentX + 30, 492 + i * 52);
                row.ValueChanged += OnRowValueChanged;
                Controls.Add(row);
                _quickRows.Add(row);
                RegisterRow(def.Key, row);
            }
        }

        private void BuildLaunchControls()
        {
            _launchBtn = new GradientButton();
            _launchBtn.Text = "原神启动!";
            _launchBtn.Size = new Size(150, 48);
            _launchBtn.Location = new Point(396, 344);
            _launchBtn.Click += OnLaunchClick;
            Controls.Add(_launchBtn);
            _toolTip.SetToolTip(_launchBtn, "写入最新配置与启动参数，以管理员权限启动游戏并注入 25 项功能。");

            _browseBtn = new PillButton(Theme.CardBg);
            _browseBtn.UseTransparentSurface();
            _browseBtn.Text = "浏览...";
            _browseBtn.Font = Theme.FontBody;
            _browseBtn.Size = new Size(88, 42);
            _browseBtn.Location = new Point(1160, 195);
            _browseBtn.FillColor = Color.FromArgb(252, 235, 231);
            _browseBtn.HoverColor = Color.FromArgb(249, 222, 217);
            _browseBtn.BorderColor = Color.FromArgb(244, 219, 213);
            _browseBtn.TextColor = Color.FromArgb(111, 86, 86);
            _browseBtn.CornerRadius = 10f;
            _browseBtn.Click += OnBrowseClick;
            Controls.Add(_browseBtn);
            _toolTip.SetToolTip(_browseBtn, "手动选择 YuanShen.exe 或 GenshinImpact.exe。");

            _argsBox = new TextBox();
            _argsBox.BorderStyle = BorderStyle.None;
            _argsBox.BackColor = Theme.InputBg;
            _argsBox.ForeColor = Theme.TextPrimary;
            _argsBox.Font = Theme.FontBody;
            _argsBox.Location = new Point(410, 300);
            _argsBox.Size = new Size(824, 24);
            _argsBox.Text = _launchArgs;
            _argsBox.TextChanged += OnArgsTextChanged;
            Controls.Add(_argsBox);
            _toolTip.SetToolTip(_argsBox, "传给游戏本体的启动参数，可手动修改或点击上方预设。");

            int total = 4 * 8;
            for (int i = 0; i < PresetWidths.Length; i++) total += PresetWidths[i];
            int x = 1248 - total;
            for (int i = 0; i < PresetNames.Length; i++)
            {
                int presetIndex = i;
                PillButton chip = new PillButton(Theme.CardBg);
                chip.UseTransparentSurface();
                chip.Text = PresetNames[i];
                chip.Font = Theme.FontSmall;
                chip.Size = new Size(PresetWidths[i], 32);
                chip.Location = new Point(x, 249);
                chip.FillColor = Color.White;
                chip.HoverColor = Color.FromArgb(255, 244, 241);
                chip.BorderColor = Color.FromArgb(239, 219, 213);
                chip.TextColor = Color.FromArgb(138, 113, 113);
                chip.SelectedFillColor = Theme.AccentPink;
                chip.SelectedTextColor = Color.White;
                chip.CornerRadius = 9f;
                chip.Click += delegate { ApplyPreset(presetIndex); };
                Controls.Add(chip);
                _presetButtons.Add(chip);
                x += PresetWidths[i] + 8;
            }
            UpdatePresetSelection();
        }

        private void BuildStatusControls()
        {
            _endGameBtn = new PillButton(Theme.StatusCardBg);
            _endGameBtn.UseTransparentSurface();
            _endGameBtn.Text = "结束游戏";
            _endGameBtn.Font = Theme.FontSmall;
            _endGameBtn.Size = new Size(96, 32);
            _endGameBtn.Location = new Point(36, 760);
            _endGameBtn.FillColor = Color.FromArgb(251, 234, 229);
            _endGameBtn.HoverColor = Color.FromArgb(247, 219, 213);
            _endGameBtn.BorderColor = Color.Transparent;
            _endGameBtn.DrawBorder = false;
            _endGameBtn.TextColor = Color.FromArgb(114, 87, 87);
            _endGameBtn.CornerRadius = 9f;
            _endGameBtn.Enabled = false;
            _endGameBtn.Click += OnEndGameClick;
            Controls.Add(_endGameBtn);
            _toolTip.SetToolTip(_endGameBtn, "结束当前正在运行的游戏进程。");

            _dirBtn = new PillButton(Theme.StatusCardBg);
            _dirBtn.UseTransparentSurface();
            _dirBtn.Text = "打开目录";
            _dirBtn.Font = Theme.FontSmall;
            _dirBtn.Size = new Size(96, 32);
            _dirBtn.Location = new Point(144, 760);
            _dirBtn.FillColor = Color.FromArgb(251, 234, 229);
            _dirBtn.HoverColor = Color.FromArgb(247, 219, 213);
            _dirBtn.BorderColor = Color.Transparent;
            _dirBtn.DrawBorder = false;
            _dirBtn.TextColor = Color.FromArgb(114, 87, 87);
            _dirBtn.CornerRadius = 9f;
            _dirBtn.Click += OnOpenDirClick;
            Controls.Add(_dirBtn);
            _toolTip.SetToolTip(_dirBtn, "在资源管理器中打开游戏所在目录。");
        }

        private void BuildQuickToolsControls()
        {
            _quickOpenBtn = new PillButton(Theme.CardBg);
            _quickOpenBtn.UseTransparentSurface();
            _quickOpenBtn.Text = "打开快捷设置";
            _quickOpenBtn.Font = Theme.FontBodyBold;
            _quickOpenBtn.Size = new Size(168, 40);
            _quickOpenBtn.Location = new Point(ContentRight - 30 - 168, 500);
            _quickOpenBtn.FillColor = Theme.AccentPink;
            _quickOpenBtn.HoverColor = Color.FromArgb(242, 137, 154);
            _quickOpenBtn.BorderColor = Color.Transparent;
            _quickOpenBtn.DrawBorder = false;
            _quickOpenBtn.TextColor = Color.White;
            _quickOpenBtn.CornerRadius = 11f;
            _quickOpenBtn.Visible = false;
            _quickOpenBtn.Click += OnQuickToolsClick;
            Controls.Add(_quickOpenBtn);
            _toolTip.SetToolTip(_quickOpenBtn, "打开快捷操作模式与连点器的详细设置窗口。");
        }

        private void BuildAppearanceControls()
        {
            _opacitySlider = new SliderBar(AppearanceStore.MinOpacity, AppearanceStore.MaxOpacity, _bgOpacity);
            _opacitySlider.Location = new Point(560, (int)Math.Round(GetAppearanceCardY() + 88f));
            _opacitySlider.Size = new Size(672, 36);
            _opacitySlider.Visible = false;
            _opacitySlider.ValueChanged += OnOpacitySliderChanged;
            Controls.Add(_opacitySlider);
            _toolTip.SetToolTip(_opacitySlider, "拖动调整整张背景图的透明度，松开自动保存。");
        }

        private void OnOpacitySliderChanged(object sender, EventArgs e)
        {
            if (_opacitySlider == null) return;
            _bgOpacity = _opacitySlider.Value;
            AppearanceStore.SaveOpacity(_appearancePath, _bgOpacity);
            Invalidate();
        }

        private void ApplyLoadedValues()
        {
            foreach (SettingRow row in _allRows)
            {
                row.SetRawValue(_config.GetRaw(row.Definition.Key), true);
            }
        }

        private void UpdatePresetSelection()
        {
            string current = (_argsBox != null && _argsBox.Text != null) ? _argsBox.Text.Trim() : string.Empty;
            for (int i = 0; i < _presetButtons.Count; i++)
            {
                _presetButtons[i].Selected = string.Equals(current, PresetArgs[i].Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        private void ApplyPreset(int index)
        {
            if (index < 0 || index >= PresetArgs.Length) return;
            _launchArgs = PresetArgs[index];
            if (_argsBox != null)
            {
                _argsBox.Text = _launchArgs;
                _argsBox.SelectionStart = _argsBox.Text.Length;
            }
            UpdatePresetSelection();
            SettingsStore.SaveSettings(_settingsPath, _gamePath, _launchArgs);
        }

        private void OnArgsTextChanged(object sender, EventArgs e)
        {
            _launchArgs = _argsBox.Text.Trim();
            UpdatePresetSelection();
            SettingsStore.SaveSettings(_settingsPath, _gamePath, _launchArgs);
        }

        private void OnRowValueChanged(object sender, EventArgs e)
        {
            SettingRow row = sender as SettingRow;
            if (row == null) return;
            string key = row.Definition.Key;
            string raw = row.RawValue;
            _config.SetRaw(key, raw);
            List<SettingRow> list;
            if (_rowsByKey.TryGetValue(key, out list))
            {
                foreach (SettingRow other in list)
                {
                    if (other != row) other.SetRawValue(raw, true);
                }
            }
            MarkDirty();
        }

        private bool IsValidGame(string path)
        {
            return GameLocator.IsValidGame(path);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_shownInitialized) return;
            _shownInitialized = true;
            RefreshProcessState();
            _processTimer.Start();
            _quickFpsSvc.Start();
            _autoClicker.ApplyConfig(_quickCfg);
            if (_coverVisible && _coverWarmTimer == null)
            {
                // 取消启动模糊入场：打开软件后直接显示清晰封面，并预热启动页快照。
                ScheduleCoverPrewarm(120);
            }
            if (_loadError != null)
            {
                MessageBox.Show(this, "读取配置时遇到问题，本次已临时使用内置默认值：\r\n" + _loadError, "梦心启动器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exitConfirmed && !_closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (!_closePromptOpen)
                {
                    _closePromptOpen = true;
                    BeginInvoke((Action)ShowCloseChoice);
                }
                return;
            }
            _closing = true;
            CancelStartupBlur();
            CancelCoverPrewarm();
            EndCoverTransition();
            _saveTimer.Stop();
            _processTimer.Stop();
            _launchTimer.Stop();
            _resetTimer.Stop();
            try { _quickFpsSvc.Stop(); } catch { }
            try { _autoClicker.Shutdown(); } catch { }
            if (_savePending)
            {
                try { _config.Save(); _savePending = false; } catch { }
            }
            try { SettingsStore.SaveSettings(_settingsPath, _gamePath, (_launchArgs ?? string.Empty).Trim()); } catch { }
            DisposeTrayIcon();
            base.OnFormClosing(e);
        }

        private void ShowCloseChoice()
        {
            try
            {
                if (IsDisposed || _closing) return;
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                if (!Visible)
                {
                    ShowInTaskbar = true;
                    Show();
                }
                Activate();
                using (CloseChoiceForm dlg = new CloseChoiceForm())
                {
                    dlg.ShowDialog(this);
                    if (dlg.Choice == CloseChoice.MinimizeToBackground)
                    {
                        MinimizeToBackground();
                    }
                    else if (dlg.Choice == CloseChoice.Exit)
                    {
                        _exitConfirmed = true;
                        Close();
                    }
                }
            }
            finally
            {
                _closePromptOpen = false;
            }
        }

        private void MinimizeToBackground()
        {
            try { FlushSave(); } catch { }
            try { SettingsStore.SaveSettings(_settingsPath, _gamePath, (_launchArgs ?? string.Empty).Trim()); } catch { }
            EnsureTrayIcon();
            Hide();
            ShowInTaskbar = false;
            if (_trayIcon != null)
            {
                _trayIcon.Visible = true;
                if (!_trayHintShown)
                {
                    _trayHintShown = true;
                    try
                    {
                        _trayIcon.ShowBalloonTip(2400, "梦心启动器",
                            "已在后台运行，单击托盘图标可重新打开。", ToolTipIcon.Info);
                    }
                    catch { }
                }
            }
        }

        private void EnsureTrayIcon()
        {
            if (_trayIcon != null) return;
            _trayMenu = new ContextMenuStrip();
            ToolStripMenuItem showItem = new ToolStripMenuItem("显示主界面");
            showItem.Click += delegate { RestoreFromBackground(); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出程序");
            exitItem.Click += delegate { ExitApplication(); };
            _trayMenu.Items.Add(showItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon();
            Icon icon = this.Icon;
            _trayIcon.Icon = icon != null ? icon : SystemIcons.Application;
            _trayIcon.Text = "梦心启动器";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) RestoreFromBackground();
            };
            _trayIcon.Visible = false;
        }

        private void RestoreFromBackground()
        {
            if (IsDisposed) return;
            ShowInTaskbar = true;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void ExitApplication()
        {
            _exitConfirmed = true;
            Close();
        }

        private void DisposeTrayIcon()
        {
            if (_trayIcon != null)
            {
                try { _trayIcon.Visible = false; _trayIcon.Dispose(); } catch { }
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                try { _trayMenu.Dispose(); } catch { }
                _trayMenu = null;
            }
        }

        private int NavIndexAt(Point p)
        {
            if (p.X < 20 || p.X > 278 || p.Y < 292) return -1;
            int offset = p.Y - 292;
            int idx = offset / 58;
            int local = offset % 58;
            if (idx < 0 || idx >= _pages.Count) return -1;
            if (local > 46) return -1;
            return idx;
        }

        private int TopButtonAt(Point p)
        {
            if (CloseRect.Contains(p)) return 2;
            if (MinRect.Contains(p)) return 1;
            if (AboutRect.Contains(p)) return 0;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_coverTransitioning) return;
            Point p = ToLogical(e.Location);
            if (_coverVisible)
            {
                bool overButton = CoverButtonRect.Contains(p);
                int coverTop = TopButtonAt(p);
                if (coverTop == 0) coverTop = -1;
                if (overButton != _hoverCover || coverTop != _hoverTop)
                {
                    _hoverCover = overButton;
                    _hoverTop = coverTop;
                    Invalidate();
                }
                Cursor = (overButton || coverTop >= 0) ? Cursors.Hand : Cursors.Default;
                return;
            }
            int nav = NavIndexAt(p);
            if (nav != _hoverNav)
            {
                _hoverNav = nav;
                Invalidate(UiRect(0, 282, SidebarW, 330));
            }
            int top = TopButtonAt(p);
            if (top != _hoverTop)
            {
                _hoverTop = top;
                Invalidate(UiRect(1150, 0, W - 1150, 58));
            }
            if (top >= 0 || nav >= 0) Cursor = Cursors.Hand;
            else if (_pageIndex == 0 && PathFieldRect.Contains(p)) Cursor = Cursors.Hand;
            else if (_pageIndex == 0 && ArgsFieldRect.Contains(p)) Cursor = Cursors.IBeam;
            else Cursor = Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverCover)
            {
                _hoverCover = false;
                Invalidate();
            }
            if (_hoverNav != -1)
            {
                _hoverNav = -1;
                Invalidate(UiRect(0, 282, SidebarW, 330));
            }
            if (_hoverTop != -1)
            {
                _hoverTop = -1;
                Invalidate(UiRect(1150, 0, W - 1150, 58));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_coverTransitioning) return;

            Point p = ToLogical(e.Location);
            int top = TopButtonAt(p);
            if (top == 2) { Close(); return; }
            if (top == 1) { WindowState = FormWindowState.Minimized; return; }

            if (_coverVisible)
            {
                if (top == 0) return;
                if (CoverButtonRect.Contains(p))
                {
                    BeginCoverToLaunchTransition();
                    return;
                }
                if (p.Y < 56)
                {
                    WindowNative.ReleaseCapture();
                    WindowNative.SendMessage(Handle, WindowNative.WM_NCLBUTTONDOWN, (IntPtr)WindowNative.HTCAPTION, IntPtr.Zero);
                }
                return;
            }

            if (top == 0) { OnAboutClick(this, EventArgs.Empty); return; }

            int nav = NavIndexAt(p);
            if (nav >= 0)
            {
                SetActivePage(nav);
                return;
            }
            if (_pageIndex == 0 && PathFieldRect.Contains(p))
            {
                OnBrowseClick(this, EventArgs.Empty);
                return;
            }
            if (_pageIndex == 0 && ArgsFieldRect.Contains(p))
            {
                _argsBox.Focus();
                _argsBox.SelectionStart = _argsBox.Text.Length;
                return;
            }
            if (p.Y < 56)
            {
                WindowNative.ReleaseCapture();
                WindowNative.SendMessage(Handle, WindowNative.WM_NCLBUTTONDOWN, (IntPtr)WindowNative.HTCAPTION, IntPtr.Zero);
            }
        }

        private void SetActivePage(int index)
        {
            if (index < 0 || index >= _pages.Count) return;
            _pageIndex = index;
            bool launchPage = index == 0;
            bool showControls = !_coverVisible;

            _launchBtn.Visible = showControls && launchPage;
            _browseBtn.Visible = showControls && launchPage;
            _argsBox.Visible = showControls && launchPage;
            foreach (PillButton chip in _presetButtons) chip.Visible = showControls && launchPage;
            foreach (SettingRow row in _quickRows) row.Visible = showControls && launchPage;
            if (_quickOpenBtn != null) _quickOpenBtn.Visible = showControls && index == 3;
            if (_opacitySlider != null) _opacitySlider.Visible = showControls && index == 4;
            if (_resetBtn != null) _resetBtn.Visible = showControls;
            if (_endGameBtn != null) _endGameBtn.Visible = showControls;
            if (_dirBtn != null) _dirBtn.Visible = showControls;

            for (int p = 1; p < _pages.Count; p++)
            {
                bool visible = showControls && p == index;
                foreach (SettingRow row in _pages[p].Rows) row.Visible = visible;
            }

            _hoverNav = -1;
            _hoverCover = false;
            Invalidate();
        }

        private void ScheduleCoverPrewarm(int delayMs)
        {
            if (!_coverVisible || _coverWarmTimer != null || _closing) return;
            _coverWarmTimer = new Timer();
            _coverWarmTimer.Interval = Math.Max(1, delayMs);
            _coverWarmTimer.Tick += (s, args) =>
            {
                CancelCoverPrewarm();
                PrewarmLaunchSnapshot();
            };
            _coverWarmTimer.Start();
        }

        // 真正的可分离高斯模糊：先在缩小图上做横、纵两遍高斯卷积，再高质量放大回原尺寸，效果自然且启动耗时低。
        private static Bitmap CreateGaussianBlurBitmap(Bitmap source, int downscale, double sigma)
        {
            int sw = Math.Max(1, source.Width / Math.Max(1, downscale));
            int sh = Math.Max(1, source.Height / Math.Max(1, downscale));
            int radius = Math.Max(1, (int)Math.Ceiling(sigma * 3.0));
            float[] kernel = new float[radius * 2 + 1];
            double sum = 0.0;
            for (int i = -radius; i <= radius; i++)
            {
                double v = Math.Exp(-(i * i) / (2.0 * sigma * sigma));
                kernel[i + radius] = (float)v;
                sum += v;
            }
            for (int i = 0; i < kernel.Length; i++) kernel[i] = (float)(kernel[i] / sum);

            using (Bitmap small = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(source, new Rectangle(0, 0, sw, sh));
                }

                Rectangle sr = new Rectangle(0, 0, sw, sh);
                BitmapData bd = small.LockBits(sr, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                try
                {
                    int stride = bd.Stride / 4;
                    int[] src = new int[stride * sh];
                    int[] tmp = new int[stride * sh];
                    int[] dst = new int[stride * sh];
                    Marshal.Copy(bd.Scan0, src, 0, src.Length);

                    // 横向高斯卷积
                    for (int y = 0; y < sh; y++)
                    {
                        int row = y * stride;
                        for (int x = 0; x < sw; x++)
                        {
                            float a = 0f, r = 0f, g = 0f, b = 0f;
                            for (int k = -radius; k <= radius; k++)
                            {
                                int xi = x + k;
                                if (xi < 0) xi = 0; else if (xi >= sw) xi = sw - 1;
                                float w = kernel[k + radius];
                                int p = src[row + xi];
                                a += ((p >> 24) & 0xFF) * w;
                                r += ((p >> 16) & 0xFF) * w;
                                g += ((p >> 8) & 0xFF) * w;
                                b += (p & 0xFF) * w;
                            }
                            tmp[row + x] = PackArgb(a, r, g, b);
                        }
                    }

                    // 纵向高斯卷积
                    for (int y = 0; y < sh; y++)
                    {
                        for (int x = 0; x < sw; x++)
                        {
                            float a = 0f, r = 0f, g = 0f, b = 0f;
                            for (int k = -radius; k <= radius; k++)
                            {
                                int yi = y + k;
                                if (yi < 0) yi = 0; else if (yi >= sh) yi = sh - 1;
                                float w = kernel[k + radius];
                                int p = tmp[yi * stride + x];
                                a += ((p >> 24) & 0xFF) * w;
                                r += ((p >> 16) & 0xFF) * w;
                                g += ((p >> 8) & 0xFF) * w;
                                b += (p & 0xFF) * w;
                            }
                            dst[y * stride + x] = PackArgb(a, r, g, b);
                        }
                    }
                    Marshal.Copy(dst, 0, bd.Scan0, dst.Length);
                }
                finally
                {
                    small.UnlockBits(bd);
                }

                Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(result))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(small, new Rectangle(0, 0, source.Width, source.Height));
                }
                return result;
            }
        }

        private static int PackArgb(float a, float r, float g, float b)
        {
            int ia = a < 0f ? 0 : (a > 255f ? 255 : (int)Math.Round(a));
            int ir = r < 0f ? 0 : (r > 255f ? 255 : (int)Math.Round(r));
            int ig = g < 0f ? 0 : (g > 255f ? 255 : (int)Math.Round(g));
            int ib = b < 0f ? 0 : (b > 255f ? 255 : (int)Math.Round(b));
            return (ia << 24) | (ir << 16) | (ig << 8) | ib;
        }

        private static int ComputeAnimFrameMs()
        {
            int hz = 0;
            try
            {
                IntPtr dc = WindowNative.GetDC(IntPtr.Zero);
                if (dc != IntPtr.Zero)
                {
                    // VREFRESH = 116：当前显示器刷新率（Hz）
                    hz = WindowNative.GetDeviceCaps(dc, 116);
                    WindowNative.ReleaseDC(IntPtr.Zero, dc);
                }
            }
            catch { }
            if (hz < 24 || hz > 480) hz = 60;
            return Math.Max(1, (int)Math.Round(1000.0 / hz));
        }

        private void BeginAnimTimerResolution()
        {
            _animFrameMs = ComputeAnimFrameMs();
            if (!_highResTimerActive)
            {
                try { WindowNative.timeBeginPeriod(1); _highResTimerActive = true; } catch { }
            }
        }

        private void EndAnimTimerResolution()
        {
            if (_highResTimerActive && !_startupBlurActive && !_coverTransitioning)
            {
                try { WindowNative.timeEndPeriod(1); } catch { }
                _highResTimerActive = false;
            }
        }

        private void DrawStartupBlurFrame(Graphics g, Rectangle dest, float pos)
        {
            if (_startupBlurLevels == null || _startupBlurLevels.Count == 0) return;
            int last = _startupBlurLevels.Count - 1;
            float p = Math.Max(0f, Math.Min((float)last, pos));
            int i0 = (int)Math.Floor(p);
            int i1 = Math.Min(last, i0 + 1);
            float f = p - i0;
            Bitmap b0 = _startupBlurLevels[i0];
            g.DrawImage(b0, dest, 0, 0, b0.Width, b0.Height, GraphicsUnit.Pixel);
            if (i1 != i0 && f > 0.001f)
            {
                Bitmap b1 = _startupBlurLevels[i1];
                using (ImageAttributes attrs = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = Math.Max(0f, Math.Min(1f, f));
                    attrs.SetColorMatrix(cm);
                    g.DrawImage(b1, dest, 0, 0, b1.Width, b1.Height, GraphicsUnit.Pixel, attrs);
                }
            }
        }

        private void DisposeStartupBlurLevels()
        {
            if (_startupBlurLevels != null)
            {
                foreach (Bitmap b in _startupBlurLevels)
                {
                    if (b != null) { try { b.Dispose(); } catch { } }
                }
                _startupBlurLevels = null;
            }
        }

        // 启动入场：用多档真实高斯模糊画面连续过渡，模糊半径逐渐减小直到完全清晰。
        private bool StartStartupBlurTransition()
        {
            try
            {
                int pw = ClientSize.Width;
                int ph = ClientSize.Height;
                if (pw <= 0 || ph <= 0) return false;

                Bitmap sharp = new Bitmap(pw, ph, PixelFormat.Format32bppArgb);
                using (Graphics sg = Graphics.FromImage(sharp))
                {
                    Theme.ConfigureGraphics(sg);
                    sg.ScaleTransform(_s, _s);
                    using (GraphicsPath clip = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
                    {
                        sg.SetClip(clip, CombineMode.Intersect);
                    }
                    DrawCover(sg);
                }

                // 多档高斯模糊（由强到弱），最后一档为清晰原图；相邻两档之间再插值，过渡连续不重影。
                double[] fullSigmas = new double[] { 12.0, 9.0, 6.5, 4.0, 2.0 };
                DisposeStartupBlurLevels();
                List<Bitmap> levels = new List<Bitmap>();
                foreach (double sigmaFull in fullSigmas)
                {
                    // 缩小 4 倍后卷积，再把高斯半径换算为缩小图的半径，最后放大回原尺寸。
                    levels.Add(CreateGaussianBlurBitmap(sharp, 4, sigmaFull / 4.0));
                }
                levels.Add(sharp);
                _startupBlurLevels = levels;
                _startupBlurPos = 0f;
                _startupBlurActive = true;
                _startupBlurStarted = DateTime.UtcNow;
                BeginAnimTimerResolution();
                if (_startupBlurTimer == null)
                {
                    _startupBlurTimer = new Timer();
                    _startupBlurTimer.Tick += OnStartupBlurTick;
                }
                _startupBlurTimer.Interval = _animFrameMs;
                _startupBlurTimer.Start();
                Invalidate();
                return true;
            }
            catch
            {
                CancelStartupBlur();
                return false;
            }
        }

        private void OnStartupBlurTick(object sender, EventArgs e)
        {
            if (!_startupBlurActive || _startupBlurLevels == null || _startupBlurLevels.Count == 0)
            {
                CancelStartupBlur();
                return;
            }
            double elapsed = (DateTime.UtcNow - _startupBlurStarted).TotalMilliseconds;
            double t = elapsed / StartupBlurMs;
            if (t >= 1.0)
            {
                EndStartupBlurTransition();
                return;
            }
            double eased = 0.5 - 0.5 * Math.Cos(Math.PI * Math.Max(0.0, t));
            _startupBlurPos = (float)(eased * (_startupBlurLevels.Count - 1));
            Invalidate();
            Update();
        }

        private void EndStartupBlurTransition()
        {
            if (_startupBlurTimer != null)
            {
                try { _startupBlurTimer.Stop(); } catch { }
                _startupBlurTimer.Dispose();
                _startupBlurTimer = null;
            }
            _startupBlurActive = false;
            _startupBlurPos = 0f;
            DisposeStartupBlurLevels();
            EndAnimTimerResolution();
            if (!_closing && !IsDisposed && IsHandleCreated)
            {
                Invalidate();
                Update();
            }
            if (_coverVisible && !_coverTransitioning) ScheduleCoverPrewarm(40);
        }

        private void CancelStartupBlur()
        {
            if (_startupBlurTimer != null)
            {
                try { _startupBlurTimer.Stop(); } catch { }
                _startupBlurTimer.Dispose();
                _startupBlurTimer = null;
            }
            _startupBlurActive = false;
            _startupBlurPos = 0f;
            DisposeStartupBlurLevels();
            EndAnimTimerResolution();
        }

        private void CancelCoverPrewarm()
        {
            if (_coverWarmTimer != null)
            {
                try { _coverWarmTimer.Stop(); } catch { }
                _coverWarmTimer.Dispose();
                _coverWarmTimer = null;
            }
        }

        // 启动页快照提前在后台缓存好，点击「开始护理！」时不再花时间临时渲染，做到立即开始渐变。
        private void PrewarmLaunchSnapshot()
        {
            if (_launchSnapshot != null || _coverTransitioning || _coverPrewarming || _startupBlurActive) return;
            _coverPrewarming = true;
            bool oldCover = _coverVisible;
            int oldPage = _pageIndex;
            try
            {
                int pw = ClientSize.Width;
                int ph = ClientSize.Height;
                if (pw <= 0 || ph <= 0) return;
                _coverVisible = false;
                SetActivePage(0);
                Bitmap snap = new Bitmap(pw, ph, PixelFormat.Format32bppArgb);
                DrawToBitmap(snap, new Rectangle(0, 0, pw, ph));
                _launchSnapshot = snap;
            }
            catch
            {
            }
            finally
            {
                _coverVisible = oldCover;
                _coverPrewarming = false;
                if (!_coverTransitioning && !_closing && !IsDisposed)
                {
                    SetActivePage(oldPage);
                    Invalidate();
                }
            }
        }

        private void BeginCoverToLaunchTransition()
        {
            if (_coverTransitioning) return;
            _coverTransitioning = true;
            CancelCoverPrewarm();
            try
            {
                int pw = ClientSize.Width;
                int ph = ClientSize.Height;

                // 1. 把当前封面整幅保存为快照（含文字与按钮），作为渐隐上层。
                Bitmap coverSnap = new Bitmap(pw, ph, PixelFormat.Format32bppArgb);
                using (Graphics sg = Graphics.FromImage(coverSnap))
                {
                    Theme.ConfigureGraphics(sg);
                    sg.ScaleTransform(_s, _s);
                    using (GraphicsPath clip = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
                    {
                        sg.SetClip(clip, CombineMode.Intersect);
                    }
                    // 若在启动模糊入场尚未结束时点击，封面快照直接取当前高斯模糊档位，避免切换瞬间跳变。
                    if (_startupBlurActive && _startupBlurLevels != null)
                    {
                        DrawStartupBlurFrame(sg, new Rectangle(0, 0, W, H), _startupBlurPos);
                    }
                    else
                    {
                        DrawCover(sg);
                    }
                }
                CancelStartupBlur();

                // 2. 进入「启动」页：优先复用提前缓存好的整页快照；若用户启动后极快点击，则现场渲染兜底。
                _coverVisible = false;
                Bitmap launchSnap = _launchSnapshot;
                if (launchSnap == null)
                {
                    SetActivePage(0);
                    launchSnap = new Bitmap(pw, ph, PixelFormat.Format32bppArgb);
                    DrawToBitmap(launchSnap, new Rectangle(0, 0, pw, ph));
                }

                _coverSnapshot = coverSnap;
                _launchSnapshot = launchSnap;
                _coverFadeAlpha = 1f;

                // 3. 渐隐期间所有子控件隐藏，由 OnPaintBackground 用两张整页快照做逐帧混合，
                //    同一窗口双缓冲绘制，不创建额外窗口，也不会出现分层窗口合成造成的闪烁或卡顿。
                foreach (Control c in Controls) c.Visible = false;

                Invalidate();
                Update();

                // 点击后立刻开始渐隐，不再停留；总过渡约 0.7 秒，缓入缓出，帧间隔按当前显示器刷新率自适应。
                _coverFadeStarted = DateTime.UtcNow;
                BeginAnimTimerResolution();
                if (_coverFadeTimer == null)
                {
                    _coverFadeTimer = new Timer();
                    _coverFadeTimer.Tick += OnCoverFadeTick;
                }
                _coverFadeTimer.Interval = _animFrameMs;
                _coverFadeTimer.Start();
            }
            catch
            {
                EndCoverTransition();
            }
        }

        private void OnCoverFadeTick(object sender, EventArgs e)
        {
            if (_coverSnapshot == null || _launchSnapshot == null)
            {
                EndCoverTransition();
                return;
            }
            double elapsed = (DateTime.UtcNow - _coverFadeStarted).TotalMilliseconds;
            if (elapsed < 0.0) return;
            double t = elapsed / CoverFadeMs;
            if (t >= 1.0)
            {
                EndCoverTransition();
                return;
            }
            // 缓入缓出（正弦曲线），让封面淡出的开始和结束都柔和自然。
            double eased = 0.5 - 0.5 * Math.Cos(Math.PI * t);
            _coverFadeAlpha = (float)(1.0 - eased);
            Invalidate();
            Update();
        }

        private void EndCoverTransition()
        {
            if (_coverFadeTimer != null)
            {
                try { _coverFadeTimer.Stop(); } catch { }
                _coverFadeTimer.Dispose();
                _coverFadeTimer = null;
            }
            bool wasTransitioning = _coverTransitioning;
            _coverTransitioning = false;
            _coverFadeAlpha = 0f;
            EndAnimTimerResolution();
            if (_coverSnapshot != null)
            {
                try { _coverSnapshot.Dispose(); } catch { }
                _coverSnapshot = null;
            }
            if (_launchSnapshot != null)
            {
                try { _launchSnapshot.Dispose(); } catch { }
                _launchSnapshot = null;
            }
            if (_coverFrame != null)
            {
                try { _coverFrame.Dispose(); } catch { }
                _coverFrame = null;
            }
            if (_coverOverlay != null)
            {
                try { _coverOverlay.Dispose(); } catch { }
                _coverOverlay = null;
            }
            if (wasTransitioning && !_closing && !IsDisposed && IsHandleCreated)
            {
                SetActivePage(_pageIndex);
                Invalidate();
                Update();
                try { Activate(); } catch { }
            }
        }

        private void SetStatus(string text, Color color, bool error)
        {
            _statusText = text;
            _statusColor = color;
            _statusError = error;
            InvalidateStatus();
        }

        private void InvalidateStatus()
        {
            Invalidate(UiRect(0, 652, SidebarW, H - 652));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            // 所有界面元素按逻辑坐标绘制，再整体乘以 DPI/分辨率缩放系数；文字与图形均按目标像素重新栅格化。
            g.ScaleTransform(_s, _s);

            if (_coverTransitioning && _coverSnapshot != null && _launchSnapshot != null)
            {
                // 过渡期间直接用两张整页快照在双缓冲画布内合成：下层「启动」页，上层封面按 alpha 淡出。
                g.DrawImage(_launchSnapshot, new Rectangle(0, 0, W, H), 0, 0, _launchSnapshot.Width, _launchSnapshot.Height, GraphicsUnit.Pixel);
                float alpha = Math.Max(0f, Math.Min(1f, _coverFadeAlpha));
                if (alpha > 0.001f)
                {
                    using (ImageAttributes attrs = new ImageAttributes())
                    {
                        ColorMatrix cm = new ColorMatrix();
                        cm.Matrix33 = alpha;
                        attrs.SetColorMatrix(cm);
                        g.DrawImage(_coverSnapshot, new Rectangle(0, 0, W, H), 0, 0, _coverSnapshot.Width, _coverSnapshot.Height, GraphicsUnit.Pixel, attrs);
                    }
                }
                return;
            }

            if (_coverVisible && _startupBlurActive && _startupBlurLevels != null)
            {
                // 启动入场：逐帧绘制不同高斯模糊半径的封面，从强模糊平滑过渡到完全清晰。
                DrawStartupBlurFrame(g, new Rectangle(0, 0, W, H), _startupBlurPos);
                return;
            }

            if (_coverVisible)
            {
                DrawCover(g);
                return;
            }

            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.WindowBg, Theme.WindowBgBottom, 90f))
            {
                g.FillRectangle(bg, new Rectangle(0, 0, W, H));
            }

            using (GraphicsPath frame = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
            {
                GraphicsState frameState = g.Save();
                g.SetClip(frame, CombineMode.Intersect);

                Theme.DrawBackground(g, new Rectangle(0, 0, W, H), _bgOpacity / 100f);

                // Soft decorative shapes on the main canvas (peek from behind the cards, like the reference).
                using (SolidBrush blobPink = new SolidBrush(Color.FromArgb(34, 248, 191, 173)))
                {
                    g.FillEllipse(blobPink, W - 390f, -170f, 560f, 390f);
                }
                using (SolidBrush blobPink2 = new SolidBrush(Color.FromArgb(26, 249, 205, 188)))
                {
                    g.FillEllipse(blobPink2, W - 240f, -90f, 300f, 280f);
                }
                using (SolidBrush blobCream = new SolidBrush(Color.FromArgb(58, 247, 225, 202)))
                {
                    g.FillEllipse(blobCream, W - 290f, H - 250f, 430f, 390f);
                }

                // Sidebar background (translucent so the wallpaper shows through softly).
                Rectangle sidebarRect = new Rectangle(0, 0, SidebarW, H);
                using (LinearGradientBrush side = new LinearGradientBrush(sidebarRect, Color.FromArgb(182, 255, 243, 239), Color.FromArgb(166, 253, 235, 229), 90f))
                {
                    g.FillRectangle(side, sidebarRect);
                }
                using (SolidBrush soft = new SolidBrush(Color.FromArgb(50, 255, 220, 214)))
                {
                    g.FillEllipse(soft, -90f, 320f, 260f, 260f);
                }
                using (Pen sideLine = new Pen(Theme.SidebarLine, 1f))
                {
                    g.DrawLine(sideLine, SidebarW - 0.5f, 0f, SidebarW - 0.5f, H);
                }

                g.Restore(frameState);
            }

            DrawSidebar(g);
            DrawMain(g);
            DrawTopBar(g);

            DrawSoftWindowBorder(g, 0.8f);
        }

private void DrawCover(Graphics g)
        {
            // 打开软件后的首个页面：整窗封面使用背景图，固定 100% 不透明，与高级 DEV 的透明度滑条互不影响。
            using (LinearGradientBrush fallback = new LinearGradientBrush(new Rectangle(0, 0, W, H), Theme.WindowBg, Theme.WindowBgBottom, 90f))
            {
                g.FillRectangle(fallback, new Rectangle(0, 0, W, H));
            }

            using (GraphicsPath frame = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
            {
                GraphicsState coverState = g.Save();
                g.SetClip(frame, CombineMode.Intersect);

                Theme.DrawBackground(g, new Rectangle(0, 0, W, H), 1f);

                // 左上角：保留梦心启动器图标与名称。
                RectangleF logoRect = new RectangleF(34f, 28f, 46f, 46f);
                Theme.DrawSoftShadow(g, new RectangleF(logoRect.X - 4f, logoRect.Y - 4f, logoRect.Width + 8f, logoRect.Height + 8f), 27f, 5, 34);
                Theme.FillRound(g, new RectangleF(logoRect.X - 4f, logoRect.Y - 4f, logoRect.Width + 8f, logoRect.Height + 8f), 27f, Color.FromArgb(175, 255, 255, 255));
                Theme.DrawLogo(g, logoRect, 23f);
                using (Pen ring = new Pen(Color.FromArgb(240, 255, 255, 255), 2.5f))
                {
                    g.DrawEllipse(ring, logoRect.X + 1f, logoRect.Y + 1f, logoRect.Width - 2f, logoRect.Height - 2f);
                }
                DrawCoverHaloText(g, "梦心启动器", Theme.FontBrand, Theme.TextPrimary, Color.FromArgb(195, 255, 255, 255), 94f, 36f);

                // 左下角：作者署名小字（浅灰色、无描边，低调不显眼）。
                using (SolidBrush authorBrush = new SolidBrush(Color.FromArgb(196, 196, 200)))
                {
                    g.DrawString("作者：超能梦心", Theme.FontSmallBold, authorBrush, 36f, 823f);
                }

                // 右下角开始入口，位置对齐原版启动器右下角的“点击启动游戏”。
                DrawCoverButton(g);

                // 右上角保留最小化和关闭按钮（无边框窗口需要保留退出入口）。
                DrawCoverWindowButtons(g);

                g.Restore(coverState);
            }

            DrawSoftWindowBorder(g, 1f);
        }

        private static void DrawSoftWindowBorder(Graphics g, float strength)
        {
            // 多层低透明度圆角描边叠加，模拟柔焦/轻微高斯模糊的边框过渡。
            float[] widths = new float[] { 5.0f, 3.8f, 2.6f, 1.6f, 0.8f };
            float[] insets = new float[] { 0.6f, 1.2f, 1.8f, 2.3f, 2.7f };
            int[] alphas = new int[] { 12, 16, 20, 22, 18 };
            for (int i = 0; i < widths.Length; i++)
            {
                int a = (int)Math.Round(alphas[i] * strength);
                if (a <= 0) continue;
                float inset = insets[i];
                Theme.DrawRound(g, new RectangleF(inset, inset, W - inset * 2f, H - inset * 2f),
                    18f - inset, Color.FromArgb(a, 150, 150, 156), widths[i]);
            }
        }

        private static void DrawCoverHaloText(Graphics g, string text, Font font, Color color, Color halo, float x, float y)
        {
            const float o = 1f;
            Theme.DrawText(g, text, font, halo, x - o, y);
            Theme.DrawText(g, text, font, halo, x + o, y);
            Theme.DrawText(g, text, font, halo, x, y - o);
            Theme.DrawText(g, text, font, halo, x, y + o);
            Theme.DrawText(g, text, font, color, x, y);
        }
        private void DrawCoverButton(Graphics g)
        {
            RectangleF r = CoverButtonRect;
            Theme.DrawSoftShadow(g, r, 16f, 8, 48);

            Color top = _hoverCover ? Color.FromArgb(250, 166, 178) : Color.FromArgb(244, 149, 164);
            Color bottom = _hoverCover ? Color.FromArgb(241, 121, 140) : Color.FromArgb(232, 103, 124);
            using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 2f, r.Width, r.Height + 4f), top, bottom, 90f))
            using (GraphicsPath path = Theme.RoundedRect(r, 16f))
            {
                g.FillPath(brush, path);
            }
            using (Pen inner = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
            {
                using (GraphicsPath innerPath = Theme.RoundedRect(new RectangleF(r.X + 1.5f, r.Y + 1.5f, r.Width - 3f, r.Height - 3f), 14.5f))
                {
                    g.DrawPath(inner, innerPath);
                }
            }

            float cy = r.Y + r.Height * 0.5f;
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                PointF[] tri = new PointF[]
                {
                    new PointF(r.X + 44f, cy - 8f),
                    new PointF(r.X + 44f, cy + 8f),
                    new PointF(r.X + 59f, cy)
                };
                g.FillPolygon(white, tri);
            }
            Theme.DrawTextSlightlyBolder(g, "开始护理！", Theme.FontCardTitle, Color.White,
                new RectangleF(r.X + 66f, r.Y, r.Width - 66f - 22f, r.Height), StringAlignment.Center, StringAlignment.Center, false, 0.32f);
        }

        private void DrawCoverWindowButtons(Graphics g)
        {
            if (_hoverTop == 1) Theme.FillRound(g, MinRect, 9f, Color.FromArgb(205, 255, 255, 255));
            else Theme.FillRound(g, MinRect, 9f, Color.FromArgb(100, 255, 255, 255));
            Color minColor = _hoverTop == 1 ? Theme.TextPrimary : Color.FromArgb(188, 103, 86, 88);
            using (Pen pen = new Pen(minColor, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, MinRect.X + 10.5f, MinRect.Y + 15.5f, MinRect.X + 21.5f, MinRect.Y + 15.5f);
            }

            if (_hoverTop == 2) Theme.FillRound(g, CloseRect, 9f, Color.FromArgb(215, 246, 219, 218));
            else Theme.FillRound(g, CloseRect, 9f, Color.FromArgb(100, 255, 255, 255));
            Color closeColor = _hoverTop == 2 ? Theme.TextPrimary : Color.FromArgb(188, 103, 86, 88);
            float cx = CloseRect.X + CloseRect.Width * 0.5f;
            float cy = CloseRect.Y + CloseRect.Height * 0.5f;
            using (Pen pen = new Pen(closeColor, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
            }
        }

        private void DrawTopBar(Graphics g)
        {
            // About text button.
            if (_hoverTop == 0) Theme.FillRound(g, AboutRect, 8f, Color.FromArgb(250, 235, 231));
            Theme.DrawText(g, "关于", Theme.FontSmall, _hoverTop == 0 ? Theme.TextSecondary : Theme.TextMuted,
                AboutRect, StringAlignment.Center, StringAlignment.Center, false);

            // Minimize button.
            if (_hoverTop == 1) Theme.FillRound(g, MinRect, 8f, Color.FromArgb(249, 233, 228));
            Color minColor = _hoverTop == 1 ? Theme.TextPrimary : Color.FromArgb(147, 124, 124);
            using (Pen pen = new Pen(minColor, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, MinRect.X + 10.5f, MinRect.Y + 15.5f, MinRect.X + 21.5f, MinRect.Y + 15.5f);
            }

            // Close button.
            if (_hoverTop == 2) Theme.FillRound(g, CloseRect, 8f, Color.FromArgb(246, 219, 218));
            Color closeColor = _hoverTop == 2 ? Theme.TextPrimary : Color.FromArgb(147, 124, 124);
            using (Pen pen = new Pen(closeColor, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = CloseRect.X + CloseRect.Width * 0.5f;
                float cy = CloseRect.Y + CloseRect.Height * 0.5f;
                g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
            }
        }

        private static int PageIconIndex(int page)
        {
            switch (page)
            {
                case 0: return SigewinneIcons.BubbleGun;
                case 1: return SigewinneIcons.PulseHeart;
                case 2: return SigewinneIcons.CameraLens;
                case 3: return SigewinneIcons.RibbonBow;
                default: return SigewinneIcons.GearHeart;
            }
        }

        private void DrawSidebar(Graphics g)
        {
            // Avatar halo + round lantern illustration (our existing in-app icon).
            Theme.FillRound(g, new RectangleF(93f, 55f, 112f, 112f), 56f, Color.FromArgb(72, 255, 255, 255));
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(34, 236, 150, 154)))
            {
                g.FillEllipse(halo, 92f, 62f, 114f, 110f);
            }
            Theme.DrawLogo(g, new RectangleF(99f, 61f, 100f, 100f), 50f);
            using (GraphicsPath ring = new GraphicsPath())
            {
                ring.AddEllipse(99.5f, 61.5f, 99f, 99f);
                using (Pen pen = new Pen(Color.FromArgb(235, 255, 255, 255), 3f))
                {
                    g.DrawPath(pen, ring);
                }
            }

            Theme.DrawText(g, "梦心启动器", Theme.FontBrand, Theme.TextPrimary,
                new RectangleF(0f, 180f, SidebarW, 32f), StringAlignment.Center, StringAlignment.Center, false);
            Theme.DrawText(g, "希格雯的本地护理站", Theme.FontSmall, Theme.TextMuted,
                new RectangleF(0f, 213f, SidebarW, 20f), StringAlignment.Center, StringAlignment.Center, false);

            RectangleF badge = new RectangleF((SidebarW - 140f) * 0.5f, 245f, 140f, 28f);
            Theme.DrawSoftShadow(g, badge, 14f, 4, 20);
            Theme.FillRound(g, badge, 14f, Color.FromArgb(255, 250, 247));
            Theme.DrawRound(g, new RectangleF(badge.X + 0.5f, badge.Y + 0.5f, badge.Width - 1f, badge.Height - 1f), 14f, Color.FromArgb(246, 229, 223), 1f);
            Theme.DrawText(g, "原神 7.3 · 插件 0.1.2", Theme.FontBadge, Color.FromArgb(213, 125, 138),
                badge, StringAlignment.Center, StringAlignment.Center, false);

            for (int i = 0; i < _pages.Count; i++)
            {
                RectangleF r = new RectangleF(20f, 292f + i * 58f, 258f, 46f);
                if (i == _pageIndex)
                {
                    Theme.DrawSoftShadow(g, r, 14f, 5, 30);
                    Theme.FillRound(g, r, 14f, Color.White);
                    Theme.FillRound(g, new RectangleF(28f, r.Y + 11f, 4f, 24f), 2f, Theme.AccentPink);
                }
                else if (i == _hoverNav)
                {
                    Theme.FillRound(g, r, 14f, Color.FromArgb(110, 255, 255, 255));
                }
                SigewinneIcons.Draw(g, PageIconIndex(i), new RectangleF(48f, r.Y + 10f, 26f, 26f));
                if (i == _pageIndex)
                {
                    Theme.DrawText(g, _pages[i].Nav, Theme.FontNav, Theme.AccentPink,
                        new RectangleF(84f, r.Y, 184f, r.Height), StringAlignment.Near, StringAlignment.Center, true);
                }
                else
                {
                    Theme.DrawText(g, _pages[i].Nav, Theme.FontNavRegular, Color.FromArgb(121, 96, 96),
                        new RectangleF(84f, r.Y, 184f, r.Height), StringAlignment.Near, StringAlignment.Center, true);
                }
            }

            // Status card at the bottom of the sidebar.
            RectangleF card = new RectangleF(18f, 660f, 262f, 154f);
            Theme.DrawSoftShadow(g, card, 16f, 6, 24);
            Theme.FillRound(g, card, 16f, Color.FromArgb(190, 255, 251, 247));
            Theme.DrawRound(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1f, card.Height - 1f), 16f, Color.FromArgb(236, 247, 232, 227), 1f);

            SigewinneIcons.Draw(g, SigewinneIcons.PotionBottle, new RectangleF(33f, 668.5f, 20f, 20f));
            Theme.DrawText(g, "游戏状态", Theme.FontSmall, Theme.TextMuted, 57f, 672f);

            Color dotColor = _gameRunning ? (_gameInjected ? Theme.Success : Theme.Warning) : Color.FromArgb(190, 173, 173);
            using (SolidBrush glow = new SolidBrush(Theme.WithAlpha(dotColor, 55)))
            {
                g.FillEllipse(glow, 34f, 696f, 13f, 13f);
            }
            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, 37f, 699f, 7f, 7f);
            }
            string mainState = _gameRunning ? (_gamePid > 0 ? string.Format("运行中 · PID {0}", _gamePid) : "运行中") : "未运行";
            Theme.DrawText(g, mainState, Theme.FontBodyBold, Theme.TextPrimary,
                new RectangleF(54f, 691f, 208f, 24f), StringAlignment.Near, StringAlignment.Center, true);

            Color detailColor = _statusError ? Theme.Danger : Theme.TextMuted;
            // 状态说明允许折成两行完整显示；更长内容可在鼠标悬停时查看完整提示。
            Theme.DrawText(g, _statusText, Theme.FontTiny, detailColor,
                new RectangleF(36f, 717f, 226f, 38f), StringAlignment.Near, StringAlignment.Near, false);

            Theme.DrawText(g, "v0.1.2 · 本地精简版", Theme.FontTiny, Theme.TextFaint,
                new RectangleF(0f, 836f, SidebarW, 20f), StringAlignment.Center, StringAlignment.Center, false);
        }

        private void DrawMain(Graphics g)
        {
            PageDef page = _pages[_pageIndex];

            // Top header with a Sigewinne-themed icon matching the current page.
            int pageIcon = PageIconIndex(_pageIndex);
            SigewinneIcons.Draw(g, pageIcon, new RectangleF(ContentX, 47f, 36f, 36f));
            Theme.DrawText(g, page.Title, Theme.FontHeading, Theme.TextPrimary, ContentX + 46f, 47f);
            Theme.DrawText(g, page.Subtitle, Theme.FontSmall, Theme.TextSecondary, ContentX + 47f, 94f);
            Theme.DrawText(g, "改动即保存", Theme.FontSmall, Theme.TextMuted,
                new RectangleF(1192f, 57f, 80f, 22f), StringAlignment.Far, StringAlignment.Center, false);

            if (_pageIndex == 0)
            {
                // Launch card.
                RectangleF start = new RectangleF(ContentX, StartCardY, ContentW, StartCardH);
                Theme.DrawGlassCard(g, start, 20f);
                SigewinneIcons.Draw(g, SigewinneIcons.Syringe, new RectangleF(362f, 134f, 26f, 26f));
                Theme.DrawText(g, "开始游戏", Theme.FontCardTitle, Theme.TextPrimary, 396f, 136f);
                Theme.DrawText(g, "游戏路径", Theme.FontSmall, Theme.TextMuted, 396f, 172f);

                Theme.FillRound(g, PathFieldRect, 10f, Theme.InputBg);
                Theme.DrawRound(g, new RectangleF(PathFieldRect.X + 0.5f, PathFieldRect.Y + 0.5f, PathFieldRect.Width - 1f, PathFieldRect.Height - 1f), 10f, Theme.InputBorder, 1f);
                bool valid = IsValidGame(_gamePath);
                string pathText = valid ? _gamePath : "未找到游戏，请点击“浏览...”选择 YuanShen.exe";
                Theme.DrawText(g, pathText, Theme.FontPath, valid ? Theme.TextPrimary : Theme.Warning,
                    new RectangleF(410f, 195f, 724f, 42f), StringAlignment.Near, StringAlignment.Center, true);

                Theme.DrawText(g, "额外启动参数", Theme.FontSmall, Theme.TextMuted, 396f, 256f);
                Theme.FillRound(g, ArgsFieldRect, 10f, Theme.InputBg);
                Theme.DrawRound(g, new RectangleF(ArgsFieldRect.X + 0.5f, ArgsFieldRect.Y + 0.5f, ArgsFieldRect.Width - 1f, ArgsFieldRect.Height - 1f), 10f, Theme.InputBorder, 1f);

                // Quick switches card.
                RectangleF quick = new RectangleF(ContentX, 438f, ContentW, 338f);
                Theme.DrawGlassCard(g, quick, 20f);
                SigewinneIcons.Draw(g, SigewinneIcons.Sparkle, new RectangleF(362f, 452f, 26f, 26f));
                Theme.DrawText(g, "快速开关", Theme.FontCardTitle, Theme.TextPrimary, 396f, 454f);
            }
            else
            {
                int count = page.Rows.Count;
                float cardH = 85f + count * 52f;
                RectangleF card = new RectangleF(ContentX, 115f, ContentW, cardH);
                Theme.DrawGlassCard(g, card, 20f);
                SigewinneIcons.Draw(g, pageIcon, new RectangleF(362f, 134f, 26f, 26f));
                Theme.DrawText(g, page.Title, Theme.FontCardTitle, Theme.TextPrimary, 396f, 136f);
                Theme.DrawText(g, string.Format("共 {0} 项功能", count), Theme.FontSmall, Theme.TextMuted,
                    new RectangleF(ContentRight - 37f - 160f, 134f, 160f, 22f), StringAlignment.Far, StringAlignment.Center, false);
                if (_pageIndex == 3) DrawQuickToolsCard(g);
                if (_pageIndex == 4) DrawAppearanceCard(g);
            }

            // Footer hint with hydro bubble check icon.
            SigewinneIcons.Draw(g, SigewinneIcons.BubbleCheck, new RectangleF(ContentX, 794f, 20f, 20f));
            Theme.DrawText(g, "改动即时保存；插件本体与注入模块都在本目录，删掉本目录即可恢复原样。", Theme.FontSmall, Theme.TextMuted, ContentX + 28f, 796.5f);
        }

        private void MarkDirty()
        {
            _savePending = true;
            _statusText = "正在保存配置…";
            _statusColor = Theme.AccentPink;
            _statusError = false;
            InvalidateStatus();
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void OnSaveTimerTick(object sender, EventArgs e)
        {
            FlushSave();
        }

        private bool FlushSave()
        {
            _saveTimer.Stop();
            if (!_savePending) return true;
            try
            {
                _config.Save();
                _savePending = false;
                string suffix = _injectedActive ? " · 游戏内自动热重载" : " · 启动游戏后生效";
                _statusText = "已保存 " + DateTime.Now.ToString("HH:mm:ss") + suffix;
                _statusColor = Theme.Success;
                _statusError = false;
                InvalidateStatus();
                return true;
            }
            catch (Exception ex)
            {
                _statusText = "保存失败：" + ex.Message;
                _statusColor = Theme.Danger;
                _statusError = true;
                InvalidateStatus();
                Injector.Log("[Config] 保存失败：" + ex);
                return false;
            }
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            if (!_resetArmed)
            {
                _resetArmed = true;
                _resetBtn.Text = "再次点击确认";
                _resetTimer.Stop();
                _resetTimer.Start();
                return;
            }

            _resetArmed = false;
            _resetTimer.Stop();
            _resetBtn.Text = "恢复默认";
            foreach (SettingRow row in _allRows) row.ResetToDefault();
            _config.ResetDefaults();
            MarkDirty();
            if (FlushSave())
            {
                _statusText = "已恢复默认配置 · " + DateTime.Now.ToString("HH:mm:ss");
                _statusColor = Theme.Success;
                _statusError = false;
                InvalidateStatus();
            }
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "选择原神游戏程序";
                ofd.Filter = "原神游戏程序 (YuanShen.exe;GenshinImpact.exe)|YuanShen.exe;GenshinImpact.exe|可执行文件 (*.exe)|*.exe";
                ofd.CheckFileExists = true;
                ofd.Multiselect = false;
                if (IsValidGame(_gamePath))
                {
                    try { ofd.InitialDirectory = Path.GetDirectoryName(_gamePath); } catch { }
                }
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                if (!GameLocator.IsSupportedExe(ofd.FileName))
                {
                    MessageBox.Show(this, "请选择《原神》的 YuanShen.exe 或 GenshinImpact.exe。", "路径不正确", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _gamePath = ofd.FileName;
                SettingsStore.SaveSettings(_settingsPath, _gamePath, (_launchArgs ?? string.Empty).Trim());
                Invalidate();
                SetStatus("已更新游戏路径 · 启动时自动注入", Theme.Success, false);
            }
        }

        private void OnAboutClick(object sender, EventArgs e)
        {
            using (AboutForm form = new AboutForm())
            {
                form.ShowDialog(this);
            }
            Activate();
        }

        private float GetAppearanceCardY()
        {
            int count = (_pages != null && _pages.Count > 4) ? _pages[4].Rows.Count : 0;
            return Math.Max(434f, 115f + 85f + count * 52f + 16f);
        }

        private void DrawAppearanceCard(Graphics g)
        {
            float y = GetAppearanceCardY();
            RectangleF card = new RectangleF(ContentX, y, ContentW, 150f);
            Theme.DrawGlassCard(g, card, 20f);
            SigewinneIcons.Draw(g, SigewinneIcons.SigewinneBow, new RectangleF(362f, y + 18f, 26f, 26f));
            Theme.DrawText(g, "背景外观", Theme.FontCardTitle, Theme.TextPrimary, 396f, y + 20f);
            Theme.DrawText(g, "整张窗口使用半透明壁纸，拖动滑条即可调整背景图的透明度。", Theme.FontSmall, Theme.TextMuted, 396f, y + 54f);
            Theme.DrawText(g, "背景图透明度", Theme.FontBodyBold, Theme.TextSecondary,
                new RectangleF(396f, y + 88f, 160f, 36f), StringAlignment.Near, StringAlignment.Center, false);
            Theme.DrawText(g, "0% 隐藏 · 100% 不透明", Theme.FontTiny, Theme.TextFaint,
                new RectangleF(396f, y + 118f, 160f, 20f), StringAlignment.Near, StringAlignment.Center, false);
        }

        private void DrawQuickToolsCard(Graphics g)
        {
            RectangleF card = new RectangleF(ContentX, 476f, ContentW, 164f);
            Theme.DrawGlassCard(g, card, 20f);
            SigewinneIcons.Draw(g, SigewinneIcons.Tail, new RectangleF(362f, 494f, 26f, 26f));
            Theme.DrawText(g, "快捷操作与连点器", Theme.FontCardTitle, Theme.TextPrimary, 396f, 495f);
            Theme.DrawText(g, "用快捷键切换预设帧率 / 微调目标帧率，或按住触发键模拟高频连点。", Theme.FontSmall, Theme.TextMuted, 396f, 524f);

            string line1;
            Color color1;
            if (_quickCfg.QuickFpsEnabled)
            {
                line1 = string.Format("快捷操作：已开启 · 槽位 1/2/3 = {0}/{1}/{2} FPS · 幅度 {3}",
                    _quickCfg.SlotFps[0], _quickCfg.SlotFps[1], _quickCfg.SlotFps[2], _quickCfg.AdjustStep);
                color1 = Theme.Success;
            }
            else
            {
                line1 = "快捷操作：未开启";
                color1 = Theme.TextMuted;
            }

            string line2;
            Color color2;
            if (_quickCfg.AutoClickerEnabled)
            {
                string modeText = _quickCfg.AutoClickerMode == AutoClickerService.ModeMouseLeft ? "鼠标左键" :
                    (_quickCfg.AutoClickerMode == AutoClickerService.ModeMouseRight ? "鼠标右键" : "键盘");
                string stopText = _quickCfg.StopKey > 0 ? " · 按 " + KeyText.Describe(_quickCfg.StopKey) + " 停止" : " · 未设置停止键";
                line2 = "连点器：已开启 · " + modeText + "模式" + stopText;
                color2 = Theme.Success;
            }
            else
            {
                line2 = "连点器：未开启";
                color2 = Theme.TextMuted;
            }

            Theme.DrawText(g, line1, Theme.FontSmall, color1, 396f, 551f);
            Theme.DrawText(g, line2, Theme.FontSmall, color2, 396f, 575f);
            Theme.DrawText(g, "快捷键仅在游戏运行时响应；连点器在启动器运行期间生效。", Theme.FontTiny, Theme.TextMuted, 396f, 599f);
        }

        private void OnQuickToolsClick(object sender, EventArgs e)
        {
            if (_quickForm != null && !_quickForm.IsDisposed)
            {
                _quickForm.Activate();
                return;
            }
            _quickFpsSvc.Paused = true;
            QuickToolsForm form = new QuickToolsForm(_quickCfg, OnQuickConfigChanged);
            _quickForm = form;
            try
            {
                form.ShowDialog(this);
            }
            finally
            {
                _quickForm = null;
                _quickFpsSvc.Paused = false;
                try { form.Dispose(); } catch { }
            }
            Activate();
            Invalidate();
        }

        private void OnQuickConfigChanged(QuickToolsConfig cfg)
        {
            if (cfg == null) return;
            _quickCfg = cfg.Clone();
            _quickCfg.Normalize();
            QuickToolsConfig.Save(_quickConfigPath, _quickCfg);
            _quickFpsSvc.ApplyConfig(_quickCfg);
            _autoClicker.ApplyConfig(_quickCfg);
            if (_pageIndex == 3) Invalidate(UiRect(ContentX, 470, ContentW, 180));
        }

        private void OnQuickSlotTriggered(int slot, int fps)
        {
            if (_closing) return;
            ApplyQuickTargetFps(fps, string.Format("快捷操作 · 已切换到槽位 {0}（{1} FPS）", slot + 1, fps));
        }

        private void OnQuickAdjustRequested(int delta)
        {
            if (_closing) return;
            int current = 60;
            int parsed;
            if (int.TryParse(_config.GetRaw("TargetFps"), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) current = parsed;
            int next = Math.Max(QuickToolsConfig.MinHotkeyFps, Math.Min(QuickToolsConfig.MaxFps, current + delta));
            ApplyQuickTargetFps(next, string.Format("快捷操作 · 目标帧率 {0} → {1} FPS", current, next));
        }

        private void ApplyQuickTargetFps(int fps, string message)
        {
            if (_closing) return;
            fps = Math.Max(QuickToolsConfig.MinSlotFps, Math.Min(QuickToolsConfig.MaxFps, fps));
            string raw = fps.ToString(CultureInfo.InvariantCulture);
            if (!string.Equals(_config.GetRaw("TargetFps"), raw, StringComparison.Ordinal))
            {
                _config.SetRaw("TargetFps", raw);
                List<SettingRow> rows;
                if (_rowsByKey.TryGetValue("TargetFps", out rows))
                {
                    foreach (SettingRow row in rows) row.SetRawValue(raw, true);
                }
                _savePending = true;
                FlushSave();
            }
            _statusText = message;
            _statusColor = Theme.Success;
            _statusError = false;
            InvalidateStatus();
        }

        private void OnAutoClickerStoppedByHotkey()
        {
            if (_closing || IsDisposed) return;
            try
            {
                if (IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate { HandleAutoClickerStoppedByHotkey(); });
                }
            }
            catch { }
        }

        private void HandleAutoClickerStoppedByHotkey()
        {
            if (_closing) return;
            _quickCfg.AutoClickerEnabled = false;
            QuickToolsConfig.Save(_quickConfigPath, _quickCfg);
            _autoClicker.ApplyConfig(_quickCfg);
            if (_quickForm != null && !_quickForm.IsDisposed) _quickForm.NotifyStoppedByHotkey();
            SetStatus("连点器已通过停止快捷键关闭", Theme.Warning, false);
            if (_pageIndex == 3) Invalidate(UiRect(ContentX, 470, ContentW, 180));
        }

        private void OnOpenDirClick(object sender, EventArgs e)
        {
            try
            {
                if (IsValidGame(_gamePath))
                {
                    Process.Start("explorer.exe", "/select,\"" + _gamePath + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "\"" + Injector.BaseDirectory.TrimEnd('\\') + "\"");
                }
            }
            catch (Exception ex)
            {
                SetStatus("无法打开目录：" + ex.Message, Theme.Danger, true);
            }
        }

        private void OnEndGameClick(object sender, EventArgs e)
        {
            Process game = GameLocator.FindRunningGame();
            if (game == null)
            {
                RefreshProcessState();
                return;
            }
            try
            {
                DialogResult result = MessageBox.Show(this, "确定要结束正在运行的游戏吗？未保存的游戏进度可能丢失。", "结束游戏",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes)
                {
                    game.Dispose();
                    return;
                }
                try
                {
                    if (!game.CloseMainWindow() || !game.WaitForExit(2500))
                    {
                        game.Kill();
                        game.WaitForExit(1500);
                    }
                }
                catch { }
                game.Dispose();
                RefreshProcessState();
                SetStatus("已结束游戏进程", Theme.Warning, false);
            }
            catch (Exception ex)
            {
                try { game.Dispose(); } catch { }
                SetStatus("结束游戏失败：" + ex.Message, Theme.Danger, true);
            }
        }

        private void RefreshProcessState()
        {
            if (_launching) return;
            Process game = GameLocator.FindRunningGame();
            bool running = game != null;
            if (running)
            {
                DateTime started = DateTime.Now;
                int pid = 0;
                try { started = game.StartTime; pid = game.Id; } catch { }
                bool injected = HeartbeatIsFresh(started);
                game.Dispose();
                _injectedActive = injected;
                _gameRunning = true;
                _gameInjected = injected;
                _gamePid = pid;
                _endGameBtn.Enabled = true;

                _launchBtn.Enabled = false;
                _launchBtn.Text = "游戏运行中";
                if (!_wasRunning)
                {
                    if (injected) SetStatus("已检测到游戏运行中 · 修改配置将自动热重载", Theme.Success, false);
                    else SetStatus("检测到游戏正在运行\n通过本程序启动可启用自动注入", Theme.Warning, false);
                }
                else InvalidateStatus();
                _wasRunning = true;
            }
            else
            {
                bool hadBeenRunning = _wasRunning;
                _wasRunning = false;
                _gameRunning = false;
                _gameInjected = false;
                _gamePid = 0;
                _injectedActive = false;
                _endGameBtn.Enabled = false;
                _launchBtn.Enabled = true;
                _launchBtn.Text = "原神启动!";
                if (hadBeenRunning) SetStatus("游戏已退出 · 当前配置已保留", Theme.TextMuted, false);
                else InvalidateStatus();
            }
        }

        private bool HeartbeatIsFresh(DateTime processStart)
        {
            try
            {
                if (!File.Exists(Injector.HeartbeatPath)) return false;
                DateTime hb = File.GetLastWriteTime(Injector.HeartbeatPath);
                return hb >= processStart.AddSeconds(-3) && hb <= DateTime.Now.AddSeconds(5);
            }
            catch { return false; }
        }

        private static long HeartbeatStamp()
        {
            try
            {
                if (!File.Exists(Injector.HeartbeatPath)) return 0;
                return File.GetLastWriteTimeUtc(Injector.HeartbeatPath).Ticks;
            }
            catch { return 0; }
        }

        private async void OnLaunchClick(object sender, EventArgs e)
        {
            if (_launching) return;
            if (GameLocator.FindRunningGame() != null)
            {
                RefreshProcessState();
                return;
            }
            if (!IsValidGame(_gamePath))
            {
                OnBrowseClick(sender, e);
                if (!IsValidGame(_gamePath)) return;
            }

            string coreError;
            if (!Injector.ValidateCore(out coreError))
            {
                MessageBox.Show(this, "无法启动：\r\n" + coreError, "梦心启动器", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!FlushSave()) return;

            _launching = true;
            _launchBtn.Enabled = false;
            _launchBtn.Text = "正在启动…";
            _browseBtn.Enabled = false;
            _statusText = IsAdministrator() ? "正在注入核心并启动游戏…" : "正在请求管理员权限并注入核心…";
            _statusColor = Theme.Warning;
            _statusError = false;
            InvalidateStatus();

            _heartbeatBeforeTicks = HeartbeatStamp();
            _launchStartedAt = DateTime.Now;
            string gamePath = _gamePath;
            string coreDir = Injector.CoreDirectory;
            string extraArgs = (_argsBox != null ? _argsBox.Text : _launchArgs) ?? string.Empty;
            extraArgs = extraArgs.Trim();
            _launchArgs = extraArgs;
            SettingsStore.SaveSettings(_settingsPath, _gamePath, _launchArgs);

            try
            {
                if (IsAdministrator())
                {
                    await Task.Run(delegate { Injector.LaunchAndInject(gamePath, coreDir, extraArgs); });
                }
                else
                {
                    string result = await Task.Run<string>(delegate { return LaunchElevated(gamePath, coreDir, extraArgs); });
                    if (result == "CANCEL")
                    {
                        CancelLaunch("已取消启动 · 未获得管理员权限", false);
                        return;
                    }
                    if (result != "OK") throw new Exception(result.StartsWith("ERR:") ? result.Substring(4) : result);
                }

                _statusText = "已发送注入指令 · 正在等待游戏初始化…";
                _statusColor = Theme.AccentPink;
                _statusError = false;
                InvalidateStatus();
                _launchTimer.Start();
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) CancelLaunch("已取消启动 · 未获得管理员权限", false);
                else FailLaunch("启动失败：" + ex.Message, true);
            }
            catch (Exception ex)
            {
                Injector.Log("[Launch] 启动失败：" + ex);
                FailLaunch("启动失败：" + ex.Message, true);
            }
        }

        private static string QuoteArg(string value)
        {
            if (value == null) value = string.Empty;
            string escaped = value.Replace("\"", "\\\"");
            if (escaped.EndsWith("\\")) escaped += "\\";
            return "\"" + escaped + "\"";
        }

        private static string LaunchElevated(string gamePath, string coreDir, string extraArgs)
        {
            string resultPath = Path.Combine(Path.GetTempPath(), "mengxin_launch_" + Process.GetCurrentProcess().Id + "_" + DateTime.Now.Ticks + ".txt");
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = Application.ExecutablePath;
            psi.Arguments = "--elevated-launch " + QuoteArg(gamePath) + " " + QuoteArg(coreDir) + " " + QuoteArg(extraArgs ?? string.Empty) + " " + QuoteArg(resultPath);
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            psi.WorkingDirectory = Injector.BaseDirectory;
            try
            {
                using (Process process = Process.Start(psi))
                {
                    if (process == null) throw new Exception("未能启动管理员注入进程");
                    if (!process.WaitForExit(30000))
                    {
                        try { process.Kill(); } catch { }
                        throw new Exception("管理员注入进程超时");
                    }
                    string msg = string.Empty;
                    try
                    {
                        if (File.Exists(resultPath)) msg = File.ReadAllText(resultPath).Trim();
                    }
                    catch { }
                    try { if (File.Exists(resultPath)) File.Delete(resultPath); } catch { }
                    if (process.ExitCode == 0) return "OK";
                    if (msg.StartsWith("ERR:")) return msg;
                    return "ERR:管理员注入进程退出码 " + process.ExitCode;
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return "CANCEL";
                throw;
            }
        }

        private void CancelLaunch(string text, bool error)
        {
            _launchTimer.Stop();
            _launching = false;
            _wasRunning = false;
            _injectedActive = false;
            _gameRunning = false;
            _gameInjected = false;
            _gamePid = 0;
            _endGameBtn.Enabled = false;
            _launchBtn.Enabled = true;
            _launchBtn.Text = "原神启动!";
            _browseBtn.Enabled = true;
            SetStatus(text, Theme.TextMuted, error);
            Invalidate();
        }

        private void FailLaunch(string message, bool showDialog)
        {
            _launchTimer.Stop();
            _launching = false;
            _wasRunning = false;
            _injectedActive = false;
            _gameRunning = false;
            _gameInjected = false;
            _gamePid = 0;
            _endGameBtn.Enabled = false;
            _launchBtn.Enabled = true;
            _launchBtn.Text = "原神启动!";
            _browseBtn.Enabled = true;
            SetStatus(message, Theme.Danger, true);
            Invalidate();
            if (showDialog)
            {
                MessageBox.Show(this, message + "\r\n\r\n详细信息已写入 logs\\launcher.log。", "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PollLaunchState(object sender, EventArgs e)
        {
            if (!_launching)
            {
                _launchTimer.Stop();
                return;
            }

            long nowTicks = HeartbeatStamp();
            if (nowTicks > _heartbeatBeforeTicks)
            {
                _launchTimer.Stop();
                _launching = false;
                _wasRunning = true;
                _injectedActive = true;
                _gameRunning = true;
                _gameInjected = true;
                Process runningGame = GameLocator.FindRunningGame();
                if (runningGame != null)
                {
                    try { _gamePid = runningGame.Id; } catch { }
                    runningGame.Dispose();
                }
                _launchBtn.Enabled = false;
                _launchBtn.Text = "游戏运行中";
                _browseBtn.Enabled = true;
                _endGameBtn.Enabled = true;
                SetStatus("启动成功 · 25 项功能已注入，修改配置可热重载", Theme.Success, false);
                Invalidate();
                return;
            }

            Process game = GameLocator.FindRunningGame();
            bool running = game != null;
            if (game != null) game.Dispose();

            double elapsed = (DateTime.Now - _launchStartedAt).TotalSeconds;
            if (!running && elapsed > 4.0)
            {
                Injector.Log("[Launch] 游戏进程启动后很快退出");
                FailLaunch("启动失败：游戏进程启动后很快退出，未检测到注入日志", true);
                return;
            }

            if (elapsed > 18.0)
            {
                _launchTimer.Stop();
                _launching = false;
                _browseBtn.Enabled = true;
                _launchBtn.Enabled = !running;
                _launchBtn.Text = running ? "游戏运行中" : "原神启动!";
                _wasRunning = running;
                _injectedActive = false;
                _gameRunning = running;
                _gameInjected = false;
                _gamePid = 0;
                _endGameBtn.Enabled = running;
                SetStatus(running ? "游戏已启动，但未检测到注入心跳 · 请查看 logs\\launcher.log" : "启动失败 · 未检测到游戏进程", running ? Theme.Warning : Theme.Danger, !running);
                Invalidate();
            }
        }
    }
}