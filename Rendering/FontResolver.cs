using System;
using System.Drawing;

namespace SaatClock
{
    /// <summary>
    /// Finds the first installed font family from a list of candidates, so the clock looks
    /// as good as possible on the user's machine and always has a safe fallback.
    /// </summary>
    internal static class FontResolver
    {
        private static FontFamily digitFamily;
        private static bool digitIsSemiBold;
        private static FontFamily textFamily;

        /// <summary>Family used for the big flip digits (shared for the process lifetime).</summary>
        public static FontFamily DigitFamily
        {
            get { EnsureResolved(); return digitFamily; }
        }

        /// <summary>True when the family is a named semi-bold instance and needs no Bold flag.</summary>
        public static bool DigitFamilyIsSemiBold
        {
            get { EnsureResolved(); return digitIsSemiBold; }
        }

        public static FontFamily TextFamily
        {
            get { EnsureResolved(); return textFamily; }
        }

        public static bool IsInstalled(string name)
        {
            return Find(name) != null;
        }

        public static FontFamily Find(string name)
        {
            try
            {
                foreach (FontFamily family in FontFamily.Families)
                {
                    if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                        return family;
                }
            }
            catch
            {
                // Font enumeration can fail on locked-down systems; callers fall back.
            }
            return null;
        }

        private static void EnsureResolved()
        {
            if (digitFamily != null && textFamily != null) return;

            string[] digitCandidates =
            {
                "Bahnschrift SemiBold Condensed",
                "Bahnschrift SemiBold",
                "Segoe UI Semibold",
                "Segoe UI",
                "Arial"
            };

            foreach (string name in digitCandidates)
            {
                FontFamily found = Find(name);
                if (found == null) continue;
                digitFamily = found;
                digitIsSemiBold = name.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  name.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) >= 0;
                break;
            }
            if (digitFamily == null)
            {
                digitFamily = FontFamily.GenericSansSerif;
                digitIsSemiBold = false;
            }

            textFamily = Find("Segoe UI") ?? Find("Arial") ?? FontFamily.GenericSansSerif;
        }
    }
}
