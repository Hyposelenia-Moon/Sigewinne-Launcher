using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MengxinLauncher
{
    /// <summary>
    /// Hand-drawn vector icons themed after Sigewinne (希格雯): pastel pink / aqua / cream,
    /// bubbly toy bubble-gun, heartbeat heart, camera lens, ribbon bow, medical syringe,
    /// potion bottle and hydro bubble check.
    /// Every icon is drawn on a 32x32 design grid and scaled to the target rect.
    /// </summary>
    internal static class SigewinneIcons
    {
        public const int BubbleGun = 0;
        public const int PulseHeart = 1;
        public const int CameraLens = 2;
        public const int RibbonBow = 3;
        public const int GearHeart = 4;
        public const int Syringe = 5;
        public const int Sparkle = 6;
        public const int PotionBottle = 7;
        public const int BubbleCheck = 8;
        public const int Tail = 9;
        public const int SigewinneBow = 10;

        private static readonly Color Line = Color.FromArgb(150, 80, 100);
        private static readonly Color LineSoft = Color.FromArgb(196, 122, 138);
        private static readonly Color Pink = Color.FromArgb(247, 166, 187);
        private static readonly Color PinkLight = Color.FromArgb(255, 221, 231);
        private static readonly Color PinkDeep = Color.FromArgb(238, 119, 148);
        private static readonly Color RoseDeep = Color.FromArgb(202, 78, 108);
        private static readonly Color Teal = Color.FromArgb(120, 201, 219);
        private static readonly Color TealLight = Color.FromArgb(206, 240, 246);
        private static readonly Color TealDeep = Color.FromArgb(82, 168, 191);
        private static readonly Color White = Color.FromArgb(255, 253, 251);
        private static readonly Color Gold = Color.FromArgb(247, 205, 134);
        private static readonly Color GoldDeep = Color.FromArgb(214, 156, 84);
        private static readonly Color GoldLight = Color.FromArgb(255, 231, 177);

        public static void Draw(Graphics g, int kind, RectangleF rect)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            float size = Math.Min(rect.Width, rect.Height);
            float scale = size / 32f;
            g.TranslateTransform(rect.X + (rect.Width - size) * 0.5f, rect.Y + (rect.Height - size) * 0.5f);
            g.ScaleTransform(scale, scale);

            switch (kind)
            {
                case BubbleGun: DrawBubbleGun(g); break;
                case PulseHeart: DrawPulseHeart(g); break;
                case CameraLens: DrawCameraLens(g); break;
                case RibbonBow: DrawRibbonBow(g); break;
                case GearHeart: DrawGearHeart(g); break;
                case Syringe: DrawSyringe(g); break;
                case Sparkle: DrawSparkle(g); break;
                case PotionBottle: DrawPotionBottle(g); break;
                case BubbleCheck: DrawBubbleCheck(g); break;
                case Tail: DrawTail(g); break;
                case SigewinneBow: DrawSigewinneBow(g); break;
            }
            g.Restore(state);
        }

        // ---------- shared helpers ----------

        private static Pen OutlinePen(float width)
        {
            Pen p = new Pen(Line, width);
            p.LineJoin = LineJoin.Round;
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            return p;
        }

        private static void FillAndStroke(Graphics g, GraphicsPath path, Color fill, float strokeWidth)
        {
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
            if (strokeWidth > 0f)
            {
                using (Pen p = OutlinePen(strokeWidth)) g.DrawPath(p, path);
            }
        }

        private static void FillPath(Graphics g, GraphicsPath path, Color color)
        {
            using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, path);
        }

        private static void StrokePath(Graphics g, GraphicsPath path, Color color, float width)
        {
            using (Pen p = new Pen(color, width))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawPath(p, path);
            }
        }

        private static void FillEllipse(Graphics g, float x, float y, float w, float h, Color color)
        {
            using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, x, y, w, h);
        }

        private static void StrokeEllipse(Graphics g, float x, float y, float w, float h, Color color, float width)
        {
            using (Pen p = new Pen(color, width))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawEllipse(p, x, y, w, h);
            }
        }

        /// <summary>Canonical heart in a 24x22 box, scaled into (x,y,w,h).</summary>
        private static GraphicsPath Theme_RoundedRect(RectangleF r, float radius)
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
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath HeartPath(float x, float y, float w, float h)
        {
            GraphicsPath p = new GraphicsPath();
            p.StartFigure();
            p.AddBezier(12f, 21.5f, 10.8f, 19.2f, 0.5f, 13.6f, 0.5f, 7.2f);
            p.AddBezier(0.5f, 7.2f, 0.5f, 2.8f, 3.8f, 0.5f, 7.4f, 0.5f);
            p.AddBezier(7.4f, 0.5f, 9.8f, 0.5f, 11.2f, 1.9f, 12f, 3.5f);
            p.AddBezier(12f, 3.5f, 12.8f, 1.9f, 14.2f, 0.5f, 16.6f, 0.5f);
            p.AddBezier(16.6f, 0.5f, 20.2f, 0.5f, 23.5f, 2.8f, 23.5f, 7.2f);
            p.AddBezier(23.5f, 7.2f, 23.5f, 13.6f, 13.2f, 19.2f, 12f, 21.5f);
            p.CloseFigure();
            using (Matrix m = new Matrix())
            {
                m.Translate(x, y);
                m.Scale(w / 24f, h / 22f);
                p.Transform(m);
            }
            return p;
        }

        /// <summary>Four-point sparkle (rounded look through round joins).</summary>
        private static GraphicsPath SparklePath(float cx, float cy, float radius)
        {
            float inner = radius * 0.30f;
            PointF[] pts = new PointF[]
            {
                new PointF(cx, cy - radius),
                new PointF(cx + inner, cy - inner),
                new PointF(cx + radius, cy),
                new PointF(cx + inner, cy + inner),
                new PointF(cx, cy + radius),
                new PointF(cx - inner, cy + inner),
                new PointF(cx - radius, cy),
                new PointF(cx - inner, cy - inner)
            };
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(pts);
            return p;
        }

        private static void DrawBubble(Graphics g, float cx, float cy, float r, Color fill, Color outline, float outlineWidth)
        {
            FillEllipse(g, cx - r, cy - r, r * 2f, r * 2f, fill);
            if (outlineWidth > 0f) StrokeEllipse(g, cx - r, cy - r, r * 2f, r * 2f, outline, outlineWidth);
            FillEllipse(g, cx - r * 0.55f, cy - r * 0.58f, r * 0.62f, r * 0.46f, Color.FromArgb(185, 255, 255, 255));
        }

        private static void DrawSparkle(Graphics g, float cx, float cy, float radius, Color fill, Color outline, float outlineWidth)
        {
            using (GraphicsPath p = SparklePath(cx, cy, radius))
            {
                FillAndStroke(g, p, fill, outlineWidth);
            }
        }

        // ---------- 0: Sigewinne's bubble gun (启动) ----------
        // Clean, simplified silhouette of her actual bubble gun, matching the other icons:
        // cream horn-cup muzzle with a soft bubble lens, hot-pink receiver with a pink-to-aqua
        // pill gauge window, pink grip with a teal heart gem, gold trigger guard, and the gold
        // wind-up key ring at the rear. One aqua bubble floats by the muzzle.
        private static void DrawBubbleGun(Graphics g)
        {
            Color creamLight = Color.FromArgb(255, 241, 217);
            Color creamMid = Color.FromArgb(242, 218, 176);
            Color creamDeep = Color.FromArgb(218, 188, 136);
            Color gunPinkLight = Color.FromArgb(252, 168, 192);
            Color gunPinkDeep = Color.FromArgb(224, 92, 132);

            // Optically center the left-heavy muzzle with the other sidebar icons.
            g.TranslateTransform(2.3f, 0f);

            // One floating aqua bubble.
            DrawBubble(g, 5.9f, 4.1f, 2.05f, TealLight, TealDeep, 0.9f);

            // Rear wind-up key: short gold collar + curly ring.
            RectangleF keyCollar = new RectangleF(23.9f, 15.6f, 2.6f, 2.6f);
            using (GraphicsPath kc = Theme_RoundedRect(keyCollar, 1.15f))
            {
                FillAndStroke(g, kc, GoldLight, 1.15f);
            }
            using (Pen ringOuter = new Pen(Line, 2.6f))
            using (Pen ringInner = new Pen(GoldLight, 1.25f))
            {
                ringOuter.LineJoin = LineJoin.Round; ringInner.LineJoin = LineJoin.Round;
                g.DrawEllipse(ringOuter, 26.5f, 15.2f, 3.6f, 3.6f);
                g.DrawEllipse(ringInner, 26.5f, 15.2f, 3.6f, 3.6f);
            }

            // Pink grip, tucked under the receiver.
            using (GraphicsPath grip = new GraphicsPath())
            {
                grip.StartFigure();
                grip.AddLine(19.6f, 20.9f, 23.5f, 20.8f);
                grip.AddBezier(23.5f, 20.8f, 24.6f, 20.9f, 25.2f, 21.8f, 24.9f, 22.9f);
                grip.AddLine(24.9f, 22.9f, 23.2f, 28.9f);
                grip.AddBezier(23.2f, 28.9f, 22.8f, 30.0f, 21.9f, 30.5f, 20.8f, 30.5f);
                grip.AddLine(20.8f, 30.5f, 19.6f, 30.5f);
                grip.AddBezier(19.6f, 30.5f, 18.5f, 30.5f, 18.0f, 29.7f, 18.3f, 28.7f);
                grip.AddLine(18.3f, 28.7f, 19.6f, 20.9f);
                grip.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(18f, 20.8f, 7.2f, 10f), gunPinkLight, gunPinkDeep, 90f))
                {
                    g.FillPath(lb, grip);
                }
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, grip);
            }
            // Teal heart gem on the grip.
            using (GraphicsPath gem = HeartPath(20.0f, 25.2f, 3.1f, 2.9f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(20f, 25.2f, 3.1f, 2.9f), Color.FromArgb(206, 244, 250), Teal, 90f))
                {
                    g.FillPath(lb, gem);
                }
                using (Pen p = new Pen(TealDeep, 0.85f)) g.DrawPath(p, gem);
            }

            // Gold trigger guard looping from the cup to the grip.
            using (Pen guardOuter = new Pen(Line, 2.2f))
            using (Pen guardInner = new Pen(GoldLight, 1.15f))
            {
                guardOuter.StartCap = LineCap.Round; guardOuter.EndCap = LineCap.Round;
                guardInner.StartCap = LineCap.Round; guardInner.EndCap = LineCap.Round;
                g.DrawBezier(guardOuter, 14.2f, 22.2f, 14.9f, 25.6f, 17.1f, 27.4f, 19.3f, 26.2f);
                g.DrawBezier(guardInner, 14.2f, 22.2f, 14.9f, 25.6f, 17.1f, 27.4f, 19.3f, 26.2f);
            }

            // Cream trumpet-cup muzzle.
            using (GraphicsPath cup = new GraphicsPath())
            {
                cup.StartFigure();
                cup.AddBezier(14.6f, 10.3f, 12.0f, 8.2f, 8.2f, 6.9f, 5.3f, 7.1f);
                cup.AddBezier(5.3f, 7.1f, 3.2f, 7.3f, 2.4f, 8.8f, 2.4f, 11.0f);
                cup.AddLine(2.4f, 11.0f, 2.4f, 21.2f);
                cup.AddBezier(2.4f, 21.2f, 2.4f, 23.6f, 3.4f, 25.0f, 5.4f, 25.0f);
                cup.AddBezier(5.4f, 25.0f, 8.4f, 25.0f, 12.0f, 23.9f, 14.6f, 22.1f);
                cup.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(2f, 7f, 13f, 18f), creamLight, creamMid, 90f))
                {
                    g.FillPath(lb, cup);
                }
                GraphicsState st = g.Save();
                g.SetClip(cup, CombineMode.Intersect);
                FillEllipse(g, 3.6f, 8.0f, 2.2f, 9.0f, Color.FromArgb(95, 255, 255, 255));
                g.Restore(st);
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, cup);
            }
            // Front gold rim and shimmering bubble-emitter lens.
            RectangleF rimRect = new RectangleF(1.5f, 7.0f, 5.0f, 18.0f);
            using (GraphicsPath rim = new GraphicsPath())
            {
                rim.AddEllipse(rimRect);
                using (LinearGradientBrush lb = new LinearGradientBrush(rimRect, creamLight, creamDeep, 90f))
                {
                    g.FillPath(lb, rim);
                }
                using (Pen p = OutlinePen(1.55f)) g.DrawPath(p, rim);
            }
            RectangleF lensRect = new RectangleF(2.55f, 9.4f, 2.9f, 13.2f);
            using (GraphicsPath lens = new GraphicsPath())
            {
                lens.AddEllipse(lensRect);
                using (LinearGradientBrush lb = new LinearGradientBrush(lensRect, Color.FromArgb(255, 224, 235), Color.FromArgb(178, 232, 243), 90f))
                {
                    g.FillPath(lb, lens);
                }
                using (Pen p = new Pen(GoldDeep, 0.85f)) g.DrawPath(p, lens);
            }
            FillEllipse(g, 3.15f, 10.8f, 0.6f, 2.6f, Color.FromArgb(180, 255, 255, 255));

            // Hot-pink receiver over the cup junction.
            using (GraphicsPath body = new GraphicsPath())
            {
                body.StartFigure();
                body.AddLine(13.0f, 10.8f, 22.9f, 13.2f);
                body.AddBezier(22.9f, 13.2f, 23.9f, 13.4f, 24.6f, 14.3f, 24.6f, 15.5f);
                body.AddLine(24.6f, 15.5f, 24.6f, 18.8f);
                body.AddBezier(24.6f, 18.8f, 24.6f, 20.0f, 23.9f, 20.8f, 22.9f, 21.1f);
                body.AddLine(22.9f, 21.1f, 13.0f, 22.4f);
                body.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(13f, 10.6f, 12f, 12f), gunPinkLight, gunPinkDeep, 90f))
                {
                    g.FillPath(lb, body);
                }
                GraphicsState st = g.Save();
                g.SetClip(body, CombineMode.Intersect);
                FillEllipse(g, 14.0f, 11.4f, 8.0f, 1.8f, Color.FromArgb(95, 255, 255, 255));
                g.Restore(st);
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, body);
            }

            // Pink-to-aqua pill gauge window (her syringe-style tank).
            RectangleF glassRect = new RectangleF(15.4f, 13.8f, 7.6f, 5.8f);
            using (GraphicsPath glass = Theme_RoundedRect(glassRect, 2.9f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(glassRect, Color.FromArgb(255, 176, 208), Color.FromArgb(150, 210, 244), 0f))
                {
                    g.FillPath(lb, glass);
                }
                using (Pen p = OutlinePen(1.35f)) g.DrawPath(p, glass);
            }
            FillEllipse(g, 16.8f, 14.6f, 3.8f, 0.75f, Color.FromArgb(135, 255, 255, 255));
            using (Pen tick = new Pen(Color.FromArgb(120, 150, 88, 126), 0.5f))
            {
                tick.StartCap = LineCap.Round; tick.EndCap = LineCap.Round;
                g.DrawLine(tick, 18.4f, 15.2f, 18.4f, 18.2f);
                g.DrawLine(tick, 20.1f, 15.2f, 20.1f, 18.2f);
            }
        }

        // ---------- 1: pink / blue / pale-pink heart + ECG pulse (帧率与画面) ----------
        // Three clean bands only, from outside in: pink rim, gear-blue bezel ring, pale-pink
        // inner heart, with the rose-red ECG pulse line in the middle.

        private static void DrawPulseHeart(Graphics g)
        {
            // 1) Outer pink heart (shared mauve outline).
            using (GraphicsPath outer = HeartPath(3.4f, 4.7f, 25.2f, 24.4f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new RectangleF(3.4f, 4.7f, 25.2f, 24.4f),
                    Color.FromArgb(255, 186, 204), Color.FromArgb(241, 128, 158), 75f))
                {
                    g.FillPath(lb, outer);
                }
                using (Pen p = OutlinePen(1.7f)) g.DrawPath(p, outer);
            }

            // 2) Blue bezel ring, tuned to the GearHeart (高级·DEV) sky-blue.
            using (GraphicsPath bezel = HeartPath(6.6f, 7.8f, 18.8f, 18.2f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new RectangleF(6.6f, 7.8f, 18.8f, 18.2f),
                    Color.FromArgb(120, 208, 232), Color.FromArgb(48, 162, 194), 90f))
                {
                    g.FillPath(lb, bezel);
                }
            }

            // 3) Pale-pink inner heart with the RoseDeep ECG pulse line.
            using (GraphicsPath inner = HeartPath(9.7f, 11.1f, 12.6f, 12.2f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new RectangleF(9.7f, 11.1f, 12.6f, 12.2f),
                    Color.FromArgb(255, 235, 242), Color.FromArgb(255, 200, 218), 90f))
                {
                    g.FillPath(lb, inner);
                }

                PointF[] pulse = new PointF[]
                {
                    new PointF(11.7f, 16.8f),
                    new PointF(14.0f, 16.8f),
                    new PointF(15.5f, 14.1f),
                    new PointF(17.0f, 19.35f),
                    new PointF(18.4f, 15.25f),
                    new PointF(19.4f, 16.8f),
                    new PointF(20.9f, 16.8f)
                };
                using (Pen p = new Pen(RoseDeep, 1.45f))
                {
                    p.LineJoin = LineJoin.Round;
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLines(p, pulse);
                }
            }

            // Same accent bubble + sparkle as the original heartbeat-heart icon.
            DrawBubble(g, 26.7f, 6.5f, 2.45f, TealLight, TealDeep, 1.0f);
            DrawSparkle(g, 5.2f, 24.4f, 2.5f, GoldLight, GoldDeep, 0.9f);
        }

        // ---------- 2: pastel camera lens (视角与镜头) ----------

        private static void DrawCameraLens(Graphics g)
        {
            // Top viewfinder hump behind the camera body.
            using (GraphicsPath hump = Theme_RoundedRect(new RectangleF(10.2f, 5.8f, 9.6f, 6.4f), 2.2f))
            {
                FillAndStroke(g, hump, TealLight, 1.5f);
            }

            // Pastel pink camera body.
            RectangleF bodyRect = new RectangleF(3.6f, 9.4f, 24.8f, 17.4f);
            using (GraphicsPath body = Theme_RoundedRect(bodyRect, 4.8f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(bodyRect,
                    Color.FromArgb(255, 226, 233), Color.FromArgb(247, 168, 190), 90f))
                {
                    g.FillPath(lb, body);
                }
                GraphicsState st = g.Save();
                g.SetClip(body, CombineMode.Intersect);
                FillEllipse(g, 5.5f, 10.2f, 12.5f, 3.0f, Color.FromArgb(150, 255, 255, 255));
                FillEllipse(g, 2.5f, 21.5f, 27f, 8f, Color.FromArgb(60, 255, 196, 214));
                g.Restore(st);
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, body);
            }

            // Small cream grip on the left.
            using (GraphicsPath grip = Theme_RoundedRect(new RectangleF(5.6f, 11.6f, 3.4f, 4.2f), 1.4f))
            {
                FillAndStroke(g, grip, White, 1.1f);
            }

            // Gold flash / shutter lamp on the right.
            FillEllipse(g, 23.4f, 11.6f, 3.0f, 3.0f, GoldLight);
            StrokeEllipse(g, 23.4f, 11.6f, 3.0f, 3.0f, Line, 0.95f);
            FillEllipse(g, 24.2f, 12.2f, 1.0f, 0.8f, Color.FromArgb(210, 255, 255, 255));

            // Round lens: cream ring, aqua glass, rosy heart reflection.
            float lx = 15.8f, ly = 18.0f;
            FillEllipse(g, lx - 7.1f, ly - 7.1f, 14.2f, 14.2f, White);
            StrokeEllipse(g, lx - 7.1f, ly - 7.1f, 14.2f, 14.2f, Line, 1.45f);

            FillEllipse(g, lx - 5.3f, ly - 5.3f, 10.6f, 10.6f, Teal);
            StrokeEllipse(g, lx - 5.3f, ly - 5.3f, 10.6f, 10.6f, TealDeep, 0.95f);
            FillEllipse(g, lx - 4.4f, ly - 4.5f, 4.4f, 2.5f, Color.FromArgb(135, 255, 255, 255));

            using (GraphicsPath heart = HeartPath(lx - 2.75f, ly - 2.2f, 5.5f, 5.0f))
            {
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(248, 146, 170))) g.FillPath(hb, heart);
                using (Pen hp = new Pen(RoseDeep, 0.8f))
                {
                    hp.LineJoin = LineJoin.Round;
                    g.DrawPath(hp, heart);
                }
            }
            FillEllipse(g, lx - 1.9f, ly - 1.1f, 1.25f, 0.85f, Color.FromArgb(195, 255, 255, 255));

            // Sigewinne sparkle + tiny bubble.
            DrawSparkle(g, 27.2f, 5.8f, 2.6f, GoldLight, GoldDeep, 0.9f);
            DrawBubble(g, 26.9f, 26.0f, 1.6f, TealLight, TealDeep, 0.85f);
        }

        // ---------- 3: ribbon bow (玩法与快捷) ----------

        private static void DrawRibbonBow(Graphics g)
        {
            // Pink ribbon tails.
            using (GraphicsPath leftTail = new GraphicsPath())
            {
                leftTail.StartFigure();
                leftTail.AddBezier(14.4f, 20.2f, 13.3f, 22.8f, 11.4f, 25.2f, 9.5f, 27.6f);
                leftTail.AddLine(9.5f, 27.6f, 12.0f, 26.2f);
                leftTail.AddLine(12.0f, 26.2f, 14.2f, 28.5f);
                leftTail.AddBezier(14.2f, 28.5f, 14.7f, 25.6f, 15.2f, 22.8f, 15.6f, 20.5f);
                leftTail.CloseFigure();
                using (SolidBrush b = new SolidBrush(PinkLight)) g.FillPath(b, leftTail);
                using (Pen p = OutlinePen(1.45f)) g.DrawPath(p, leftTail);
            }
            using (GraphicsPath rightTail = new GraphicsPath())
            {
                rightTail.StartFigure();
                rightTail.AddBezier(17.6f, 20.2f, 18.7f, 22.8f, 20.6f, 25.2f, 22.5f, 27.6f);
                rightTail.AddLine(22.5f, 27.6f, 20.0f, 26.2f);
                rightTail.AddLine(20.0f, 26.2f, 17.8f, 28.5f);
                rightTail.AddBezier(17.8f, 28.5f, 17.3f, 25.6f, 16.8f, 22.8f, 16.4f, 20.5f);
                rightTail.CloseFigure();
                using (SolidBrush b = new SolidBrush(PinkLight)) g.FillPath(b, rightTail);
                using (Pen p = OutlinePen(1.45f)) g.DrawPath(p, rightTail);
            }

            Color foldColor = Color.FromArgb(210, 104, 130);

            // Left bow loop.
            using (GraphicsPath leftLoop = new GraphicsPath())
            {
                leftLoop.StartFigure();
                leftLoop.AddBezier(13.0f, 18.4f, 10.2f, 18.0f, 6.7f, 18.8f, 4.2f, 19.7f);
                leftLoop.AddBezier(4.2f, 19.7f, 3.8f, 17.5f, 3.5f, 15.2f, 3.5f, 12.8f);
                leftLoop.AddBezier(3.5f, 12.8f, 3.6f, 10.6f, 4.0f, 9.2f, 4.8f, 8.5f);
                leftLoop.AddBezier(4.8f, 8.5f, 7.2f, 8.8f, 10.0f, 10.2f, 12.3f, 12.1f);
                leftLoop.AddBezier(12.3f, 12.1f, 12.9f, 12.6f, 13.2f, 13.4f, 13.4f, 14.2f);
                leftLoop.AddLine(13.4f, 14.2f, 13.0f, 18.4f);
                leftLoop.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(3.5f, 8.5f, 10f, 11.5f),
                    Color.FromArgb(255, 190, 206), Pink, 90f))
                {
                    g.FillPath(lb, leftLoop);
                }
                GraphicsState st = g.Save();
                g.SetClip(leftLoop, CombineMode.Intersect);
                using (Pen fold = new Pen(foldColor, 1.8f))
                {
                    fold.StartCap = LineCap.Round; fold.EndCap = LineCap.Round;
                    g.DrawBezier(fold, 5.0f, 9.3f, 7.2f, 9.6f, 9.8f, 10.8f, 12.0f, 12.5f);
                    g.DrawBezier(fold, 7.9f, 18.2f, 9.4f, 17.7f, 10.8f, 17.6f, 12.2f, 17.5f);
                }
                g.Restore(st);
                using (Pen p = OutlinePen(1.55f)) g.DrawPath(p, leftLoop);
            }

            // Right bow loop.
            using (GraphicsPath rightLoop = new GraphicsPath())
            {
                rightLoop.StartFigure();
                rightLoop.AddBezier(19.0f, 17.6f, 21.6f, 17.4f, 25.2f, 18.0f, 27.6f, 19.2f);
                rightLoop.AddBezier(27.6f, 19.2f, 28.2f, 16.8f, 28.3f, 14.4f, 28.1f, 12.2f);
                rightLoop.AddBezier(28.1f, 12.2f, 27.9f, 10.2f, 27.4f, 8.6f, 26.5f, 7.5f);
                rightLoop.AddBezier(26.5f, 7.5f, 26.2f, 6.8f, 25.6f, 6.8f, 25.1f, 7.3f);
                rightLoop.AddBezier(25.1f, 7.3f, 23.0f, 8.5f, 20.8f, 10.3f, 19.3f, 12.0f);
                rightLoop.AddBezier(19.3f, 12.0f, 19.0f, 12.7f, 19.0f, 15.0f, 19.1f, 17.0f);
                rightLoop.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(19f, 6.7f, 9.3f, 12.5f),
                    Color.FromArgb(255, 190, 206), Pink, 90f))
                {
                    g.FillPath(lb, rightLoop);
                }
                GraphicsState st = g.Save();
                g.SetClip(rightLoop, CombineMode.Intersect);
                using (Pen fold = new Pen(foldColor, 1.8f))
                {
                    fold.StartCap = LineCap.Round; fold.EndCap = LineCap.Round;
                    g.DrawBezier(fold, 25.3f, 7.6f, 23.3f, 9.0f, 21.0f, 10.8f, 19.5f, 12.4f);
                    g.DrawBezier(fold, 19.4f, 16.4f, 21.0f, 16.4f, 23.0f, 16.9f, 24.7f, 17.4f);
                }
                g.Restore(st);
                using (Pen p = OutlinePen(1.55f)) g.DrawPath(p, rightLoop);
            }

            // Center knot with aqua bubble gem.
            using (GraphicsPath knot = Theme_RoundedRect(new RectangleF(13.2f, 11.9f, 5.6f, 7.8f), 2.7f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(13.2f, 11.9f, 5.6f, 7.8f),
                    Color.FromArgb(255, 197, 213), Pink, 90f))
                {
                    g.FillPath(lb, knot);
                }
                using (Pen p = OutlinePen(1.5f)) g.DrawPath(p, knot);
            }
            DrawBubble(g, 16f, 15.8f, 1.75f, TealLight, TealDeep, 0.85f);

            DrawSparkle(g, 26.4f, 24.2f, 2.3f, GoldLight, GoldDeep, 0.85f);
            DrawSparkle(g, 5.4f, 6.4f, 1.9f, TealLight, TealDeep, 0.8f);
        }

        // ---------- 10: Sigewinne's back bow (背景外观) ----------
        // The complete back ribbon bow from her outfit: two large pale-blue wing loops,
        // a gold-framed hydro brooch, crimson bow loops and tails, the round hydro tail puff,
        // plus the same floating bubble / sparkle accents used by the rest of the icon set.
        private static void DrawSigewinneBow(Graphics g)
        {
            Color wingTop = Color.FromArgb(255, 254, 252);
            Color wingBottom = Color.FromArgb(213, 237, 247);
            Color wingShade = Color.FromArgb(190, 224, 242);
            Color rose = Color.FromArgb(236, 118, 148);
            Color roseDark = Color.FromArgb(190, 64, 96);
            Color gemTop = Color.FromArgb(228, 251, 255);
            Color gemBottom = Color.FromArgb(102, 191, 220);

            // Upper pale-blue wing loops swept up and out.
            using (GraphicsPath leftWing = new GraphicsPath())
            {
                leftWing.StartFigure();
                leftWing.AddBezier(15.3f, 13.7f, 12.4f, 10.1f, 7.5f, 6.1f, 3.2f, 4.7f);
                leftWing.AddBezier(3.2f, 4.7f, 2.1f, 7.3f, 2.3f, 11.5f, 4.3f, 14.5f);
                leftWing.AddBezier(4.3f, 14.5f, 6.6f, 16.5f, 10.5f, 17.0f, 14.4f, 16.3f);
                leftWing.AddBezier(14.4f, 16.3f, 14.8f, 15.3f, 15.1f, 14.4f, 15.3f, 13.7f);
                leftWing.CloseFigure();
                using (LinearGradientBrush wb = new LinearGradientBrush(
                    new RectangleF(2.3f, 4.5f, 13.2f, 12.6f), wingTop, wingBottom, 90f))
                {
                    g.FillPath(wb, leftWing);
                }
                GraphicsState ws = g.Save();
                g.SetClip(leftWing, CombineMode.Intersect);
                using (GraphicsPath glow = new GraphicsPath())
                {
                    glow.StartFigure();
                    glow.AddBezier(14.4f, 15.0f, 10.9f, 14.0f, 7.3f, 12.2f, 4.6f, 9.5f);
                    glow.AddBezier(4.6f, 9.5f, 7.0f, 13.4f, 10.2f, 15.8f, 14.2f, 16.4f);
                    glow.CloseFigure();
                    using (SolidBrush gb = new SolidBrush(wingShade)) g.FillPath(gb, glow);
                }
                using (Pen crease = new Pen(LineSoft, 0.95f))
                {
                    crease.StartCap = LineCap.Round; crease.EndCap = LineCap.Round;
                    g.DrawBezier(crease, 13.6f, 13.6f, 10.7f, 10.2f, 7.2f, 7.4f, 4.1f, 6.0f);
                }
                using (Pen shine = new Pen(Color.FromArgb(210, 255, 255, 255), 1.15f))
                {
                    shine.StartCap = LineCap.Round; shine.EndCap = LineCap.Round;
                    g.DrawBezier(shine, 4.0f, 9.3f, 6.2f, 13.2f, 8.9f, 14.7f, 12.2f, 15.2f);
                }
                g.Restore(ws);
                using (Pen p = OutlinePen(1.45f)) g.DrawPath(p, leftWing);
            }
            using (GraphicsPath rightWing = new GraphicsPath())
            {
                rightWing.StartFigure();
                rightWing.AddBezier(16.7f, 13.7f, 19.6f, 10.1f, 24.5f, 6.1f, 28.8f, 4.7f);
                rightWing.AddBezier(28.8f, 4.7f, 29.9f, 7.3f, 29.7f, 11.5f, 27.7f, 14.5f);
                rightWing.AddBezier(27.7f, 14.5f, 25.4f, 16.5f, 21.5f, 17.0f, 17.6f, 16.3f);
                rightWing.AddBezier(17.6f, 16.3f, 17.2f, 15.3f, 16.9f, 14.4f, 16.7f, 13.7f);
                rightWing.CloseFigure();
                using (LinearGradientBrush wb = new LinearGradientBrush(
                    new RectangleF(16.5f, 4.5f, 13.2f, 12.6f), wingTop, wingBottom, 90f))
                {
                    g.FillPath(wb, rightWing);
                }
                GraphicsState ws = g.Save();
                g.SetClip(rightWing, CombineMode.Intersect);
                using (GraphicsPath glow = new GraphicsPath())
                {
                    glow.StartFigure();
                    glow.AddBezier(17.6f, 15.0f, 21.1f, 14.0f, 24.7f, 12.2f, 27.4f, 9.5f);
                    glow.AddBezier(27.4f, 9.5f, 25.0f, 13.4f, 21.8f, 15.8f, 17.8f, 16.4f);
                    glow.CloseFigure();
                    using (SolidBrush gb = new SolidBrush(wingShade)) g.FillPath(gb, glow);
                }
                using (Pen crease = new Pen(LineSoft, 0.95f))
                {
                    crease.StartCap = LineCap.Round; crease.EndCap = LineCap.Round;
                    g.DrawBezier(crease, 18.4f, 13.6f, 21.3f, 10.2f, 24.8f, 7.4f, 27.9f, 6.0f);
                }
                using (Pen shine = new Pen(Color.FromArgb(210, 255, 255, 255), 1.15f))
                {
                    shine.StartCap = LineCap.Round; shine.EndCap = LineCap.Round;
                    g.DrawBezier(shine, 28.0f, 9.3f, 25.8f, 13.2f, 23.1f, 14.7f, 19.8f, 15.2f);
                }
                g.Restore(ws);
                using (Pen p = OutlinePen(1.45f)) g.DrawPath(p, rightWing);
            }

            // Long pale-blue ribbon tails belonging to the big bow (behind the red bow).
            using (GraphicsPath blueTailL = new GraphicsPath())
            {
                blueTailL.StartFigure();
                blueTailL.AddBezier(14.6f, 16.1f, 12.2f, 17.0f, 9.9f, 18.7f, 9.0f, 21.0f);
                blueTailL.AddBezier(9.0f, 21.0f, 8.2f, 23.3f, 7.7f, 26.2f, 7.8f, 29.4f);
                blueTailL.AddLine(7.8f, 29.4f, 9.6f, 28.1f);
                blueTailL.AddLine(9.6f, 28.1f, 10.9f, 29.2f);
                blueTailL.AddBezier(10.9f, 29.2f, 11.0f, 26.5f, 11.5f, 24.1f, 12.4f, 22.0f);
                blueTailL.AddBezier(12.4f, 22.0f, 13.2f, 20.0f, 14.3f, 18.3f, 15.7f, 17.3f);
                blueTailL.CloseFigure();
                using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(7.7f, 16.1f, 8.0f, 13.3f),
                    wingTop, Color.FromArgb(202, 233, 246), 90f)) g.FillPath(tb, blueTailL);
                GraphicsState ts = g.Save();
                g.SetClip(blueTailL, CombineMode.Intersect);
                using (Pen fold = new Pen(LineSoft, 0.8f))
                {
                    fold.StartCap = LineCap.Round; fold.EndCap = LineCap.Round;
                    g.DrawBezier(fold, 14.2f, 17.3f, 11.8f, 19.0f, 9.2f, 23.2f, 9.1f, 27.4f);
                }
                using (Pen shine = new Pen(Color.FromArgb(210, 255, 255, 255), 1.0f))
                {
                    shine.StartCap = LineCap.Round; shine.EndCap = LineCap.Round;
                    g.DrawBezier(shine, 8.7f, 24.8f, 8.5f, 26.3f, 8.6f, 27.5f, 8.7f, 28.3f);
                }
                g.Restore(ts);
                using (Pen p = OutlinePen(1.15f)) g.DrawPath(p, blueTailL);
            }
            using (GraphicsPath blueTailR = new GraphicsPath())
            {
                blueTailR.StartFigure();
                blueTailR.AddBezier(17.4f, 16.1f, 19.8f, 17.0f, 22.1f, 18.7f, 23.0f, 21.0f);
                blueTailR.AddBezier(23.0f, 21.0f, 23.8f, 23.3f, 24.3f, 26.2f, 24.2f, 29.4f);
                blueTailR.AddLine(24.2f, 29.4f, 22.4f, 28.1f);
                blueTailR.AddLine(22.4f, 28.1f, 21.1f, 29.2f);
                blueTailR.AddBezier(21.1f, 29.2f, 21.0f, 26.5f, 20.5f, 24.1f, 19.6f, 22.0f);
                blueTailR.AddBezier(19.6f, 22.0f, 18.8f, 20.0f, 17.7f, 18.3f, 16.3f, 17.3f);
                blueTailR.CloseFigure();
                using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(16.3f, 16.1f, 8.0f, 13.3f),
                    wingTop, Color.FromArgb(202, 233, 246), 90f)) g.FillPath(tb, blueTailR);
                GraphicsState ts = g.Save();
                g.SetClip(blueTailR, CombineMode.Intersect);
                using (Pen fold = new Pen(LineSoft, 0.8f))
                {
                    fold.StartCap = LineCap.Round; fold.EndCap = LineCap.Round;
                    g.DrawBezier(fold, 17.8f, 17.3f, 20.2f, 19.0f, 22.8f, 23.2f, 22.9f, 27.4f);
                }
                using (Pen shine = new Pen(Color.FromArgb(210, 255, 255, 255), 1.0f))
                {
                    shine.StartCap = LineCap.Round; shine.EndCap = LineCap.Round;
                    g.DrawBezier(shine, 23.3f, 24.8f, 23.5f, 26.3f, 23.4f, 27.5f, 23.3f, 28.3f);
                }
                g.Restore(ts);
                using (Pen p = OutlinePen(1.15f)) g.DrawPath(p, blueTailR);
            }

            // Shorter crimson ribbon tails layered on top of the blue-white bow.
            using (GraphicsPath tailL = new GraphicsPath())
            {
                tailL.StartFigure();
                tailL.AddBezier(15.2f, 17.0f, 14.1f, 18.0f, 13.2f, 19.3f, 12.5f, 20.9f);
                tailL.AddBezier(12.5f, 20.9f, 12.0f, 22.1f, 11.8f, 23.2f, 11.7f, 24.5f);
                tailL.AddLine(11.7f, 24.5f, 13.1f, 23.7f);
                tailL.AddLine(13.1f, 23.7f, 13.8f, 24.5f);
                tailL.AddBezier(13.8f, 24.5f, 13.8f, 23.2f, 14.1f, 21.7f, 14.6f, 20.4f);
                tailL.AddBezier(14.6f, 20.4f, 15.0f, 19.3f, 15.6f, 18.3f, 16.0f, 17.6f);
                tailL.CloseFigure();
                using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(11.7f, 17.0f, 4.5f, 7.5f),
                    rose, roseDark, 70f)) g.FillPath(tb, tailL);
                using (Pen p = OutlinePen(1.1f)) g.DrawPath(p, tailL);
            }
            using (GraphicsPath tailR = new GraphicsPath())
            {
                tailR.StartFigure();
                tailR.AddBezier(16.8f, 17.0f, 17.9f, 18.0f, 18.8f, 19.3f, 19.5f, 20.9f);
                tailR.AddBezier(19.5f, 20.9f, 20.0f, 22.1f, 20.2f, 23.2f, 20.3f, 24.5f);
                tailR.AddLine(20.3f, 24.5f, 18.9f, 23.7f);
                tailR.AddLine(18.9f, 23.7f, 18.2f, 24.5f);
                tailR.AddBezier(18.2f, 24.5f, 18.2f, 23.2f, 17.9f, 21.7f, 17.4f, 20.4f);
                tailR.AddBezier(17.4f, 20.4f, 17.0f, 19.3f, 16.4f, 18.3f, 16.0f, 17.6f);
                tailR.CloseFigure();
                using (LinearGradientBrush tb = new LinearGradientBrush(new RectangleF(16.0f, 17.0f, 4.5f, 7.5f),
                    rose, roseDark, 110f)) g.FillPath(tb, tailR);
                using (Pen p = OutlinePen(1.1f)) g.DrawPath(p, tailR);
            }

            // Small crimson bow loops directly under the brooch.
            using (GraphicsPath loopL = new GraphicsPath())
            {
                loopL.StartFigure();
                loopL.AddBezier(15.4f, 16.8f, 14.4f, 16.0f, 13.0f, 15.8f, 12.0f, 16.4f);
                loopL.AddBezier(12.0f, 16.4f, 11.1f, 17.0f, 11.3f, 18.2f, 12.3f, 18.7f);
                loopL.AddBezier(12.3f, 18.7f, 13.3f, 19.2f, 14.5f, 18.6f, 15.4f, 17.8f);
                loopL.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(11.1f, 15.8f, 4.4f, 3.4f),
                    rose, roseDark, 90f)) g.FillPath(lb, loopL);
                using (Pen p = OutlinePen(1.2f)) g.DrawPath(p, loopL);
            }
            using (GraphicsPath loopR = new GraphicsPath())
            {
                loopR.StartFigure();
                loopR.AddBezier(16.6f, 16.8f, 17.6f, 16.0f, 19.0f, 15.8f, 20.0f, 16.4f);
                loopR.AddBezier(20.0f, 16.4f, 20.9f, 17.0f, 20.7f, 18.2f, 19.7f, 18.7f);
                loopR.AddBezier(19.7f, 18.7f, 18.7f, 19.2f, 17.5f, 18.6f, 16.6f, 17.8f);
                loopR.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(16.6f, 15.8f, 4.4f, 3.4f),
                    rose, roseDark, 90f)) g.FillPath(lb, loopR);
                using (Pen p = OutlinePen(1.2f)) g.DrawPath(p, loopR);
            }

            // Red center knot.
            using (GraphicsPath knot = Theme_RoundedRect(new RectangleF(14.95f, 16.15f, 2.1f, 2.7f), 1.05f))
            {
                using (LinearGradientBrush kb = new LinearGradientBrush(new RectangleF(14.95f, 16.15f, 2.1f, 2.7f),
                    rose, roseDark, 90f)) g.FillPath(kb, knot);
                using (Pen p = OutlinePen(1.15f)) g.DrawPath(p, knot);
            }

            // Gold crest + teardrop brooch with a hydro gem.
            using (GraphicsPath crest = new GraphicsPath())
            {
                crest.AddEllipse(14.8f, 8.8f, 2.4f, 2.1f);
                using (SolidBrush cb = new SolidBrush(GoldLight)) g.FillPath(cb, crest);
                using (Pen p = OutlinePen(1.15f)) g.DrawPath(p, crest);
            }
            using (GraphicsPath brooch = new GraphicsPath())
            {
                brooch.StartFigure();
                brooch.AddBezier(16f, 9.7f, 17.7f, 9.7f, 19.2f, 11.0f, 19.2f, 13.0f);
                brooch.AddBezier(19.2f, 13.0f, 19.2f, 15.1f, 17.5f, 16.4f, 16f, 17.2f);
                brooch.AddBezier(16f, 17.2f, 14.5f, 16.4f, 12.8f, 15.1f, 12.8f, 13.0f);
                brooch.AddBezier(12.8f, 13.0f, 12.8f, 11.0f, 14.3f, 9.7f, 16f, 9.7f);
                brooch.CloseFigure();
                using (LinearGradientBrush bb = new LinearGradientBrush(new RectangleF(12.8f, 9.7f, 6.4f, 7.5f),
                    GoldLight, Gold, 90f)) g.FillPath(bb, brooch);
                using (Pen p = OutlinePen(1.35f)) g.DrawPath(p, brooch);
            }
            using (GraphicsPath gem = new GraphicsPath())
            {
                gem.StartFigure();
                gem.AddBezier(16f, 11.1f, 17.0f, 11.8f, 17.8f, 12.8f, 17.8f, 13.6f);
                gem.AddBezier(17.8f, 13.6f, 17.8f, 14.6f, 17.0f, 15.5f, 16f, 16.0f);
                gem.AddBezier(16f, 16.0f, 15.0f, 15.5f, 14.2f, 14.6f, 14.2f, 13.6f);
                gem.AddBezier(14.2f, 13.6f, 14.2f, 12.8f, 15.0f, 11.8f, 16f, 11.1f);
                gem.CloseFigure();
                using (LinearGradientBrush gb = new LinearGradientBrush(new RectangleF(14.2f, 11.1f, 3.6f, 4.9f),
                    gemTop, gemBottom, 90f)) g.FillPath(gb, gem);
                using (Pen p = new Pen(TealDeep, 0.95f))
                {
                    p.LineJoin = LineJoin.Round;
                    g.DrawPath(p, gem);
                }
                FillEllipse(g, 15.0f, 12.1f, 0.9f, 1.2f, Color.FromArgb(230, 255, 255, 255));
            }
            FillEllipse(g, 15.5f, 16.35f, 1.0f, 1.0f, GoldLight);
            StrokeEllipse(g, 15.5f, 16.35f, 1.0f, 1.0f, GoldDeep, 0.55f);

            // Two small floating accents tucked near the silhouette edges, like the other icons.
            DrawSparkle(g, 28.4f, 19.2f, 2.0f, GoldLight, GoldDeep, 0.8f);
            DrawBubble(g, 4.7f, 27.2f, 1.85f, TealLight, TealDeep, 0.8f);
        }

        // ---------- 4: gear heart (高级 · DEV) ----------

        private static GraphicsPath GearPath(float cx, float cy, float outer, float root, int teeth)
        {
            List<PointF> pts = new List<PointF>();
            double step = Math.PI * 2.0 / teeth;
            for (int k = 0; k < teeth; k++)
            {
                double center = k * step - Math.PI / 2.0;
                double half = step * 0.5;
                double[] offsets = new double[] { -half, -half * 0.55, half * 0.55, half };
                float[] radii = new float[] { root, outer, outer, root };
                for (int j = 0; j < 4; j++)
                {
                    double a = center + offsets[j];
                    pts.Add(new PointF(cx + (float)Math.Cos(a) * radii[j], cy + (float)Math.Sin(a) * radii[j]));
                }
            }
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(pts.ToArray());
            return p;
        }

        private static void DrawGearHeart(Graphics g)
        {
            using (GraphicsPath gear = GearPath(15.8f, 16.2f, 14.0f, 10.6f, 8))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(2f, 2f, 28f, 28f),
                    Color.FromArgb(120, 208, 232), Color.FromArgb(48, 162, 194), 90f))
                {
                    g.FillPath(lb, gear);
                }
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, gear);
            }

            // Cream hub.
            FillEllipse(g, 9.2f, 9.6f, 13.2f, 13.2f, White);
            StrokeEllipse(g, 9.2f, 9.6f, 13.2f, 13.2f, Line, 1.45f);

            using (GraphicsPath heart = HeartPath(12.0f, 12.4f, 7.6f, 7.1f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(12f, 12.4f, 7.6f, 7.1f),
                    Color.FromArgb(255, 176, 196), PinkDeep, 90f))
                {
                    g.FillPath(lb, heart);
                }
                using (Pen p = OutlinePen(1.1f)) g.DrawPath(p, heart);
            }
            FillEllipse(g, 13.5f, 13.8f, 1.5f, 1.0f, Color.FromArgb(200, 255, 255, 255));

            DrawSparkle(g, 27.2f, 5.2f, 2.5f, GoldLight, GoldDeep, 0.9f);
            FillEllipse(g, 4.4f, 25.4f, 1.9f, 1.9f, Color.FromArgb(255, 226, 234));
        }

        // ---------- 5: syringe (开始游戏) ----------

        private static void DrawSyringe(Graphics g)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(16.0f, 16.0f);
            g.RotateTransform(-38f);

            // Plunger rod.
            using (GraphicsPath rod = Theme_RoundedRect(new RectangleF(-10.6f, -1.35f, 4.3f, 2.7f), 1.2f))
            {
                FillAndStroke(g, rod, Color.FromArgb(236, 248, 251), 1.3f);
            }
            // Plunger end cap.
            using (GraphicsPath cap = Theme_RoundedRect(new RectangleF(-13.0f, -4.3f, 2.9f, 8.6f), 1.35f))
            {
                FillAndStroke(g, cap, PinkDeep, 1.5f);
            }
            // Back flange.
            using (GraphicsPath flange = Theme_RoundedRect(new RectangleF(-8.2f, -5.1f, 2.3f, 10.2f), 1.05f))
            {
                FillAndStroke(g, flange, Teal, 1.45f);
            }
            // Main barrel.
            RectangleF barrel = new RectangleF(-6.6f, -4.35f, 14.6f, 8.7f);
            using (GraphicsPath bp = Theme_RoundedRect(barrel, 2.9f))
            {
                FillAndStroke(g, bp, White, 1.6f);

                GraphicsState clipState = g.Save();
                g.SetClip(bp, CombineMode.Intersect);
                // Rosy liquid inside.
                using (SolidBrush liquid = new SolidBrush(Color.FromArgb(255, 218, 228)))
                {
                    g.FillRectangle(liquid, -6.6f, -4.35f, 12.4f, 8.7f);
                }
                FillEllipse(g, -5.4f, -3.6f, 9.5f, 2.0f, Color.FromArgb(120, 255, 255, 255));
                g.Restore(clipState);
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, bp);
            }

            // Little heart floating in the barrel.
            using (GraphicsPath heart = HeartPath(-2.8f, -2.5f, 5.4f, 5.0f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(-2.8f, -2.5f, 5.4f, 5.0f),
                    Color.FromArgb(255, 162, 186), PinkDeep, 90f))
                {
                    g.FillPath(lb, heart);
                }
                using (Pen p = new Pen(RoseDeep, 0.8f)) g.DrawPath(p, heart);
            }
            FillEllipse(g, -1.8f, -1.4f, 1.2f, 0.85f, Color.FromArgb(185, 255, 255, 255));

            // Measuring tick.
            using (Pen tick = new Pen(LineSoft, 1.05f))
            {
                tick.StartCap = LineCap.Round;
                tick.EndCap = LineCap.Round;
                g.DrawLine(tick, 2.7f, -4.0f, 2.7f, -2.2f);
                g.DrawLine(tick, 4.85f, -4.0f, 4.85f, -2.2f);
            }

            // Nozzle hub.
            using (GraphicsPath hub = Theme_RoundedRect(new RectangleF(8.0f, -2.45f, 3.4f, 4.9f), 1.3f))
            {
                FillAndStroke(g, hub, Gold, 1.5f);
            }
            // Needle.
            using (Pen needle = new Pen(Line, 1.45f))
            {
                needle.StartCap = LineCap.Round;
                needle.EndCap = LineCap.Round;
                g.DrawLine(needle, 11.4f, 0f, 19.2f, 0f);
            }
            // Tiny drop on the needle tip.
            FillEllipse(g, 18.4f, -1.65f, 2.7f, 3.3f, Color.FromArgb(196, 235, 243));
            StrokeEllipse(g, 18.4f, -1.65f, 2.7f, 3.3f, TealDeep, 0.9f);

            g.Restore(st);

            // Floating bubbles and sparkle.
            DrawBubble(g, 26.4f, 24.8f, 2.4f, TealLight, TealDeep, 0.95f);
            DrawSparkle(g, 5.8f, 5.7f, 2.4f, GoldLight, GoldDeep, 0.9f);
        }

        // ---------- 6: sparkle (快速开关) ----------

        private static void DrawSparkle(Graphics g)
        {
            // Sigewinne's nurse cap: tall chamfered white folded crown with double rose
            // stripes, a flared trapezoid cuff with a narrow teal-blue rim, and a small
            // gold clasp with an aqua gem, plus the family's sparkle & bubbles.

            // 1) Chamfered folded white crown.
            using (GraphicsPath crown = new GraphicsPath())
            {
                crown.StartFigure();
                crown.AddBezier(10.4f, 6.6f, 13.0f, 6.3f, 17.8f, 6.3f, 20.4f, 6.6f);
                crown.AddBezier(20.4f, 6.6f, 21.4f, 6.9f, 21.8f, 7.7f, 22.0f, 8.6f);
                crown.AddBezier(22.0f, 8.6f, 22.6f, 10.8f, 23.0f, 13.6f, 23.4f, 16.2f);
                crown.AddBezier(23.4f, 16.2f, 20.0f, 16.8f, 10.8f, 16.8f, 7.4f, 16.2f);
                crown.AddBezier(7.4f, 16.2f, 7.8f, 13.6f, 8.2f, 10.8f, 8.8f, 8.6f);
                crown.AddBezier(8.8f, 8.6f, 9.0f, 7.7f, 9.4f, 6.9f, 10.4f, 6.6f);
                crown.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(7.4f, 6.4f, 16.0f, 10.4f),
                    Color.FromArgb(255, 255, 255), Color.FromArgb(208, 232, 247), 90f))
                {
                    g.FillPath(lb, crown);
                }
                GraphicsState st = g.Save();
                g.SetClip(crown, CombineMode.Intersect);
                // Signature double rose stripes on the crown.
                using (Pen thin = new Pen(Color.FromArgb(255, 168, 188), 0.95f))
                {
                    thin.StartCap = LineCap.Round; thin.EndCap = LineCap.Round;
                    g.DrawBezier(thin, 10.6f, 9.5f, 12.8f, 8.9f, 18.0f, 8.9f, 20.2f, 9.5f);
                }
                using (Pen stripe = new Pen(PinkDeep, 1.85f))
                {
                    stripe.StartCap = LineCap.Round; stripe.EndCap = LineCap.Round;
                    g.DrawBezier(stripe, 9.6f, 11.9f, 12.6f, 11.1f, 18.2f, 11.1f, 21.2f, 11.9f);
                }
                FillEllipse(g, 11.4f, 7.2f, 2.8f, 0.85f, Color.FromArgb(150, 255, 255, 255));
                g.Restore(st);
                using (Pen p = OutlinePen(1.65f)) g.DrawPath(p, crown);
            }

            // 2) Flared trapezoid cuff: white folded corners + narrow teal-blue rim.
            using (GraphicsPath cuff = new GraphicsPath())
            {
                cuff.StartFigure();
                cuff.AddBezier(15.4f, 14.0f, 18.6f, 14.0f, 21.8f, 13.9f, 24.8f, 13.7f);
                cuff.AddBezier(24.8f, 13.7f, 25.8f, 13.7f, 26.2f, 14.4f, 25.9f, 15.3f);
                cuff.AddBezier(25.9f, 15.3f, 25.1f, 16.8f, 23.6f, 18.7f, 21.8f, 19.7f);
                cuff.AddBezier(21.8f, 19.7f, 19.8f, 20.4f, 11.0f, 20.4f, 9.0f, 19.7f);
                cuff.AddBezier(9.0f, 19.7f, 7.2f, 18.7f, 5.7f, 16.8f, 4.9f, 15.3f);
                cuff.AddBezier(4.9f, 15.3f, 4.6f, 14.4f, 5.0f, 13.7f, 6.0f, 13.7f);
                cuff.AddBezier(6.0f, 13.7f, 9.0f, 13.9f, 12.2f, 14.0f, 15.4f, 14.0f);
                cuff.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(4.8f, 13.7f, 21.2f, 6.7f),
                    Color.FromArgb(255, 255, 255), Color.FromArgb(206, 232, 247), 90f))
                {
                                    g.FillPath(lb, cuff);
                }
                GraphicsState st = g.Save();
                g.SetClip(cuff, CombineMode.Intersect);
                using (GraphicsPath band = new GraphicsPath())
                {
                    band.StartFigure();
                    band.AddBezier(7.4f, 17.4f, 10.2f, 18.3f, 13.0f, 18.8f, 15.4f, 18.9f);
                    band.AddBezier(15.4f, 18.9f, 17.8f, 18.8f, 20.6f, 18.3f, 23.4f, 17.4f);
                    band.AddLine(23.4f, 17.4f, 24.4f, 21.8f);
                    band.AddLine(24.4f, 21.8f, 6.4f, 21.8f);
                    band.AddLine(6.4f, 21.8f, 7.4f, 17.4f);
                    band.CloseFigure();
                    using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(6.4f, 17.4f, 18.0f, 4.4f),
                        Color.FromArgb(126, 205, 223), Color.FromArgb(80, 166, 190), 90f))
                    {
                                                g.FillPath(lb, band);
                    }
                }
                g.Restore(st);
                using (Pen p = OutlinePen(1.65f)) g.DrawPath(p, cuff);
            }

            // 3) Small gold heart pin with an aqua gem, centered on the white cuff.
            using (GraphicsPath pin = HeartPath(13.5f, 15.5f, 3.8f, 3.5f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(13.5f, 15.5f, 3.8f, 3.5f),
                    Color.FromArgb(255, 234, 176), Color.FromArgb(214, 156, 82), 90f))
                {
                    g.FillPath(lb, pin);
                }
                using (Pen p = OutlinePen(1.15f)) g.DrawPath(p, pin);
            }
            DrawBubble(g, 15.4f, 17.05f, 0.55f, TealLight, TealDeep, 0.5f);

            // 4) Side accents matching the family: gold sparkle, aqua & pink bubbles.
            DrawBubble(g, 24.6f, 24.6f, 2.0f, TealLight, TealDeep, 0.9f);
            DrawBubble(g, 6.8f, 24.4f, 1.7f, Color.FromArgb(255, 232, 238), PinkDeep, 0.85f);
            using (GraphicsPath spark = SparklePath(25.4f, 6.8f, 2.2f))
            {
                FillAndStroke(g, spark, GoldLight, 0.9f);
            }
        }
        private static void DrawTail(Graphics g)
        {
            // Alternate for 快速开关: Sigewinne's round fluffy puff tail.
            // Top white fluff, wavy rose band, periwinkle-blue lower puff, a tiny
            // pink swirl and the pale four-point clover mark, plus family accents.

            using (GraphicsPath tail = new GraphicsPath())
            {
                tail.StartFigure();
                tail.AddBezier(15.4f, 5.6f, 20.4f, 5.6f, 24.6f, 9.4f, 25.6f, 14.4f);
                tail.AddBezier(25.6f, 14.4f, 26.2f, 17.8f, 24.0f, 21.2f, 20.6f, 22.9f);
                tail.AddBezier(20.6f, 22.9f, 18.8f, 23.8f, 16.8f, 24.0f, 15.4f, 24.0f);
                tail.AddBezier(15.4f, 24.0f, 14.0f, 24.0f, 12.0f, 23.8f, 10.2f, 22.9f);
                tail.AddBezier(10.2f, 22.9f, 6.8f, 21.2f, 4.6f, 17.8f, 5.2f, 14.4f);
                tail.AddBezier(5.2f, 14.4f, 6.2f, 9.4f, 10.4f, 5.6f, 15.4f, 5.6f);
                tail.CloseFigure();
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(5.2f, 5.6f, 20.4f, 18.4f), Color.White, Color.FromArgb(150, 190, 240), 90f))
                {
                    lb.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { Color.FromArgb(255, 255, 255), Color.FromArgb(255, 240, 245), Color.FromArgb(255, 208, 228), Color.FromArgb(188, 216, 249), Color.FromArgb(148, 189, 240) },
                        Positions = new[] { 0f, 0.28f, 0.50f, 0.63f, 1f }
                    };
                    g.FillPath(lb, tail);
                }
                GraphicsState st = g.Save();
                g.SetClip(tail, CombineMode.Intersect);
                // Soft wavy rose band across the middle.
                using (Pen wave = new Pen(Color.FromArgb(240, 255, 186, 210), 2.7f))
                {
                    wave.StartCap = LineCap.Round; wave.EndCap = LineCap.Round;
                    g.DrawBezier(wave, 4.4f, 13.6f, 8.4f, 11.0f, 11.6f, 15.2f, 15.4f, 13.8f);
                    g.DrawBezier(wave, 15.4f, 13.8f, 19.2f, 12.5f, 22.4f, 11.6f, 26.2f, 13.0f);
                }
                using (Pen waveHi = new Pen(Color.FromArgb(205, 255, 230, 240), 1.15f))
                {
                    waveHi.StartCap = LineCap.Round; waveHi.EndCap = LineCap.Round;
                    g.DrawBezier(waveHi, 5.2f, 12.5f, 8.8f, 10.3f, 11.6f, 14.1f, 15.4f, 12.8f);
                    g.DrawBezier(waveHi, 15.4f, 12.8f, 19.2f, 11.6f, 22.2f, 10.8f, 25.8f, 12.1f);
                }
                // Soft white shine on the upper-left puff.
                FillEllipse(g, 8.6f, 8.0f, 6.2f, 2.9f, Color.FromArgb(180, 255, 255, 255));
                // Tiny rosy swirl curl on the right side (as on the original tail).
                using (Pen curl = new Pen(Color.FromArgb(215, 255, 180, 206), 1.05f))
                {
                    curl.StartCap = LineCap.Round; curl.EndCap = LineCap.Round;
                    g.DrawBezier(curl, 19.4f, 16.9f, 21.6f, 16.7f, 22.5f, 15.0f, 21.3f, 13.9f);
                    g.DrawBezier(curl, 21.3f, 13.9f, 20.5f, 13.2f, 19.5f, 13.9f, 19.9f, 14.8f);
                }
                g.Restore(st);
                using (Pen p = OutlinePen(1.75f)) g.DrawPath(p, tail);
            }

            // Small pale four-point clover mark near the bottom of the puff.
            using (GraphicsPath mark = SparklePath(15.4f, 19.2f, 1.95f))
            {
                FillPath(g, mark, Color.FromArgb(245, 255, 243, 248));
                StrokePath(g, mark, Color.FromArgb(238, 176, 204), 0.55f);
            }

            // Family accents: gold sparkle, aqua & pink bubbles.
            DrawBubble(g, 24.4f, 25.0f, 1.9f, TealLight, TealDeep, 0.9f);
            DrawBubble(g, 6.4f, 24.6f, 1.65f, Color.FromArgb(255, 232, 238), PinkDeep, 0.85f);
            using (GraphicsPath spark = SparklePath(26.0f, 6.6f, 2.2f))
            {
                FillAndStroke(g, spark, GoldLight, 0.9f);
            }
        }
        // ---------- 7: aqua potion bottle (游戏状态) ----------

        private static void DrawPotionBottle(Graphics g)
        {
            // Floating bubbles around the bottle.
            DrawBubble(g, 26.6f, 6.4f, 2.5f, TealLight, TealDeep, 0.95f);
            DrawBubble(g, 5.2f, 9.2f, 1.55f, Color.FromArgb(255, 232, 238), LineSoft, 0.85f);

            // Narrow glass neck, tucked behind the body and the cap.
            RectangleF neckRect = new RectangleF(12.4f, 6.6f, 7.2f, 5.8f);
            using (GraphicsPath neck = Theme_RoundedRect(neckRect, 1.8f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(neckRect,
                    Color.FromArgb(255, 254, 252), Color.FromArgb(222, 245, 250), 90f))
                {
                    g.FillPath(lb, neck);
                }
                using (Pen p = OutlinePen(1.6f)) g.DrawPath(p, neck);
            }

            // Round glass body with aqua liquid and little bubbles.
            RectangleF bodyRect = new RectangleF(7.2f, 10.2f, 17.6f, 18.8f);
            using (GraphicsPath body = Theme_RoundedRect(bodyRect, 5.6f))
            {
                using (LinearGradientBrush glass = new LinearGradientBrush(bodyRect,
                    Color.FromArgb(255, 254, 252), Color.FromArgb(226, 246, 250), 90f))
                {
                    g.FillPath(glass, body);
                }

                GraphicsState st = g.Save();
                g.SetClip(body, CombineMode.Intersect);
                RectangleF liquidRect = new RectangleF(5f, 17.6f, 22f, 13f);
                using (LinearGradientBrush liquid = new LinearGradientBrush(liquidRect,
                    Color.FromArgb(158, 230, 242), Color.FromArgb(88, 182, 206), 90f))
                {
                    g.FillRectangle(liquid, liquidRect);
                }
                // Soft wavy surface highlight.
                FillEllipse(g, 7.8f, 16.4f, 16.4f, 2.4f, Color.FromArgb(150, 226, 249, 253));
                // Bubbles rising in the potion.
                DrawBubble(g, 12.8f, 22.8f, 1.15f, Color.FromArgb(220, 255, 255, 255), TealDeep, 0.55f);
                DrawBubble(g, 18.8f, 25.0f, 0.85f, Color.FromArgb(210, 255, 255, 255), TealDeep, 0.5f);
                DrawBubble(g, 19.2f, 19.9f, 0.65f, Color.FromArgb(205, 255, 255, 255), TealDeep, 0.45f);
                // Glass shine on the upper-left.
                FillEllipse(g, 9.9f, 12.6f, 2.0f, 4.4f, Color.FromArgb(150, 255, 255, 255));
                g.Restore(st);

                using (Pen p = OutlinePen(1.65f)) g.DrawPath(p, body);
            }

            // Pastel pink stopper cap.
            RectangleF capRect = new RectangleF(10.2f, 3.4f, 11.6f, 4.8f);
            using (GraphicsPath cap = Theme_RoundedRect(capRect, 2.3f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(capRect,
                    Color.FromArgb(255, 190, 206), PinkDeep, 90f))
                {
                    g.FillPath(lb, cap);
                }
                using (Pen p = OutlinePen(1.5f)) g.DrawPath(p, cap);
            }
            FillEllipse(g, 12.5f, 4.5f, 3.8f, 1.25f, Color.FromArgb(175, 255, 255, 255));
            // Tiny white shine dot on the glass shoulder.
            FillEllipse(g, 21.2f, 12.2f, 1.2f, 1.2f, Color.FromArgb(170, 255, 255, 255));
        }

        // ---------- 8: hydro bubble check (底部“改动即时保存”) ----------

        private static void DrawBubbleCheck(Graphics g)
        {
            RectangleF bubbleRect = new RectangleF(3.2f, 3.8f, 25.2f, 25.2f);
            using (GraphicsPath bubble = new GraphicsPath())
            {
                bubble.AddEllipse(bubbleRect);
                using (LinearGradientBrush lb = new LinearGradientBrush(bubbleRect,
                    Color.FromArgb(224, 248, 252), Color.FromArgb(102, 192, 216), 72f))
                {
                    g.FillPath(lb, bubble);
                }
                GraphicsState st = g.Save();
                g.SetClip(bubble, CombineMode.Intersect);
                FillEllipse(g, 7.6f, 7.0f, 9.4f, 4.2f, Color.FromArgb(130, 255, 255, 255));
                FillEllipse(g, 2.0f, 23.0f, 27.0f, 10.0f, Color.FromArgb(42, 255, 255, 255));
                g.Restore(st);
                using (Pen p = OutlinePen(1.7f)) g.DrawPath(p, bubble);
            }
            // Glossy highlight dots.
            FillEllipse(g, 8.1f, 8.3f, 2.5f, 2.5f, Color.FromArgb(190, 255, 255, 255));

            // White check mark with a soft dark-aqua halo so it stays readable at 20px.
            PointF[] check = new PointF[]
            {
                new PointF(9.8f, 16.7f),
                new PointF(14.0f, 20.9f),
                new PointF(22.6f, 11.7f)
            };
            using (Pen halo = new Pen(Color.FromArgb(72, 55, 126, 146), 4.1f))
            {
                halo.LineJoin = LineJoin.Round;
                halo.StartCap = LineCap.Round;
                halo.EndCap = LineCap.Round;
                g.DrawLines(halo, check);
            }
            using (Pen p = new Pen(Color.White, 3.1f))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, check);
            }

            // Companion bubbles: aqua top-right, pink bottom-left.
            DrawBubble(g, 27.0f, 6.0f, 2.45f, TealLight, TealDeep, 0.95f);
            DrawBubble(g, 4.9f, 25.8f, 1.55f, PinkLight, LineSoft, 0.85f);
        }
    }
}
