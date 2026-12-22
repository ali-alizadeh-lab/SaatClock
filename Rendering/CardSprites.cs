using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SaatClock
{
    /// <summary>
    /// Pre-rendered artwork for one card size: ten digit faces, the soft drop shadow and the two
    /// hinge shadow gradients. Rendering these once means a frame only has to blit and transform
    /// bitmaps - no fonts, brushes or paths are created while the clock is running.
    /// </summary>
    internal sealed class CardSprites : IDisposable
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Bitmap[] Faces = new Bitmap[10];
        public Bitmap Shadow;
        public int ShadowMargin;
        public Bitmap HingeTop;       // dark gradient, strongest at the bottom edge (the hinge)
        public Bitmap HingeBottom;    // dark gradient, strongest at the top edge (the hinge)

        private CardSprites(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public static CardSprites Build(int width, int height, ClockSettings s)
        {
            CardSprites sprites = new CardSprites(width, height);
            try
            {
                sprites.BuildFaces(s);
                sprites.BuildShadow();
                sprites.BuildHingeShadows();
                return sprites;
            }
            catch
            {
                sprites.Dispose();
                throw;
            }
        }

        // ------------------------------------------------------------------ faces

        private void BuildFaces(ClockSettings s)
        {
            FontFamily family = FontResolver.DigitFamily;
            FontStyle style = FontResolver.DigitFamilyIsSemiBold ? FontStyle.Regular : FontStyle.Bold;
            if (!family.IsStyleAvailable(style))
                style = family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;

            float em = ComputeEmSize(family, style);

            // The reference glyph "0" decides the vertical placement for every digit, so all
            // digits share one baseline and the hinge cuts through their optical centre.
            RectangleF reference;
            using (GraphicsPath zero = CreateGlyph("0", family, style, em))
                reference = zero.GetBounds();
            float dy = Height / 2f - (reference.Y + reference.Height / 2f);

            for (int digit = 0; digit < 10; digit++)
            {
                using (GraphicsPath glyph = CreateGlyph(digit.ToString(), family, style, em))
                {
                    RectangleF b = glyph.GetBounds();
                    float dx = Width / 2f - (b.X + b.Width / 2f);
                    using (Matrix move = new Matrix())
                    {
                        move.Translate(dx, dy);
                        glyph.Transform(move);
                    }
                    Faces[digit] = RenderFace(glyph, s);
                }
            }
        }

        private float ComputeEmSize(FontFamily family, FontStyle style)
        {
            const float Probe = 100f;
            float maxGlyphWidth = 1f;
            float zeroHeight = 1f;
            for (int d = 0; d < 10; d++)
            {
                using (GraphicsPath p = CreateGlyph(d.ToString(), family, style, Probe))
                {
                    RectangleF b = p.GetBounds();
                    if (b.Width > maxGlyphWidth) maxGlyphWidth = b.Width;
                    if (d == 0) zeroHeight = Math.Max(1f, b.Height);
                }
            }

            float byHeight = Probe * (Height * 0.60f) / zeroHeight;
            float byWidth = Probe * (Width * 0.78f) / maxGlyphWidth;
            return Math.Max(4f, Math.Min(byHeight, byWidth));
        }

        private static GraphicsPath CreateGlyph(string text, FontFamily family, FontStyle style, float em)
        {
            GraphicsPath path = new GraphicsPath();
            using (StringFormat format = StringFormat.GenericTypographic)
                path.AddString(text, family, (int)style, em, new PointF(0f, 0f), format);
            return path;
        }

        private Bitmap RenderFace(GraphicsPath glyph, ClockSettings s)
        {
            Bitmap bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            bitmap.SetResolution(96f, 96f);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    Gfx.HighQuality(g);
                    g.Clear(Color.Transparent);
                    DrawFace(g, glyph, s);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private void DrawFace(Graphics g, GraphicsPath glyph, ClockSettings s)
        {
            float w = Width;
            float h = Height;
            Color card = s.CardColor;
            float lum = Gfx.Luminance(card);
            float dk = 1f - 0.45f * lum;       // light cards get gentler shading

            Color topEdge = Gfx.Lighten(card, 0.11f);
            Color topHinge = Gfx.Darken(card, 0.12f * dk);
            Color bottomHinge = Gfx.Darken(card, 0.30f * dk);
            Color bottomEdge = Gfx.Lighten(card, 0.035f);

            float radius = s.CardCornerRadius / 100f * w;
            RectangleF rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            RectangleF full = new RectangleF(0f, 0f, w, h);

            using (GraphicsPath cardPath = Gfx.RoundedRect(rect, radius))
            {
                // Body: two half-card gradients meeting at the hinge.
                using (LinearGradientBrush body = new LinearGradientBrush(full, topEdge, bottomEdge, LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(4);
                    blend.Positions = new float[] { 0f, 0.4995f, 0.5005f, 1f };
                    blend.Colors = new Color[] { topEdge, topHinge, bottomHinge, bottomEdge };
                    body.InterpolationColors = blend;
                    g.FillPath(body, cardPath);
                }

                // Digit: soft shadow first, then the lit glyph.
                Color digit = s.DigitColor;
                bool lightDigit = Gfx.Luminance(digit) > lum;
                Color glyphShadow = lightDigit ? Color.FromArgb(95, 0, 0, 0) : Color.FromArgb(80, 255, 255, 255);
                using (GraphicsPath shadowPath = (GraphicsPath)glyph.Clone())
                using (Matrix drop = new Matrix())
                using (SolidBrush shadowBrush = new SolidBrush(glyphShadow))
                {
                    drop.Translate(0f, Math.Max(1f, h * 0.009f));
                    shadowPath.Transform(drop);
                    g.FillPath(shadowBrush, shadowPath);
                }

                Color glyphTop = Gfx.Lighten(digit, 0.08f);
                Color glyphBottom = Gfx.Darken(digit, 0.10f);
                using (LinearGradientBrush glyphBrush = new LinearGradientBrush(full, glyphTop, glyphBottom, LinearGradientMode.Vertical))
                    g.FillPath(glyphBrush, glyph);

                // Bevel: light along the top edge, dark along the bottom edge.
                using (LinearGradientBrush edge = new LinearGradientBrush(full, Color.White, Color.Black, LinearGradientMode.Vertical))
                {
                    ColorBlend eb = new ColorBlend(3);
                    eb.Positions = new float[] { 0f, 0.5f, 1f };
                    eb.Colors = new Color[]
                    {
                        Color.FromArgb(64, 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255),
                        Color.FromArgb(96, 0, 0, 0)
                    };
                    edge.InterpolationColors = eb;
                    using (Pen pen = new Pen(edge, Math.Max(1f, h * 0.004f)))
                        g.DrawPath(pen, cardPath);
                }
            }
        }

        // ------------------------------------------------------------------ shadows

        private void BuildShadow()
        {
            int margin = Math.Max(4, (int)Math.Round(Height * 0.07f));
            ShadowMargin = margin;
            int w = Width + margin * 2;
            int h = Height + margin * 2;

            Bitmap bitmap = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            bitmap.SetResolution(96f, 96f);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    // A stack of growing rounded rectangles approximates a Gaussian falloff.
                    const int Layers = 14;
                    float radius = Math.Max(2f, Width * 0.07f);
                    for (int i = Layers; i >= 1; i--)
                    {
                        float grow = margin * (i / (float)Layers);
                        RectangleF r = new RectangleF(margin - grow, margin - grow, Width + grow * 2f, Height + grow * 2f);
                        using (GraphicsPath p = Gfx.RoundedRect(r, radius + grow * 0.6f))
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(15, 0, 0, 0)))
                            g.FillPath(b, p);
                    }
                }
                Shadow = bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        private void BuildHingeShadows()
        {
            int half = Height / 2;
            HingeTop = BuildHinge(half, true);
            HingeBottom = BuildHinge(half, false);
        }

        private Bitmap BuildHinge(int half, bool hingeAtBottom)
        {
            Bitmap bitmap = new Bitmap(Width, half, PixelFormat.Format32bppPArgb);
            bitmap.SetResolution(96f, 96f);
            try
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, half), Color.Black, Color.Black, LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(4);
                    if (hingeAtBottom)
                    {
                        blend.Positions = new float[] { 0f, 0.5f, 0.8f, 1f };
                        blend.Colors = new Color[]
                        {
                            Color.FromArgb(0, 0, 0, 0), Color.FromArgb(40, 0, 0, 0),
                            Color.FromArgb(130, 0, 0, 0), Color.FromArgb(255, 0, 0, 0)
                        };
                    }
                    else
                    {
                        blend.Positions = new float[] { 0f, 0.2f, 0.5f, 1f };
                        blend.Colors = new Color[]
                        {
                            Color.FromArgb(255, 0, 0, 0), Color.FromArgb(130, 0, 0, 0),
                            Color.FromArgb(40, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)
                        };
                    }
                    brush.InterpolationColors = blend;
                    g.FillRectangle(brush, 0, 0, Width, half);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < Faces.Length; i++)
            {
                if (Faces[i] != null) { Faces[i].Dispose(); Faces[i] = null; }
            }
            if (Shadow != null) { Shadow.Dispose(); Shadow = null; }
            if (HingeTop != null) { HingeTop.Dispose(); HingeTop = null; }
            if (HingeBottom != null) { HingeBottom.Dispose(); HingeBottom = null; }
        }
    }
}
