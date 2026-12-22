using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace SaatClock
{
    /// <summary>State of one flip card. Every digit owns its own animation.</summary>
    internal sealed class FlipDigit
    {
        public int Current;        // value shown while idle
        public int Previous;       // value being flipped away
        public int Target;         // value being flipped in
        public bool Animating;
        public long StartTimestamp;
        public double DurationMs;
        public float Angle;        // 0..180 degrees
    }

    /// <summary>
    /// Draws the whole clock scene (background, cards, flip animation, date) into any Graphics.
    /// It is deliberately independent of Control so the very same code renders the full screen
    /// screensaver, the Windows preview pane and the live preview inside the settings window.
    /// All artwork is pre-rendered; painting a frame allocates nothing except text layout.
    /// </summary>
    internal sealed class ClockRenderer : IDisposable
    {
        private const float CameraFactor = 2.7f;      // camera distance in card heights
        private static readonly double TicksPerMs = Stopwatch.Frequency / 1000.0;

        private ClockSettings settings = new ClockSettings();
        private Size size;
        private ClockLayout layout;
        private CardSprites sprites;
        private readonly BackgroundLayer background = new BackgroundLayer();

        private FlipDigit[] digits = new FlipDigit[0];
        private readonly int[] target = new int[6];
        private Rectangle dirty;

        // Date / AM-PM
        private string dateText = string.Empty;
        private string ampmText = string.Empty;
        private DateTime infoDate = DateTime.MinValue;
        private bool infoStale = true;
        private float dateWidth;
        private float ampmWidth;
        private Font dateFont;
        private Font ampmFont;

        // Reusable drawing resources
        private readonly StringFormat centerFormat = new StringFormat();
        private readonly StringFormat centerFormatRtl = new StringFormat();
        private readonly SolidBrush textBrush = new SolidBrush(Color.White);
        private readonly SolidBrush textShadowBrush = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
        private readonly SolidBrush pillBrush = new SolidBrush(Color.Black);
        private readonly SolidBrush colonBrush = new SolidBrush(Color.White);
        private readonly SolidBrush colonGlowBrush = new SolidBrush(Color.FromArgb(60, 0, 0, 0));
        private readonly SolidBrush dimBrush = new SolidBrush(Color.Black);
        private readonly SolidBrush notchBrush = new SolidBrush(Color.FromArgb(175, 0, 0, 0));
        private readonly Pen seamDark = new Pen(Color.FromArgb(235, 0, 0, 0), 2f);
        private readonly Pen seamLight = new Pen(Color.FromArgb(34, 255, 255, 255), 1f);
        private readonly Pen edgePen = new Pen(Color.White, 1f);
        private readonly Pen outlinePen = new Pen(Color.Black, 1f);
        private readonly ImageAttributes flapAttributes = new ImageAttributes();
        private readonly ImageAttributes alphaAttributes = new ImageAttributes();
        private readonly ColorMatrix flapMatrix = new ColorMatrix();
        private readonly ColorMatrix alphaMatrix = new ColorMatrix();
        private readonly PointF[] quad = new PointF[3];
        private Bitmap measureBitmap;
        private Graphics measureGraphics;
        private Color accent = Color.White;
        private float detail = 1f;               // adaptive flap detail (0.3 .. 1)
        private double paintAverageMs;
        private bool dimActive;
        private bool disposed;

        public ClockRenderer()
        {
            centerFormat.Alignment = StringAlignment.Center;
            centerFormat.LineAlignment = StringAlignment.Center;
            centerFormat.FormatFlags = StringFormatFlags.NoWrap;
            centerFormatRtl.Alignment = StringAlignment.Center;
            centerFormatRtl.LineAlignment = StringAlignment.Center;
            centerFormatRtl.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.DirectionRightToLeft;

            flapAttributes.SetWrapMode(WrapMode.TileFlipXY);
            alphaAttributes.SetWrapMode(WrapMode.TileFlipXY);
            edgePen.LineJoin = LineJoin.Round;
            outlinePen.LineJoin = LineJoin.Round;

            measureBitmap = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
            measureGraphics = Graphics.FromImage(measureBitmap);
            measureGraphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        // ------------------------------------------------------------------ configuration

        public bool IsConfigured
        {
            get { return layout != null && sprites != null; }
        }

        /// <summary>Why the configured background image is not shown (None when fine).</summary>
        public ImageLoadError BackgroundError
        {
            get { return background.ImageError; }
        }

        public bool IsAnimating
        {
            get
            {
                for (int i = 0; i < digits.Length; i++)
                    if (digits[i].Animating) return true;
                return false;
            }
        }

        /// <summary>Frame rate the animation loop should aim for.</summary>
        public int TargetFrameRate
        {
            get
            {
                switch (settings.AnimationQuality)
                {
                    case AnimationQuality.Efficient: return 30;
                    case AnimationQuality.Maximum: return Gfx.Clamp(NativeMethods.GetDisplayRefreshRate(), 60, 144);
                    default: return 60;
                }
            }
        }

        /// <summary>
        /// (Re)builds geometry, artwork and background for a surface size. The image is borrowed,
        /// not owned: the caller may dispose it after this call returns.
        /// </summary>
        public void Configure(Size newSize, ClockSettings newSettings, LoadedBackground image)
        {
            ClockSettings s = newSettings.Clone();
            s.Normalize();
            settings = s;
            size = newSize;

            DisposeSprites();
            layout = null;

            if (size.Width < 16 || size.Height < 16)
            {
                dirty = Rectangle.Empty;
                return;
            }

            ClockLayout newLayout = ClockLayout.Compute(size, s);
            sprites = CardSprites.Build(newLayout.CardWidth, newLayout.CardHeight, s);
            layout = newLayout;
            background.Build(size, s, image);

            detail = 1f;
            paintAverageMs = 0;
            UpdateStyleResources();
            DateTime now = DateTime.Now;
            EnsureDigits(now);
            infoStale = true;
            RefreshInfo(now);
            dirty = new Rectangle(Point.Empty, size);
        }

        private void UpdateStyleResources()
        {
            Color card = settings.CardColor;
            Color digit = settings.DigitColor;
            accent = Gfx.Luminance(digit) > Gfx.Luminance(card) ? digit : card;
            float lum = Gfx.Luminance(accent);
            if (lum < 0.7f) accent = Gfx.Lighten(accent, (0.7f - lum) * 0.9f);

            colonBrush.Color = accent;
            textBrush.Color = Color.FromArgb(235, accent);
            int pillAlpha = (int)Gfx.Clamp(background.Luminance * 210f, 0f, 175f);
            pillBrush.Color = Color.FromArgb(pillAlpha, 0, 0, 0);

            int dimAlpha = (int)Math.Round((100 - settings.Brightness) * 2.55);
            dimActive = dimAlpha > 0;
            dimBrush.Color = Color.FromArgb(Gfx.Clamp(dimAlpha, 0, 255), 0, 0, 0);

            edgePen.Color = Gfx.Lighten(card, 0.55f);
            if (dateFont != null) dateFont.Dispose();
            if (ampmFont != null) ampmFont.Dispose();
            dateFont = new Font(FontResolver.TextFamily, layout.DateFontPx, FontStyle.Regular, GraphicsUnit.Pixel);
            ampmFont = new Font(FontResolver.TextFamily, layout.AmPmFontPx, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        private void EnsureDigits(DateTime now)
        {
            int count = layout.DigitCount;
            FillTarget(now);
            if (digits.Length == count) return;

            digits = new FlipDigit[count];
            for (int i = 0; i < count; i++)
            {
                FlipDigit d = new FlipDigit();
                d.Current = d.Previous = d.Target = target[i];
                d.Angle = 180f;
                digits[i] = d;
            }
        }

        private void FillTarget(DateTime now)
        {
            int hour = now.Hour;
            if (!settings.Use24Hour)
            {
                hour %= 12;
                if (hour == 0) hour = 12;
            }
            target[0] = hour / 10;
            target[1] = hour % 10;
            target[2] = now.Minute / 10;
            target[3] = now.Minute % 10;
            target[4] = now.Second / 10;
            target[5] = now.Second % 10;
        }

        // ------------------------------------------------------------------ time stepping

        /// <summary>Advances digits and animations. Returns true when something needs repainting.</summary>
        public bool Update(DateTime now, long timestamp)
        {
            if (layout == null) return false;

            FillTarget(now);
            bool changed = false;

            for (int i = 0; i < digits.Length; i++)
            {
                FlipDigit d = digits[i];
                int wanted = target[i];

                if (d.Target != wanted)
                {
                    if (!settings.FlipEnabled)
                    {
                        d.Current = d.Previous = d.Target = wanted;
                        d.Animating = false;
                        d.Angle = 180f;
                    }
                    else
                    {
                        // If a flip is still running its target is what the viewer sees last.
                        d.Previous = d.Target;
                        d.Target = wanted;
                        d.StartTimestamp = timestamp;
                        d.DurationMs = FlipMotion.DurationMs(settings.AnimationSpeed);
                        d.Animating = true;
                        d.Angle = 0f;
                    }
                    MarkDirty(layout.DigitDirty[i]);
                    changed = true;
                }
                else if (d.Animating)
                {
                    double elapsedMs = (timestamp - d.StartTimestamp) / TicksPerMs;
                    float u = (float)(elapsedMs / d.DurationMs);
                    if (u >= 1f)
                    {
                        d.Animating = false;
                        d.Current = d.Target;
                        d.Angle = 180f;
                    }
                    else
                    {
                        d.Angle = FlipMotion.Angle(u);
                    }
                    MarkDirty(layout.DigitDirty[i]);
                    changed = true;
                }
            }

            if (RefreshInfo(now)) changed = true;
            return changed;
        }

        private bool RefreshInfo(DateTime now)
        {
            bool changed = false;

            if (settings.ShowDate)
            {
                if (infoStale || now.Date != infoDate)
                {
                    dateText = DateFormatter.Format(now, settings.UsePersianDate);
                    dateWidth = Measure(dateText, dateFont);
                    infoDate = now.Date;
                    MarkDirty(layout.DateBand);
                    changed = true;
                }
            }
            else if (dateText.Length != 0)
            {
                dateText = string.Empty;
                changed = true;
            }

            string ampm = settings.Use24Hour ? string.Empty : DateFormatter.AmPm(now);
            if (infoStale || ampm != ampmText)
            {
                ampmText = ampm;
                ampmWidth = Measure(ampm, ampmFont);
                MarkDirty(layout.AmPmBand);
                changed = true;
            }

            infoStale = false;
            return changed;
        }

        private float Measure(string text, Font font)
        {
            if (string.IsNullOrEmpty(text) || font == null) return 0f;
            return measureGraphics.MeasureString(text, font, 20000, centerFormat).Width;
        }

        private void MarkDirty(Rectangle r)
        {
            if (r.IsEmpty) return;
            r.Intersect(new Rectangle(Point.Empty, size));
            if (r.IsEmpty) return;
            dirty = Gfx.Union(dirty, r);
        }

        /// <summary>Returns (and clears) the region that must be repainted.</summary>
        public Rectangle TakeDirty()
        {
            Rectangle r = dirty;
            dirty = Rectangle.Empty;
            return r;
        }

        // ------------------------------------------------------------------ painting

        public void Paint(Graphics g, Rectangle clip)
        {
            clip.Intersect(new Rectangle(Point.Empty, size));
            if (clip.Width <= 0 || clip.Height <= 0) return;

            long started = Stopwatch.GetTimestamp();
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.CompositingMode = CompositingMode.SourceOver;
                background.Paint(g, clip);

                ClockLayout l = layout;
                CardSprites sp = sprites;
                if (l == null || sp == null) return;

                PaintInfo(g, l, clip);
                PaintColons(g, l, clip);
                PaintCards(g, l, sp, clip);

                if (dimActive)
                {
                    g.SmoothingMode = SmoothingMode.None;
                    g.FillRectangle(dimBrush, clip);
                }
            }
            finally
            {
                g.Restore(state);
                if (IsAnimating)
                    AdaptDetail((Stopwatch.GetTimestamp() - started) / TicksPerMs);
            }
        }

        /// <summary>
        /// Keeps animation smooth on slow machines: if frames take too long the flap is drawn
        /// with fewer slices and simpler shading, and detail returns when there is headroom.
        /// </summary>
        private void AdaptDetail(double milliseconds)
        {
            paintAverageMs = paintAverageMs * 0.8 + milliseconds * 0.2;
            double budget = 1000.0 / Math.Max(15, TargetFrameRate) * 0.7;
            if (paintAverageMs > budget) detail = Math.Max(0.3f, detail - 0.06f);
            else if (paintAverageMs < budget * 0.45) detail = Math.Min(1f, detail + 0.02f);
        }

        private void PaintInfo(Graphics g, ClockLayout l, Rectangle clip)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            if (settings.ShowDate && dateText.Length > 0 && l.DateBand.IntersectsWith(clip))
                PaintPillText(g, dateText, dateFont, l.DateBand, dateWidth, settings.UsePersianDate, l.Block);

            if (!settings.Use24Hour && ampmText.Length > 0 && l.AmPmBand.IntersectsWith(clip))
                PaintPillText(g, ampmText, ampmFont, l.AmPmBand, ampmWidth, false, l.Block);
        }

        private void PaintPillText(Graphics g, string text, Font font, Rectangle band, float textWidth,
            bool rightToLeft, Rectangle block)
        {
            float centerX = block.X + block.Width / 2f;
            RectangleF layoutRect = new RectangleF(centerX - band.Width / 2f, band.Y, band.Width, band.Height);
            StringFormat format = rightToLeft ? centerFormatRtl : centerFormat;

            if (pillBrush.Color.A > 3)
            {
                float padX = font.Size * 0.9f;
                float padY = band.Height * 0.16f;
                RectangleF pill = new RectangleF(centerX - textWidth / 2f - padX, band.Y + padY,
                    textWidth + padX * 2f, band.Height - padY * 2f);
                using (GraphicsPath path = Gfx.RoundedRect(pill, pill.Height / 2f))
                    g.FillPath(pillBrush, path);
            }

            RectangleF shadowRect = layoutRect;
            shadowRect.Offset(1f, 1f);
            g.DrawString(text, font, textShadowBrush, shadowRect, format);
            g.DrawString(text, font, textBrush, layoutRect, format);
        }

        private void PaintColons(Graphics g, ClockLayout l, Rectangle clip)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dot = l.DotSize;
            float glow = dot * 0.7f;
            for (int i = 0; i < l.Colons.Length; i++)
            {
                Rectangle cell = l.Colons[i];
                if (!cell.IntersectsWith(clip)) continue;

                float cx = cell.X + cell.Width / 2f;
                float y1 = cell.Y + cell.Height * 0.36f;
                float y2 = cell.Y + cell.Height * 0.62f;
                g.FillEllipse(colonGlowBrush, cx - dot / 2f - glow, y1 - dot / 2f - glow + 1f, dot + glow * 2f, dot + glow * 2f);
                g.FillEllipse(colonGlowBrush, cx - dot / 2f - glow, y2 - dot / 2f - glow + 1f, dot + glow * 2f, dot + glow * 2f);
                g.FillEllipse(colonBrush, cx - dot / 2f, y1 - dot / 2f, dot, dot);
                g.FillEllipse(colonBrush, cx - dot / 2f, y2 - dot / 2f, dot, dot);
            }
        }

        private void PaintCards(Graphics g, ClockLayout l, CardSprites sp, Rectangle clip)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // Pass 1: all drop shadows, so a neighbour's shadow never darkens a finished card.
            int m = sp.ShadowMargin;
            int offset = (int)Math.Round(l.CardHeight * 0.02f);
            for (int i = 0; i < l.Cards.Length; i++)
            {
                Rectangle c = l.Cards[i];
                Rectangle sr = new Rectangle(c.X - m, c.Y - m + offset, c.Width + m * 2, c.Height + m * 2);
                if (sr.IntersectsWith(clip))
                    g.DrawImage(sp.Shadow, sr, 0, 0, sp.Shadow.Width, sp.Shadow.Height, GraphicsUnit.Pixel);
            }

            // Pass 2: the cards themselves.
            for (int i = 0; i < l.Cards.Length; i++)
            {
                if (!l.DigitDirty[i].IntersectsWith(clip)) continue;
                FlipDigit d = digits[i];
                if (d.Animating)
                    DrawFlipping(g, sp, d, l.Cards[i]);
                else
                    DrawResting(g, sp, l.Cards[i], d.Current);
            }
        }

        private void DrawResting(Graphics g, CardSprites sp, Rectangle card, int value)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(sp.Faces[value], card, 0, 0, card.Width, card.Height, GraphicsUnit.Pixel);
            DrawSeam(g, card);
        }

        private void DrawSeam(Graphics g, Rectangle card)
        {
            int hh = card.Height / 2;
            int y = card.Y + hh;
            int thickness = Math.Max(2, (int)Math.Round(card.Height * 0.007f));
            thickness += thickness & 1;      // even, so the line sits on whole pixel rows

            g.SmoothingMode = SmoothingMode.None;
            seamDark.Width = thickness;
            g.DrawLine(seamDark, card.X + 1, y, card.Right - 1, y);
            g.DrawLine(seamLight, card.X + 2, y + thickness / 2 + 0.5f, card.Right - 2, y + thickness / 2 + 0.5f);

            // Hinge pin notches at both ends of the seam.
            float r = Math.Max(2f, card.Height * 0.016f);
            GraphicsState state = g.Save();
            g.SetClip(card, CombineMode.Intersect);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(notchBrush, card.X - r, y - r, r * 2f, r * 2f);
            g.FillEllipse(notchBrush, card.Right - r, y - r, r * 2f, r * 2f);
            g.Restore(state);
        }

        private void DrawAlpha(Graphics g, Bitmap sprite, Rectangle dest, float strength)
        {
            if (strength < 0.01f) return;
            alphaMatrix.Matrix33 = Gfx.Clamp01(strength);
            alphaAttributes.SetColorMatrix(alphaMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(sprite, dest, 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, alphaAttributes);
        }

        // ------------------------------------------------------------------ the flip

        private void DrawFlipping(Graphics g, CardSprites sp, FlipDigit d, Rectangle card)
        {
            float angle = d.Angle;
            if (angle <= 0.4f) { DrawResting(g, sp, card, d.Previous); return; }
            if (angle >= 179.6f) { DrawResting(g, sp, card, d.Target); return; }

            int x = card.X;
            int y = card.Y;
            int w = card.Width;
            int h = card.Height;
            int hh = h / 2;
            int cy = y + hh;

            float rad = (float)(angle * Math.PI / 180.0);
            float sin = (float)Math.Sin(rad);
            float cos = (float)Math.Cos(rad);

            // Static layers: the NEW upper half and the OLD lower half sit behind the moving leaf.
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(sp.Faces[d.Target], new Rectangle(x, y, w, hh), 0, 0, w, hh, GraphicsUnit.Pixel);
            g.DrawImage(sp.Faces[d.Previous], new Rectangle(x, cy, w, hh), 0, hh, w, hh, GraphicsUnit.Pixel);

            // Dynamic shadows: the leaf shades what is below it, and the revealed half brightens
            // as the leaf lifts away.
            float topShadow = angle < 90f ? 0.62f * (1f - angle / 90f) : 0f;
            float bottomShadow = 0.85f * sin;
            if (detail >= 0.35f)
            {
                DrawAlpha(g, sp.HingeTop, new Rectangle(x, y, w, hh), topShadow);
                DrawAlpha(g, sp.HingeBottom, new Rectangle(x, cy, w, hh), bottomShadow);
            }

            DrawFlap(g, sp, d, angle, sin, cos, x, cy, w, hh, h);
            DrawSeam(g, card);
        }

        private void DrawFlap(Graphics g, CardSprites sp, FlipDigit d, float angle, float sin, float cos,
            int x, int cy, int w, int hh, int h)
        {
            bool front = angle < 90f;
            Bitmap face = front ? sp.Faces[d.Previous] : sp.Faces[d.Target];
            if (Math.Abs(cos) < 0.0015f)
            {
                DrawFlapEdge(g, x, cy, w, hh, h, sin, cos);
                return;
            }

            float camera = h * CameraFactor;
            float cx = x + w / 2f;
            float shade = 0.42f * sin;
            bool shaded = shade > 0.004f && detail >= 0.45f;

            AnimationQuality quality = settings.AnimationQuality;
            int maxStrips = quality == AnimationQuality.Efficient ? 20 : (quality == AnimationQuality.Maximum ? 64 : 36);
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = quality == AnimationQuality.Maximum
                ? InterpolationMode.HighQualityBilinear : InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            float freeScale = camera / (camera - hh * sin);
            float visible = hh * Math.Abs(cos) * (1f + freeScale) * 0.5f;
            int n = (int)Math.Ceiling(Math.Max(visible, hh * 0.25f) / 2.5f);
            n = Gfx.Clamp((int)Math.Ceiling(Math.Min(n, maxStrips) * detail), 6, maxStrips);

            float d0 = 0f;
            float s0 = 1f;
            float y0 = cy;
            for (int i = 1; i <= n; i++)
            {
                float d1 = hh * (i / (float)n);
                float s1 = camera / (camera - d1 * sin);
                float y1 = cy - d1 * cos * s1;

                float destTop;
                float destBottom;
                float srcTop;
                float srcBottom;
                if (front)
                {
                    destTop = y1; destBottom = y0;
                    srcTop = hh - d1; srcBottom = hh - d0;
                }
                else
                {
                    destTop = y0; destBottom = y1;
                    srcTop = hh + d0; srcBottom = hh + d1;
                }

                if (destBottom - destTop > 0.15f)
                {
                    float half = w * 0.5f * (s0 + s1) * 0.5f;
                    quad[0] = new PointF(cx - half, destTop);
                    quad[1] = new PointF(cx + half, destTop);
                    quad[2] = new PointF(cx - half, destBottom);

                    // Overlap the source by half a row so neighbouring strips blend without seams.
                    float sTop = Math.Max(front ? 0f : hh, srcTop - 0.5f);
                    float sBottom = Math.Min(front ? hh : h, srcBottom + 0.5f);
                    if (sBottom - sTop < 0.5f)
                    {
                        d0 = d1; s0 = s1; y0 = y1;
                        continue;
                    }
                    RectangleF source = new RectangleF(0f, sTop, w, sBottom - sTop);

                    if (shaded)
                    {
                        float dMid = (d0 + d1) * 0.5f / hh;
                        float f = 1f - shade * (0.70f + 0.60f * dMid);
                        if (f < 0.25f) f = 0.25f;
                        flapMatrix.Matrix00 = f;
                        flapMatrix.Matrix11 = f;
                        flapMatrix.Matrix22 = f;
                        flapAttributes.SetColorMatrix(flapMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    }
                    else
                    {
                        flapAttributes.ClearColorMatrix(ColorAdjustType.Bitmap);
                    }

                    g.DrawImage(face, quad, source, GraphicsUnit.Pixel, flapAttributes);
                }

                d0 = d1;
                s0 = s1;
                y0 = y1;
            }

            DrawFlapEdge(g, x, cy, w, hh, h, sin, cos);
        }

        /// <summary>Highlight on the leaf's free edge plus a soft outline that hides stair-stepping.</summary>
        private void DrawFlapEdge(Graphics g, int x, int cy, int w, int hh, int h, float sin, float cos)
        {
            float camera = h * CameraFactor;
            float cx = x + w / 2f;
            float scale = camera / (camera - hh * sin);
            float yEdge = cy - hh * cos * scale;
            float halfEdge = w * 0.5f * scale;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            int alpha = (int)(70f + 150f * sin * sin);

            outlinePen.Color = Color.FromArgb((int)(60f + 60f * sin), 0, 0, 0);
            outlinePen.Width = 1.2f;
            g.DrawLine(outlinePen, x, cy, cx - halfEdge, yEdge);
            g.DrawLine(outlinePen, x + w, cy, cx + halfEdge, yEdge);

            Color edge = edgePen.Color;
            edgePen.Color = Color.FromArgb(Gfx.Clamp(alpha, 0, 255), edge);
            edgePen.Width = Math.Max(1f, h * 0.007f * scale);
            g.DrawLine(edgePen, cx - halfEdge, yEdge, cx + halfEdge, yEdge);
            edgePen.Color = Color.FromArgb(255, edge);
        }

        // ------------------------------------------------------------------ cleanup

        private void DisposeSprites()
        {
            CardSprites old = sprites;
            sprites = null;
            if (old != null) old.Dispose();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            DisposeSprites();
            background.Dispose();
            if (dateFont != null) dateFont.Dispose();
            if (ampmFont != null) ampmFont.Dispose();
            centerFormat.Dispose();
            centerFormatRtl.Dispose();
            textBrush.Dispose();
            textShadowBrush.Dispose();
            pillBrush.Dispose();
            colonBrush.Dispose();
            colonGlowBrush.Dispose();
            dimBrush.Dispose();
            notchBrush.Dispose();
            seamDark.Dispose();
            seamLight.Dispose();
            edgePen.Dispose();
            outlinePen.Dispose();
            flapAttributes.Dispose();
            alphaAttributes.Dispose();
            measureGraphics.Dispose();
            measureBitmap.Dispose();
        }
    }
}
