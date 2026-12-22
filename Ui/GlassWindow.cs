using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Borderless top-level window that hosts a <see cref="UiScene"/> on a translucent glass
    /// surface. The scene is rendered into a premultiplied-alpha DIB; depending on the
    /// <see cref="GlassMode"/> that bitmap is either handed to the compositor directly (real
    /// acrylic) or composited over a frosted / solid backdrop first. Only dirty rectangles are
    /// re-rendered and copied, so hover animations and the live preview stay cheap.
    /// </summary>
    internal abstract class GlassWindow : Form
    {
        private readonly UiScene scene;
        private readonly UiCanvas canvas = new UiCanvas();
        private readonly System.Windows.Forms.Timer animationTimer = new System.Windows.Forms.Timer();
        protected readonly GlassBackdrop Backdrop;

        private DibSurface uiSurface;
        private DibSurface frameSurface;
        private Rectangle uiDirty;
        private float scale = 1f;
        private long lastAnimationTick;

        protected GlassWindow(UiScene scene, GlassPreference preference)
        {
            this.scene = scene;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = true;
            MinimizeBox = true;
            MaximizeBox = false;
            KeyPreview = false;
            BackColor = Color.Black;
            DoubleBuffered = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, false);

            Backdrop = new GlassBackdrop(preference);
            if (Backdrop.Mode == GlassMode.Frosted) Backdrop.CaptureDesktop();

            scale = ComputeInitialScale();
            ClientSize = DeviceSize(scale);

            scene.InvalidateRequested = delegate(Rectangle r) { InvalidateUi(scene.ToScreenRect(r)); };
            scene.AnimationRequested = StartAnimation;
            animationTimer.Interval = 15;
            animationTimer.Tick += OnAnimationTick;
        }

        protected float UiScale { get { return scale; } }

        protected UiScene Scene { get { return scene; } }

        private Size DeviceSize(float s)
        {
            return new Size((int)Math.Round(scene.LogicalSize.Width * s), (int)Math.Round(scene.LogicalSize.Height * s));
        }

        // ------------------------------------------------------------------ DPI and size

        private float ComputeInitialScale()
        {
            float dpi = 96f;
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX;
            }
            catch (Exception) { }
            return FitToScreen(dpi / 96f, Screen.FromPoint(Cursor.Position));
        }

        /// <summary>Never let the window be larger than the working area of its screen.</summary>
        private float FitToScreen(float dpiScale, Screen screen)
        {
            Rectangle area = screen.WorkingArea;
            float fitW = area.Width * 0.97f / scene.LogicalSize.Width;
            float fitH = area.Height * 0.97f / scene.LogicalSize.Height;
            return Math.Max(0.5f, Math.Min(dpiScale, Math.Min(fitW, fitH)));
        }

        private void ApplyScale(float newScale)
        {
            scale = newScale;
            scene.SetScale(newScale);
            EnsureSurfaces();
            ApplyWindowShape();
            uiDirty = ClientRectangle;
            Invalidate();
        }

        private void EnsureSurfaces()
        {
            Size size = ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            if (uiSurface != null && uiSurface.Width == size.Width && uiSurface.Height == size.Height) return;

            if (uiSurface != null) uiSurface.Dispose();
            if (frameSurface != null) frameSurface.Dispose();
            uiSurface = new DibSurface(size.Width, size.Height);
            frameSurface = new DibSurface(size.Width, size.Height);
            uiDirty = new Rectangle(Point.Empty, size);
        }

        /// <summary>Windows 11 rounds borderless windows itself; on Windows 10 clip with a region.</summary>
        private void ApplyWindowShape()
        {
            if (!IsHandleCreated) return;
            if (NativeMethods.GetWindowsBuild() >= 22000) return;
            int radius = (int)Math.Round(SettingsScene.WindowRadius * 2 * scale);
            IntPtr region = NativeMethods.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, radius, radius);
            NativeMethods.SetWindowRgn(Handle, region, true);   // the system takes ownership of the region
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00020000;    // WS_MINIMIZEBOX: allows taskbar minimise / restore
                cp.Style |= 0x00080000;    // WS_SYSMENU
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Backdrop.Attach(Handle);
            EnsureSurfaces();
            ApplyWindowShape();
            scene.SetScale(scale);
            OnGlassReady();
        }

        /// <summary>Called once the window exists and the final glass mode is known.</summary>
        protected virtual void OnGlassReady() { }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            scene.StartPreview();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (WindowState == FormWindowState.Minimized)
            {
                scene.SuspendPreview();
                return;
            }
            EnsureSurfaces();
            ApplyWindowShape();
            scene.ResumePreview();
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            // The frosted snapshot is positioned relative to the window, so it must be re-laid.
            if (Backdrop.Mode != GlassMode.DwmAcrylic && IsHandleCreated) Invalidate();
        }

        // ------------------------------------------------------------------ painting

        private void InvalidateUi(Rectangle logical)
        {
            Rectangle device = Rectangle.FromLTRB(
                (int)Math.Floor(logical.X * scale) - 1, (int)Math.Floor(logical.Y * scale) - 1,
                (int)Math.Ceiling(logical.Right * scale) + 1, (int)Math.Ceiling(logical.Bottom * scale) + 1);
            device.Intersect(ClientRectangle);
            if (device.Width <= 0 || device.Height <= 0) return;

            uiDirty = Gfx.Union(uiDirty, device);
            if (IsHandleCreated) Invalidate(device);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureSurfaces();
            if (uiSurface == null) return;

            Rectangle client = new Rectangle(Point.Empty, uiSurface.Bitmap.Size);
            Rectangle clip = Rectangle.Intersect(e.ClipRectangle, client);
            Rectangle render = Rectangle.Intersect(uiDirty, client);
            uiDirty = Rectangle.Empty;

            if (!render.IsEmpty) RenderUi(render);

            Rectangle present = Gfx.Union(clip, render);
            present.Intersect(client);
            if (present.IsEmpty) return;

            DibSurface source = uiSurface;
            if (Backdrop.Mode != GlassMode.DwmAcrylic)
            {
                Compose(present);
                source = frameSurface;
            }

            IntPtr hdc = e.Graphics.GetHdc();
            try
            {
                source.BlitTo(hdc, present);
            }
            finally
            {
                e.Graphics.ReleaseHdc(hdc);
            }
        }

        private void RenderUi(Rectangle device)
        {
            using (Graphics g = Graphics.FromImage(uiSurface.Bitmap))
            {
                g.SetClip(device);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceOver;
                g.ScaleTransform(scale, scale);

                canvas.G = g;
                canvas.Scale = scale;
                canvas.Clip = Rectangle.FromLTRB(
                    (int)Math.Floor(device.X / scale) - 1, (int)Math.Floor(device.Y / scale) - 1,
                    (int)Math.Ceiling(device.Right / scale) + 1, (int)Math.Ceiling(device.Bottom / scale) + 1);
                scene.Render(canvas);
                canvas.G = null;
            }
        }

        private void Compose(Rectangle area)
        {
            using (Graphics g = Graphics.FromImage(frameSurface.Bitmap))
            {
                g.SetClip(area);
                Backdrop.PaintBase(g, area, Location, frameSurface.Bitmap.Size);
                g.CompositingMode = CompositingMode.SourceOver;
                g.DrawImage(uiSurface.Bitmap, area, area.X, area.Y, area.Width, area.Height, GraphicsUnit.Pixel);
            }
        }

        // ------------------------------------------------------------------ animation

        private void StartAnimation()
        {
            if (animationTimer.Enabled) return;
            lastAnimationTick = Stopwatch.GetTimestamp();
            animationTimer.Start();
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            float dt = (float)((now - lastAnimationTick) / (double)Stopwatch.Frequency);
            lastAnimationTick = now;
            dt = Gfx.Clamp(dt, 0.001f, 0.05f);
            if (!scene.Animate(dt)) animationTimer.Stop();
        }

        // ------------------------------------------------------------------ input

        private Point ToLogical(Point device)
        {
            return new Point((int)Math.Floor(device.X / scale), (int)Math.Floor(device.Y / scale));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point p = ToLogical(e.Location);
            scene.MouseMove(p);
            Cursor = scene.WidgetAtWindowPoint(p) != null ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            scene.MouseLeave();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) scene.MouseDown(ToLogical(e.Location));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) scene.MouseUp(ToLogical(e.Location));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            scene.MouseWheel(ToLogical(e.Location), e.Delta);
        }

        protected virtual void OnEscapePressed() { }

        protected virtual void OnEnterPressed() { }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool shift = (keyData & Keys.Shift) == Keys.Shift;
            bool modified = (keyData & (Keys.Control | Keys.Alt)) != 0;
            if (modified) return base.ProcessDialogKey(keyData);

            if (key == Keys.Tab) { scene.MoveFocus(shift); return true; }
            if (key == Keys.Escape) { OnEscapePressed(); return true; }
            if (scene.KeyDown(key)) return true;
            if (key == Keys.Enter && scene.Focused == null) { OnEnterPressed(); return true; }
            return base.ProcessDialogKey(keyData);
        }

        // ------------------------------------------------------------------ window messages

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case NativeMethods.WM_ERASEBKGND:
                    m.Result = (IntPtr)1;
                    return;

                case NativeMethods.WM_NCHITTEST:
                    base.WndProc(ref m);
                    if ((int)m.Result == NativeMethods.HTCLIENT)
                    {
                        long l = m.LParam.ToInt64();
                        Point screenPoint = new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF));
                        if (scene.IsCaptionPoint(ToLogical(PointToClient(screenPoint))))
                            m.Result = (IntPtr)NativeMethods.HTCAPTION;
                    }
                    return;

                case NativeMethods.WM_DPICHANGED:
                    HandleDpiChanged(ref m);
                    return;

                case NativeMethods.WM_ENTERSIZEMOVE:
                    Backdrop.SetMoving(Handle, true);
                    break;

                case NativeMethods.WM_EXITSIZEMOVE:
                    Backdrop.SetMoving(Handle, false);
                    break;
            }
            base.WndProc(ref m);
        }

        private void HandleDpiChanged(ref Message m)
        {
            float dpi = (int)((long)m.WParam & 0xFFFF);
            NativeMethods.RECT suggested = (NativeMethods.RECT)Marshal.PtrToStructure(m.LParam, typeof(NativeMethods.RECT));

            Screen screen = Screen.FromRectangle(Rectangle.FromLTRB(suggested.Left, suggested.Top, suggested.Right, suggested.Bottom));
            float newScale = FitToScreen(dpi / 96f, screen);
            Size device = DeviceSize(newScale);
            NativeMethods.SetBounds(Handle, suggested.Left, suggested.Top, device.Width, device.Height);
            ApplyScale(newScale);
            m.Result = IntPtr.Zero;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animationTimer.Stop();
                animationTimer.Dispose();
                scene.InvalidateRequested = null;
                scene.AnimationRequested = null;
                if (uiSurface != null) uiSurface.Dispose();
                if (frameSurface != null) frameSurface.Dispose();
                canvas.Dispose();
                Backdrop.Dispose();
                scene.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
