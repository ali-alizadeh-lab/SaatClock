using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace SaatClock
{
    internal enum TextAlign { Start, Center, End }

    /// <summary>Colour palette of the dark glass theme. Everything is a translucent white or black.</summary>
    internal static class UiPalette
    {
        public static readonly Color Accent = Color.FromArgb(255, 76, 194, 255);
        public static readonly Color AccentDim = Color.FromArgb(255, 44, 128, 178);
        public static readonly Color OnAccent = Color.FromArgb(255, 8, 24, 36);
        public static readonly Color Danger = Color.FromArgb(255, 232, 72, 85);
        public static readonly Color Warning = Color.FromArgb(255, 255, 196, 84);

        public static Color White(int alpha) { return Color.FromArgb(alpha, 255, 255, 255); }
        public static Color Black(int alpha) { return Color.FromArgb(alpha, 0, 0, 0); }

        public static Color Text { get { return White(242); } }
        public static Color TextDim { get { return White(168); } }
        public static Color TextFaint { get { return White(104); } }
    }

    /// <summary>Caches fonts so painting never creates GDI objects per frame.</summary>
    internal sealed class UiFonts : IDisposable
    {
        private readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();
        private readonly FontFamily family;
        private readonly FontFamily iconFamily;

        public UiFonts()
        {
            FontFamily text = null;
            if (!Loc.Persian) text = FontResolver.Find("Segoe UI Variable Text");
            family = text ?? FontResolver.Find("Segoe UI") ?? FontResolver.TextFamily;
            iconFamily = FontResolver.Find("Segoe Fluent Icons") ?? FontResolver.Find("Segoe MDL2 Assets");
        }

        public bool HasIcons
        {
            get { return iconFamily != null; }
        }

        public Font Get(float pixels, bool bold)
        {
            string key = pixels.ToString("0.#", CultureInfo.InvariantCulture) + (bold ? "b" : "r");
            Font font;
            if (!cache.TryGetValue(key, out font))
            {
                FontStyle style = bold && family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular;
                font = new Font(family, pixels, style, GraphicsUnit.Pixel);
                cache[key] = font;
            }
            return font;
        }

        public Font Icon(float pixels)
        {
            if (iconFamily == null) return null;
            string key = "i" + pixels.ToString("0.#", CultureInfo.InvariantCulture);
            Font font;
            if (!cache.TryGetValue(key, out font))
            {
                font = new Font(iconFamily, pixels, FontStyle.Regular, GraphicsUnit.Pixel);
                cache[key] = font;
            }
            return font;
        }

        public void Dispose()
        {
            foreach (Font f in cache.Values) f.Dispose();
            cache.Clear();
        }
    }

    /// <summary>
    /// Drawing context handed to widgets. Widgets work in logical, left-to-right coordinates;
    /// the canvas mirrors geometry and text alignment when the UI language is right-to-left.
    /// </summary>
    internal sealed class UiCanvas : IDisposable
    {
        public Graphics G;
        public float Scale = 1f;
        public int Width;                  // logical width, needed for mirroring
        public bool Rtl;
        public UiFonts Fonts;
        public Rectangle Clip;             // dirty rectangle in logical coordinates

        private readonly SolidBrush brush = new SolidBrush(Color.White);
        private readonly Pen pen = new Pen(Color.White, 1f);
        private readonly StringFormat[] formats = new StringFormat[3];
        private readonly StringFormat wrapFormat = new StringFormat();

        public UiCanvas()
        {
            for (int i = 0; i < formats.Length; i++)
            {
                formats[i] = new StringFormat();
                formats[i].LineAlignment = StringAlignment.Center;
                formats[i].Trimming = StringTrimming.EllipsisCharacter;
                formats[i].FormatFlags = StringFormatFlags.NoWrap;
            }
            formats[(int)TextAlign.Start].Alignment = StringAlignment.Near;
            formats[(int)TextAlign.Center].Alignment = StringAlignment.Center;
            formats[(int)TextAlign.End].Alignment = StringAlignment.Far;
            wrapFormat.Alignment = StringAlignment.Near;
            wrapFormat.LineAlignment = StringAlignment.Near;
            wrapFormat.Trimming = StringTrimming.Word;
        }

        /// <summary>Applies the language direction; call before painting.</summary>
        public void SetDirection(bool rtl)
        {
            Rtl = rtl;
            for (int i = 0; i < formats.Length; i++)
            {
                if (rtl) formats[i].FormatFlags |= StringFormatFlags.DirectionRightToLeft;
                else formats[i].FormatFlags &= ~StringFormatFlags.DirectionRightToLeft;
            }
            if (rtl) wrapFormat.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
            else wrapFormat.FormatFlags &= ~StringFormatFlags.DirectionRightToLeft;
        }

        public Rectangle R(Rectangle r)
        {
            return Rtl ? new Rectangle(Width - r.Right, r.Y, r.Width, r.Height) : r;
        }

        public RectangleF R(RectangleF r)
        {
            return Rtl ? new RectangleF(Width - r.Right, r.Y, r.Width, r.Height) : r;
        }

        public float MirrorX(float x)
        {
            return Rtl ? Width - x : x;
        }

        public bool Intersects(Rectangle r)
        {
            return r.IntersectsWith(Clip);
        }

        public void Fill(Rectangle r, int radius, Color color)
        {
            brush.Color = color;
            RectangleF m = R((RectangleF)r);
            if (radius <= 0) { G.FillRectangle(brush, m); return; }
            using (GraphicsPath p = Gfx.RoundedRect(m, radius))
                G.FillPath(brush, p);
        }

        public void Stroke(Rectangle r, int radius, Color color, float width)
        {
            pen.Color = color;
            pen.Width = width;
            RectangleF m = R((RectangleF)r);
            float half = width / 2f;
            m = new RectangleF(m.X + half, m.Y + half, m.Width - width, m.Height - width);
            if (radius <= 0) { G.DrawRectangle(pen, m.X, m.Y, m.Width, m.Height); return; }
            using (GraphicsPath p = Gfx.RoundedRect(m, Math.Max(0, radius - half)))
                G.DrawPath(pen, p);
        }

        public void FillGradient(Rectangle r, int radius, Color top, Color bottom)
        {
            RectangleF m = R((RectangleF)r);
            if (m.Width <= 0 || m.Height <= 0) return;
            using (LinearGradientBrush lg = new LinearGradientBrush(m, top, bottom, LinearGradientMode.Vertical))
            using (GraphicsPath p = Gfx.RoundedRect(m, radius))
                G.FillPath(lg, p);
        }

        public void FillCircle(float cx, float cy, float radius, Color color)
        {
            brush.Color = color;
            G.FillEllipse(brush, MirrorX(cx) - radius, cy - radius, radius * 2f, radius * 2f);
        }

        public void StrokeCircle(float cx, float cy, float radius, Color color, float width)
        {
            pen.Color = color;
            pen.Width = width;
            G.DrawEllipse(pen, MirrorX(cx) - radius, cy - radius, radius * 2f, radius * 2f);
        }

        public void Line(float x1, float y1, float x2, float y2, Color color, float width)
        {
            pen.Color = color;
            pen.Width = width;
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            G.DrawLine(pen, MirrorX(x1), y1, MirrorX(x2), y2);
        }

        public void HLine(int x, int y, int length, Color color)
        {
            brush.Color = color;
            RectangleF m = R(new RectangleF(x, y, length, 1f));
            G.FillRectangle(brush, m);
        }

        public void Text(string text, Font font, Color color, Rectangle r, TextAlign align)
        {
            if (string.IsNullOrEmpty(text) || font == null) return;
            brush.Color = color;
            G.DrawString(text, font, brush, R((RectangleF)r), formats[(int)align]);
        }

        public void WrappedText(string text, Font font, Color color, Rectangle r)
        {
            if (string.IsNullOrEmpty(text) || font == null) return;
            brush.Color = color;
            G.DrawString(text, font, brush, R((RectangleF)r), wrapFormat);
        }

        /// <summary>Draws a symbol glyph centred in a rectangle (not mirrored, direction neutral).</summary>
        public void Glyph(string text, Font font, Color color, Rectangle r)
        {
            if (string.IsNullOrEmpty(text) || font == null) return;
            brush.Color = color;
            using (StringFormat f = new StringFormat())
            {
                f.Alignment = StringAlignment.Center;
                f.LineAlignment = StringAlignment.Center;
                G.DrawString(text, font, brush, R((RectangleF)r), f);
            }
        }

        public float MeasureWidth(string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return G.MeasureString(text, font, 10000, formats[0]).Width;
        }

        public void Dispose()
        {
            brush.Dispose();
            pen.Dispose();
            for (int i = 0; i < formats.Length; i++) formats[i].Dispose();
            wrapFormat.Dispose();
        }
    }
}
