using System;
using System.Drawing;
using Microsoft.Win32;

namespace SaatClock
{
    /// <summary>
    /// Persists settings under HKEY_CURRENT_USER\Software\SaatClock. Existing AquaClock
    /// settings remain readable and are carried forward when the user next saves preferences.
    /// </summary>
    internal static class SettingsStore
    {
        private const string RegistryPath = @"Software\SaatClock";
        private const string LegacyRegistryPath = @"Software\AquaClock";
        private const int CurrentVersion = 2;

        public static ClockSettings Load()
        {
            ClockSettings s = new ClockSettings();
            try
            {
                using (RegistryKey key = OpenSettingsKey())
                {
                    if (key == null) return s;

                    int version = ReadInt(key, "SettingsVersion", 1);

                    // ---- values that exist in every version ----
                    s.ShowSeconds = ReadBool(key, "ShowSeconds", s.ShowSeconds);
                    s.ShowDate = ReadBool(key, "ShowDate", s.ShowDate);
                    s.Use24Hour = ReadBool(key, "Use24Hour", s.Use24Hour);
                    s.UsePersianDate = ReadBool(key, "UsePersianDate", s.UsePersianDate);
                    s.ClockScale = ReadInt(key, "ClockScale", s.ClockScale);
                    s.Brightness = ReadInt(key, "Brightness", s.Brightness);
                    s.Theme = ReadInt(key, "Theme", s.Theme);

                    if (version < 2)
                    {
                        MigrateLegacy(s);
                    }
                    else
                    {
                        s.Position = (ClockPosition)ReadInt(key, "Position", (int)s.Position);
                        s.DigitSpacing = ReadInt(key, "DigitSpacing", s.DigitSpacing);
                        s.DigitColor = Color.FromArgb(ReadInt(key, "DigitColor", s.DigitColor.ToArgb()));
                        s.CardColor = Color.FromArgb(ReadInt(key, "CardColor", s.CardColor.ToArgb()));
                        s.CardCornerRadius = ReadInt(key, "CardCornerRadius", s.CardCornerRadius);

                        s.BackgroundType = (BackgroundKind)ReadInt(key, "BackgroundType", (int)s.BackgroundType);
                        s.BackgroundImagePath = ReadString(key, "BackgroundImagePath", s.BackgroundImagePath);
                        s.BackgroundColor = Color.FromArgb(ReadInt(key, "BackgroundColor", s.BackgroundColor.ToArgb()));
                        s.BackgroundFit = (BackgroundFit)ReadInt(key, "BackgroundFit", (int)s.BackgroundFit);
                        s.BackgroundBrightness = ReadInt(key, "BackgroundBrightness", s.BackgroundBrightness);
                        s.OverlayEnabled = ReadBool(key, "OverlayEnabled", s.OverlayEnabled);
                        s.OverlayOpacity = ReadInt(key, "OverlayOpacity", s.OverlayOpacity);

                        s.FlipEnabled = ReadBool(key, "FlipEnabled", s.FlipEnabled);
                        s.AnimationSpeed = ReadInt(key, "AnimationSpeed", s.AnimationSpeed);
                        s.AnimationQuality = (AnimationQuality)ReadInt(key, "AnimationQuality", (int)s.AnimationQuality);

                        s.MonitorMode = (MonitorMode)ReadInt(key, "MonitorMode", (int)s.MonitorMode);
                        s.SelectedScreen = ReadString(key, "SelectedScreen", s.SelectedScreen);
                        s.OtherMonitors = (OtherMonitorsBehavior)ReadInt(key, "OtherMonitors", (int)s.OtherMonitors);
                        s.HideCursor = ReadBool(key, "HideCursor", s.HideCursor);
                        s.WakeSensitivity = (WakeSensitivity)ReadInt(key, "WakeSensitivity", (int)s.WakeSensitivity);
                    }

                    s.Language = (UiLanguage)ReadInt(key, "Language", (int)s.Language);
                    int glassFallback = (int)s.GlassPreference;
                    if (key.GetValue("GlassPreference") == null)
                    {
                        using (RegistryKey legacyGlassKey = Registry.CurrentUser.OpenSubKey(LegacyRegistryPath, false))
                        {
                            if (legacyGlassKey != null)
                                glassFallback = ReadInt(legacyGlassKey, "GlassPreference", glassFallback);
                        }
                    }
                    s.GlassPreference = (GlassPreference)ReadInt(key, "GlassPreference", glassFallback);
                }
            }
            catch
            {
                // Restricted registry or corrupt values: fall back to what was read so far.
            }

            s.Normalize();
            return s;
        }

        private static RegistryKey OpenSettingsKey()
        {
            RegistryKey current = Registry.CurrentUser.OpenSubKey(RegistryPath, false);
            if (current != null) return current;
            return Registry.CurrentUser.OpenSubKey(LegacyRegistryPath, false);
        }

        /// <summary>
        /// Settings written by the first version only knew themes 0-2, where a theme also
        /// chose the solid background. Translate that into the new, more flexible model.
        /// </summary>
        private static void MigrateLegacy(ClockSettings s)
        {
            int legacyTheme = ClockSettings.Clamp(s.Theme, 0, 2);
            s.Theme = legacyTheme;
            s.DigitColor = ThemePresets.All[legacyTheme].DigitColor;
            s.CardColor = ThemePresets.All[legacyTheme].CardColor;
            if (legacyTheme != 0)
            {
                s.BackgroundType = BackgroundKind.SolidColor;
                s.BackgroundColor = ThemePresets.LegacyBackground(legacyTheme);
            }
        }

        public static void Save(ClockSettings settings)
        {
            ClockSettings s = settings.Clone();
            s.Normalize();

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
            {
                if (key == null) throw new InvalidOperationException("Could not open the SaatClock registry key.");

                WriteInt(key, "SettingsVersion", CurrentVersion);

                WriteBool(key, "ShowSeconds", s.ShowSeconds);
                WriteBool(key, "ShowDate", s.ShowDate);
                WriteBool(key, "Use24Hour", s.Use24Hour);
                WriteBool(key, "UsePersianDate", s.UsePersianDate);
                WriteInt(key, "ClockScale", s.ClockScale);
                WriteInt(key, "Position", (int)s.Position);
                WriteInt(key, "DigitSpacing", s.DigitSpacing);

                WriteInt(key, "Theme", s.Theme);
                WriteInt(key, "DigitColor", s.DigitColor.ToArgb());
                WriteInt(key, "CardColor", s.CardColor.ToArgb());
                WriteInt(key, "CardCornerRadius", s.CardCornerRadius);

                WriteInt(key, "BackgroundType", (int)s.BackgroundType);
                key.SetValue("BackgroundImagePath", s.BackgroundImagePath, RegistryValueKind.String);
                WriteInt(key, "BackgroundColor", s.BackgroundColor.ToArgb());
                WriteInt(key, "BackgroundFit", (int)s.BackgroundFit);
                WriteInt(key, "BackgroundBrightness", s.BackgroundBrightness);
                WriteBool(key, "OverlayEnabled", s.OverlayEnabled);
                WriteInt(key, "OverlayOpacity", s.OverlayOpacity);

                WriteBool(key, "FlipEnabled", s.FlipEnabled);
                WriteInt(key, "AnimationSpeed", s.AnimationSpeed);
                WriteInt(key, "AnimationQuality", (int)s.AnimationQuality);

                WriteInt(key, "MonitorMode", (int)s.MonitorMode);
                key.SetValue("SelectedScreen", s.SelectedScreen, RegistryValueKind.String);
                WriteInt(key, "OtherMonitors", (int)s.OtherMonitors);
                WriteBool(key, "HideCursor", s.HideCursor);
                WriteInt(key, "WakeSensitivity", (int)s.WakeSensitivity);
                WriteInt(key, "Brightness", s.Brightness);

                WriteInt(key, "Language", (int)s.Language);
                // GlassPreference is an advanced hand-edited switch and is intentionally not written.
            }
        }

        private static void WriteInt(RegistryKey key, string name, int value)
        {
            key.SetValue(name, value, RegistryValueKind.DWord);
        }

        private static void WriteBool(RegistryKey key, string name, bool value)
        {
            key.SetValue(name, value ? 1 : 0, RegistryValueKind.DWord);
        }

        private static bool ReadBool(RegistryKey key, string name, bool fallback)
        {
            object value = key.GetValue(name);
            if (value == null) return fallback;
            try { return Convert.ToInt32(value) != 0; }
            catch { return fallback; }
        }

        private static int ReadInt(RegistryKey key, string name, int fallback)
        {
            object value = key.GetValue(name);
            if (value == null) return fallback;
            try { return Convert.ToInt32(value); }
            catch { return fallback; }
        }

        private static string ReadString(RegistryKey key, string name, string fallback)
        {
            object value = key.GetValue(name);
            string text = value as string;
            return text ?? fallback;
        }
    }
}
