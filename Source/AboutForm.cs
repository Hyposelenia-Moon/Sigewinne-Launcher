using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal sealed class AboutForm : Form
    {
        private const int W = 640;
        private const int H = 560;
        private readonly float _s = Theme.UiScale;
        private IconButton _closeIcon;
        private PillButton _openDirBtn;
        private PillButton _okBtn;

        public AboutForm()
        {
            Text = "关于梦心启动器";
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
            _closeIcon.Click += delegate { Close(); };
            Controls.Add(_closeIcon);

            _openDirBtn = new PillButton(Theme.WindowBg);
            _openDirBtn.Text = "打开程序目录";
            _openDirBtn.Font = Theme.FontBody;
            _openDirBtn.Size = new Size(138, 38);
            _openDirBtn.Location = new Point(34, 490);
            _openDirBtn.FillColor = Color.White;
            _openDirBtn.HoverColor = Theme.AccentPinkSoft;
            _openDirBtn.BorderColor = Theme.InputBorder;
            _openDirBtn.TextColor = Theme.TextSecondary;
            _openDirBtn.CornerRadius = 10f;
            _openDirBtn.Click += OnOpenDirectory;
            Controls.Add(_openDirBtn);

            _okBtn = new PillButton(Theme.WindowBg);
            _okBtn.Text = "关闭";
            _okBtn.Font = Theme.FontBodyBold;
            _okBtn.Size = new Size(110, 38);
            _okBtn.Location = new Point(W - 34 - _okBtn.Width, 490);
            _okBtn.FillColor = Theme.AccentPink;
            _okBtn.HoverColor = Color.FromArgb(242, 137, 154);
            _okBtn.BorderColor = Color.Transparent;
            _okBtn.DrawBorder = false;
            _okBtn.TextColor = Color.White;
            _okBtn.CornerRadius = 10f;
            _okBtn.Click += delegate { Close(); };
            Controls.Add(_okBtn);
            Theme.ScaleControlTree(this, _s);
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

        private void OnOpenDirectory(object sender, EventArgs e)
        {
            try
            {
                Process.Start("explorer.exe", "\"" + Injector.BaseDirectory.TrimEnd('\\') + "\"");
            }
            catch { }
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
                using (SolidBrush blob = new SolidBrush(Color.FromArgb(52, 247, 225, 202)))
                {
                    g.FillEllipse(blob, W - 220f, H - 210f, 320f, 300f);
                }
                g.Restore(state);
            }

            using (SolidBrush halo = new SolidBrush(Color.FromArgb(42, 244, 176, 176)))
            {
                g.FillEllipse(halo, 26f, 20f, 88f, 86f);
            }
            Theme.DrawLogo(g, new RectangleF(34f, 26f, 72f, 72f), 22f);
            Theme.DrawText(g, "关于梦心启动器", Theme.FontBrand, Theme.TextPrimary, 124f, 26f);
            Theme.DrawText(g, "版本 0.1.2  ·  游戏 7.3 / 插件 0.1.2", Theme.FontSmall, Theme.TextMuted, 126f, 62f);

            using (Pen line = new Pen(Theme.CardBorder, 1f))
            {
                g.DrawLine(line, 34, 114, W - 34, 114);
            }

            Color body = Color.FromArgb(111, 90, 90);
            Color heading = Color.FromArgb(213, 117, 132);
            Theme.DrawText(g,
                "为《原神》打造的轻量增强配置面板，修改即保存。",
                Theme.FontBody, Theme.TextPrimary, new RectangleF(34f, 130f, 572f, 44f), StringAlignment.Near, StringAlignment.Near, false);

            Theme.DrawText(g, "实现说明", Theme.FontSmallBold, heading, 34f, 186f);
            Theme.DrawText(g,
                "界面、配置读写与启动注入流程为本项目编写；核心随游戏启动注入并在配置变化后自动热重载。",
                Theme.FontSmall, body, new RectangleF(34f, 206f, 572f, 48f), StringAlignment.Near, StringAlignment.Near, false);

            Theme.DrawText(g, "开源与致谢", Theme.FontSmallBold, heading, 34f, 266f);
            Theme.DrawText(g,
                "原生核心基于 FufuLauncher.UnlockerIsland（AGPL-3.0）及其本地离线构建；界面与工程结构参考 FocalorsLauncher（MIT）。对应源码压缩包与许可证已放在 Source 和 Licenses 文件夹。",
                Theme.FontSmall, body, new RectangleF(34f, 286f, 572f, 66f), StringAlignment.Near, StringAlignment.Near, false);

            Theme.DrawText(g, "使用提醒", Theme.FontSmallBold, Color.FromArgb(201, 140, 72), 34f, 364f);
            Theme.DrawText(g,
                "第三方注入可能随游戏更新失效，也存在账号与游戏条款风险。启动时会请求管理员权限用于向游戏进程注入核心；遇到问题请查看 logs\\launcher.log 与 Core\\heartbeat.log。",
                Theme.FontSmall, body, new RectangleF(34f, 384f, 572f, 48f), StringAlignment.Near, StringAlignment.Near, false);

            Theme.DrawText(g, "配置位置：Core\\config.ini   ·   日志目录：logs\\launcher.log", Theme.FontSmall, Theme.TextMuted, 34f, 446f);

            Theme.DrawRound(g, new RectangleF(0.5f, 0.5f, W - 1f, H - 1f), 18f, Color.FromArgb(235, 220, 214), 1f);
        }
    }
}