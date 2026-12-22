using System;
using System.Collections.Generic;
using System.Globalization;

namespace SaatClock
{
    /// <summary>English / Persian string table for the settings window.</summary>
    internal static class Loc
    {
        private static readonly Dictionary<string, string[]> Table = Create();

        public static bool Persian { get; private set; }

        /// <summary>True when the layout must be mirrored (right-to-left language).</summary>
        public static bool Rtl
        {
            get { return Persian; }
        }

        public static void Initialize(UiLanguage preference)
        {
            switch (preference)
            {
                case UiLanguage.Persian: Persian = true; break;
                case UiLanguage.English: Persian = false; break;
                default:
                    Persian = string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "fa",
                        StringComparison.OrdinalIgnoreCase);
                    break;
            }
        }

        public static string T(string key)
        {
            string[] pair;
            if (!Table.TryGetValue(key, out pair)) return key;
            return Persian ? pair[1] : pair[0];
        }

        /// <summary>Formats a number with the digits of the active language.</summary>
        public static string Num(int value)
        {
            string s = value.ToString(CultureInfo.InvariantCulture);
            return Persian ? DateFormatter.ToPersianDigits(s) : s;
        }

        public static string Percent(int value)
        {
            return Persian ? Num(value) + "٪" : value.ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static void Add(Dictionary<string, string[]> d, string key, string en, string fa)
        {
            d[key] = new[] { en, fa };
        }

        private static Dictionary<string, string[]> Create()
        {
            Dictionary<string, string[]> d = new Dictionary<string, string[]>();

            Add(d, "app.title", "SaatClock Settings", "تنظیمات SaatClock");
            Add(d, "nav.clock", "Clock", "ساعت");
            Add(d, "nav.appearance", "Appearance", "ظاهر");
            Add(d, "nav.background", "Background", "پس‌زمینه");
            Add(d, "nav.animation", "Animation", "انیمیشن");
            Add(d, "nav.display", "Display", "نمایشگر");
            Add(d, "nav.about", "About", "درباره");

            Add(d, "btn.ok", "OK", "تأیید");
            Add(d, "btn.apply", "Apply", "اعمال");
            Add(d, "btn.cancel", "Cancel", "انصراف");
            Add(d, "btn.browse", "Browse…", "انتخاب…");
            Add(d, "btn.resetbg", "Restore default black background", "بازگشت به پس‌زمینه مشکی پیش‌فرض");
            Add(d, "btn.resetall", "Restore all defaults", "بازگشت همه تنظیمات به پیش‌فرض");

            Add(d, "status.hint", "Changes are saved when you press Apply or OK.", "تغییرات با زدن «اعمال» یا «تأیید» ذخیره می‌شوند.");
            Add(d, "status.unsaved", "Unsaved changes", "تغییرات ذخیره‌نشده");
            Add(d, "status.saved", "Settings saved", "تنظیمات ذخیره شد");
            Add(d, "status.savefail", "Settings could not be saved", "ذخیره تنظیمات انجام نشد");
            Add(d, "status.defaults", "Defaults restored. Press Apply to keep them.", "تنظیمات پیش‌فرض برگشت. برای حفظ آن‌ها «اعمال» را بزنید.");

            Add(d, "preview.title", "Live preview", "پیش‌نمایش زنده");

            Add(d, "clock.format", "Time format", "قالب ساعت");
            Add(d, "clock.24h", "24-hour", "۲۴ ساعته");
            Add(d, "clock.12h", "12-hour", "۱۲ ساعته");
            Add(d, "clock.seconds", "Show seconds", "نمایش ثانیه");
            Add(d, "clock.date", "Show date", "نمایش تاریخ");
            Add(d, "clock.calendar", "Calendar", "نوع تقویم");
            Add(d, "clock.persian", "Persian", "شمسی");
            Add(d, "clock.gregorian", "Gregorian", "میلادی");
            Add(d, "clock.size", "Clock size", "اندازه ساعت");
            Add(d, "clock.position", "Clock position", "موقعیت ساعت");
            Add(d, "clock.spacing", "Digit spacing", "فاصله ارقام");

            Add(d, "app.theme", "Theme", "پوسته");
            Add(d, "theme.classic", "Classic Black", "مشکی کلاسیک");
            Add(d, "theme.graphite", "Graphite", "خاکستری تیره");
            Add(d, "theme.midnight", "Midnight Blue", "آبی تیره");
            Add(d, "theme.aqua", "Aqua", "آبی دریایی");
            Add(d, "theme.amber", "Amber", "کهربایی");
            Add(d, "theme.emerald", "Emerald", "زمردی");
            Add(d, "theme.crimson", "Crimson", "قرمز تیره");
            Add(d, "theme.ivory", "Ivory", "عاجی");
            Add(d, "theme.custom", "Custom", "سفارشی");
            Add(d, "app.digitcolor", "Digit color", "رنگ ارقام");
            Add(d, "app.cardcolor", "Card color", "رنگ کارت");
            Add(d, "app.radius", "Corner radius", "گردی گوشه‌ها");

            Add(d, "bg.type", "Background type", "نوع پس‌زمینه");
            Add(d, "bg.default", "Default black", "مشکی پیش‌فرض");
            Add(d, "bg.color", "Solid color", "رنگ ساده");
            Add(d, "bg.image", "Image", "تصویر");
            Add(d, "bg.file", "Image file", "فایل تصویر");
            Add(d, "bg.none", "No image selected", "تصویری انتخاب نشده");
            Add(d, "bg.fit", "Display mode", "حالت نمایش");
            Add(d, "bg.fill", "Fill", "پر کردن");
            Add(d, "bg.fitto", "Fit", "متناسب");
            Add(d, "bg.stretch", "Stretch", "کشیده");
            Add(d, "bg.center", "Center", "وسط");
            Add(d, "bg.tile", "Tile", "موزاییکی");
            Add(d, "bg.brightness", "Image brightness", "روشنایی تصویر");
            Add(d, "bg.overlay", "Dark overlay", "لایه تیره");
            Add(d, "bg.overlayopacity", "Overlay opacity", "شفافیت لایه تیره");
            Add(d, "bg.solidcolor", "Background color", "رنگ پس‌زمینه");
            Add(d, "bg.loading", "Loading image…", "در حال بارگذاری تصویر…");
            Add(d, "bg.loaded", "Image loaded", "تصویر بارگذاری شد");
            Add(d, "bg.err.notfound", "The image file was not found. A plain background is used instead.", "فایل تصویر پیدا نشد. به‌جای آن پس‌زمینه ساده نمایش داده می‌شود.");
            Add(d, "bg.err.access", "Access to the image file was denied.", "دسترسی به فایل تصویر ممکن نیست.");
            Add(d, "bg.err.unsupported", "This image format is not supported.", "قالب این تصویر پشتیبانی نمی‌شود.");
            Add(d, "bg.err.toolarge", "The image is too large to load.", "تصویر برای بارگذاری بیش از حد بزرگ است.");
            Add(d, "bg.err.failed", "The image could not be loaded.", "بارگذاری تصویر انجام نشد.");
            Add(d, "bg.err.nopath", "Choose an image file to use as background.", "برای پس‌زمینه یک فایل تصویر انتخاب کنید.");

            Add(d, "anim.flip", "Flip animation", "انیمیشن ورق‌زدن");
            Add(d, "anim.speed", "Animation speed", "سرعت انیمیشن");
            Add(d, "anim.smooth", "Smoothness", "نرمی حرکت");
            Add(d, "anim.eff", "Efficient", "کم‌مصرف");
            Add(d, "anim.bal", "Balanced", "متعادل");
            Add(d, "anim.max", "Maximum", "حداکثر");
            Add(d, "anim.hint", "Efficient runs at 30 fps, Balanced at 60 fps. Maximum targets your display refresh rate, clamped to 60–144 fps, and uses the highest rendering quality.", "کم‌مصرف با ۳۰ فریم و متعادل با ۶۰ فریم اجرا می‌شود. حداکثر با بالاترین کیفیت، نرخ تازه‌سازی نمایشگر را در بازه ۶۰ تا ۱۴۴ فریم بر ثانیه هدف می‌گیرد.");

            Add(d, "disp.mode", "Show clock on", "نمایش ساعت روی");
            Add(d, "disp.all", "All monitors", "همه نمایشگرها");
            Add(d, "disp.primary", "Primary only", "فقط اصلی");
            Add(d, "disp.selected", "Selected", "انتخاب‌شده");
            Add(d, "disp.screen", "Monitor", "نمایشگر");
            Add(d, "disp.others", "Other monitors", "سایر نمایشگرها");
            Add(d, "disp.blank", "Black", "سیاه");
            Add(d, "disp.leave", "Untouched", "بدون تغییر");
            Add(d, "disp.cursor", "Hide mouse cursor", "پنهان‌کردن نشانگر ماوس");
            Add(d, "disp.wake", "Wake sensitivity", "حساسیت خروج");
            Add(d, "disp.low", "Low", "کم");
            Add(d, "disp.medium", "Medium", "متوسط");
            Add(d, "disp.high", "High", "زیاد");
            Add(d, "disp.brightness", "Overall brightness", "روشنایی کلی");
            Add(d, "disp.hint", "The screensaver always covers the full screen of every monitor it uses.", "اسکرین‌سیور همیشه تمام صفحه هر نمایشگری را که استفاده می‌کند می‌پوشاند.");

            Add(d, "about.version", "Version", "نسخه");
            Add(d, "about.effect", "Window effect", "افکت پنجره");
            Add(d, "about.developer", "Developer", "توسعه‌دهنده");
            Add(d, "about.github", "GitHub", "گیت‌هاب");
            Add(d, "about.email", "Email", "ایمیل");
            Add(d, "about.effect.dwm", "Acrylic (Windows)", "آکریلیک (ویندوز)");
            Add(d, "about.effect.frosted", "Frosted glass", "شیشه مات");
            Add(d, "about.effect.solid", "Solid", "ساده");
            Add(d, "about.language", "Language", "زبان");
            Add(d, "about.lang.auto", "Auto", "خودکار");
            Add(d, "about.lang.en", "English", "English");
            Add(d, "about.lang.fa", "فارسی", "فارسی");
            Add(d, "about.text", "A customizable flip-clock screensaver for Windows. Make it yours with themes, smooth animations and custom backgrounds.", "یک اسکرین‌سیور ساعت فلیپ قابل شخصی‌سازی برای ویندوز؛ با پوسته‌های متنوع، انیمیشن روان و امکان انتخاب تصویر پس‌زمینه دلخواه.");
            Add(d, "about.link.error", "Windows could not open this link. Check your default browser or email app.", "ویندوز نتوانست این پیوند را باز کند. مرورگر یا برنامه پیش‌فرض ایمیل را بررسی کنید.");

            return d;
        }
    }
}
