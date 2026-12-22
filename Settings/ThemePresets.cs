using System.Drawing;

namespace SaatClock
{
    internal sealed class ThemePreset
    {
        public readonly string Key;
        public readonly Color DigitColor;
        public readonly Color CardColor;

        public ThemePreset(string key, Color digit, Color card)
        {
            Key = key;
            DigitColor = digit;
            CardColor = card;
        }
    }

    /// <summary>
    /// Built-in clock themes. Indices 0-2 are the three themes of the original application and
    /// keep their numbers, so previously saved settings keep their meaning.
    /// </summary>
    internal static class ThemePresets
    {
        public static readonly ThemePreset[] All =
        {
            new ThemePreset("theme.classic",  Color.FromArgb(246, 246, 246), Color.FromArgb(34, 34, 34)),
            new ThemePreset("theme.graphite", Color.FromArgb(240, 242, 245), Color.FromArgb(41, 44, 50)),
            new ThemePreset("theme.midnight", Color.FromArgb(232, 240, 255), Color.FromArgb(27, 40, 60)),
            new ThemePreset("theme.aqua",     Color.FromArgb(226, 251, 255), Color.FromArgb(14, 78, 100)),
            new ThemePreset("theme.amber",    Color.FromArgb(255, 196, 84),  Color.FromArgb(30, 24, 18)),
            new ThemePreset("theme.emerald",  Color.FromArgb(212, 255, 232), Color.FromArgb(14, 62, 46)),
            new ThemePreset("theme.crimson",  Color.FromArgb(255, 228, 228), Color.FromArgb(72, 18, 24)),
            new ThemePreset("theme.ivory",    Color.FromArgb(32, 32, 36),    Color.FromArgb(232, 229, 222))
        };

        /// <summary>Legacy solid background colour of the original themes 0-2.</summary>
        public static Color LegacyBackground(int legacyTheme)
        {
            if (legacyTheme == 1) return Color.FromArgb(12, 14, 18);
            if (legacyTheme == 2) return Color.FromArgb(5, 12, 24);
            return Color.Black;
        }

        public static int FindMatch(Color digit, Color card)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (SameRgb(All[i].DigitColor, digit) && SameRgb(All[i].CardColor, card))
                    return i;
            }
            return ClockSettings.CustomThemeId;
        }

        private static bool SameRgb(Color a, Color b)
        {
            return a.R == b.R && a.G == b.G && a.B == b.B;
        }
    }
}
