using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Container for lightweight widgets: input routing (hover, press, capture, wheel, keyboard
    /// focus), animation stepping and painting. It knows nothing about windows, so the very same
    /// scene can be hosted by the glass window or rendered offscreen.
    /// </summary>
    internal class UiScene : IWidgetHost, IDisposable
    {
        public readonly List<Widget> Widgets = new List<Widget>();
        public Size LogicalSize = new Size(1040, 680);
        public UiFonts Fonts = new UiFonts();

        /// <summary>Raised with a logical-coordinate rectangle that needs repainting.</summary>
        public Action<Rectangle> InvalidateRequested;
        public Action AnimationRequested;

        private Widget hovered;
        private Widget pressed;
        private Widget focused;

        public bool Rtl
        {
            get { return Loc.Rtl; }
        }

        // ------------------------------------------------------------------ widget management

        public T Add<T>(T widget) where T : Widget
        {
            widget.Host = this;
            Widgets.Add(widget);
            return widget;
        }

        public void ClearWidgets()
        {
            hovered = pressed = focused = null;
            Widgets.Clear();
        }

        public void InvalidateWidget(Widget widget)
        {
            if (widget != null && widget.Visible && InvalidateRequested != null)
                InvalidateRequested(widget.InvalidRect);
        }

        public void RequestAnimation()
        {
            if (AnimationRequested != null) AnimationRequested();
        }

        public void InvalidateAll()
        {
            if (InvalidateRequested != null)
                InvalidateRequested(new Rectangle(Point.Empty, LogicalSize));
        }

        // ------------------------------------------------------------------ host hooks

        /// <summary>Device pixels per logical pixel; lets scenes size pixel-exact content.</summary>
        public virtual void SetScale(float scale) { }

        public virtual void StartPreview() { }

        public virtual void SuspendPreview() { }

        public virtual void ResumePreview() { }

        /// <summary>True where dragging the window is allowed (the title bar).</summary>
        public virtual bool IsCaptionPoint(Point windowPoint) { return false; }

        // ------------------------------------------------------------------ painting

        protected virtual void DrawChrome(UiCanvas c) { }

        public void Render(UiCanvas c)
        {
            c.Width = LogicalSize.Width;
            c.SetDirection(Rtl);
            c.Fonts = Fonts;
            c.G.SmoothingMode = SmoothingMode.AntiAlias;
            c.G.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            c.G.PixelOffsetMode = PixelOffsetMode.HighQuality;

            DrawChrome(c);
            for (int i = 0; i < Widgets.Count; i++)
            {
                Widget w = Widgets[i];
                if (w.Visible && c.Intersects(c.Rtl ? MirrorRect(w.InvalidRect) : w.InvalidRect))
                    w.Draw(c);
            }
        }

        private Rectangle MirrorRect(Rectangle r)
        {
            return new Rectangle(LogicalSize.Width - r.Right, r.Y, r.Width, r.Height);
        }

        /// <summary>Converts a rectangle in scene coordinates to the mirrored on-screen rectangle.</summary>
        public Rectangle ToScreenRect(Rectangle r)
        {
            return Rtl ? MirrorRect(r) : r;
        }

        // ------------------------------------------------------------------ input (scene coordinates)

        /// <summary>Point is in unmirrored window coordinates; the scene mirrors it for RTL.</summary>
        private Point ToScene(Point windowPoint)
        {
            return Rtl ? new Point(LogicalSize.Width - windowPoint.X, windowPoint.Y) : windowPoint;
        }

        private Widget HitTest(Point p)
        {
            for (int i = Widgets.Count - 1; i >= 0; i--)
            {
                Widget w = Widgets[i];
                if (w.Visible && w.Enabled && w.Contains(p)) return w;
            }
            return null;
        }

        public Widget WidgetAtWindowPoint(Point windowPoint)
        {
            return HitTest(ToScene(windowPoint));
        }

        public void MouseMove(Point windowPoint)
        {
            Point p = ToScene(windowPoint);
            if (pressed != null)
            {
                pressed.MouseMove(p);
                return;
            }

            Widget hit = HitTest(p);
            if (hit != hovered)
            {
                if (hovered != null)
                {
                    hovered.Hovered = false;
                    hovered.MouseLeave();
                    hovered.HoverChanged();
                }
                hovered = hit;
                if (hovered != null)
                {
                    hovered.Hovered = true;
                    hovered.HoverChanged();
                }
            }
            if (hovered != null) hovered.MouseMove(p);
        }

        public void MouseLeave()
        {
            if (hovered != null)
            {
                hovered.Hovered = false;
                hovered.MouseLeave();
                hovered.HoverChanged();
                hovered = null;
            }
        }

        public void MouseDown(Point windowPoint)
        {
            Point p = ToScene(windowPoint);
            Widget hit = HitTest(p);
            SetFocus(null);
            if (hit == null) return;
            pressed = hit;
            hit.Pressed = true;
            hit.MouseDown(p);
            hit.HoverChanged();
        }

        public void MouseUp(Point windowPoint)
        {
            Point p = ToScene(windowPoint);
            Widget w = pressed;
            pressed = null;
            if (w == null) return;
            w.MouseUp(p);
            w.Pressed = false;
            w.HoverChanged();
            // The hover state may have changed while the mouse was captured.
            MouseMove(windowPoint);
        }

        public void MouseWheel(Point windowPoint, int delta)
        {
            Point p = ToScene(windowPoint);
            Widget hit = HitTest(p);
            if (hit != null) hit.MouseWheel(p, delta);
        }

        // ------------------------------------------------------------------ keyboard

        public Widget Focused { get { return focused; } }

        private void SetFocus(Widget w)
        {
            if (focused == w) return;
            if (focused != null) { focused.Focused = false; InvalidateWidget(focused); }
            focused = w;
            if (focused != null) { focused.Focused = true; InvalidateWidget(focused); }
        }

        public void MoveFocus(bool backwards)
        {
            List<Widget> order = new List<Widget>();
            foreach (Widget w in Widgets)
                if (w.Visible && w.Enabled && w.Focusable) order.Add(w);
            if (order.Count == 0) return;

            int index = focused == null ? -1 : order.IndexOf(focused);
            if (backwards) index = index <= 0 ? order.Count - 1 : index - 1;
            else index = (index + 1) % order.Count;
            SetFocus(order[index]);
        }

        public bool KeyDown(Keys key)
        {
            if (focused == null) return false;
            return focused.KeyDown(key, Rtl);
        }

        // ------------------------------------------------------------------ animation

        /// <summary>Steps all widget animations; returns true while another frame is needed.</summary>
        public bool Animate(float dt)
        {
            bool more = false;
            for (int i = 0; i < Widgets.Count; i++)
            {
                Widget w = Widgets[i];
                if (w.Visible && w.Animate(dt)) more = true;
            }
            return more;
        }

        public virtual void Dispose()
        {
            Fonts.Dispose();
        }
    }
}
