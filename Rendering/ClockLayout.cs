using System;
using System.Drawing;

namespace SaatClock
{
    /// <summary>
    /// Pixel geometry of the clock for a given surface size and settings. Computed once per
    /// configuration change, never per frame. Card rectangles are integer aligned so that the
    /// pre-rendered card artwork is copied 1:1 without blurring.
    /// </summary>
    internal sealed class ClockLayout
    {
        public Size Bounds;
        public int DigitCount;
        public int ColonCount;

        public int CardWidth;
        public int CardHeight;          // always even: the hinge sits on a whole pixel row

        public Rectangle[] Cards;
        public Rectangle[] Colons;      // the cell reserved for each ':' separator
        public Rectangle Block;         // bounding box of the cards

        public Rectangle AmPmBand;
        public Rectangle DateBand;
        public float AmPmFontPx;
        public float DateFontPx;
        public float DotSize;

        /// <summary>Region that must be repainted when a digit animates (flap + shadows).</summary>
        public Rectangle[] DigitDirty;

        private const float CardAspect = 0.66f;
        private const float ColonUnits = 0.20f;
        private const float GapUnits = 0.055f;
        private const float AmPmGapUnits = 0.10f;
        private const float AmPmBandUnits = 0.17f;
        private const float DateGapUnits = 0.10f;

        public static ClockLayout Compute(Size bounds, ClockSettings s)
        {
            ClockLayout l = new ClockLayout();
            l.Bounds = bounds;

            bool seconds = s.ShowSeconds;
            l.DigitCount = seconds ? 6 : 4;
            l.ColonCount = seconds ? 2 : 1;

            float spacing = s.DigitSpacing / 100f;
            float gapUnit = GapUnits * spacing;
            int elements = l.DigitCount + l.ColonCount;

            // Everything scales linearly with the card height ("unit"), so fitting the clock
            // into the available area is a matter of picking the largest unit that fits.
            float widthPerUnit = l.DigitCount * CardAspect + l.ColonCount * ColonUnits + (elements - 1) * gapUnit;
            float dateBandUnit = 0.105f * 2.0f;
            float heightPerUnit = 1f;
            if (!s.Use24Hour) heightPerUnit += AmPmGapUnits + AmPmBandUnits;
            if (s.ShowDate) heightPerUnit += DateGapUnits + dateBandUnit;

            float heightFactor = seconds ? 0.30f : 0.36f;
            float widthFactor = seconds ? 0.105f : 0.18f;
            float requested = Math.Min(bounds.Height * heightFactor, bounds.Width * widthFactor) * (s.ClockScale / 100f);

            float maxByWidth = bounds.Width * 0.92f / widthPerUnit;
            float maxByHeight = bounds.Height * 0.90f / heightPerUnit;
            float unit = Math.Min(requested, Math.Min(maxByWidth, maxByHeight));
            if (unit < 4f) unit = 4f;

            int cardH = ((int)Math.Round(unit / 2f)) * 2;
            if (cardH < 4) cardH = 4;
            int cardW = Math.Max(2, (int)Math.Round(cardH * CardAspect));
            int gap = (int)Math.Round(cardH * gapUnit);
            int colonW = Math.Max(2, (int)Math.Round(cardH * ColonUnits));
            l.CardWidth = cardW;
            l.CardHeight = cardH;
            l.DotSize = Math.Max(2f, cardH * 0.045f);

            int blockW = l.DigitCount * cardW + l.ColonCount * colonW + (elements - 1) * gap;

            float dateFont = Math.Max(6f, cardH * 0.105f);
            float ampmFont = Math.Max(5f, cardH * 0.085f);
            int ampmBand = (int)Math.Round(cardH * AmPmBandUnits);
            int dateBand = (int)Math.Round(dateFont * 2.0f);
            l.DateFontPx = dateFont;
            l.AmPmFontPx = ampmFont;

            int contentH = cardH;
            if (!s.Use24Hour) contentH += (int)Math.Round(cardH * AmPmGapUnits) + ampmBand;
            if (s.ShowDate) contentH += (int)Math.Round(cardH * DateGapUnits) + dateBand;

            // Position of the whole block inside the surface.
            int margin = (int)Math.Round(Math.Min(bounds.Width, bounds.Height) * 0.05f);
            int x0 = (bounds.Width - blockW) / 2;
            int y0 = (bounds.Height - contentH) / 2;
            switch (s.Position)
            {
                case ClockPosition.Left:
                case ClockPosition.TopLeft:
                case ClockPosition.BottomLeft:
                    x0 = margin; break;
                case ClockPosition.Right:
                case ClockPosition.TopRight:
                case ClockPosition.BottomRight:
                    x0 = bounds.Width - margin - blockW; break;
            }
            switch (s.Position)
            {
                case ClockPosition.Top:
                case ClockPosition.TopLeft:
                case ClockPosition.TopRight:
                    y0 = margin; break;
                case ClockPosition.Bottom:
                case ClockPosition.BottomLeft:
                case ClockPosition.BottomRight:
                    y0 = bounds.Height - margin - contentH; break;
            }
            x0 = Gfx.Clamp(x0, 0, Math.Max(0, bounds.Width - blockW));
            y0 = Gfx.Clamp(y0, 0, Math.Max(0, bounds.Height - contentH));

            l.Cards = new Rectangle[l.DigitCount];
            l.Colons = new Rectangle[l.ColonCount];
            int x = x0;
            int digit = 0;
            int colon = 0;
            for (int e = 0; e < elements; e++)
            {
                bool isColon = seconds ? (e == 2 || e == 5) : (e == 2);
                if (isColon)
                {
                    l.Colons[colon++] = new Rectangle(x, y0, colonW, cardH);
                    x += colonW;
                }
                else
                {
                    l.Cards[digit++] = new Rectangle(x, y0, cardW, cardH);
                    x += cardW;
                }
                x += gap;
            }

            l.Block = new Rectangle(x0, y0, blockW, cardH);

            int y = y0 + cardH;
            if (!s.Use24Hour)
            {
                y += (int)Math.Round(cardH * AmPmGapUnits);
                l.AmPmBand = new Rectangle(x0 - bounds.Width, y, blockW + bounds.Width * 2, ampmBand);
                y += ampmBand;
            }
            if (s.ShowDate)
            {
                y += (int)Math.Round(cardH * DateGapUnits);
                l.DateBand = new Rectangle(x0 - bounds.Width, y, blockW + bounds.Width * 2, dateBand);
            }

            // Dirty regions: flap overshoot above the card, drop shadow below it.
            int sideMargin = (int)Math.Ceiling(cardW * 0.20f) + 2;
            int topMargin = (int)Math.Ceiling(cardH * 0.14f) + 2;
            int bottomMargin = (int)Math.Ceiling(cardH * 0.09f) + 3;
            Rectangle surface = new Rectangle(Point.Empty, bounds);
            l.DigitDirty = new Rectangle[l.DigitCount];
            for (int i = 0; i < l.DigitCount; i++)
            {
                Rectangle c = l.Cards[i];
                Rectangle r = Rectangle.FromLTRB(c.Left - sideMargin, c.Top - topMargin,
                    c.Right + sideMargin, c.Bottom + bottomMargin);
                r.Intersect(surface);
                l.DigitDirty[i] = r;
            }

            return l;
        }
    }
}
