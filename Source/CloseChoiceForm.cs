using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal enum CloseChoice
    {
        None = 0,
        MinimizeToBackground = 1,
        Exit = 2
    }

    /// <summary>点击主窗口关闭时弹出的选择框：后台最小化（系统托盘）或退出程序。</summary>
    internal sealed class CloseChoiceForm : Form
    {
        private const int W = 540;
        private const int H = 260;
        private static readonly RectangleF MinCard = new RectangleF(30f, 108f, 234f, 98f);
        private static readonly RectangleF ExitCard = new RectangleF(276f, 108f, 234f, 98f);

        private readonly float _s = Theme.UiScale;
        private IconButton _closeIcon;
        private int _hoverCard = -1;

        public CloseChoice Choice { get; private set; }

        public CloseChoiceForm()
        {
            Choice = CloseChoice.None;
            Text = "关闭梦心启动器";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size((int)Math.Round(W * _s), (int)Math.Round(H * _s));
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = Theme.WindowBg;
            Font = Theme.FontBody;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _closeIcon = new IconButton(true, Theme.WindowBg);
            _closeIcon.Location = new Point(W - 16 - _closeIcon.Width, 14);
            _closeIcon.Click += delegate { CancelChoice(); };
            Controls.Add(_closeIcon);
            Theme.ScaleControlTree(this, _s);
        }

        private void CancelChoice()
        {
            Choice = CloseChoice.None;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private int CardAt(PointF logical)
        {
            if (MinCard.Contains(logical)) return 0;
            if (ExitCard.Contains(logical)) return 1;
            return -1;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateWindowRegion();
        }

        private void UpdateWindowRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            Region old = Region;
            using (GraphicsPath path = Theme.RoundedRect(new RectangleF(0f, 0f, Width, Height), 18f * _s))
            {
                Region = new Region(path);
            }
            if (old != null) old.Dispose();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF p = new PointF(e.X / _s, e.Y / _s);
            int hover = CardAt(p);
            if (hover != _hoverCard)
            {
                _hoverCard = hover;
                Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverCard != -1)
            {
                _hoverCard = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            PointF p = new PointF(e.X / _s, e.Y / _s);
            int card = CardAt(p);
            if (card == 0)
            {
                Choice = CloseChoice.MinimizeToBackground;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            if (card == 1)
            {
                Choice = CloseChoice.Exit;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            if (e.Y < 56f * _s)
            {
                WindowNative.ReleaseCapture();
                WindowNative.SendMessage(Handle, WindowNative.WM_NCLBUTTONDOWN, (IntPtr)WindowNative.HTCAPTION, IntPtr.Zero);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                CancelChoice();
                e.Handled = true;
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
                g.FillRectangle(bg, new RectangleF(0f, 0f, W, H));
            }

            using (GraphicsPath frame = Theme.RoundedRect(new RectangleF(0f, 0f, W, H), 18f))
            {
                GraphicsState state = g.Save();
                g.SetClip(frame, CombineMode.Intersect);
                using (SolidBrush blob = new SolidBrush(Color.FromArgb(38, 248, 191, 173)))
                {
                    g.FillEllipse(blob, W - 290f, -150f, 380f, 260f);
                }
                using (SolidBrush blob2 = new SolidBrush(Color.FromArgb(42, 247, 225, 202)))
                {
                    g.FillEllipse(blob2, W - 200f, H - 180f, 280f, 260f);
                }
                g.Restore(state);
            }

            using (SolidBrush halo = new SolidBrush(Color.FromArgb(42, 244, 176, 176)))
            {
                g.FillEllipse(halo, 22f, 18f, 62f, 60f);
            }
            Theme.DrawLogo(g, new RectangleF(30f, 24f, 46f, 46f), 16f);
            Theme.DrawText(g, "关闭梦心启动器", Theme.FontBrand, Theme.TextPrimary, 90f, 20f);
            Theme.DrawText(g, "选择后台最小化，或直接退出程序", Theme.FontSmall, Theme.TextMuted, 92f, 56f);

            using (Pen line = new Pen(Theme.CardBorder, 1f))
            {
                g.DrawLine(line, 30f, 92f, W - 30f, 92f);
            }

            DrawChoiceCard(g, MinCard, "最小化到后台", "隐藏到系统托盘\n快捷键与连点器继续生效", false, _hoverCard == 0);
            DrawChoiceCard(g, ExitCard, "退出程序", "关闭启动器\n停止后台快捷键与连点器", true, _hoverCard == 1);

            Theme.DrawText(g, "后台最小化后，可单击系统托盘图标恢复或退出。", Theme.FontTiny, Theme.TextMuted,
                new RectangleF(34f, 222f, 390f, 18f), StringAlignment.Near, StringAlignment.Center, false);
            Theme.DrawText(g, "Esc 取消", Theme.FontTiny, Theme.TextFaint,
                new RectangleF(W - 34f - 80f, 222f, 80f, 18f), StringAlignment.Far, StringAlignment.Center, false);

            Theme.DrawRound(g, new RectangleF(0.5f, 0.5f, W - 1f, H - 1f), 18f, Color.FromArgb(235, 220, 214), 1f);
        }

        private static void DrawChoiceCard(Graphics g, RectangleF r, string title, string subtitle, bool primary, bool hover)
        {
            Theme.DrawSoftShadow(g, r, 16f, 5, hover ? 34 : 22);
            Color fill;
            if (hover) fill = primary ? Theme.AccentPinkSoft : Color.FromArgb(255, 249, 246);
            else fill = primary ? Color.FromArgb(255, 247, 245) : Color.White;
            Theme.FillRound(g, r, 16f, fill);
            Color border = hover ? Theme.AccentPink : (primary ? Color.FromArgb(246, 214, 214) : Theme.CardBorder);
            Theme.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 16f, border, hover ? 1.4f : 1f);

            RectangleF badge = new RectangleF(r.X + 18f, r.Y + (r.Height - 38f) * 0.5f, 38f, 38f);
            using (SolidBrush b = new SolidBrush(primary ? Color.FromArgb(252, 230, 232) : Color.FromArgb(224, 244, 246)))
            {
                g.FillEllipse(b, badge);
            }

            float cx = badge.X + badge.Width * 0.5f;
            float cy = badge.Y + badge.Height * 0.5f;
            if (primary)
            {
                Color c = Color.FromArgb(213, 108, 126);
                using (Pen pen = new Pen(c, 1.7f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - 7.5f, cy - 7.5f, 15f, 15f, -55f, 290f);
                    g.DrawLine(pen, cx, cy - 6.5f, cx, cy + 0.5f);
                }
            }
            else
            {
                Color c = Color.FromArgb(82, 168, 191);
                using (Pen pen = new Pen(c, 1.7f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLine(pen, cx, cy - 8f, cx, cy + 1.5f);
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 4.5f, cy - 2.5f), new PointF(cx, cy + 2f), new PointF(cx + 4.5f, cy - 2.5f) });
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 7f, cy + 3.5f), new PointF(cx - 7f, cy + 6.5f), new PointF(cx + 7f, cy + 6.5f), new PointF(cx + 7f, cy + 3.5f) });
                }
            }

            Theme.DrawText(g, title, Theme.FontBodyBold, Theme.TextPrimary,
                new RectangleF(r.X + 68f, r.Y + 17f, r.Width - 80f, 22f), StringAlignment.Near, StringAlignment.Center, false);
            Theme.DrawText(g, subtitle, Theme.FontSmall, Theme.TextMuted,
                new RectangleF(r.X + 68f, r.Y + 43f, r.Width - 78f, 42f), StringAlignment.Near, StringAlignment.Near, false);
        }
    }
}
