using System;
using System.Runtime.InteropServices;

namespace SaatClock
{
    /// <summary>All P/Invoke declarations in one place. Every wrapper fails soft.</summary>
    internal static class NativeMethods
    {
        // ---------------------------------------------------------------- constants
        private const int GWL_STYLE = -16;
        private const long WS_CHILD = 0x40000000L;
        private const long WS_VISIBLE = 0x10000000L;
        private const long WS_POPUP = unchecked((long)0x80000000);
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;

        internal const int WM_NCHITTEST = 0x0084;
        internal const int WM_NCLBUTTONDOWN = 0x00A1;
        internal const int WM_ERASEBKGND = 0x0014;
        internal const int WM_DPICHANGED = 0x02E0;
        internal const int WM_ENTERSIZEMOVE = 0x0231;
        internal const int WM_EXITSIZEMOVE = 0x0232;
        internal const int WM_NCCALCSIZE = 0x0083;
        internal const int HTCLIENT = 1;
        internal const int HTCAPTION = 2;
        internal const int SRCCOPY = 0x00CC0020;
        internal const uint DIB_RGB_COLORS = 0;

        // ---------------------------------------------------------------- structures
        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MARGINS
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct BITMAPINFOHEADER
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OSVERSIONINFOEX
        {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        // ---------------------------------------------------------------- user32
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindow(IntPtr handle);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetClientRect(IntPtr handle, out RECT rect);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter,
            int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong", SetLastError = true)]
        private static extern int GetWindowLong32(IntPtr handle, int index);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr64(IntPtr handle, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong", SetLastError = true)]
        private static extern int SetWindowLong32(IntPtr handle, int index, int value);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr64(IntPtr handle, int index, IntPtr value);

        [DllImport("user32.dll")]
        internal static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        internal static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr handle, ref WindowCompositionAttributeData data);

        [DllImport("user32.dll")]
        internal static extern int SetWindowRgn(IntPtr handle, IntPtr region, bool redraw);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNumber, ref DEVMODE mode);

        // ---------------------------------------------------------------- gdi32
        [DllImport("gdi32.dll")]
        internal static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER header, uint usage,
            out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        internal static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll")]
        internal static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        internal static extern bool BitBlt(IntPtr dest, int x, int y, int width, int height,
            IntPtr source, int sourceX, int sourceY, int rop);

        // ---------------------------------------------------------------- dwmapi / ntdll / winmm
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr handle, ref MARGINS margins);

        [DllImport("dwmapi.dll")]
        private static extern int DwmIsCompositionEnabled(out bool enabled);

        [DllImport("ntdll.dll")]
        private static extern int RtlGetVersion(ref OSVERSIONINFOEX info);

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint milliseconds);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint milliseconds);

        // ---------------------------------------------------------------- preview window helpers
        internal static bool IsWindowHandleValid(IntPtr handle)
        {
            return handle != IntPtr.Zero && IsWindow(handle);
        }

        internal static void SetChildWindowStyle(IntPtr handle)
        {
            long style;
            if (IntPtr.Size == 8)
                style = GetWindowLongPtr64(handle, GWL_STYLE).ToInt64();
            else
                style = unchecked((uint)GetWindowLong32(handle, GWL_STYLE));

            style &= ~WS_POPUP;
            style |= WS_CHILD | WS_VISIBLE;

            if (IntPtr.Size == 8)
                SetWindowLongPtr64(handle, GWL_STYLE, new IntPtr(style));
            else
                SetWindowLong32(handle, GWL_STYLE, unchecked((int)style));
        }

        internal static void FitChildToParent(IntPtr child, IntPtr parent)
        {
            if (!IsWindowHandleValid(parent) || child == IntPtr.Zero) return;
            RECT rect;
            if (!GetClientRect(parent, out rect)) return;
            int width = Math.Max(1, rect.Right - rect.Left);
            int height = Math.Max(1, rect.Bottom - rect.Top);
            SetWindowPos(child, IntPtr.Zero, 0, 0, width, height,
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }

        /// <summary>Moves/resizes a top level window without activating it.</summary>
        internal static void SetBounds(IntPtr handle, int x, int y, int width, int height)
        {
            SetWindowPos(handle, IntPtr.Zero, x, y, width, height, SWP_NOZORDER | SWP_NOACTIVATE);
        }

        // ---------------------------------------------------------------- timers and display
        /// <summary>
        /// Requests 1 ms timer resolution. The return value must be passed to End so failed
        /// requests are never paired with an unmatched timeEndPeriod call.
        /// </summary>
        internal static bool BeginHighResolutionTimer()
        {
            try { return timeBeginPeriod(1) == 0; }
            catch (Exception) { return false; }
        }

        internal static void EndHighResolutionTimer(bool requestSucceeded)
        {
            if (!requestSucceeded) return;
            try { timeEndPeriod(1); }
            catch (Exception) { }
        }

        private static int cachedRefreshRate;

        /// <summary>Refresh rate of the primary display in Hz (60 if it cannot be read).</summary>
        internal static int GetDisplayRefreshRate()
        {
            if (cachedRefreshRate > 0) return cachedRefreshRate;
            int rate = 60;
            try
            {
                DEVMODE mode = new DEVMODE();
                mode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (EnumDisplaySettings(null, -1, ref mode) && mode.dmDisplayFrequency > 1)
                    rate = mode.dmDisplayFrequency;
            }
            catch (Exception) { }
            cachedRefreshRate = rate;
            return rate;
        }

        // ---------------------------------------------------------------- OS and DWM
        private static int cachedBuild = -1;

        /// <summary>Windows build number (e.g. 19045 for Windows 10 22H2, 22631 for Windows 11 23H2); 0 if unknown.</summary>
        internal static int GetWindowsBuild()
        {
            if (cachedBuild >= 0) return cachedBuild;
            int build = 0;
            try
            {
                OSVERSIONINFOEX info = new OSVERSIONINFOEX();
                info.dwOSVersionInfoSize = Marshal.SizeOf(typeof(OSVERSIONINFOEX));
                if (RtlGetVersion(ref info) == 0 && info.dwMajorVersion >= 10)
                    build = info.dwBuildNumber;
            }
            catch (Exception) { }
            cachedBuild = build;
            return build;
        }

        internal static bool IsCompositionEnabled()
        {
            try
            {
                bool enabled;
                return DwmIsCompositionEnabled(out enabled) == 0 && enabled;
            }
            catch (Exception)
            {
                return false;
            }
        }

        internal static bool SetDwmInt(IntPtr handle, int attribute, int value)
        {
            try { return DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)) == 0; }
            catch (Exception) { return false; }
        }

        internal static bool ExtendFrame(IntPtr handle, int left, int right, int top, int bottom)
        {
            try
            {
                MARGINS m = new MARGINS();
                m.Left = left; m.Right = right; m.Top = top; m.Bottom = bottom;
                return DwmExtendFrameIntoClientArea(handle, ref m) == 0;
            }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// Applies (or removes, state 0) a DWM accent such as blur-behind or acrylic.
        /// <paramref name="tintAbgr"/> is 0xAABBGGRR. Returns false when the API is unavailable.
        /// </summary>
        internal static bool SetAccent(IntPtr handle, int state, uint tintAbgr)
        {
            IntPtr buffer = IntPtr.Zero;
            try
            {
                AccentPolicy policy = new AccentPolicy();
                policy.AccentState = state;
                policy.AccentFlags = 2;
                policy.GradientColor = tintAbgr;

                int size = Marshal.SizeOf(typeof(AccentPolicy));
                buffer = Marshal.AllocHGlobal(size);
                Marshal.StructureToPtr(policy, buffer, false);

                WindowCompositionAttributeData data = new WindowCompositionAttributeData();
                data.Attribute = 19;    // WCA_ACCENT_POLICY
                data.Data = buffer;
                data.SizeOfData = size;
                return SetWindowCompositionAttribute(handle, ref data) != 0;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
