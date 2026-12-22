using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace SaatClock
{
    internal static class Program
    {
        /// <summary>Window handle passed by Windows as /c:HWND, used as dialog owner.</summary>
        private sealed class Win32Owner : IWin32Window
        {
            private readonly IntPtr handle;
            public Win32Owner(IntPtr handle) { this.handle = handle; }
            public IntPtr Handle { get { return handle; } }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string command = args.Length > 0 ? args[0].Trim() : string.Empty;
            ClockSettings settings = SettingsStore.Load();

            // /p (preview inside the Screen Saver Settings dialog)
            if (IsPreviewCommand(command))
            {
                IntPtr parent = ParseHandle(args, command);
                if (parent != IntPtr.Zero && NativeMethods.IsWindow(parent))
                    RunQuiet(delegate { Application.Run(new PreviewHostForm(parent, settings)); });
                return;      // an invalid preview window is simply nothing to draw into
            }

            // /s (run the screensaver)
            if (IsCommand(command, "/s", "-s"))
            {
                bool owned;
                using (Mutex single = new Mutex(true, @"Local\SaatClock.ScreenSaver", out owned))
                {
                    if (!owned) return;         // already running in this session
                    try
                    {
                        RunQuiet(delegate { Application.Run(new ScreenSaverContext(settings)); });
                    }
                    finally
                    {
                        single.ReleaseMutex();
                    }
                }
                return;
            }

            // /c, /c:HWND, or launching the .scr directly: settings.
            RunSettings(settings, ParseHandle(args, command));
        }

        private static void RunSettings(ClockSettings settings, IntPtr ownerHandle)
        {
            using (SettingsForm form = new SettingsForm(settings))
            {
                if (ownerHandle != IntPtr.Zero && NativeMethods.IsWindow(ownerHandle))
                {
                    form.StartPosition = FormStartPosition.CenterParent;
                    form.ShowDialog(new Win32Owner(ownerHandle));
                }
                else
                {
                    form.StartPosition = FormStartPosition.CenterScreen;
                    Application.Run(form);
                }
            }
        }

        /// <summary>A screensaver must never show an error dialog over a locked-away desktop.</summary>
        private static void RunQuiet(Action run)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate { Environment.Exit(1); };
            try
            {
                run();
            }
            catch (Exception)
            {
                Environment.Exit(1);
            }
        }

        private static bool IsCommand(string value, string slash, string dash)
        {
            return string.Equals(value, slash, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, dash, StringComparison.OrdinalIgnoreCase) ||
                   value.StartsWith(slash + ":", StringComparison.OrdinalIgnoreCase) ||
                   value.StartsWith(dash + ":", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPreviewCommand(string value)
        {
            return IsCommand(value, "/p", "-p");
        }

        /// <summary>Reads the window handle from "/p:123", "/c:123", "/p 123" or "/p 0x7B".</summary>
        private static IntPtr ParseHandle(string[] args, string command)
        {
            string value = null;
            int colon = command.IndexOf(':');
            if (colon >= 0 && colon < command.Length - 1)
                value = command.Substring(colon + 1);
            else if (args.Length > 1)
                value = args[1];

            if (string.IsNullOrWhiteSpace(value))
                return IntPtr.Zero;

            value = value.Trim();
            long handle;
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (long.TryParse(value.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out handle))
                    return new IntPtr(handle);
            }
            else if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out handle))
            {
                return new IntPtr(handle);
            }

            return IntPtr.Zero;
        }
    }
}
