using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SaatClock
{
    /// <summary>
    /// The picture behind the clock. For image backgrounds the scaled, brightness-adjusted and
    /// darkened result is baked once into a screen-sized bitmap, so painting a frame is a plain
    /// blit of the dirty region instead of re-scaling a photo 60 times per second.
    /// </summary>
    internal sealed class BackgroundLayer : IDisposable
    {
        private readonly SolidBrush fillBrush = new SolidBrush(Color.Black);
        private Bitmap cache;

        /// <summary>Average brightness (0..1) of what is behind the clock.</summary>
        public float Luminance { get; private set; }

        /// <summary>Why the configured image is not shown (None when everything is fine).</summary>
        public ImageLoadError ImageError { get; private set; }

        public bool HasImage
        {
            get { return cache != null; }
        }

        public void Build(Size size, ClockSettings settings, LoadedBackground image)
        {
            DisposeCache();
            ImageError = ImageLoadError.None;

            Color baseColor = settings.BackgroundType == BackgroundKind.Default
                ? Color.Black : settings.BackgroundColor;
            fillBrush.Color = baseColor;
            Luminance = Gfx.Luminance(baseColor);

            if (settings.BackgroundType != BackgroundKind.Image) return;

            if (image == null)
            {
                ImageError = ImageLoadError.NoPath;
                return;
            }
            if (!image.IsValid)
            {
                ImageError = image.Error == ImageLoadError.None ? ImageLoadError.Failed : image.Error;
                return;
            }
            if (size.Width <= 0 || size.Height <= 0) return;

            Bitmap bitmap = null;
            try
            {
                bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                bitmap.SetResolution(96f, 96f);
                Render(bitmap, settings, image.Image, baseColor);
                cache = bitmap;
                bitmap = null;
                Luminance = MeasureLuminance(cache);
            }
            catch (OutOfMemoryException)
            {
                ImageError = ImageLoadError.TooLarge;
            }
            finally
            {
                if (bitmap != null) bitmap.Dispose();
            }
        }

        private static void Render(Bitmap target, ClockSettings s, Bitmap source, Color baseColor)
        {
            int width = target.Width;
            int height = target.Height;

            using (Graphics g = Graphics.FromImage(target))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                g.Clear(baseColor);
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                float b = s.BackgroundBrightness / 100f;
                ColorMatrix matrix = new ColorMatrix(new float[][]
                {
                    new float[] { b, 0, 0, 0, 0 },
                    new float[] { 0, b, 0, 0, 0 },
                    new float[] { 0, 0, b, 0, 0 },
                    new float[] { 0, 0, 0, 1, 0 },
                    new float[] { 0, 0, 0, 0, 1 }
                });
                attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                int iw = source.Width;
                int ih = source.Height;

                if (s.BackgroundFit == BackgroundFit.Tile)
                {
                    using (TextureBrush tile = new TextureBrush(source, new Rectangle(0, 0, iw, ih), attributes))
                    {
                        tile.WrapMode = WrapMode.Tile;
                        g.FillRectangle(tile, 0, 0, width, height);
                    }
                }
                else
                {
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    Rectangle dest = ComputeDestination(s.BackgroundFit, width, height, iw, ih);
                    g.DrawImage(source, dest, 0, 0, iw, ih, GraphicsUnit.Pixel, attributes);
                }

                if (s.OverlayEnabled && s.OverlayOpacity > 0)
                {
                    using (SolidBrush overlay = new SolidBrush(
                        Color.FromArgb((int)Math.Round(s.OverlayOpacity * 2.55), 0, 0, 0)))
                    {
                        g.CompositingMode = CompositingMode.SourceOver;
                        g.FillRectangle(overlay, 0, 0, width, height);
                    }
                }
            }
        }

        internal static Rectangle ComputeDestination(BackgroundFit fit, int sw, int sh, int iw, int ih)
        {
            switch (fit)
            {
                case BackgroundFit.Stretch:
                    return new Rectangle(0, 0, sw, sh);

                case BackgroundFit.Center:
                    return new Rectangle((sw - iw) / 2, (sh - ih) / 2, iw, ih);

                case BackgroundFit.Fit:
                case BackgroundFit.Fill:
                default:
                {
                    double scaleX = (double)sw / iw;
                    double scaleY = (double)sh / ih;
                    double scale = fit == BackgroundFit.Fit ? Math.Min(scaleX, scaleY) : Math.Max(scaleX, scaleY);
                    int w = Math.Max(1, (int)Math.Round(iw * scale));
                    int h = Math.Max(1, (int)Math.Round(ih * scale));
                    return new Rectangle((sw - w) / 2, (sh - h) / 2, w, h);
                }
            }
        }

        private static float MeasureLuminance(Bitmap bitmap)
        {
            const int N = 16;
            using (Bitmap small = new Bitmap(N, N, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(bitmap, new Rectangle(0, 0, N, N), 0, 0, bitmap.Width, bitmap.Height,
                        GraphicsUnit.Pixel);
                }

                float sum = 0f;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                        sum += Gfx.Luminance(small.GetPixel(x, y));
                return sum / (N * N);
            }
        }

        public void Paint(Graphics g, Rectangle clip)
        {
            if (clip.Width <= 0 || clip.Height <= 0) return;

            if (cache != null)
            {
                CompositingMode previous = g.CompositingMode;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(cache, clip, clip.X, clip.Y, clip.Width, clip.Height, GraphicsUnit.Pixel);
                g.CompositingMode = previous;
            }
            else
            {
                g.FillRectangle(fillBrush, clip);
            }
        }

        private void DisposeCache()
        {
            Bitmap old = cache;
            cache = null;
            if (old != null) old.Dispose();
        }

        public void Dispose()
        {
            DisposeCache();
            fillBrush.Dispose();
        }
    }
}
