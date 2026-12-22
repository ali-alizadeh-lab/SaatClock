using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SaatClock
{
    internal interface IWidgetHost
    {
        void InvalidateWidget(Widget widget);
        void RequestAnimation();
    }

    /// <summary>Base class of all lightweight (window-less) controls of the glass UI.</summary>
    internal abstract class Widget
    {
        public Rectangle Bounds;
        public bool Visible = true;
        public bool Enabled = true;
        public bool Hovered;
        public bool Pressed;
        public bool Focused;
        public IWidgetHost Host;
        protected float hover;

        public virtual bool Focusable
        {
            get { return false; }
        }

        public virtual Rectangle InvalidRect
        {
            get { return Rectangle.Inflate(Bounds, 4, 4); }
        }

        public virtual bool Contains(Point p)
        {
            return Bounds.Contains(p);
        }

        public abstract void Draw(UiCanvas c);

        public virtual void MouseDown(Point p) { }
        public virtual void MouseMove(Point p) { }
        public virtual void MouseUp(Point p) { }
        public virtual void MouseLeave() { }
        public virtual void MouseWheel(Point p, int delta) { }

        /// <summary>Returns true when the key was handled.</summary>
        public virtual bool KeyDown(Keys key, bool rtl) { return false; }

        /// <summary>Advances animations. Returns true while more frames are needed.</summary>
        public virtual bool Animate(float dt)
        {
            float target = (Hovered && Enabled) ? 1f : 0f;
            if (hover == target) return false;
            hover += (target - hover) * Math.Min(1f, dt * 14f);
            if (Math.Abs(target - hover) < 0.015f) hover = target;
            Invalidate();
            return hover != target;
        }

        public void HoverChanged()
        {
            if (Host != null) Host.RequestAnimation();
        }

        protected void Invalidate()
        {
            if (Host != null) Host.InvalidateWidget(this);
        }

        protected static Color Fade(Color c, bool enabled)
        {
            return enabled ? c : Color.FromArgb((int)(c.A * 0.38f), c);
        }

        protected void DrawFocusRing(UiCanvas c, Rectangle r, int radius)
        {
            if (!Focused) return;
            c.Stroke(Rectangle.Inflate(r, 2, 2), radius + 2, Color.FromArgb(215, UiPalette.Accent), 1.6f);
        }
    }

    // ===================================================================== static widgets

    internal sealed class PanelWidget : Widget
    {
        public int Radius = 14;
        public int FillAlpha = 12;

        public override bool Contains(Point p) { return false; }

        public override void Draw(UiCanvas c)
        {
            c.FillGradient(Bounds, Radius, UiPalette.White(FillAlpha + 6), UiPalette.White(FillAlpha - 4));
            c.Stroke(Bounds, Radius, UiPalette.White(28), 1f);
        }
    }

    internal sealed class LabelWidget : Widget
    {
        public string Text = string.Empty;
        public float Size = 13f;
        public bool Bold;
        public Color Color = UiPalette.Text;
        public TextAlign Align = TextAlign.Start;
        public bool Wrap;

        public override bool Contains(Point p) { return false; }

        public override void Draw(UiCanvas c)
        {
            Font font = c.Fonts.Get(Size, Bold);
            if (Wrap) c.WrappedText(Text, font, Fade(Color, Enabled), Bounds);
            else c.Text(Text, font, Fade(Color, Enabled), Bounds, Align);
        }
    }

    // ===================================================================== inputs

    internal sealed class ToggleWidget : Widget
    {
        public bool Value;
        public Action Changed;
        private float knob;

        public override bool Focusable { get { return true; } }

        private Rectangle Pill
        {
            get { return new Rectangle(Bounds.Right - 44, Bounds.Y + (Bounds.Height - 22) / 2, 44, 22); }
        }

        public override Rectangle InvalidRect { get { return Rectangle.Inflate(Pill, 6, 6); } }

        public override bool Contains(Point p) { return Rectangle.Inflate(Pill, 6, 6).Contains(p); }

        public void SetValueSilently(bool value)
        {
            Value = value;
            knob = value ? 1f : 0f;
            Invalidate();
        }

        public override void Draw(UiCanvas c)
        {
            Rectangle pill = Pill;
            Color off = UiPalette.White((int)(34 + 20 * hover));
            Color track = Gfx.Lerp(off, UiPalette.Accent, knob);
            c.Fill(pill, 11, Fade(track, Enabled));
            if (knob < 0.98f) c.Stroke(pill, 11, Fade(UiPalette.White((int)(110 * (1f - knob))), Enabled), 1f);

            float cx = pill.X + 11 + knob * 22f;
            Color dot = Gfx.Lerp(UiPalette.White(235), UiPalette.OnAccent, knob);
            c.FillCircle(cx, pill.Y + 11, 7.5f + hover * 0.5f, Fade(dot, Enabled));
            DrawFocusRing(c, pill, 11);
        }

        public override bool Animate(float dt)
        {
            bool more = base.Animate(dt);
            float target = Value ? 1f : 0f;
            if (knob != target)
            {
                knob += (target - knob) * Math.Min(1f, dt * 16f);
                if (Math.Abs(target - knob) < 0.02f) knob = target;
                Invalidate();
                more = more || knob != target;
            }
            return more;
        }

        public override void MouseUp(Point p)
        {
            if (Pressed && Contains(p)) Toggle();
        }

        private void Toggle()
        {
            Value = !Value;
            if (Host != null) Host.RequestAnimation();
            if (Changed != null) Changed();
            Invalidate();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            if (key == Keys.Space || key == Keys.Enter) { Toggle(); return true; }
            return false;
        }
    }

    internal sealed class SliderWidget : Widget
    {
        public int Min;
        public int Max = 100;
        public int Step = 1;
        public int Value;
        public Func<int, string> Format;
        public Action Changed;
        private const int ValueWidth = 62;
        private const int ThumbRadius = 8;

        public override bool Focusable { get { return true; } }

        private int TrackLeft { get { return Bounds.X + ThumbRadius; } }
        private int TrackRight { get { return Bounds.Right - ValueWidth - 10 - ThumbRadius; } }

        public void SetValueSilently(int value)
        {
            Value = Gfx.Clamp(value, Min, Max);
            Invalidate();
        }

        public override void Draw(UiCanvas c)
        {
            int cy = Bounds.Y + Bounds.Height / 2;
            int left = TrackLeft;
            int right = TrackRight;
            float t = Max > Min ? (Value - Min) / (float)(Max - Min) : 0f;
            int thumbX = left + (int)Math.Round((right - left) * t);

            Rectangle track = new Rectangle(left, cy - 2, right - left, 4);
            c.Fill(track, 2, Fade(UiPalette.White(40), Enabled));
            if (thumbX > left)
                c.Fill(new Rectangle(left, cy - 2, thumbX - left, 4), 2, Fade(UiPalette.Accent, Enabled));

            float r = ThumbRadius + hover * 1.0f + (Pressed ? 1f : 0f);
            if (Enabled)
            {
                c.FillCircle(thumbX, cy + 1, r + 2, UiPalette.Black(50));
                if (hover > 0.01f || Pressed)
                    c.FillCircle(thumbX, cy, r + 5, UiPalette.White((int)(26 * Math.Max(hover, Pressed ? 1f : 0f))));
            }
            c.FillCircle(thumbX, cy, r, Fade(UiPalette.White(250), Enabled));
            c.FillCircle(thumbX, cy, r - 3.2f, Fade(UiPalette.Accent, Enabled));

            string text = Format != null ? Format(Value) : Loc.Num(Value);
            Rectangle labelRect = new Rectangle(Bounds.Right - ValueWidth, Bounds.Y, ValueWidth, Bounds.Height);
            c.Text(text, c.Fonts.Get(12.5f, false), Fade(UiPalette.TextDim, Enabled), labelRect, TextAlign.End);
            DrawFocusRing(c, new Rectangle(left - 4, cy - 12, right - left + 8, 24), 8);
        }

        public override Rectangle InvalidRect { get { return Rectangle.Inflate(Bounds, 10, 10); } }

        public override void MouseDown(Point p) { SetFromX(p.X); }

        public override void MouseMove(Point p)
        {
            if (Pressed) SetFromX(p.X);
        }

        public override void MouseUp(Point p) { Invalidate(); }

        public override void MouseWheel(Point p, int delta)
        {
            Nudge(delta > 0 ? 1 : -1);
        }

        private void SetFromX(int x)
        {
            int left = TrackLeft;
            int right = TrackRight;
            float t = right > left ? Gfx.Clamp01((x - left) / (float)(right - left)) : 0f;
            int steps = (int)Math.Round(t * (Max - Min) / Step);
            Set(Min + steps * Step);
        }

        private void Nudge(int direction)
        {
            Set(Value + direction * Step);
        }

        private void Set(int value)
        {
            value = Gfx.Clamp(value, Min, Max);
            if (value == Value) return;
            Value = value;
            Invalidate();
            if (Changed != null) Changed();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            int dir = rtl ? -1 : 1;
            switch (key)
            {
                case Keys.Right: case Keys.Up: Nudge(dir); return true;
                case Keys.Left: case Keys.Down: Nudge(-dir); return true;
                case Keys.Home: Set(Min); return true;
                case Keys.End: Set(Max); return true;
            }
            return false;
        }
    }

    internal sealed class SegmentedWidget : Widget
    {
        public string[] Items = new string[0];
        public int Selected;
        public Action Changed;
        private float pillPos;
        private int hoverIndex = -1;

        public override bool Focusable { get { return true; } }

        private float ItemWidth { get { return Bounds.Width / (float)Math.Max(1, Items.Length); } }

        public void SetSelectedSilently(int index)
        {
            Selected = index;
            pillPos = index;
            Invalidate();
        }

        public override void Draw(UiCanvas c)
        {
            c.Fill(Bounds, 9, Fade(UiPalette.White(15), Enabled));
            c.Stroke(Bounds, 9, Fade(UiPalette.White(30), Enabled), 1f);

            float iw = ItemWidth;
            Font font = c.Fonts.Get(12.5f, false);

            // sliding highlight
            Rectangle pill = new Rectangle(Bounds.X + 3 + (int)Math.Round(pillPos * iw), Bounds.Y + 3,
                Math.Max(4, (int)Math.Round(iw) - 6), Bounds.Height - 6);
            c.Fill(pill, 7, Fade(UiPalette.Accent, Enabled));

            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle item = new Rectangle(Bounds.X + (int)Math.Round(i * iw), Bounds.Y, (int)Math.Round(iw), Bounds.Height);
                if (i == hoverIndex && i != Selected && Enabled)
                    c.Fill(Rectangle.Inflate(item, -3, -3), 7, UiPalette.White(20));
                float sel = Gfx.Clamp01(1f - Math.Abs(pillPos - i));
                Color text = Gfx.Lerp(UiPalette.Text, UiPalette.OnAccent, sel);
                c.Text(Items[i], font, Fade(text, Enabled), Rectangle.Inflate(item, -6, 0), TextAlign.Center);
            }
            DrawFocusRing(c, Bounds, 9);
        }

        public override bool Animate(float dt)
        {
            bool more = base.Animate(dt);
            if (Math.Abs(pillPos - Selected) > 0.001f)
            {
                pillPos += (Selected - pillPos) * Math.Min(1f, dt * 18f);
                if (Math.Abs(Selected - pillPos) < 0.01f) pillPos = Selected;
                Invalidate();
                more = true;
            }
            return more;
        }

        private int IndexAt(Point p)
        {
            if (Items.Length == 0) return -1;
            int i = (int)((p.X - Bounds.X) / ItemWidth);
            return Gfx.Clamp(i, 0, Items.Length - 1);
        }

        public override void MouseMove(Point p)
        {
            int index = IndexAt(p);
            if (index != hoverIndex) { hoverIndex = index; Invalidate(); }
        }

        public override void MouseLeave()
        {
            hoverIndex = -1;
            Invalidate();
        }

        public override void MouseDown(Point p) { Select(IndexAt(p)); }

        private void Select(int index)
        {
            if (index < 0 || index >= Items.Length || index == Selected) return;
            Selected = index;
            if (Host != null) Host.RequestAnimation();
            Invalidate();
            if (Changed != null) Changed();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            int dir = rtl ? -1 : 1;
            if (key == Keys.Right || key == Keys.Down) { Select(Selected + dir); return true; }
            if (key == Keys.Left || key == Keys.Up) { Select(Selected - dir); return true; }
            return false;
        }
    }

    internal enum ButtonStyle { Primary, Secondary, Subtle }

    internal sealed class ButtonWidget : Widget
    {
        public string Text = string.Empty;
        public ButtonStyle Style = ButtonStyle.Secondary;
        public Action Clicked;

        public override bool Focusable { get { return true; } }

        public override void Draw(UiCanvas c)
        {
            float press = Pressed ? 1f : 0f;
            Color fill;
            Color text;
            switch (Style)
            {
                case ButtonStyle.Primary:
                    fill = Gfx.Lerp(UiPalette.Accent, Color.White, 0.14f * hover);
                    fill = Gfx.Lerp(fill, UiPalette.AccentDim, 0.35f * press);
                    text = UiPalette.OnAccent;
                    break;
                case ButtonStyle.Subtle:
                    fill = UiPalette.White((int)(8 * hover + 12 * press));
                    text = UiPalette.Text;
                    break;
                default:
                    fill = UiPalette.White((int)(17 + 15 * hover - 6 * press));
                    text = UiPalette.Text;
                    break;
            }
            c.Fill(Bounds, 8, Fade(fill, Enabled));
            if (Style == ButtonStyle.Secondary) c.Stroke(Bounds, 8, Fade(UiPalette.White(46), Enabled), 1f);
            c.Text(Text, c.Fonts.Get(13f, Style == ButtonStyle.Primary), Fade(text, Enabled), Rectangle.Inflate(Bounds, -8, 0), TextAlign.Center);
            DrawFocusRing(c, Bounds, 8);
        }

        public override void MouseUp(Point p)
        {
            Invalidate();
            if (Pressed && Contains(p) && Clicked != null) Clicked();
        }

        public override void MouseDown(Point p) { Invalidate(); }

        public override bool KeyDown(Keys key, bool rtl)
        {
            if (key == Keys.Space || key == Keys.Enter)
            {
                if (Clicked != null) Clicked();
                return true;
            }
            return false;
        }
    }

    internal enum CaptionKind { Minimize, Close }

    internal sealed class CaptionButtonWidget : Widget
    {
        public CaptionKind Kind;
        public Action Clicked;

        public override void Draw(UiCanvas c)
        {
            if (hover > 0.01f)
            {
                Color bg = Kind == CaptionKind.Close
                    ? Color.FromArgb((int)(230 * hover), UiPalette.Danger)
                    : UiPalette.White((int)(24 * hover));
                c.Fill(Bounds, 0, bg);
            }

            float cx = Bounds.X + Bounds.Width / 2f;
            float cy = Bounds.Y + Bounds.Height / 2f;
            Color glyph = UiPalette.White(Kind == CaptionKind.Close && hover > 0.5f ? 255 : 215);
            if (Kind == CaptionKind.Minimize)
            {
                c.Line(cx - 5f, cy, cx + 5f, cy, glyph, 1.2f);
            }
            else
            {
                c.Line(cx - 5f, cy - 5f, cx + 5f, cy + 5f, glyph, 1.2f);
                c.Line(cx - 5f, cy + 5f, cx + 5f, cy - 5f, glyph, 1.2f);
            }
        }

        public override void MouseUp(Point p)
        {
            if (Pressed && Contains(p) && Clicked != null) Clicked();
        }
    }

    internal sealed class SwatchWidget : Widget
    {
        public Color Value = Color.White;
        public Action Clicked;

        public override bool Focusable { get { return true; } }

        public override void Draw(UiCanvas c)
        {
            c.Fill(Bounds, 9, Fade(UiPalette.White((int)(15 + 12 * hover)), Enabled));
            c.Stroke(Bounds, 9, Fade(UiPalette.White(34), Enabled), 1f);

            Rectangle chip = new Rectangle(Bounds.X + 8, Bounds.Y + (Bounds.Height - 22) / 2, 36, 22);
            c.Fill(chip, 6, Fade(Value, Enabled));
            c.Stroke(chip, 6, Fade(UiPalette.White(90), Enabled), 1f);

            string hex = "#" + Value.R.ToString("X2") + Value.G.ToString("X2") + Value.B.ToString("X2");
            Rectangle text = new Rectangle(chip.Right + 12, Bounds.Y, Bounds.Width - 36 - 28, Bounds.Height);
            c.Text(hex, c.Fonts.Get(12.5f, false), Fade(UiPalette.TextDim, Enabled), text, TextAlign.Start);
            DrawFocusRing(c, Bounds, 9);
        }

        public override void MouseUp(Point p)
        {
            if (Pressed && Contains(p) && Clicked != null) Clicked();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            if ((key == Keys.Space || key == Keys.Enter) && Clicked != null) { Clicked(); return true; }
            return false;
        }
    }

    /// <summary>Read-only text field, used to show the chosen image file.</summary>
    internal sealed class TextPillWidget : Widget
    {
        public string Text = string.Empty;
        public string Placeholder = string.Empty;
        public Color AccentColor = Color.Empty;

        public override bool Contains(Point p) { return false; }

        public override void Draw(UiCanvas c)
        {
            c.Fill(Bounds, 9, Fade(UiPalette.White(12), Enabled));
            c.Stroke(Bounds, 9, Fade(UiPalette.White(28), Enabled), 1f);
            bool empty = string.IsNullOrEmpty(Text);
            Color color = empty ? UiPalette.TextFaint : UiPalette.Text;
            c.Text(empty ? Placeholder : Text, c.Fonts.Get(12.5f, false), Fade(color, Enabled),
                Rectangle.Inflate(Bounds, -12, 0), TextAlign.Start);
        }
    }

    /// <summary>3 x 3 selector that mirrors the real screen layout (never flipped for RTL).</summary>
    internal sealed class PositionGridWidget : Widget
    {
        public ClockPosition Value;
        public Action Changed;
        public const int Cell = 34;
        public const int Gap = 6;
        private int hoverCell = -1;

        private static readonly ClockPosition[,] Map =
        {
            { ClockPosition.TopLeft, ClockPosition.Top, ClockPosition.TopRight },
            { ClockPosition.Left, ClockPosition.Center, ClockPosition.Right },
            { ClockPosition.BottomLeft, ClockPosition.Bottom, ClockPosition.BottomRight }
        };

        public override bool Focusable { get { return true; } }

        private static bool Rtl { get { return Loc.Rtl; } }

        private Rectangle CellRect(int row, int col)
        {
            int slot = Rtl ? 2 - col : col;       // the canvas mirrors slots back to the true column
            return new Rectangle(Bounds.X + slot * (Cell + Gap), Bounds.Y + row * (Cell + Gap), Cell, Cell);
        }

        public override void Draw(UiCanvas c)
        {
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    Rectangle r = CellRect(row, col);
                    bool selected = Map[row, col] == Value;
                    bool hot = hoverCell == row * 3 + col;
                    c.Fill(r, 8, Fade(selected ? UiPalette.Accent : UiPalette.White(hot ? 30 : 16), Enabled));
                    if (!selected) c.Stroke(r, 8, Fade(UiPalette.White(36), Enabled), 1f);
                    Rectangle dot = new Rectangle(r.X + (Cell - 12) / 2, r.Y + (Cell - 8) / 2, 12, 8);
                    c.Fill(dot, 2, Fade(selected ? UiPalette.OnAccent : UiPalette.White(hot ? 190 : 110), Enabled));
                }
            }
            DrawFocusRing(c, Bounds, 8);
        }

        private bool CellAt(Point p, out int row, out int col)
        {
            for (row = 0; row < 3; row++)
                for (col = 0; col < 3; col++)
                    if (CellRect(row, col).Contains(p)) return true;
            row = col = -1;
            return false;
        }

        public override void MouseMove(Point p)
        {
            int row, col;
            int index = CellAt(p, out row, out col) ? row * 3 + col : -1;
            if (index != hoverCell) { hoverCell = index; Invalidate(); }
        }

        public override void MouseLeave() { hoverCell = -1; Invalidate(); }

        public override void MouseDown(Point p)
        {
            int row, col;
            if (CellAt(p, out row, out col)) Set(Map[row, col]);
        }

        private void Set(ClockPosition value)
        {
            if (value == Value) return;
            Value = value;
            Invalidate();
            if (Changed != null) Changed();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            int row = 1, col = 1;
            for (int r = 0; r < 3; r++)
                for (int cc = 0; cc < 3; cc++)
                    if (Map[r, cc] == Value) { row = r; col = cc; }

            switch (key)
            {
                case Keys.Left: col = Math.Max(0, col - 1); break;
                case Keys.Right: col = Math.Min(2, col + 1); break;
                case Keys.Up: row = Math.Max(0, row - 1); break;
                case Keys.Down: row = Math.Min(2, row + 1); break;
                default: return false;
            }
            Set(Map[row, col]);
            return true;
        }
    }

    internal sealed class ThemeTileWidget : Widget
    {
        public string Name = string.Empty;
        public Color Card = Color.Black;
        public Color Digit = Color.White;
        public bool Selected;
        public Action Clicked;

        public override bool Focusable { get { return true; } }

        public override void Draw(UiCanvas c)
        {
            Rectangle tile = new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height - 20);
            Color top = Gfx.Lighten(Card, 0.10f);
            Color bottom = Gfx.Darken(Card, 0.22f);
            c.FillGradient(tile, 9, Fade(top, Enabled), Fade(bottom, Enabled));

            // hinge line and miniature digits
            int mid = tile.Y + tile.Height / 2;
            c.Fill(new Rectangle(tile.X + 1, mid, tile.Width - 2, 1), 0, UiPalette.Black(150));
            Font digits = c.Fonts.Get(tile.Height * 0.52f, true);
            c.Text("12", digits, Fade(Digit, Enabled), tile, TextAlign.Center);

            if (Selected)
                c.Stroke(Rectangle.Inflate(tile, 2, 2), 11, UiPalette.Accent, 2f);
            else
                c.Stroke(tile, 9, UiPalette.White((int)(36 + 50 * hover)), 1f);

            Rectangle label = new Rectangle(Bounds.X, Bounds.Bottom - 18, Bounds.Width, 18);
            c.Text(Name, c.Fonts.Get(11.5f, false), Selected ? UiPalette.Text : UiPalette.TextDim, label, TextAlign.Center);
            DrawFocusRing(c, tile, 9);
        }

        public override void MouseUp(Point p)
        {
            if (Pressed && Contains(p) && Clicked != null) Clicked();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            if ((key == Keys.Space || key == Keys.Enter) && Clicked != null) { Clicked(); return true; }
            return false;
        }
    }

    internal sealed class NavItemWidget : Widget
    {
        public string Text = string.Empty;
        public string Icon = string.Empty;
        public bool Selected;
        public Action Clicked;

        public override bool Focusable { get { return true; } }

        public override void Draw(UiCanvas c)
        {
            if (Selected) c.Fill(Bounds, 9, UiPalette.White(26));
            else if (hover > 0.01f) c.Fill(Bounds, 9, UiPalette.White((int)(14 * hover)));

            if (Selected) c.Fill(new Rectangle(Bounds.X + 3, Bounds.Y + (Bounds.Height - 18) / 2, 3, 18), 2, UiPalette.Accent);

            Font iconFont = c.Fonts.Icon(16f);
            int textX = Bounds.X + 18;
            if (iconFont != null && Icon.Length > 0)
            {
                Rectangle ir = new Rectangle(Bounds.X + 14, Bounds.Y, 24, Bounds.Height);
                c.Glyph(Icon, iconFont, Selected ? UiPalette.Accent : UiPalette.TextDim, ir);
                textX = Bounds.X + 46;
            }
            Rectangle tr = new Rectangle(textX, Bounds.Y, Bounds.Right - textX - 8, Bounds.Height);
            c.Text(Text, c.Fonts.Get(13.5f, Selected), Selected ? UiPalette.Text : UiPalette.TextDim, tr, TextAlign.Start);
            DrawFocusRing(c, Bounds, 9);
        }

        public override void MouseUp(Point p)
        {
            if (Pressed && Contains(p) && Clicked != null) Clicked();
        }

        public override bool KeyDown(Keys key, bool rtl)
        {
            if ((key == Keys.Space || key == Keys.Enter) && Clicked != null) { Clicked(); return true; }
            return false;
        }
    }

    /// <summary>Embeds a live <see cref="ClockRenderer"/> (real flip animation) in the UI.</summary>
    internal sealed class PreviewWidget : Widget
    {
        public ClockRenderer Renderer;
        public Size DeviceSize;                 // size the renderer was configured for
        public int Radius = 12;

        public override bool Contains(Point p) { return false; }

        public override Rectangle InvalidRect { get { return Rectangle.Inflate(Bounds, 2, 2); } }

        public override void Draw(UiCanvas c)
        {
            Rectangle m = c.R(Bounds);
            c.Fill(Bounds, Radius, UiPalette.Black(255));

            if (Renderer != null && Renderer.IsConfigured)
            {
                GraphicsState state = c.G.Save();
                try
                {
                    using (GraphicsPath clipPath = Gfx.RoundedRect(m, Radius))
                        c.G.SetClip(clipPath, CombineMode.Intersect);
                    c.G.TranslateTransform(m.X, m.Y);
                    c.G.ScaleTransform(1f / c.Scale, 1f / c.Scale);
                    c.G.SmoothingMode = SmoothingMode.None;
                    Rectangle clipDevice = new Rectangle(0, 0, DeviceSize.Width, DeviceSize.Height);
                    Renderer.Paint(c.G, clipDevice);
                }
                finally
                {
                    c.G.Restore(state);
                }
            }
            c.Stroke(Bounds, Radius, UiPalette.White(60), 1.2f);
        }
    }
}
