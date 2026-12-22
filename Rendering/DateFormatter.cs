using System;
using System.Globalization;

namespace SaatClock
{
    /// <summary>Formats the date line (Persian or Gregorian) and the AM/PM marker.</summary>
    internal static class DateFormatter
    {
        private static readonly PersianCalendar Persian = new PersianCalendar();
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        private static readonly string[] PersianWeekdays =
            { "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه" };

        private static readonly string[] PersianMonths =
            { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
              "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };

        private static readonly char[] PersianDigitChars =
            { '۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹' };

        public static string Format(DateTime now, bool persian)
        {
            if (!persian)
                return now.ToString("ddd, MMM dd yyyy", English);

            try
            {
                int day = Persian.GetDayOfMonth(now);
                int month = Persian.GetMonth(now);
                int year = Persian.GetYear(now);
                string text = PersianWeekdays[(int)now.DayOfWeek] + "، " +
                              day.ToString("00", CultureInfo.InvariantCulture) + " " +
                              PersianMonths[month - 1] + " " +
                              year.ToString(CultureInfo.InvariantCulture);
                return ToPersianDigits(text);
            }
            catch (ArgumentOutOfRangeException)
            {
                // Dates outside the Persian calendar range: fall back to Gregorian.
                return now.ToString("ddd, MMM dd yyyy", English);
            }
        }

        public static string AmPm(DateTime now)
        {
            return now.Hour < 12 ? "AM" : "PM";
        }

        public static string ToPersianDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            char[] chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '0' && chars[i] <= '9')
                    chars[i] = PersianDigitChars[chars[i] - '0'];
            }
            return new string(chars);
        }
    }
}
