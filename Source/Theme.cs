using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace MengxinLauncher
{
    internal static class Theme
    {
        // 全局界面缩放：以 2K（2560×1440）为 1.0 基准，按屏幕分辨率等比适配 4K（1.5）与 1080p（0.75），矢量重绘不靠位图拉伸。
        public static float UiScale = 1f;

        public static void InitUiScale()
        {
            const float BaseW = 2560f;
            const float BaseH = 1440f;
            float scale = 1f;
            try
            {
                Rectangle bounds = Screen.PrimaryScreen.Bounds;
                if (bounds.Width > 0 && bounds.Height > 0)
                {
                    scale = Math.Min(bounds.Width / BaseW, bounds.Height / BaseH);
                }
            }
            catch { scale = 1f; }
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f) scale = 1f;
            UiScale = Math.Max(0.5f, Math.Min(3f, scale));
        }

        public static Font ScaleFont(Font baseFont, float scale)
        {
            if (baseFont == null) return null;
            return new Font(baseFont.FontFamily, baseFont.Size * scale, baseFont.Style, GraphicsUnit.Pixel);
        }

        public static void ScaleControlTree(Control parent, float scale)
        {
            if (parent == null) return;
            foreach (Control c in parent.Controls)
            {
                Rectangle b = c.Bounds;
                c.Bounds = new Rectangle(
                    (int)Math.Round(b.X * scale),
                    (int)Math.Round(b.Y * scale),
                    (int)Math.Round(b.Width * scale),
                    (int)Math.Round(b.Height * scale));
                NumberStepper stepper = c as NumberStepper;
                if (stepper != null) stepper.ApplyUiScale(scale);
                if (c.HasChildren) ScaleControlTree(c, scale);
            }
        }

        private static Font Px(string family, float pt, FontStyle style)
        {
            // 统一用像素字号的矢量字形，再配合缩放矩阵重绘：在 100% / 150% / 200% DPI 下都由系统按目标像素重新栅格化。
            return new Font(family, pt * 96f / 72f, style, GraphicsUnit.Pixel);
        }
        // Warm cream / peach-pink palette tuned to the reference layout.
        public static readonly Color WindowBg = Color.FromArgb(251, 246, 243);
        public static readonly Color WindowBgBottom = Color.FromArgb(252, 247, 244);
        public static readonly Color SidebarTop = Color.FromArgb(254, 241, 236);
        public static readonly Color SidebarBottom = Color.FromArgb(252, 235, 229);
        public static readonly Color SidebarLine = Color.FromArgb(246, 226, 220);
        public static readonly Color CardBg = Color.FromArgb(255, 254, 253);
        public static readonly Color CardBorder = Color.FromArgb(243, 228, 222);
        public static readonly Color InputBg = Color.FromArgb(255, 253, 252);
        public static readonly Color InputBorder = Color.FromArgb(238, 220, 214);
        public static readonly Color StatusCardBg = Color.FromArgb(255, 251, 247);

        public static readonly Color TextPrimary = Color.FromArgb(62, 45, 45);
        public static readonly Color TextSecondary = Color.FromArgb(111, 90, 90);
        public static readonly Color TextMuted = Color.FromArgb(160, 137, 137);
        public static readonly Color TextFaint = Color.FromArgb(190, 168, 168);

        public static readonly Color AccentPink = Color.FromArgb(238, 121, 140);
        public static readonly Color AccentPinkDark = Color.FromArgb(225, 100, 121);
        public static readonly Color AccentPinkLight = Color.FromArgb(247, 166, 179);
        public static readonly Color AccentPinkSoft = Color.FromArgb(252, 232, 230);
        public static readonly Color AccentPinkHover = Color.FromArgb(249, 219, 216);

        public static readonly Color Success = Color.FromArgb(66, 184, 131);
        public static readonly Color Warning = Color.FromArgb(224, 158, 74);
        public static readonly Color Danger = Color.FromArgb(223, 96, 114);

        public static readonly Font FontHeading = Px("Microsoft YaHei UI", 21.5f, FontStyle.Bold);
        public static readonly Font FontCardTitle = Px("Microsoft YaHei UI", 12.2f, FontStyle.Bold);
        public static readonly Font FontLabel = Px("Microsoft YaHei UI", 10.2f, FontStyle.Bold);
        public static readonly Font FontBody = Px("Microsoft YaHei UI", 9.6f, FontStyle.Regular);
        public static readonly Font FontBodyBold = Px("Microsoft YaHei UI", 9.6f, FontStyle.Bold);
        public static readonly Font FontSmall = Px("Microsoft YaHei UI", 8.6f, FontStyle.Regular);
        public static readonly Font FontSmallBold = Px("Microsoft YaHei UI", 8.6f, FontStyle.Bold);
        public static readonly Font FontTiny = Px("Microsoft YaHei UI", 7.6f, FontStyle.Regular);
        public static readonly Font FontValue = Px("Microsoft YaHei UI", 10f, FontStyle.Bold);
        public static readonly Font FontButton = Px("Microsoft YaHei UI", 13.5f, FontStyle.Bold);
        public static readonly Font FontBrand = Px("Microsoft YaHei UI", 16.5f, FontStyle.Bold);
        public static readonly Font FontNav = Px("Microsoft YaHei UI", 10.6f, FontStyle.Bold);
        public static readonly Font FontNavRegular = Px("Microsoft YaHei UI", 10.6f, FontStyle.Regular);
        public static readonly Font FontBadge = Px("Microsoft YaHei UI", 8.2f, FontStyle.Bold);
        public static readonly Font FontPath = Px("Microsoft YaHei UI", 9.4f, FontStyle.Regular);

        public static void ConfigureGraphics(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 1f)
            {
                path.AddRectangle(r);
                return path;
            }

            float x = r.X;
            float y = r.Y;
            float w = r.Width;
            float h = r.Height;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            using (GraphicsPath p = RoundedRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void DrawRound(Graphics g, RectangleF r, float radius, Color color, float width)
        {
            using (GraphicsPath p = RoundedRect(r, radius))
            using (Pen pen = new Pen(color, width))
            {
                pen.Alignment = PenAlignment.Inset;
                g.DrawPath(pen, p);
            }
        }

        public static void DrawSoftShadow(Graphics g, RectangleF rect, float radius, int layers, int maxAlpha)
        {
            for (int i = layers; i >= 1; i--)
            {
                float spread = i * 1.35f;
                RectangleF r = new RectangleF(rect.X - spread + 1f, rect.Y + 2f - spread * 0.35f, rect.Width + spread * 2f, rect.Height + spread * 2f);
                int alpha = maxAlpha * (layers - i + 1) / (layers * (layers + 1) / 2);
                if (alpha <= 0) continue;
                FillRound(g, r, radius + spread * 0.6f, Color.FromArgb(alpha, 158, 111, 102));
            }
        }

        public static void DrawCard(Graphics g, RectangleF rect, float radius)
        {
            DrawSoftShadow(g, rect, radius, 8, 42);
            FillRound(g, rect, radius, CardBg);
            DrawRound(g, new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), radius, CardBorder, 1f);
        }

        public const int GlassCardAlpha = 184;

        public static void DrawGlassCard(Graphics g, RectangleF rect, float radius)
        {
            DrawSoftShadow(g, rect, radius, 8, 42);
            FillRound(g, rect, radius, Color.FromArgb(GlassCardAlpha, 255, 253, 251));
            DrawRound(g, new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), radius, Color.FromArgb(235, 244, 226, 220), 1f);
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(color))
            {
                g.DrawString(text, font, b, x, y, StringFormat.GenericTypographic);
            }
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment align, StringAlignment lineAlign, bool ellipsis)
        {
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            {
                sf.Alignment = align;
                sf.LineAlignment = lineAlign;
                sf.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                sf.FormatFlags = ellipsis ? StringFormatFlags.NoWrap : 0;
                g.DrawString(text, font, b, rect, sf);
            }
        }

        // 稍微加粗一点：同一段文字按极小偏移再叠一遍，保持 ClearType 清晰度的同时增加一点笔画厚度。
        public static void DrawTextSlightlyBolder(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment align, StringAlignment lineAlign, bool ellipsis, float offset)
        {
            DrawText(g, text, font, color, rect, align, lineAlign, ellipsis);
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(offset, offset);
                DrawText(g, text, font, color, rect, align, lineAlign, ellipsis);
            }
            finally
            {
                g.Restore(state);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        private static Image _logoImage;
        private static bool _logoLoadTried;

        private static Image GetLogoImage()
        {
            if (_logoLoadTried) return _logoImage;
            _logoLoadTried = true;
            try
            {
                using (Stream stream = typeof(Theme).Assembly.GetManifestResourceStream("MengxinLauncher.window-logo.jpg"))
                {
                    if (stream != null)
                    {
                        using (Image temp = Image.FromStream(stream))
                        {
                            int side = Math.Min(temp.Width, temp.Height);
                            int sx = (temp.Width - side) / 2;
                            int sy = (temp.Height - side) / 2;
                            Bitmap scaled = new Bitmap(320, 320, PixelFormat.Format32bppPArgb);
                            using (Graphics sg = Graphics.FromImage(scaled))
                            {
                                sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                sg.CompositingQuality = CompositingQuality.HighQuality;
                                sg.DrawImage(temp, new Rectangle(0, 0, 320, 320), new Rectangle(sx, sy, side, side), GraphicsUnit.Pixel);
                            }
                            _logoImage = scaled;
                        }
                    }
                }
            }
            catch { _logoImage = null; }
            return _logoImage;
        }

        private static Image _backgroundImage;
        private static bool _backgroundLoadTried;

        private static Image GetBackgroundImage()
        {
            if (_backgroundLoadTried) return _backgroundImage;
            _backgroundLoadTried = true;
            try
            {
                using (Stream stream = typeof(Theme).Assembly.GetManifestResourceStream("MengxinLauncher.background.jpg"))
                {
                    if (stream != null)
                    {
                        using (Image temp = Image.FromStream(stream))
                        {
                            _backgroundImage = new Bitmap(temp);
                        }
                    }
                }
            }
            catch { _backgroundImage = null; }
            return _backgroundImage;
        }

        public static void DrawBackground(Graphics g, Rectangle dest, float opacity)
        {
            if (opacity <= 0f) return;
            if (opacity > 1f) opacity = 1f;
            Image img = GetBackgroundImage();
            if (img == null) return;
            int sw = img.Width;
            int sh = img.Height;
            float destRatio = (float)dest.Width / dest.Height;
            float imgRatio = (float)sw / sh;
            int sx = 0;
            int sy = 0;
            int cw = sw;
            int ch = sh;
            if (imgRatio > destRatio)
            {
                cw = (int)Math.Round(sh * destRatio);
                sx = (sw - cw) / 2;
            }
            else if (imgRatio < destRatio)
            {
                ch = (int)Math.Round(sw / destRatio);
                sy = (sh - ch) / 2;
            }
            using (ImageAttributes attrs = new ImageAttributes())
            {
                ColorMatrix matrix = new ColorMatrix();
                matrix.Matrix33 = opacity;
                attrs.SetColorMatrix(matrix);
                attrs.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(img, dest, sx, sy, cw, ch, GraphicsUnit.Pixel, attrs);
            }
        }

        public static void DrawLogo(Graphics g, RectangleF rect)
        {
            DrawLogo(g, rect, rect.Width * 0.24f);
        }

        public static void DrawLogo(Graphics g, RectangleF rect, float radius)
        {
            Image logo = GetLogoImage();
            using (GraphicsPath clip = RoundedRect(rect, radius))
            {
                GraphicsState state = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                if (logo != null)
                {
                    using (ImageAttributes attrs = new ImageAttributes())
                    {
                        attrs.SetWrapMode(WrapMode.TileFlipXY);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(logo, Rectangle.Round(rect), 0, 0, logo.Width, logo.Height, GraphicsUnit.Pixel, attrs);
                    }
                }
                else
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(rect, AccentPinkLight, AccentPink, 55f))
                    {
                        g.FillRectangle(bg, rect);
                    }
                }
                g.Restore(state);
            }
        }
    }
}