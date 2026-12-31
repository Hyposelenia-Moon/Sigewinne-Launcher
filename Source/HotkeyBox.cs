using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MengxinLauncher
{
    /// <summary>
    /// 录制热键时用低级钩子读取原始按键，避免中文输入法把字母键转成 VK_PROCESSKEY(229)
    /// （与 FocalorsLauncher 的录制方式一致，同时也支持鼠标侧键）。
    /// </summary>
    internal static class HotkeyRecorder
    {
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        private static HotkeyBox _active;
        private static IntPtr _kbHook = IntPtr.Zero;
        private static IntPtr _mouseHook = IntPtr.Zero;
        private static LowLevelKeyboardProc _kbProc;
        private static LowLevelMouseProc _mouseProc;

        public static void Begin(HotkeyBox box)
        {
            if (box == null) return;
            if (_active != null && _active != box) _active.CancelRecording();
            _active = box;
            Install();
        }

        public static void End(HotkeyBox box)
        {
            if (_active == box) _active = null;
            if (_active == null) Uninstall();
        }

        private static void Install()
        {
            if (_kbHook != IntPtr.Zero || _mouseHook != IntPtr.Zero) return;
            try
            {
                if (_kbProc == null) _kbProc = KeyboardProc;
                if (_mouseProc == null) _mouseProc = MouseProc;
                IntPtr hMod = GetModuleHandle(null);
                _kbHook = SetWindowsHookEx(13, _kbProc, hMod, 0);
                _mouseHook = SetWindowsHookExMouse(14, _mouseProc, hMod, 0);
            }
            catch { }
        }

        private static void Uninstall()
        {
            try
            {
                if (_kbHook != IntPtr.Zero) { UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
                if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
            }
            catch { }
        }

        private static IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                HotkeyBox box = _active;
                if (nCode >= 0 && box != null && box.IsRecording)
                {
                    int wp = wParam.ToInt32();
                    bool down = wp == 0x0100 || wp == 0x0104; // WM_KEYDOWN / WM_SYSKEYDOWN
                    if (down)
                    {
                        int vk = Marshal.ReadInt32(lParam);
                        if (vk == 0x1B)
                        {
                            box.CancelRecording();
                            return (IntPtr)1;
                        }
                        if (!KeyText.IsModifierOnly(vk))
                        {
                            box.CompleteRecording(vk);
                            return (IntPtr)1;
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        private static IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                HotkeyBox box = _active;
                if (nCode >= 0 && box != null && box.IsRecording)
                {
                    int message = wParam.ToInt32();
                    if (message == 0x020B) // WM_XBUTTONDOWN
                    {
                        uint mouseData = (uint)Marshal.ReadInt32(lParam, 8);
                        int button = (int)((mouseData >> 16) & 0xFFFF);
                        box.CompleteRecording(button == 2 ? 0x06 : 0x05);
                        return (IntPtr)1;
                    }
                }
            }
            catch { }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", EntryPoint = "SetWindowsHookEx", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookExMouse(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    /// <summary>点一下进入录制，再按任意键完成绑定的热键输入框。</summary>
    internal sealed class HotkeyBox : Control
    {
        private int _virtualKey;
        private bool _recording;
        private bool _hover;
        private bool _hoverClear;

        public event EventHandler KeyChanged;

        public HotkeyBox(int virtualKey, bool allowNone)
        {
            AllowNone = allowNone;
            _virtualKey = Math.Max(0, Math.Min(255, virtualKey));
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(230, 34);
            BackColor = Theme.CardBg;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool AllowNone { get; private set; }

        public int VirtualKey
        {
            get { return _virtualKey; }
            set
            {
                int v = Math.Max(0, Math.Min(255, value));
                if (!AllowNone && v == 0) v = _virtualKey > 0 ? _virtualKey : 0x77;
                if (v == _virtualKey) return;
                _virtualKey = v;
                Invalidate();
                EventHandler handler = KeyChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetKeySilent(int value)
        {
            _virtualKey = Math.Max(0, Math.Min(255, value));
            _recording = false;
            Invalidate();
        }

        public bool IsRecording { get { return _recording; } }

        public void CancelRecording()
        {
            if (!_recording) return;
            _recording = false;
            HotkeyRecorder.End(this);
            Invalidate();
        }

        public void CompleteRecording(int vk)
        {
            if (!_recording) return;
            _recording = false;
            HotkeyRecorder.End(this);
            if (_virtualKey == vk) Invalidate();
            else VirtualKey = vk;
        }

        private RectangleF ClearRect()
        {
            float s = Theme.UiScale;
            float w = Width / s;
            float h = Height / s;
            return new RectangleF(w - 52f, (h - 16f) * 0.5f, 16f, 16f);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (_recording) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _hoverClear = false; Invalidate(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            float s = Theme.UiScale;
            PointF p = new PointF(e.X / s, e.Y / s);
            bool overClear = Enabled && AllowNone && _virtualKey > 0 && !_recording && ClearRect().Contains(p);
            if (overClear != _hoverClear) { _hoverClear = overClear; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            if (e.Button == MouseButtons.Right)
            {
                if (AllowNone && _recording == false)
                {
                    _recording = false;
                    VirtualKey = 0;
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            float s = Theme.UiScale;
            PointF p = new PointF(e.X / s, e.Y / s);
            if (AllowNone && _virtualKey > 0 && !_recording && ClearRect().Contains(p))
            {
                VirtualKey = 0;
                return;
            }
            Focus();
            if (CanFocus)
            {
                _recording = true;
                HotkeyRecorder.Begin(this);
                Invalidate();
            }
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            CancelRecording();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!_recording || !Enabled) return;
            // 正常录制由 HotkeyRecorder 低级钩子完成；这里是钩子安装失败时的兜底。
            e.Handled = true;
            e.SuppressKeyPress = true;
            int vk = e.KeyValue;
            if (vk == 0x1B) { CancelRecording(); return; }
            if (KeyText.IsModifierOnly(vk)) return;
            CompleteRecording(vk);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (_recording) e.Handled = true;
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_XBUTTONDOWN = 0x020B;
            if (m.Msg == WM_XBUTTONDOWN && _recording && Enabled)
            {
                int button = (int)((long)m.WParam >> 16);
                CompleteRecording(button == 2 ? 0x06 : 0x05);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) CancelRecording();
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) CancelRecording();
            base.Dispose(disposing);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);
            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);

            Color fill = !Enabled ? Color.FromArgb(249, 242, 239) : (_recording ? Color.FromArgb(255, 244, 242) : (_hover ? Color.FromArgb(255, 249, 247) : Theme.InputBg));
            Theme.FillRound(g, rect, 9f, fill);
            Color border;
            if (_recording) border = Theme.AccentPink;
            else if (!Enabled) border = Color.FromArgb(243, 231, 227);
            else if (_hover || Focused) border = Color.FromArgb(240, 196, 190);
            else border = Theme.InputBorder;
            Theme.DrawRound(g, rect, 9f, border, _recording ? 1.6f : 1f);

            string text;
            Color textColor;
            if (!Enabled)
            {
                text = KeyText.Describe(_virtualKey);
                textColor = Color.FromArgb(190, 174, 174);
            }
            else if (_recording)
            {
                text = "请按下按键…";
                textColor = Theme.AccentPinkDark;
            }
            else if (_virtualKey <= 0)
            {
                text = "未绑定";
                textColor = Theme.TextMuted;
            }
            else
            {
                text = KeyText.Describe(_virtualKey);
                textColor = Theme.TextPrimary;
            }

            float textW = w - (_virtualKey > 0 && AllowNone && Enabled && !_recording ? 60f : 42f);
            Theme.DrawText(g, text, Theme.FontValue, textColor,
                new RectangleF(12f, 0f, Math.Max(24f, textW), h), StringAlignment.Near, StringAlignment.Center, true);

            // 右键 / 小叉：清空（停止快捷键允许留空）
            if (AllowNone && _virtualKey > 0 && Enabled && !_recording)
            {
                RectangleF cr = ClearRect();
                if (_hoverClear)
                {
                    Theme.FillRound(g, cr, 8f, Color.FromArgb(250, 228, 226));
                }
                using (Pen xp = new Pen(_hoverClear ? Theme.AccentPinkDark : Color.FromArgb(178, 156, 156), 1.4f))
                {
                    xp.StartCap = LineCap.Round;
                    xp.EndCap = LineCap.Round;
                    g.DrawLine(xp, cr.X + 5f, cr.Y + 5f, cr.X + 11f, cr.Y + 11f);
                    g.DrawLine(xp, cr.X + 11f, cr.Y + 5f, cr.X + 5f, cr.Y + 11f);
                }
            }

            // 小键盘图标
            Color iconColor = Enabled ? (_recording ? Theme.AccentPink : Color.FromArgb(170, 146, 146)) : Color.FromArgb(205, 190, 190);
            RectangleF kb = new RectangleF(w - 32f, (h - 17f) * 0.5f, 21f, 15f);
            Theme.DrawRound(g, new RectangleF(kb.X + 0.5f, kb.Y + 0.5f, kb.Width - 1f, kb.Height - 1f), 3.5f, iconColor, 1.3f);
            using (SolidBrush dot = new SolidBrush(iconColor))
            {
                for (int row = 0; row < 3; row++)
                {
                    for (int col = 0; col < 4; col++)
                    {
                        if (row == 2 && col > 0 && col < 3) continue;
                        g.FillEllipse(dot, kb.X + 3.2f + col * 4.3f, kb.Y + 3.1f + row * 3.4f, 1.6f, 1.6f);
                    }
                }
                g.FillRectangle(dot, kb.X + 3.6f, kb.Y + 10.2f, 7.4f, 1.5f);
            }
        }
    }
}