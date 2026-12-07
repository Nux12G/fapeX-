using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class LogoGen
{
    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static Bitmap Draw(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float s = size;
            float pad = s * 0.055f;
            float radius = s * 0.215f;
            GraphicsPath path = RoundedRect(pad, pad, s - 2 * pad, s - 2 * pad, radius);
            RectangleF rect = new RectangleF(pad, pad, s - 2 * pad, s - 2 * pad);
            using (LinearGradientBrush bg = new LinearGradientBrush(rect,
                Color.FromArgb(255, 13, 20, 40), Color.FromArgb(255, 20, 17, 50), 45f))
            {
                ColorBlend blend = new ColorBlend(3);
                blend.Colors = new[] {
                    Color.FromArgb(255, 10, 16, 32),
                    Color.FromArgb(255, 22, 34, 70),
                    Color.FromArgb(255, 14, 18, 38)
                };
                blend.Positions = new[] { 0f, 0.55f, 1f };
                bg.InterpolationColors = blend;
                g.FillPath(bg, path);
            }

            // All artwork stays inside the rounded tile: no outer halo.
            g.SetClip(path);
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(s * 0.18f, s * 0.08f, s * 0.66f, s * 0.84f);
                using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                {
                    glow.CenterColor = Color.FromArgb(110, 50, 214, 235);
                    glow.SurroundColors = new[] { Color.FromArgb(0, 50, 214, 235) };
                    glow.FocusScales = new PointF(0.22f, 0.22f);
                    g.FillPath(glow, glowPath);
                }
            }



            RectangleF fRect = new RectangleF(s * 0.205f, s * 0.20f, s * 0.33f, s * 0.60f);
            using (LinearGradientBrush fBrush = new LinearGradientBrush(fRect,
                Color.White, Color.FromArgb(255, 197, 220, 255), 90f))
            {
                float barW = s * 0.095f;
                float left = s * 0.225f;
                float top = s * 0.215f;
                float midY = s * 0.455f;
                float bot = s * 0.785f;
                GraphicsPath p1 = RoundedRect(left, top, barW, bot - top, barW * 0.28f);
                GraphicsPath p2 = RoundedRect(left, top, s * 0.385f, s * 0.095f, s * 0.028f);
                GraphicsPath p3 = RoundedRect(left, midY, s * 0.285f, s * 0.086f, s * 0.026f);
                g.FillPath(fBrush, p1);
                g.FillPath(fBrush, p2);
                g.FillPath(fBrush, p3);
                p1.Dispose(); p2.Dispose(); p3.Dispose();
            }

            using (GraphicsPath bolt = new GraphicsPath())
            {
                bolt.AddPolygon(new[] {
                    new PointF(s * 0.625f, s * 0.175f),
                    new PointF(s * 0.455f, s * 0.535f),
                    new PointF(s * 0.600f, s * 0.535f),
                    new PointF(s * 0.470f, s * 0.855f),
                    new PointF(s * 0.790f, s * 0.430f),
                    new PointF(s * 0.625f, s * 0.430f),
                    new PointF(s * 0.760f, s * 0.175f)
                });
                bolt.CloseFigure();
                RectangleF boltRect = new RectangleF(s * 0.45f, s * 0.17f, s * 0.35f, s * 0.70f);
                using (LinearGradientBrush boltBrush = new LinearGradientBrush(boltRect,
                    Color.FromArgb(255, 56, 225, 255), Color.FromArgb(255, 139, 92, 255), 35f))
                {
                    g.FillPath(boltBrush, bolt);
                }

                using (Pen boltPen = new Pen(Color.FromArgb(180, 255, 255, 255), Math.Max(1f, s * 0.004f)))
                {
                    g.DrawPath(boltPen, bolt);
                }
            }

            using (SolidBrush dot = new SolidBrush(Color.FromArgb(200, 56, 225, 255)))
            {
                g.FillEllipse(dot, s * 0.79f, s * 0.785f, s * 0.035f, s * 0.035f);
            }

            g.ResetClip();
            using (Pen border = new Pen(Color.FromArgb(140, 125, 158, 255), Math.Max(1f, s * 0.006f)))
            {
                g.DrawPath(border, path);
            }
            using (Pen inner = new Pen(Color.FromArgb(38, 255, 255, 255), Math.Max(1f, s * 0.003f)))
            {
                g.DrawPath(inner, RoundedRect(pad + s * 0.012f, pad + s * 0.012f,
                    s - 2 * pad - s * 0.024f, s - 2 * pad - s * 0.024f, radius - s * 0.008f));
            }

            path.Dispose();
        }
        return bmp;
    }

    public static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : Path.Combine(Environment.CurrentDirectory, "assets");
        Directory.CreateDirectory(outDir);
        using (Bitmap big = Draw(1024))
        {
            big.Save(Path.Combine(outDir, "logo.png"), ImageFormat.Png);
        }

        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        List<byte[]> pngs = new List<byte[]>();
        foreach (int size in sizes)
        {
            using (Bitmap bmp = Draw(size))
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                pngs.Add(ms.ToArray());
            }
        }

        using (FileStream fs = File.Create(Path.Combine(outDir, "logo.ico")))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)pngs.Count);
            int offset = 6 + 16 * pngs.Count;
            for (int i = 0; i < pngs.Count; i++)
            {
                int size = sizes[i];
                bw.Write((byte)(size >= 256 ? 0 : size));
                bw.Write((byte)(size >= 256 ? 0 : size));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)pngs[i].Length);
                bw.Write((uint)offset);
                offset += pngs[i].Length;
            }
            foreach (byte[] data in pngs)
            {
                bw.Write(data);
            }
        }

        Console.WriteLine("logo written to " + outDir);
    }
}
