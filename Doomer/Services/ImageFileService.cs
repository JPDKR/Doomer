using Doomer.Resources;
using SkiaSharp;
using System.Drawing.Imaging;

namespace Doomer.Services
{
    public static class ImageFileService
    {
        public static string FileFilter => $"{Strings.FileFilterImages}|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|{Strings.FileFilterAll}|*.*";

        // An image file of any format Windows Forms reads, or WebP, going by what's in it: a WebP image is often saved
        // from the web as .png or .jpg. Throws when it isn't one.
        public static Image Load(string path) => IsWebP(path) ? LoadWebP(path) : Image.FromFile(path);

        // "RIFF", the file's size and "WEBP".
        private static bool IsWebP(string path)
        {
            Span<byte> header = stackalloc byte[12];
            using var file = File.OpenRead(path);
            return file.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) == header.Length &&
                header[..4].SequenceEqual("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8);
        }

        private static Bitmap LoadWebP(string path)
        {
            using var file = File.OpenRead(path);
            using var codec = SKCodec.Create(file) ?? throw new InvalidDataException(path);
            using var pixels = SKBitmap.Decode(codec, new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul))
                ?? throw new InvalidDataException(path);

            // A bitmap over Skia's pixels, copied since those go away with it.
            using var shared = new Bitmap(pixels.Width, pixels.Height, pixels.RowBytes, PixelFormat.Format32bppArgb, pixels.GetPixels());
            return new Bitmap(shared);
        }

        public static bool IsValidImage(string path)
        {
            try
            {
                using var _ = Load(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The largest size with the image's proportions that fits in the box, at least one pixel each way.
        public static Size FitWithin(Size image, Size box)
        {
            if (image.Width <= 0 || image.Height <= 0)
                return box;

            var scale = Math.Min((double)box.Width / image.Width, (double)box.Height / image.Height);
            return new Size(Math.Max(1, (int)Math.Round(image.Width * scale)),
                            Math.Max(1, (int)Math.Round(image.Height * scale)));
        }

        // A copy of the image scaled to fit in the box without stretching it; the button centers it.
        public static Bitmap ResizeToFit(Image image, Size box)
        {
            return Resize(image, FitWithin(image.Size, box));
        }

        // A copy of the image stretched to a size.
        public static Bitmap Resize(Image image, Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            graphics.DrawImage(image, 0, 0, size.Width, size.Height);
            return bitmap;
        }

        // Puts the image in the images folder named after the WAD, replacing the one there. If its format
        // differs from the configured extension, it's re-encoded so the icon loads correctly. A moved
        // image is gone from where it was; a copied one (e.g. picked from the user's own files) stays.
        public static void Save(string source, string destination, bool move)
        {
            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                return;

            var sourceExt = Path.GetExtension(source);
            var destExt = Path.GetExtension(destination);

            if (string.Equals(sourceExt, destExt, StringComparison.OrdinalIgnoreCase))
            {
                if (move)
                    File.Move(source, destination, overwrite: true);
                else
                    File.Copy(source, destination, overwrite: true);
                return;
            }

            using (var img = Load(source))
                img.Save(destination, GetImageFormat(destExt));

            if (move)
                File.Delete(source);
        }

        private static ImageFormat GetImageFormat(string extension) => extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            _ => ImageFormat.Png
        };
    }
}
