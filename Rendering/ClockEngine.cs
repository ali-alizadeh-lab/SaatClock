using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Drives a <see cref="ClockRenderer"/>: a cheap once-per-second wake-up while nothing moves
    /// (zero repaints, zero CPU), and the high-resolution frame loop only while a digit flips.
    /// </summary>
    internal sealed class ClockEngine : IDisposable
    {
        private readonly ClockRenderer renderer;
        private readonly Action<Rectangle> invalidate;
        private readonly Timer idleTimer = new Timer();
        private readonly FrameScheduler scheduler = new FrameScheduler();
        private bool suspended = true;
        private bool disposed;

        public ClockEngine(ClockRenderer renderer, Action<Rectangle> invalidate)
        {
            this.renderer = renderer;
            this.invalidate = invalidate;
            idleTimer.Tick += OnTick;
            scheduler.Frame += OnTick;
        }

        public void Start()
        {
            suspended = false;
            Pump();
        }

        /// <summary>Stops all timers (for example while the window is minimised).</summary>
        public void Suspend()
        {
            suspended = true;
            idleTimer.Stop();
            scheduler.Stop();
        }

        public void Resume()
        {
            if (!suspended || disposed) return;
            Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            Pump();
        }

        /// <summary>Runs one update step now and re-arms the right timer.</summary>
        public void Pump()
        {
            if (suspended || disposed) return;

            DateTime now = DateTime.Now;
            renderer.Update(now, Stopwatch.GetTimestamp());
            Rectangle dirty = renderer.TakeDirty();
            if (!dirty.IsEmpty) invalidate(dirty);

            if (renderer.IsAnimating)
            {
                idleTimer.Stop();
                scheduler.Start(renderer.TargetFrameRate);
            }
            else
            {
                scheduler.Stop();
                int wait = 1000 - now.Millisecond + 4;
                idleTimer.Interval = Gfx.Clamp(wait, 10, 1000);
                idleTimer.Start();
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            idleTimer.Stop();
            idleTimer.Dispose();
            scheduler.Dispose();
        }
    }
}
