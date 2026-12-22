using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SaatClock
{
    internal enum GlassMode
    {
        /// <summary>Real, live acrylic blur from the Windows compositor (Windows 10 1803+).</summary>
        DwmAcrylic,
        /// <summary>Own frosted glass: a blurred snapshot of the desktop painted behind the UI.</summary>
        Frosted,
        /// <summary>Opaque dark gradient; used when transparency is unavailable or disabled.</summary>
        Solid
    }

    /// <summary>
    /// Provides what is behind the translucent UI. Three tiers, chosen automatically and in this
    /// order: DWM acrylic -> frosted desktop snapshot -> solid gradient. Each tier is a complete
    /// fallback for the previous one, so a missing effect never leaves a broken window.
    /// </summary>
    internal sealed class GlassBackdrop : IDisposable
    {
        private const int SnapshotDivisor = 8;
        private static readonly Color Tint = Color.FromArgb(172, 18, 20, 28);

        private Bitmap blurred;
        private Rectangle virtualScreen;
        private Bitmap noise;
        private TextureBrush noiseBrush;
        private bool moving;

        public GlassMode Mode { get; private set; }

        public GlassBackdrop(GlassPreference preference)
        {
            Mode = Choose(preference);
        }

        public string DisplayNameKey
        {
            get
            {
                switch (Mode)
                {
                    case GlassMode.DwmAcrylic: return "about.effect.dwm";
                    case GlassMode.Frosted: return "about.effect.frosted";
                    default: return "about.effect.solid";
                }
            }
        }

        private static GlassMode Choose(GlassPreference preference)
        {
            if (preference == GlassPreference.Solid || SystemInformation.HighContrast) return GlassMode.Solid;
            if (preference == GlassPreference.Frosted) return GlassMode.Frosted;

            bool dwm = NativeMethods.GetWindowsBuild() >= 17134 && NativeMethods.IsCompositionEnabled();
            return dwm ? GlassMode.DwmAcrylic : GlassMode.Frosted;
        }

        // ------------------------------------------------------------------ window integration

        /// <summary>Applies the DWM side of the effect once the window handle exists.</summary>
        public void Attach(IntPtr handle)
        {
            int build = NativeMethods.GetWindowsBuild();

            // Dark title/frame and soft shadow on Windows 10/11.
            NativeMethods.SetDwmInt(handle, 20, 1);          // DWMWA_USE_IMMERSIVE_DARK_MODE
            NativeMethods.SetDwmInt(handle, 19, 1);          // same switch on early Windows 10 builds
            NativeMethods.ExtendFrame(handle, 1, 1, 1, 1);   // gives borderless windows a DWM shadow
            if (build >= 22000)
                NativeMethods.SetDwmInt(handle, 33, 2);      // DWMWA_WINDOW_CORNER_PREFERENCE = round

            if (Mode == GlassMode.DwmAcrylic)
            {
                bool ok = NativeMethods.SetAccent(handle, 4, TintAbgr());       // acrylic blur-behind
                if (!ok) ok = NativeMethods.SetAccent(handle, 3, TintAbgr());   // plain blur-behind
                if (!ok)
                {
                    // Clear any partially applied DWM state, then prepare the promised local
                    // frosted-glass fallback before the first paint. If desktop capture is
                    // unavailable (for example, on a secure desktop), CaptureDesktop switches
                    // the mode to the solid fallback.
                    NativeMethods.SetAccent(handle, 0, TintAbgr());
                    Mode = GlassMode.Frosted;
                    CaptureDesktop();
                    if (blurred == null) Mode = GlassMode.Solid;
                }
            }
        }

        private static uint TintAbgr()
        {
            return ((uint)Tint.A << 24) | ((uint)Tint.B << 16) | ((uint)Tint.G << 8) | Tint.R;
        }

        /// <summary>Acrylic makes window dragging stutter on some Windows 10 builds; use flat blur while moving.</summary>
        public void SetMoving(IntPtr handle, bool isMoving)
        {
            if (Mode != GlassMode.DwmAcrylic || moving == isMoving) return;
            if (NativeMethods.GetWindowsBuild() >= 22000) return;
            moving = isMoving;
            NativeMethods.SetAccent(handle, isMoving ? 3 : 4, TintAbgr());
        }

        // ------------------------------------------------------------------ frosted snapshot

        /// <summary>Takes the desktop snapshot. Call before the window is shown.</summary>
        public void CaptureDesktop()
        {
            if (Mode == GlassMode.Solid) return;
            Bitmap small = null;
            try
            {
                Rectangle vs = SystemInformation.VirtualScreen;
                int w = Math.Max(2, vs.Width / SnapshotDivisor);
                int h = Math.Max(2, vs.Height / SnapshotDivisor);
                small = new Bitmap(w, h, PixelFormat.Format32bppArgb);

                using (Graphics sg = Graphics.FromImage(small))
                {
                    sg.Clear(Color.FromArgb(255, 18, 20, 28));
                    sg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    foreach (Screen screen in Screen.AllScreens)
                    {
                        Rectangle b = screen.Bounds;
                        using (Bitmap shot = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g = Graphics.FromImage(shot))
                                g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                            sg.DrawImage(shot,
                                new Rectangle((b.X - vs.X) / SnapshotDivisor, (b.Y - vs.Y) / SnapshotDivisor,
                                    Math.Max(1, b.Width / SnapshotDivisor), Math.Max(1, b.Height / SnapshotDivisor)),
                                0, 0, shot.Width, shot.Height, GraphicsUnit.Pixel);
                        }
                    }
                }

                BoxBlur(small, 3, 3);
                blurred = small;
                small = null;
                virtualScreen = vs;
                BuildNoise();
            }
            catch (Exception)
            {
                // Capture can fail (remote sessions, secure desktop): fall back to the solid tier.
                if (blurred != null) { blurred.Dispose(); blurred = null; }
                if (Mode == GlassMode.Frosted) Mode = GlassMode.Solid;
            }
            finally
            {
                if (small != null) small.Dispose();
            }
        }

        private void BuildNoise()
        {
            Bitmap bitmap = null;
            TextureBrush brush = null;
            try
            {
                bitmap = new Bitmap(96, 96, PixelFormat.Format32bppArgb);
                Random random = new Random(1337);
                for (int y = 0; y < bitmap.Height; y++)
                    for (int x = 0; x < bitmap.Width; x++)
                        bitmap.SetPixel(x, y, Color.FromArgb(random.Next(0, 13), 255, 255, 255));

                brush = new TextureBrush(bitmap, WrapMode.Tile);
                noise = bitmap;
                noiseBrush = brush;
                bitmap = null;
                brush = null;
            }
            finally
            {
                if (brush != null) brush.Dispose();
                if (bitmap != null) bitmap.Dispose();
            }
        }

        /// <summary>
        /// Paints the area behind the UI. <paramref name="windowOrigin"/> is the window's position
        /// in screen pixels, so the blurred snapshot lines up with what is really behind it.
        /// </summary>
        public void PaintBase(Graphics g, Rectangle clip, Point windowOrigin, Size windowSize)
        {
            g.CompositingMode = CompositingMode.SourceCopy;

            if (Mode == GlassMode.Frosted && blurred != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float sx = (windowOrigin.X + clip.X - virtualScreen.X) / (float)SnapshotDivisor;
                float sy = (windowOrigin.Y + clip.Y - virtualScreen.Y) / (float)SnapshotDivisor;
                float sw = clip.Width / (float)SnapshotDivisor;
                float sh = clip.Height / (float)SnapshotDivisor;
                using (SolidBrush under = new SolidBrush(Color.FromArgb(255, 18, 20, 28)))
                    g.FillRectangle(under, clip);
                using (System.Drawing.Imaging.ImageAttributes edge = new System.Drawing.Imaging.ImageAttributes())
                {
                    edge.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(blurred, clip, sx, sy, sw, sh, GraphicsUnit.Pixel, edge);
                }

                g.CompositingMode = CompositingMode.SourceOver;
                using (SolidBrush tint = new SolidBrush(Tint))
                    g.FillRectangle(tint, clip);
                if (noiseBrush != null) g.FillRectangle(noiseBrush, clip);
            }
            else
            {
                using (LinearGradientBrush solid = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(1, windowSize.Width), Math.Max(1, windowSize.Height)),
                    Color.FromArgb(255, 36, 44, 62), Color.FromArgb(255, 17, 16, 30), 55f))
                    g.FillRectangle(solid, clip);
            }
            g.CompositingMode = CompositingMode.SourceOver;
        }

        // ------------------------------------------------------------------ blur

        internal static void BoxBlur(Bitmap bitmap, int radius, int passes)
        {
            int w = bitmap.Width;
            int h = bitmap.Height;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                byte[] a = new byte[stride * h];
                byte[] b = new byte[stride * h];
                Marshal.Copy(data.Scan0, a, 0, a.Length);
                for (int i = 0; i < passes; i++)
                {
                    BlurPass(a, b, w, h, stride, radius, true);
                    BlurPass(b, a, w, h, stride, radius, false);
                }
                Marshal.Copy(a, 0, data.Scan0, a.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        private static void BlurPass(byte[] src, byte[] dst, int w, int h, int stride, int radius, bool horizontal)
        {
            int lines = horizontal ? h : w;
            int length = horizontal ? w : h;
            int step = horizontal ? 4 : stride;
            int lineStep = horizontal ? stride : 4;
            int window = radius * 2 + 1;

            for (int line = 0; line < lines; line++)
            {
                int baseIndex = line * lineStep;
                for (int channel = 0; channel < 3; channel++)
                {
                    int sum = 0;
                    for (int k = -radius; k <= radius; k++)
                        sum += src[baseIndex + Gfx.Clamp(k, 0, length - 1) * step + channel];

                    for (int i = 0; i < length; i++)
                    {
                        dst[baseIndex + i * step + channel] = (byte)(sum / window);
                        sum += src[baseIndex + Gfx.Clamp(i + radius + 1, 0, length - 1) * step + channel];
                        sum -= src[baseIndex + Gfx.Clamp(i - radius, 0, length - 1) * step + channel];
                    }
                }
                for (int i = 0; i < length; i++)
                    dst[baseIndex + i * step + 3] = 255;
            }
        }

        public void Dispose()
        {
            if (noiseBrush != null) { noiseBrush.Dispose(); noiseBrush = null; }
            if (noise != null) { noise.Dispose(); noise = null; }
            if (blurred != null) { blurred.Dispose(); blurred = null; }
        }
    }
}
