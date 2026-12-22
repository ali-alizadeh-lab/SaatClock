using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;

namespace SaatClock
{
    /// <summary>
    /// A 32-bit premultiplied-alpha bitmap that lives in a GDI DIB section: GDI+ draws into it
    /// through <see cref="Bitmap"/>, and the very same pixels (alpha channel included) can be
    /// copied to a window with BitBlt. This is what lets the compositor see the UI's transparency.
    /// </summary>
    internal sealed class DibSurface : IDisposable
    {
        public readonly int Width;
        public readonly int Height;
        public Bitmap Bitmap { get; private set; }

        private IntPtr hdc;
        private IntPtr hbitmap;
        private IntPtr previous;
        private IntPtr bits;

        public DibSurface(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);

            NativeMethods.BITMAPINFOHEADER header = new NativeMethods.BITMAPINFOHEADER();
            header.biSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
            header.biWidth = Width;
            header.biHeight = -Height;               // negative: top-down rows, like GDI+
            header.biPlanes = 1;
            header.biBitCount = 32;
            header.biCompression = 0;                // BI_RGB

            try
            {
                hdc = NativeMethods.CreateCompatibleDC(IntPtr.Zero);
                if (hdc == IntPtr.Zero) throw LastWin32Error();

                hbitmap = NativeMethods.CreateDIBSection(hdc, ref header, NativeMethods.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
                if (hbitmap == IntPtr.Zero || bits == IntPtr.Zero)
                    throw LastWin32Error();

                previous = NativeMethods.SelectObject(hdc, hbitmap);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1))
                {
                    previous = IntPtr.Zero;
                    throw LastWin32Error();
                }

                Bitmap = new Bitmap(Width, Height, Width * 4, PixelFormat.Format32bppPArgb, bits);
            }
            catch
            {
                try
                {
                    if (Bitmap != null) Bitmap.Dispose();
                }
                finally
                {
                    Bitmap = null;
                    Release();
                }
                throw;
            }
        }

        public void BlitTo(IntPtr destinationDc, Rectangle area)
        {
            area.Intersect(new Rectangle(0, 0, Width, Height));
            if (area.Width <= 0 || area.Height <= 0) return;
            NativeMethods.BitBlt(destinationDc, area.X, area.Y, area.Width, area.Height,
                hdc, area.X, area.Y, NativeMethods.SRCCOPY);
        }

        private static Win32Exception LastWin32Error()
        {
            int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            return error == 0 ? new Win32Exception() : new Win32Exception(error);
        }

        private void Release()
        {
            if (hdc != IntPtr.Zero && previous != IntPtr.Zero && previous != new IntPtr(-1))
                NativeMethods.SelectObject(hdc, previous);
            if (hbitmap != IntPtr.Zero) NativeMethods.DeleteObject(hbitmap);
            if (hdc != IntPtr.Zero) NativeMethods.DeleteDC(hdc);
            hdc = hbitmap = previous = bits = IntPtr.Zero;
        }

        public void Dispose()
        {
            try
            {
                if (Bitmap != null) Bitmap.Dispose();
            }
            finally
            {
                Bitmap = null;
                Release();
            }
        }
    }
}
