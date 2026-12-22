using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SaatClock
{
    /// <summary>Small, allocation-free drawing and colour helpers shared by all renderers.</summary>
    internal static class Gfx
    {
        public static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        public static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Lighten(Color c, float amount)
        {
            return Lerp(c, Color.White, amount);
        }

        public static Color Darken(Color c, float amount)
        {
            return Lerp(c, Color.Black, amount);
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            return Color.FromArgb(Clamp(alpha, 0, 255), c);
        }

        /// <summary>Relative luminance (Rec. 709) in the range 0..1.</summary>
        public static float Luminance(Color c)
        {
            return (0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B) / 255f;
        }

        /// <summary>Rounded rectangle path. The radius is clamped so it always fits.</summary>
        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float max = Math.Min(r.Width, r.Height) / 2f;
            if (radius > max) radius = max;
            if (radius < 0.5f || r.Width <= 0f || r.Height <= 0f)
            {
                path.AddRectangle(r);
                return path;
            }

            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Rectangle Inflate(Rectangle r, int dx, int dy)
        {
            r.Inflate(dx, dy);
            return r;
        }

        public static Rectangle Union(Rectangle a, Rectangle b)
        {
            if (a.IsEmpty) return b;
            if (b.IsEmpty) return a;
            return Rectangle.Union(a, b);
        }

        public static Rectangle ToRect(RectangleF r)
        {
            return Rectangle.FromLTRB(
                (int)Math.Floor(r.Left), (int)Math.Floor(r.Top),
                (int)Math.Ceiling(r.Right), (int)Math.Ceiling(r.Bottom));
        }

        /// <summary>Applies the best-quality 2D settings for static, pre-rendered artwork.</summary>
        public static void HighQuality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        }
    }
}
