using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;

namespace SaatClock
{
    internal enum ImageLoadError
    {
        None = 0,
        NoPath,
        NotFound,
        AccessDenied,
        Unsupported,
        TooLarge,
        Failed
    }

    /// <summary>A decoded, EXIF-corrected background image (or the reason it could not be loaded).</summary>
    internal sealed class LoadedBackground : IDisposable
    {
        public string Path;
        public Bitmap Image;
        public ImageLoadError Error;

        public bool IsValid
        {
            get { return Image != null; }
        }

        public void Dispose()
        {
            Bitmap bmp = Image;
            Image = null;
            if (bmp != null) bmp.Dispose();
        }
    }

    /// <summary>
    /// Loads background images safely: no file locks, no exceptions escaping, EXIF rotation applied,
    /// optional down-scaling to keep memory bounded, and a pixel limit against decompression bombs.
    /// </summary>
    internal static class ImageLoader
    {
        /// <summary>Upper bound for decoded images (about 460 MB as 32-bit pixels).</summary>
        public const long MaxPixels = 120000000L;

        public const string DialogFilter =
            "Images (*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff)|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|All files (*.*)|*.*";

        /// <param name="path">Image file path.</param>
        /// <param name="maxDimension">Longest side to keep (0 = keep the original size).</param>
        public static LoadedBackground Load(string path, int maxDimension)
        {
            LoadedBackground result = new LoadedBackground();
            result.Path = path;

            if (string.IsNullOrWhiteSpace(path))
            {
                result.Error = ImageLoadError.NoPath;
                return result;
            }

            try
            {
                if (!File.Exists(path))
                {
                    result.Error = ImageLoadError.NotFound;
                    return result;
                }

                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (Image source = Image.FromStream(stream, false, true))
                {
                    long pixels = (long)source.Width * source.Height;
                    if (pixels > MaxPixels || source.Width <= 0 || source.Height <= 0)
                    {
                        result.Error = ImageLoadError.TooLarge;
                        return result;
                    }

                    int width = source.Width;
                    int height = source.Height;
                    int longest = Math.Max(width, height);
                    if (maxDimension > 0 && longest > maxDimension)
                    {
                        double factor = (double)maxDimension / longest;
                        width = Math.Max(1, (int)Math.Round(width * factor));
                        height = Math.Max(1, (int)Math.Round(height * factor));
                    }

                    Bitmap bitmap = null;
                    try
                    {
                        bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
                        bitmap.SetResolution(96f, 96f);
                        using (Graphics g = Graphics.FromImage(bitmap))
                        using (ImageAttributes attributes = new ImageAttributes())
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.SmoothingMode = SmoothingMode.None;
                            attributes.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(source, new Rectangle(0, 0, width, height),
                                0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
                        }

                        ApplyExifOrientation(source, bitmap);
                        result.Image = bitmap;
                        bitmap = null;
                    }
                    catch (OutOfMemoryException)
                    {
                        result.Error = ImageLoadError.TooLarge;
                    }
                    finally
                    {
                        if (bitmap != null) bitmap.Dispose();
                    }
                }
            }
            catch (FileNotFoundException) { result.Error = ImageLoadError.NotFound; }
            catch (DirectoryNotFoundException) { result.Error = ImageLoadError.NotFound; }
            catch (UnauthorizedAccessException) { result.Error = ImageLoadError.AccessDenied; }
            catch (SecurityException) { result.Error = ImageLoadError.AccessDenied; }
            // GDI+ reports unknown or corrupt formats as ArgumentException / OutOfMemoryException.
            catch (ArgumentException) { result.Error = ImageLoadError.Unsupported; }
            catch (OutOfMemoryException) { result.Error = ImageLoadError.Unsupported; }
            catch (ExternalException) { result.Error = ImageLoadError.Unsupported; }
            catch (Exception) { result.Error = ImageLoadError.Failed; }

            if (result.Image == null && result.Error == ImageLoadError.None)
                result.Error = ImageLoadError.Failed;
            return result;
        }

        private static void ApplyExifOrientation(Image source, Bitmap bitmap)
        {
            try
            {
                if (Array.IndexOf(source.PropertyIdList, 0x0112) < 0) return;
                PropertyItem item = source.GetPropertyItem(0x0112);
                if (item == null || item.Value == null || item.Value.Length < 2) return;

                RotateFlipType transform;
                switch (BitConverter.ToUInt16(item.Value, 0))
                {
                    case 2: transform = RotateFlipType.RotateNoneFlipX; break;
                    case 3: transform = RotateFlipType.Rotate180FlipNone; break;
                    case 4: transform = RotateFlipType.RotateNoneFlipY; break;
                    case 5: transform = RotateFlipType.Rotate90FlipX; break;
                    case 6: transform = RotateFlipType.Rotate90FlipNone; break;
                    case 7: transform = RotateFlipType.Rotate270FlipX; break;
                    case 8: transform = RotateFlipType.Rotate270FlipNone; break;
                    default: return;
                }
                bitmap.RotateFlip(transform);
            }
            catch
            {
                // Missing or malformed metadata is not an error; show the image as stored.
            }
        }
    }
}
