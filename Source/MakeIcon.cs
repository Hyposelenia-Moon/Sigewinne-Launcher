using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeIcon
{
    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        GraphicsPath path = new GraphicsPath();
        float d = radius * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.X + r.Width - d, r.Y, d, d, 270, 90);
        path.AddArc(r.X + r.Width - d, r.Y + r.Height - d, d, d, 0, 90);
        path.AddArc(r.X, r.Y + r.Height - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Bitmap Draw(Image source, int s)
    {
        Bitmap bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;

            float pad = Math.Max(0.5f, s * 0.015f);
            RectangleF rect = new RectangleF(pad, pad, s - 2f * pad, s - 2f * pad);
            float radius = s * 0.22f;

            // Center-crop to a square in case the source image is not 1:1.
            float side = Math.Min(source.Width, source.Height);
            RectangleF src = new RectangleF((source.Width - side) * 0.5f, (source.Height - side) * 0.5f, side, side);

            using (GraphicsPath clip = RoundRect(rect, radius))
            {
                g.SetClip(clip);
                ImageAttributes attrs = new ImageAttributes();
                attrs.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(source, Rectangle.Round(rect), src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, attrs);
                attrs.Dispose();
                g.ResetClip();
            }

            if (s >= 32)
            {
                using (GraphicsPath border = RoundRect(rect, radius))
                using (Pen pen = new Pen(Color.FromArgb(110, 255, 255, 255), Math.Max(1f, s * 0.014f)))
                {
                    pen.Alignment = PenAlignment.Inset;
                    g.DrawPath(pen, border);
                }
            }
        }
        return bmp;
    }

    private static byte[] PngBytes(Bitmap bmp)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }
    }

    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: make-icon <source-image> <output.ico>");
            return 2;
        }
        if (!File.Exists(args[0]))
        {
            Console.Error.WriteLine("source image not found: " + args[0]);
            return 2;
        }

        int[] sizes = new int[] { 256, 128, 64, 48, 32, 24, 16 };
        List<byte[]> images = new List<byte[]>();
        using (Image source = Image.FromFile(args[0]))
        {
            foreach (int s in sizes)
            {
                using (Bitmap bmp = Draw(source, s))
                {
                    images.Add(PngBytes(bmp));
                }
            }
        }

        using (FileStream fs = new FileStream(args[1], FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)images[i].Length);
                bw.Write((uint)offset);
                offset += images[i].Length;
            }
            for (int i = 0; i < images.Count; i++) bw.Write(images[i]);
        }
        return 0;
    }
}