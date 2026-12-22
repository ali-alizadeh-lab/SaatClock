using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// One full-screen window of the screensaver: either a clock window or a plain black cover.
    /// It ends the screensaver on keyboard, mouse buttons, wheel or real mouse movement.
    /// </summary>
    internal sealed class ScreenSaverForm : Form
    {
        private readonly Rectangle screenBounds;
        private readonly System.Windows.Forms.Timer inputTimer = new System.Windows.Forms.Timer();
        private readonly ClockDisplayControl display;
        private readonly int wakeThreshold;
        private Point initialMousePosition;
        private long shownAt;
        private bool exitRaised;

        public event EventHandler ExitRequested;

        /// <param name="background">Decoded background (borrowed), or null.</param>
        /// <param name="showClock">False creates a black cover for a monitor that has no clock.</param>
        public ScreenSaverForm(Screen screen, ClockSettings settings, LoadedBackground background, bool showClock)
        {
            screenBounds = screen.Bounds;
            wakeThreshold = settings.WakeThresholdPixels;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds;
            ShowInTaskbar = false;
            ShowIcon = false;
            TopMost = !Debugger.IsAttached;      // a topmost window would make debugging impossible
            KeyPreview = true;
            BackColor = Color.Black;
            Text = "SaatClock";

            if (showClock)
            {
                display = new ClockDisplayControl(settings, background);
                display.Dock = DockStyle.Fill;
                display.MouseDown += AnyInput;
                display.MouseWheel += AnyInput;
                Controls.Add(display);
            }

            KeyDown += AnyInput;
            MouseDown += AnyInput;
            MouseWheel += AnyInput;
            Shown += OnFirstShown;

            inputTimer.Interval = 100;
            inputTimer.Tick += OnInputTimer;
        }

        private void OnFirstShown(object sender, EventArgs e)
        {
            // With per-monitor DPI awareness a window can be nudged while it is created; pin it.
            Bounds = screenBounds;
            initialMousePosition = Cursor.Position;
            shownAt = Stopwatch.GetTimestamp();
            inputTimer.Start();
            Activate();
            if (display != null) display.RepaintAll();
        }

        private void OnInputTimer(object sender, EventArgs e)
        {
            // Ignore the short burst of movement while the windows appear.
            double elapsed = (Stopwatch.GetTimestamp() - shownAt) / (double)Stopwatch.Frequency;
            if (elapsed < 0.6) return;

            Point now = Cursor.Position;
            if (Math.Abs(now.X - initialMousePosition.X) > wakeThreshold ||
                Math.Abs(now.Y - initialMousePosition.Y) > wakeThreshold)
                RaiseExitRequested();
        }

        private void AnyInput(object sender, EventArgs e)
        {
            RaiseExitRequested();
        }

        private void RaiseExitRequested()
        {
            if (exitRaised) return;
            exitRaised = true;
            EventHandler handler = ExitRequested;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_DPICHANGED)
            {
                // Never let a DPI change resize a screensaver window; it must cover its monitor exactly.
                NativeMethods.SetBounds(Handle, screenBounds.X, screenBounds.Y, screenBounds.Width, screenBounds.Height);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ShowWithoutActivation
        {
            get { return false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inputTimer.Stop();
                inputTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
