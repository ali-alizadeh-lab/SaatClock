using System;
using System.Drawing;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Full-surface control that hosts the clock for the screensaver and the Windows preview
    /// pane. All real work happens in <see cref="ClockRenderer"/> and <see cref="ClockEngine"/>.
    /// </summary>
    internal sealed class ClockDisplayControl : Control
    {
        private readonly ClockRenderer renderer = new ClockRenderer();
        private readonly ClockEngine engine;
        private readonly ClockSettings settings;
        private readonly LoadedBackground background;      // owned by the caller
        private Size configuredSize;

        public ClockDisplayControl(ClockSettings settings, LoadedBackground background)
        {
            this.settings = settings.Clone();
            this.background = background;

            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.Opaque |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;
            TabStop = false;

            engine = new ClockEngine(renderer, delegate(Rectangle r) { Invalidate(r); });
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ConfigureIfNeeded();
            engine.Start();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && IsHandleCreated)
            {
                // Make sure the very first frame is a complete one, whatever order the
                // handle, layout and visibility events arrived in.
                ConfigureIfNeeded();
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated)
            {
                ConfigureIfNeeded();
                engine.Pump();
            }
        }

        private void ConfigureIfNeeded()
        {
            Size size = ClientSize;
            if (size.Width <= 0 || size.Height <= 0 || size == configuredSize) return;

            try
            {
                renderer.Configure(size, settings, background);
                configuredSize = size;
            }
            catch (Exception)
            {
                // Out of memory or a broken font stack: keep showing the plain background
                // instead of crashing the screensaver.
                configuredSize = size;
            }
            Invalidate();
        }

        /// <summary>Repaints the whole surface immediately (used once the window is really visible).</summary>
        public void RepaintAll()
        {
            if (!IsHandleCreated) return;
            ConfigureIfNeeded();
            engine.Pump();
            Invalidate();
            Update();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Everything is painted in OnPaint; skipping this removes any flicker.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (renderer.IsConfigured)
            {
                renderer.Paint(e.Graphics, e.ClipRectangle);
            }
            else
            {
                e.Graphics.Clear(Color.Black);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                engine.Dispose();
                renderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
