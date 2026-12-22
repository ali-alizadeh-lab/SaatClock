using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// Runs the screensaver (/s): creates one window per monitor according to the display
    /// settings, shares one decoded background image between them, and shuts everything down
    /// (windows, image, cursor) as soon as any window reports user input.
    /// </summary>
    internal sealed class ScreenSaverContext : ApplicationContext
    {
        private readonly List<ScreenSaverForm> forms = new List<ScreenSaverForm>();
        private readonly LoadedBackground background;
        private readonly bool cursorHidden;
        private bool exiting;

        public ScreenSaverContext(ClockSettings settings)
        {
            ClockSettings s = settings.Clone();
            s.Normalize();

            List<Screen> clockScreens = new List<Screen>();
            List<Screen> blankScreens = new List<Screen>();
            ChooseScreens(s, clockScreens, blankScreens);

            background = LoadBackground(s, clockScreens);

            if (s.HideCursor)
            {
                Cursor.Hide();
                cursorHidden = true;
            }

            foreach (Screen screen in clockScreens)
                forms.Add(CreateForm(screen, s, background, true));
            foreach (Screen screen in blankScreens)
                forms.Add(CreateForm(screen, s, null, false));

            if (forms.Count > 0)
                MainForm = forms[0];

            foreach (ScreenSaverForm form in forms)
                form.Show();
        }

        private ScreenSaverForm CreateForm(Screen screen, ClockSettings settings, LoadedBackground image, bool clock)
        {
            ScreenSaverForm form = new ScreenSaverForm(screen, settings, image, clock);
            form.ExitRequested += OnExitRequested;
            return form;
        }

        private static void ChooseScreens(ClockSettings s, List<Screen> clock, List<Screen> blank)
        {
            Screen[] all = null;
            try { all = Screen.AllScreens; }
            catch (Exception) { }
            if (all == null || all.Length == 0) all = new[] { Screen.PrimaryScreen };

            Screen primary = Screen.PrimaryScreen ?? all[0];
            Screen chosen = null;

            if (s.MonitorMode == MonitorMode.SelectedMonitor)
            {
                foreach (Screen screen in all)
                {
                    if (string.Equals(screen.DeviceName, s.SelectedScreen, StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = screen;
                        break;
                    }
                }
            }
            if (chosen == null && s.MonitorMode != MonitorMode.AllMonitors) chosen = primary;

            foreach (Screen screen in all)
            {
                if (s.MonitorMode == MonitorMode.AllMonitors || screen == chosen)
                    clock.Add(screen);
                else if (s.OtherMonitors == OtherMonitorsBehavior.Blank)
                    blank.Add(screen);
            }
        }

        private static LoadedBackground LoadBackground(ClockSettings s, List<Screen> clockScreens)
        {
            if (s.BackgroundType != BackgroundKind.Image) return null;

            int largest = 0;
            foreach (Screen screen in clockScreens)
                largest = Math.Max(largest, Math.Max(screen.Bounds.Width, screen.Bounds.Height));

            // Centre and tile show the image pixel for pixel, so they must not be down-scaled.
            bool pixelExact = s.BackgroundFit == BackgroundFit.Center || s.BackgroundFit == BackgroundFit.Tile;
            int limit = pixelExact ? 0 : Math.Max(1280, largest * 2);
            return ImageLoader.Load(s.BackgroundImagePath, limit);
        }

        private void OnExitRequested(object sender, EventArgs e)
        {
            if (!exiting) ExitThread();
        }

        protected override void ExitThreadCore()
        {
            if (exiting)
            {
                base.ExitThreadCore();
                return;
            }

            exiting = true;
            foreach (ScreenSaverForm form in forms)
            {
                try
                {
                    if (!form.IsDisposed) form.Close();
                }
                catch (Exception)
                {
                    // Keep shutting down even if one window misbehaves.
                }
            }
            foreach (ScreenSaverForm form in forms)
            {
                try { form.Dispose(); } catch (Exception) { }
            }
            forms.Clear();

            if (background != null) background.Dispose();
            if (cursorHidden) Cursor.Show();
            base.ExitThreadCore();
        }
    }
}
