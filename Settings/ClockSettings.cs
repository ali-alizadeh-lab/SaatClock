using System;
using System.Drawing;

namespace SaatClock
{
    internal enum ClockPosition
    {
        Center = 0, Top, Bottom, Left, Right,
        TopLeft, TopRight, BottomLeft, BottomRight
    }

    internal enum BackgroundKind { Default = 0, SolidColor = 1, Image = 2 }

    internal enum BackgroundFit { Fill = 0, Fit = 1, Stretch = 2, Center = 3, Tile = 4 }

    internal enum AnimationQuality { Efficient = 0, Balanced = 1, Maximum = 2 }

    internal enum MonitorMode { AllMonitors = 0, PrimaryOnly = 1, SelectedMonitor = 2 }

    internal enum OtherMonitorsBehavior { Blank = 0, LeaveUntouched = 1 }

    internal enum WakeSensitivity { Low = 0, Medium = 1, High = 2 }

    internal enum UiLanguage { Auto = 0, English = 1, Persian = 2 }

    /// <summary>How the settings window draws its glass effect (advanced override).</summary>
    internal enum GlassPreference { Auto = 0, DwmAcrylic = 1, Frosted = 2, Solid = 3 }

    /// <summary>
    /// Plain data model for every user-configurable value. It never touches the registry
    /// (see <see cref="SettingsStore"/>) and never holds image data, only the image path.
    /// </summary>
    internal sealed class ClockSettings
    {
        public const int CustomThemeId = 100;

        // ---- Clock ---------------------------------------------------------------------
        public bool Use24Hour { get; set; }
        public bool ShowSeconds { get; set; }
        public bool ShowDate { get; set; }
        public bool UsePersianDate { get; set; }
        /// <summary>Clock size in percent (40-160).</summary>
        public int ClockScale { get; set; }
        public ClockPosition Position { get; set; }
        /// <summary>Gap between digit cards in percent of the default gap (0-200).</summary>
        public int DigitSpacing { get; set; }

        // ---- Appearance ----------------------------------------------------------------
        public int Theme { get; set; }
        public Color DigitColor { get; set; }
        public Color CardColor { get; set; }
        /// <summary>Card corner radius in percent of the card width (0-30).</summary>
        public int CardCornerRadius { get; set; }

        // ---- Background ----------------------------------------------------------------
        public BackgroundKind BackgroundType { get; set; }
        public string BackgroundImagePath { get; set; }
        public Color BackgroundColor { get; set; }
        public BackgroundFit BackgroundFit { get; set; }
        /// <summary>Background image brightness in percent (10-150).</summary>
        public int BackgroundBrightness { get; set; }
        public bool OverlayEnabled { get; set; }
        /// <summary>Dark overlay opacity in percent (0-90).</summary>
        public int OverlayOpacity { get; set; }

        // ---- Animation -----------------------------------------------------------------
        public bool FlipEnabled { get; set; }
        /// <summary>Flip speed in percent (50-250).</summary>
        public int AnimationSpeed { get; set; }
        public AnimationQuality AnimationQuality { get; set; }

        // ---- Display -------------------------------------------------------------------
        public MonitorMode MonitorMode { get; set; }
        public string SelectedScreen { get; set; }
        public OtherMonitorsBehavior OtherMonitors { get; set; }
        public bool HideCursor { get; set; }
        public WakeSensitivity WakeSensitivity { get; set; }
        /// <summary>Overall brightness of everything on screen in percent (20-100).</summary>
        public int Brightness { get; set; }

        // ---- Application ---------------------------------------------------------------
        public UiLanguage Language { get; set; }
        /// <summary>Advanced: read from the registry only, never written by the app.</summary>
        public GlassPreference GlassPreference { get; set; }

        public ClockSettings()
        {
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            Use24Hour = true;
            ShowSeconds = true;
            ShowDate = true;
            UsePersianDate = true;
            ClockScale = 100;
            Position = ClockPosition.Center;
            DigitSpacing = 100;

            Theme = 0;
            DigitColor = ThemePresets.All[0].DigitColor;
            CardColor = ThemePresets.All[0].CardColor;
            CardCornerRadius = 7;

            BackgroundType = BackgroundKind.Default;
            BackgroundImagePath = string.Empty;
            BackgroundColor = Color.Black;
            BackgroundFit = BackgroundFit.Fill;
            BackgroundBrightness = 100;
            OverlayEnabled = true;
            OverlayOpacity = 35;

            FlipEnabled = true;
            AnimationSpeed = 100;
            AnimationQuality = AnimationQuality.Balanced;

            MonitorMode = MonitorMode.AllMonitors;
            SelectedScreen = string.Empty;
            OtherMonitors = OtherMonitorsBehavior.Blank;
            HideCursor = true;
            WakeSensitivity = WakeSensitivity.Medium;
            Brightness = 100;
            // Language and GlassPreference are application level and survive a reset.
        }

        /// <summary>Restores only the background related values (the "default black" button).</summary>
        public void ResetBackground()
        {
            BackgroundType = BackgroundKind.Default;
            BackgroundImagePath = string.Empty;
            BackgroundColor = Color.Black;
            BackgroundFit = BackgroundFit.Fill;
            BackgroundBrightness = 100;
            OverlayEnabled = true;
            OverlayOpacity = 35;
        }

        public ClockSettings Clone()
        {
            return (ClockSettings)MemberwiseClone();
        }

        /// <summary>Clamps every value into its valid range; safe to call repeatedly.</summary>
        public void Normalize()
        {
            ClockScale = Clamp(ClockScale, 40, 160);
            DigitSpacing = Clamp(DigitSpacing, 0, 200);
            CardCornerRadius = Clamp(CardCornerRadius, 0, 30);
            BackgroundBrightness = Clamp(BackgroundBrightness, 10, 150);
            OverlayOpacity = Clamp(OverlayOpacity, 0, 90);
            AnimationSpeed = Clamp(AnimationSpeed, 50, 250);
            Brightness = Clamp(Brightness, 20, 100);

            if (!Enum.IsDefined(typeof(ClockPosition), Position)) Position = ClockPosition.Center;
            if (!Enum.IsDefined(typeof(BackgroundKind), BackgroundType)) BackgroundType = BackgroundKind.Default;
            if (!Enum.IsDefined(typeof(BackgroundFit), BackgroundFit)) BackgroundFit = BackgroundFit.Fill;
            if (!Enum.IsDefined(typeof(AnimationQuality), AnimationQuality)) AnimationQuality = AnimationQuality.Balanced;
            if (!Enum.IsDefined(typeof(MonitorMode), MonitorMode)) MonitorMode = MonitorMode.AllMonitors;
            if (!Enum.IsDefined(typeof(OtherMonitorsBehavior), OtherMonitors)) OtherMonitors = OtherMonitorsBehavior.Blank;
            if (!Enum.IsDefined(typeof(WakeSensitivity), WakeSensitivity)) WakeSensitivity = WakeSensitivity.Medium;
            if (!Enum.IsDefined(typeof(UiLanguage), Language)) Language = UiLanguage.Auto;
            if (!Enum.IsDefined(typeof(GlassPreference), GlassPreference)) GlassPreference = GlassPreference.Auto;

            if (Theme != CustomThemeId && (Theme < 0 || Theme >= ThemePresets.All.Length))
                Theme = CustomThemeId;

            if (BackgroundImagePath == null) BackgroundImagePath = string.Empty;
            if (SelectedScreen == null) SelectedScreen = string.Empty;

            // Colours are always stored opaque; transparency is handled by the overlay.
            DigitColor = Color.FromArgb(255, DigitColor);
            CardColor = Color.FromArgb(255, CardColor);
            BackgroundColor = Color.FromArgb(255, BackgroundColor);
        }

        /// <summary>Pixel threshold of mouse movement that ends the screensaver.</summary>
        public int WakeThresholdPixels
        {
            get
            {
                switch (WakeSensitivity)
                {
                    case WakeSensitivity.Low: return 24;
                    case WakeSensitivity.High: return 3;
                    default: return 8;
                }
            }
        }

        public static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
