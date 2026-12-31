using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal sealed class ToggleSwitch : Control
    {
        private bool _checked;
        private float _anim;
        private Timer _timer;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(52, 28);
            BackColor = Theme.CardBg;
            Cursor = Cursors.Hand;
            TabStop = true;

            _timer = new Timer();
            _timer.Interval = 15;
            _timer.Tick += OnAnimationTick;
        }

        public void UseTransparentSurface()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Invalidate();
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                StartAnimation();
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            _anim = value ? 1f : 0f;
            if (_timer != null) _timer.Stop();
            Invalidate();
        }

        private void StartAnimation()
        {
            _timer.Stop();
            _timer.Start();
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            float target = _checked ? 1f : 0f;
            float diff = target - _anim;
            if (Math.Abs(diff) <= 0.12f)
            {
                _anim = target;
                _timer.Stop();
            }
            else
            {
                _anim += diff * 0.38f;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);

            RectangleF track = new RectangleF(0f, 0f, w - 1f, h - 1f);
            Color offColor = Color.FromArgb(232, 217, 213);
            Color onColor = Theme.AccentPink;
            Color trackColor = Theme.Blend(offColor, onColor, _anim);

            using (GraphicsPath path = Theme.RoundedRect(track, h * 0.5f))
            using (SolidBrush fill = new SolidBrush(trackColor))
            {
                g.FillPath(fill, path);
            }

            float knobSize = h - 6f;
            float knobX = 3f + (w - h) * _anim;
            float knobY = 3f;
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(40, 120, 70, 70)))
            {
                g.FillEllipse(shadow, knobX - 0.3f, knobY + 1.4f, knobSize, knobSize);
            }
            RectangleF knobRect = new RectangleF(knobX, knobY, knobSize, knobSize);
            using (LinearGradientBrush knob = new LinearGradientBrush(knobRect, Color.White, Color.FromArgb(255, 244, 242), 90f))
            {
                g.FillEllipse(knob, knobRect);
            }

            if (Focused)
            {
                using (GraphicsPath focusPath = Theme.RoundedRect(new RectangleF(1.5f, 1.5f, w - 4f, h - 4f), (h - 3f) * 0.5f))
                using (Pen focusPen = new Pen(Color.FromArgb(160, 255, 255, 255), 1f))
                {
                    focusPen.DashStyle = DashStyle.Dot;
                    g.DrawPath(focusPen, focusPath);
                }
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Checked = !Checked;
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class NumberStepper : Control
    {
        private readonly int _min;
        private readonly int _max;
        private readonly int _step;
        private int _value;
        private int _hoverPart; // 0 none, -1 minus, 1 plus
        private bool _editing;
        private bool _committing;
        private TextBox _edit;

        public event EventHandler ValueChanged;

        public NumberStepper(int min, int max, int step, int value)
        {
            _min = min;
            _max = max;
            _step = step;
            _value = Math.Max(min, Math.Min(max, value));
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(132, 36);
            BackColor = Theme.CardBg;
            TabStop = true;

            _edit = new TextBox();
            _edit.BorderStyle = BorderStyle.None;
            _edit.BackColor = Theme.InputBg;
            _edit.ForeColor = Theme.TextPrimary;
            _edit.Font = Theme.FontValue;
            _edit.TextAlign = HorizontalAlignment.Center;
            _edit.Visible = false;
            _edit.KeyDown += OnEditKeyDown;
            _edit.LostFocus += OnEditLostFocus;
            Controls.Add(_edit);
        }

        public void UseTransparentSurface()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Invalidate();
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (clamped == _value) return;
                _value = clamped;
                if (!_editing) Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetValueSilent(int value)
        {
            _value = Math.Max(_min, Math.Min(_max, value));
            if (!_editing) Invalidate();
        }

        public void ApplyUiScale(float scale)
        {
            if (_edit == null) return;
            _edit.Font = Theme.ScaleFont(Theme.FontValue, scale);
        }

        private void Adjust(int delta)
        {
            Value = _value + delta;
        }

        private void BeginEdit()
        {
            if (_editing) return;
            _editing = true;
            float s = Theme.UiScale;
            _edit.Bounds = new Rectangle(
                (int)Math.Round(8f * s), (int)Math.Round(7f * s),
                (int)Math.Round((Width / s - 62f - 14f) * s), (int)Math.Round(20f * s));
            _edit.Text = _value.ToString(CultureInfo.InvariantCulture);
            _edit.Visible = true;
            _edit.Focus();
            _edit.SelectAll();
            Invalidate();
        }

        private void CommitEdit(bool cancel)
        {
            if (!_editing || _committing) return;
            _committing = true;
            if (!cancel)
            {
                int parsed;
                if (int.TryParse(_edit.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                {
                    Value = parsed;
                }
            }
            _editing = false;
            _edit.Visible = false;
            _committing = false;
            Invalidate();
        }

        private void OnEditKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitEdit(false);
                Focus();
                e.SuppressKeyPress = true;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CommitEdit(true);
                Focus();
                e.SuppressKeyPress = true;
                e.Handled = true;
            }
        }

        private void OnEditLostFocus(object sender, EventArgs e)
        {
            if (!_committing) CommitEdit(false);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            float mx = e.X / Theme.UiScale, w = Width / Theme.UiScale;
            int part = 0;
            if (mx >= w - 32) part = 1;
            else if (mx >= w - 62) part = -1;
            if (part != _hoverPart)
            {
                _hoverPart = part;
                Cursor = Cursors.Hand;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverPart != 0)
            {
                _hoverPart = 0;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            float mx = e.X / Theme.UiScale, w = Width / Theme.UiScale;
            if (mx >= w - 32) Adjust(_step);
            else if (mx >= w - 62) Adjust(-_step);
            else BeginEdit();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Adjust(e.Delta > 0 ? _step : -_step);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Adjust(-_step); e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Adjust(_step); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { BeginEdit(); e.Handled = true; }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);

            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            using (GraphicsPath path = Theme.RoundedRect(rect, 9f))
            using (SolidBrush fill = new SolidBrush(Theme.InputBg))
            {
                g.FillPath(fill, path);
            }

            if (_hoverPart != 0 && !_editing)
            {
                RectangleF zone;
                if (_hoverPart < 0) zone = new RectangleF(w - 60f, 3f, 27f, h - 7f);
                else zone = new RectangleF(w - 30f, 3f, 27f, h - 7f);
                Theme.FillRound(g, zone, 6f, Color.FromArgb(252, 236, 233));
            }

            using (Pen divider = new Pen(Color.FromArgb(242, 228, 223), 1f))
            {
                g.DrawLine(divider, w - 62, 8, w - 62, h - 9);
                g.DrawLine(divider, w - 32, 8, w - 32, h - 9);
            }

            Color border = Focused && !_editing ? Theme.AccentPink : Theme.InputBorder;
            Theme.DrawRound(g, rect, 9f, border, 1f);

            if (!_editing)
            {
                RectangleF valueRect = new RectangleF(8f, 1f, w - 62 - 16f, h - 2f);
                Theme.DrawText(g, _value.ToString(CultureInfo.InvariantCulture), Theme.FontValue, Theme.TextPrimary, valueRect, StringAlignment.Center, StringAlignment.Center, false);
            }

            Theme.DrawText(g, "−", Theme.FontBodyBold, _hoverPart < 0 ? Theme.AccentPinkDark : Theme.TextMuted,
                new RectangleF(w - 62f, 0f, 30f, h), StringAlignment.Center, StringAlignment.Center, false);
            Theme.DrawText(g, "+", Theme.FontBodyBold, _hoverPart > 0 ? Theme.AccentPinkDark : Theme.TextMuted,
                new RectangleF(w - 32f, 0f, 31f, h), StringAlignment.Center, StringAlignment.Center, false);
        }
    }

    internal sealed class KeySelector : Control
    {
        private int _virtualKey;
        private bool _hover;

        public event EventHandler KeyChanged;

        public KeySelector(int virtualKey)
        {
            _virtualKey = Math.Max(112, Math.Min(123, virtualKey));
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(116, 36);
            BackColor = Theme.CardBg;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void UseTransparentSurface()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Invalidate();
        }

        public int VirtualKey
        {
            get { return _virtualKey; }
            set
            {
                int clamped = Math.Max(112, Math.Min(123, value));
                if (clamped == _virtualKey) return;
                _virtualKey = clamped;
                Invalidate();
                EventHandler handler = KeyChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public string KeyText
        {
            get { return "F" + (_virtualKey - 111).ToString(CultureInfo.InvariantCulture); }
        }

        public void SetKeySilent(int value)
        {
            _virtualKey = Math.Max(112, Math.Min(123, value));
            Invalidate();
        }

        private void OpenPicker()
        {
            Form owner = FindForm();
            using (KeyPickerPopup popup = new KeyPickerPopup(_virtualKey))
            {
                Point p = PointToScreen(new Point(0, Height + (int)Math.Round(6f * Theme.UiScale)));
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                int margin = (int)Math.Round(6f * Theme.UiScale);
                if (p.X + popup.Width > wa.Right - margin) p.X = wa.Right - popup.Width - margin;
                if (p.Y + popup.Height > wa.Bottom - margin) p.Y = PointToScreen(new Point(0, 0)).Y - popup.Height - margin;
                popup.Location = p;
                if (popup.ShowDialog(owner) == DialogResult.OK)
                {
                    VirtualKey = popup.SelectedKey;
                }
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            OpenPicker();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OpenPicker();
                e.Handled = true;
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);
            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            Theme.FillRound(g, rect, 9f, _hover ? Color.FromArgb(255, 247, 245) : Theme.InputBg);
            Color border = Focused ? Theme.AccentPink : (_hover ? Color.FromArgb(240, 200, 194) : Theme.InputBorder);
            Theme.DrawRound(g, rect, 9f, border, 1f);
            Theme.DrawText(g, KeyText, Theme.FontValue, Theme.TextPrimary, new RectangleF(12f, 0f, w - 38f, h), StringAlignment.Near, StringAlignment.Center, false);

            float cx = w - 18f;
            float cy = h * 0.5f - 1f;
            using (Pen pen = new Pen(_hover ? Theme.AccentPinkDark : Theme.TextMuted, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new PointF[] { new PointF(cx - 4f, cy - 2f), new PointF(cx, cy + 2.5f), new PointF(cx + 4f, cy - 2f) });
            }
        }
    }

    internal sealed class KeyPickerPopup : Form
    {
        private readonly int _current;
        private int _hoverIndex = -1;
        private bool _ready;
        private const int Pad = 9;
        private const int CellW = 44;
        private const int CellH = 34;
        private const int Gap = 5;
        private const int Cols = 4;
        private readonly float _s = Theme.UiScale;

        public int SelectedKey;

        public KeyPickerPopup(int currentKey)
        {
            _current = currentKey;
            SelectedKey = currentKey;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Theme.CardBg;
            int logicalW = Pad * 2 + Cols * CellW + (Cols - 1) * Gap;
            int logicalH = Pad * 2 + 3 * CellH + 2 * Gap;
            ClientSize = new Size((int)Math.Round(logicalW * _s), (int)Math.Round(logicalH * _s));
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0, 0, Width, Height), 14f * _s))
            {
                Region = new Region(path);
            }
            KeyPreview = true;
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            _ready = true;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_ready && !IsDisposed) Close();
        }

        private RectangleF CellRect(int index)
        {
            int col = index % Cols;
            int row = index / Cols;
            return new RectangleF(Pad + col * (CellW + Gap), Pad + row * (CellH + Gap), CellW, CellH);
        }

        private int IndexAt(Point p)
        {
            float lx = p.X / _s, ly = p.Y / _s;
            for (int i = 0; i < 12; i++)
            {
                RectangleF r = CellRect(i);
                if (lx >= r.X && lx <= r.Right && ly >= r.Y && ly <= r.Bottom) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = IndexAt(e.Location);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int idx = IndexAt(e.Location);
            if (idx >= 0)
            {
                SelectedKey = 112 + idx;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            int idx = -1;
            if (e.KeyCode >= Keys.F1 && e.KeyCode <= Keys.F12) idx = (int)e.KeyCode - (int)Keys.F1;
            if (idx >= 0)
            {
                SelectedKey = 112 + idx;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.ConfigureGraphics(g);
            g.Clear(Theme.CardBg);
            g.ScaleTransform(_s, _s);
            float w = Width / _s, h = Height / _s;
            Theme.DrawRound(g, new RectangleF(0.5f, 0.5f, w - 1f, h - 1f), 14f, Theme.CardBorder, 1f);

            for (int i = 0; i < 12; i++)
            {
                RectangleF r = CellRect(i);
                bool selected = (112 + i) == _current;
                bool hover = i == _hoverIndex;
                Color fill = selected ? Theme.AccentPink : (hover ? Theme.AccentPinkSoft : Color.FromArgb(255, 250, 248));
                Theme.FillRound(g, r, 8f, fill);
                if (!selected) Theme.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 8f, Color.FromArgb(243, 228, 222), 1f);
                Theme.DrawText(g, "F" + (i + 1).ToString(CultureInfo.InvariantCulture),
                    Theme.FontSmallBold, selected ? Color.White : (hover ? Theme.AccentPinkDark : Theme.TextSecondary),
                    r, StringAlignment.Center, StringAlignment.Center, false);
            }
        }
    }

    internal sealed class SliderBar : Control
    {
        private readonly int _min;
        private readonly int _max;
        private int _value;
        private bool _dragging;
        private bool _hover;

        public event EventHandler ValueChanged;

        public SliderBar(int min, int max, int value)
        {
            _min = min;
            _max = max;
            _value = Math.Max(min, Math.Min(max, value));
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(640, 36);
            BackColor = Color.Transparent;
            TabStop = true;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (clamped == _value) return;
                _value = clamped;
                Invalidate();
                EventHandler handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetValueSilent(int value)
        {
            _value = Math.Max(_min, Math.Min(_max, value));
            Invalidate();
        }

        private float TrackLeft { get { return 10f; } }
        private float TrackRight { get { return Width / Theme.UiScale - 72f; } }

        private void UpdateFromX(int physicalX)
        {
            float x = physicalX / Theme.UiScale;
            float usable = TrackRight - TrackLeft;
            if (usable <= 1f) return;
            float t = (x - TrackLeft) / usable;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            Value = _min + (int)Math.Round((_max - _min) * t);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            UpdateFromX(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromX(e.X);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Invalidate();
            }
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Value = _value + (e.Delta > 0 ? 5 : -5);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value = _value - 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value = _value + 1; e.Handled = true; }
            else if (e.KeyCode == Keys.PageDown) { Value = _value - 10; e.Handled = true; }
            else if (e.KeyCode == Keys.PageUp) { Value = _value + 10; e.Handled = true; }
            else if (e.KeyCode == Keys.Home) { Value = _min; e.Handled = true; }
            else if (e.KeyCode == Keys.End) { Value = _max; e.Handled = true; }
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);

            float cy = h * 0.5f;
            float trackH = 6f;
            float left = TrackLeft;
            float right = TrackRight;
            float ratio = _max > _min ? (float)(_value - _min) / (_max - _min) : 0f;
            float thumbX = left + (right - left) * ratio;

            RectangleF track = new RectangleF(left, cy - trackH * 0.5f, right - left, trackH);
            Theme.FillRound(g, track, trackH * 0.5f, Color.FromArgb(245, 224, 219));
            if (thumbX > left)
            {
                RectangleF fill = new RectangleF(left, cy - trackH * 0.5f, thumbX - left, trackH);
                using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(left, cy - trackH * 0.5f, Math.Max(1f, fill.Width), trackH), Theme.AccentPinkLight, Theme.AccentPink, 0f))
                {
                    using (GraphicsPath path = Theme.RoundedRect(fill, trackH * 0.5f))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }

            float radius = (_dragging || _hover) ? 9.5f : 8.5f;
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(38, 196, 120, 132)))
            {
                g.FillEllipse(shadow, thumbX - radius + 0.5f, cy - radius + 1.6f, radius * 2f, radius * 2f);
            }
            using (SolidBrush thumb = new SolidBrush(Color.White))
            {
                g.FillEllipse(thumb, thumbX - radius, cy - radius, radius * 2f, radius * 2f);
            }
            Color ringColor = (_dragging || Focused) ? Theme.AccentPinkDark : Theme.AccentPink;
            using (Pen ring = new Pen(ringColor, 2.6f))
            {
                g.DrawEllipse(ring, thumbX - radius + 1.3f, cy - radius + 1.3f, radius * 2f - 2.6f, radius * 2f - 2.6f);
            }
            using (SolidBrush dot = new SolidBrush(Theme.AccentPink))
            {
                g.FillEllipse(dot, thumbX - 2.5f, cy - 2.5f, 5f, 5f);
            }

            string pct = _value.ToString(CultureInfo.InvariantCulture) + "%";
            Theme.DrawText(g, pct, Theme.FontValue, (_dragging || _hover) ? Theme.AccentPinkDark : Theme.TextPrimary,
                new RectangleF(w - 68f, 0f, 64f, h), StringAlignment.Far, StringAlignment.Center, false);
        }
    }

    internal sealed class GradientButton : Control
    {
        private bool _hover;
        private bool _down;

        public GradientButton()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(150, 48);
            BackColor = Color.Transparent;
            Font = Theme.FontButton;
            ForeColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Focus(); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);
            RectangleF rect = new RectangleF(0f, 0f, w - 1f, h - 1f);

            if (!Enabled)
            {
                Theme.FillRound(g, rect, 14f, Color.FromArgb(243, 222, 219));
                Theme.DrawText(g, Text, Font, Color.FromArgb(202, 172, 172), rect, StringAlignment.Center, StringAlignment.Center, true);
                return;
            }

            Color top = _down ? Theme.AccentPinkDark : (_hover ? Color.FromArgb(246, 154, 168) : Color.FromArgb(244, 149, 164));
            Color bottom = _down ? Color.FromArgb(208, 86, 108) : (_hover ? Color.FromArgb(235, 109, 130) : Color.FromArgb(232, 103, 124));
            using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(0, -2, w, h + 4), top, bottom, 90f))
            using (GraphicsPath path = Theme.RoundedRect(rect, 14f))
            {
                g.FillPath(brush, path);
            }
            using (Pen inner = new Pen(Color.FromArgb(60, 255, 255, 255), 1f))
            {
                using (GraphicsPath path = Theme.RoundedRect(new RectangleF(1.5f, 1.5f, w - 4f, h - 4f), 12.5f))
                {
                    g.DrawPath(inner, path);
                }
            }
            DrawBoldCentered(g, Text, Font, Color.White, rect);
        }

        private static void DrawBoldCentered(Graphics g, string text, Font font, Color color, RectangleF rect)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextRenderingHint oldHint = g.TextRenderingHint;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, font, b, rect, sf);
                // 稍微加粗一点点：按极小偏移再叠一遍，保持 ClearType 质感的同时让笔画略厚。
                GraphicsState state = g.Save();
                try
                {
                    g.TranslateTransform(0.32f, 0.32f);
                    g.DrawString(text, font, b, rect, sf);
                }
                finally
                {
                    g.Restore(state);
                }
            }
            g.TextRenderingHint = oldHint;
        }
    }

    internal sealed class PillButton : Control
    {
        public Color FillColor = Color.White;
        public Color HoverColor = Theme.AccentPinkSoft;
        public Color BorderColor = Theme.InputBorder;
        public Color TextColor = Theme.TextSecondary;
        public Color SelectedFillColor = Theme.AccentPink;
        public Color SelectedTextColor = Color.White;
        public float CornerRadius = 10f;
        public bool DrawBorder = true;

        private bool _hover;
        private bool _down;
        private bool _selected;

        public PillButton(Color surface)
        {
            BackColor = surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(88, 38);
            Font = Theme.FontSmall;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected == value) return; _selected = value; Invalidate(); }
        }

        public void UseTransparentSurface()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _down = true; Focus(); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);
            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);

            Color fill;
            Color textColor;
            if (!Enabled)
            {
                fill = Color.FromArgb(248, 238, 235);
                textColor = Color.FromArgb(196, 176, 176);
            }
            else if (_selected)
            {
                fill = SelectedFillColor;
                textColor = SelectedTextColor;
            }
            else
            {
                fill = _down ? Theme.AccentPinkHover : (_hover ? HoverColor : FillColor);
                textColor = TextColor;
            }

            Theme.FillRound(g, rect, CornerRadius, fill);
            if (DrawBorder && !_selected && Enabled && BorderColor.A > 0)
            {
                Theme.DrawRound(g, rect, CornerRadius, BorderColor, 1f);
            }
            Theme.DrawText(g, Text, Font, textColor, rect, StringAlignment.Center, StringAlignment.Center, true);
        }
    }

    internal sealed class IconButton : Control
    {
        private readonly bool _close;
        private bool _hover;

        public IconButton(bool close, Color surface)
        {
            _close = close;
            BackColor = surface;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(32, 30);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);
            if (_hover)
            {
                Color fill = _close ? Color.FromArgb(246, 219, 218) : Color.FromArgb(249, 233, 228);
                Theme.FillRound(g, new RectangleF(1f, 1f, w - 2f, h - 2f), 8f, fill);
            }
            Color color = _hover ? Theme.TextPrimary : Color.FromArgb(147, 124, 124);
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = w * 0.5f;
                float cy = h * 0.5f;
                if (_close)
                {
                    g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                    g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
                }
                else
                {
                    g.DrawLine(pen, cx - 5.5f, cy + 0.5f, cx + 5.5f, cy + 0.5f);
                }
            }
        }
    }

    internal sealed class SettingRow : Control
    {
        private readonly FunctionDef _def;
        private readonly ToolTip _tip;
        private readonly string _displayLabel;
        private readonly bool _showDivider;
        private ToggleSwitch _toggle;
        private NumberStepper _stepper;
        private KeySelector _keySelector;

        public event EventHandler ValueChanged;

        public FunctionDef Definition { get { return _def; } }

        public SettingRow(FunctionDef def, ToolTip tip, string labelOverride, bool showDivider)
        {
            _def = def;
            _tip = tip;
            _displayLabel = string.IsNullOrEmpty(labelOverride) ? def.Label : labelOverride;
            _showDivider = showDivider;

            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Size = new Size(888, 52);

            if (def.Kind == "bool")
            {
                _toggle = new ToggleSwitch();
                _toggle.UseTransparentSurface();
                _toggle.Location = new Point(Width - 26 - _toggle.Width, (Height - _toggle.Height) / 2);
                _toggle.SetCheckedSilent(def.DefaultValue == "1");
                _toggle.CheckedChanged += OnChildValueChanged;
                Controls.Add(_toggle);
                _tip.SetToolTip(_toggle, def.Tip);
            }
            else if (def.Kind == "int")
            {
                int defaultValue;
                if (!int.TryParse(def.DefaultValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out defaultValue)) defaultValue = def.Min;
                _stepper = new NumberStepper(def.Min, def.Max, 1, defaultValue);
                _stepper.UseTransparentSurface();
                _stepper.Location = new Point(Width - 26 - 34 - 6 - _stepper.Width, (Height - _stepper.Height) / 2);
                _stepper.ValueChanged += OnChildValueChanged;
                Controls.Add(_stepper);
                _tip.SetToolTip(_stepper, def.Tip);
            }
            else if (def.Kind == "key")
            {
                int defaultValue;
                if (!int.TryParse(def.DefaultValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out defaultValue)) defaultValue = 123;
                _keySelector = new KeySelector(defaultValue);
                _keySelector.UseTransparentSurface();
                _keySelector.Location = new Point(Width - 26 - _keySelector.Width, (Height - _keySelector.Height) / 2);
                _keySelector.KeyChanged += OnChildValueChanged;
                Controls.Add(_keySelector);
                _tip.SetToolTip(_keySelector, def.Tip);
            }

            _tip.SetToolTip(this, def.Tip);
        }

        private void OnChildValueChanged(object sender, EventArgs e)
        {
            Invalidate();
            EventHandler handler = ValueChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public bool IsActive
        {
            get
            {
                if (_def.Kind == "bool") return _toggle.Checked;
                return true;
            }
        }

        public string RawValue
        {
            get
            {
                if (_def.Kind == "bool") return _toggle.Checked ? "1" : "0";
                if (_def.Kind == "int") return _stepper.Value.ToString(CultureInfo.InvariantCulture);
                return _keySelector.VirtualKey.ToString(CultureInfo.InvariantCulture);
            }
        }

        public string DisplayValue
        {
            get
            {
                if (_def.Kind == "bool") return _toggle.Checked ? "开" : "关";
                if (_def.Kind == "int") return _stepper.Value.ToString(CultureInfo.InvariantCulture);
                return _keySelector.VirtualKey.ToString(CultureInfo.InvariantCulture);
            }
        }

        public string KeyText { get { return _keySelector != null ? _keySelector.KeyText : string.Empty; } }

        public void SetRawValue(string raw, bool silent)
        {
            if (_def.Kind == "bool")
            {
                bool on = raw == "1" || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                if (silent) _toggle.SetCheckedSilent(on);
                else _toggle.Checked = on;
            }
            else if (_def.Kind == "int")
            {
                int v;
                if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                {
                    v = int.Parse(_def.DefaultValue, CultureInfo.InvariantCulture);
                }
                if (silent) _stepper.SetValueSilent(v);
                else _stepper.Value = v;
            }
            else if (_def.Kind == "key")
            {
                int v;
                if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                {
                    v = int.Parse(_def.DefaultValue, CultureInfo.InvariantCulture);
                }
                if (silent) _keySelector.SetKeySilent(v);
                else _keySelector.VirtualKey = v;
            }
            Invalidate();
        }

        public void ResetToDefault()
        {
            SetRawValue(_def.DefaultValue, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (BackColor.A > 0) g.Clear(BackColor);
            Theme.ConfigureGraphics(g);
            float s = Theme.UiScale;
            float w = Width / s, h = Height / s;
            g.ScaleTransform(s, s);

            float textW = w - 26f - 290f;
            Theme.DrawText(g, _displayLabel, Theme.FontLabel, Theme.TextPrimary,
                new RectangleF(26f, 0f, textW, h), StringAlignment.Near, StringAlignment.Center, true);

            if (_def.Kind == "int")
            {
                RectangleF unitRect = new RectangleF(w - 26f - 34f, 0f, 34f, h);
                Theme.DrawText(g, _def.Unit, Theme.FontSmall, Theme.TextMuted, unitRect, StringAlignment.Far, StringAlignment.Center, false);
            }
            else if (_def.Kind == "key")
            {
                RectangleF hintRect = new RectangleF(w - 26f - 116f - 88f, 0f, 76f, h);
                Theme.DrawText(g, "点击选择", Theme.FontSmall, Theme.TextMuted, hintRect, StringAlignment.Far, StringAlignment.Center, false);
            }

            if (_showDivider)
            {
                using (Pen line = new Pen(Color.FromArgb(246, 233, 228), 1f))
                {
                    g.DrawLine(line, 26f, h - 1f, w - 26f, h - 1f);
                }
            }
        }
    }
}