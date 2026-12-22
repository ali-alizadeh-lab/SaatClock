using System;
using System.Drawing;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// The tiny preview (/p) inside the "Screen Saver Settings" dialog. The form becomes a child
    /// window of the HWND Windows passes in and follows its size.
    /// </summary>
    internal sealed class PreviewHostForm : Form
    {
        private readonly IntPtr parentHandle;
        private readonly System.Windows.Forms.Timer resizeTimer = new System.Windows.Forms.Timer();
        private readonly LoadedBackground background;

        public PreviewHostForm(IntPtr parentHandle, ClockSettings settings)
        {
            this.parentHandle = parentHandle;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            ShowIcon = false;
            TopMost = false;
            BackColor = Color.Black;

            NativeMethods.RECT rect;
            if (NativeMethods.GetClientRect(parentHandle, out rect))
                Bounds = new Rectangle(0, 0, Math.Max(1, rect.Right - rect.Left), Math.Max(1, rect.Bottom - rect.Top));

            // The preview is a few dozen pixels wide: keep it cheap and never load huge images.
            ClockSettings s = settings.Clone();
            s.AnimationQuality = AnimationQuality.Efficient;
            if (s.BackgroundType == BackgroundKind.Image)
                background = ImageLoader.Load(s.BackgroundImagePath, 640);

            Controls.Add(new ClockDisplayControl(s, background) { Dock = DockStyle.Fill });

            Shown += OnFirstShown;
            resizeTimer.Interval = 400;
            resizeTimer.Tick += OnResizeTimer;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Re-parent as early as possible so the form never appears as a stray top-level window.
            if (NativeMethods.IsWindowHandleValid(parentHandle))
            {
                NativeMethods.SetParent(Handle, parentHandle);
                NativeMethods.SetChildWindowStyle(Handle);
            }
        }

        private void OnFirstShown(object sender, EventArgs e)
        {
            if (!NativeMethods.IsWindowHandleValid(parentHandle))
            {
                Close();
                return;
            }

            NativeMethods.SetParent(Handle, parentHandle);
            NativeMethods.SetChildWindowStyle(Handle);
            NativeMethods.FitChildToParent(Handle, parentHandle);
            resizeTimer.Start();
        }

        private void OnResizeTimer(object sender, EventArgs e)
        {
            if (!NativeMethods.IsWindowHandleValid(parentHandle))
            {
                Close();
                return;
            }
            NativeMethods.FitChildToParent(Handle, parentHandle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_DPICHANGED)
            {
                m.Result = IntPtr.Zero;      // the parent decides our size, never DPI scaling
                return;
            }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                resizeTimer.Stop();
                resizeTimer.Dispose();
                if (background != null) background.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
