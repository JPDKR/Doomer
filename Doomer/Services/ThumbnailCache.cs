using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text;

namespace Doomer.Services
{
    // Keeps the icons already scaled to their buttons, since reading the full images (often several MB each) every time
    // the list loads is slow. One instance is used per load, so it knows which thumbnails are still in use.
    public class ThumbnailCache(string folder)
    {
        private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

        // The image scaled to fit in the box, from its thumbnail if it has one. Throws when it isn't an image.
        public Bitmap Load(string imagePath, Size box)
        {
            var thumbnail = Path.Combine(folder, GetFileName(imagePath, box));
            _used.Add(thumbnail);

            if (TryRead(thumbnail) is { } saved)
                return saved;

            using var image = ImageFileService.Load(imagePath);
            var icon = ImageFileService.ResizeToFit(image, box);
            TrySave(icon, thumbnail);
            return icon;
        }

        // Deletes the thumbnails this instance didn't load: of deleted or changed images, or of another size.
        public void RemoveUnused()
        {
            try
            {
                if (!Directory.Exists(folder))
                    return;

                foreach (var file in Directory.EnumerateFiles(folder).Where(f => !_used.Contains(f)))
                    TempFileService.TryDelete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        // Changes with the image and the size, so a thumbnail is never out of date.
        private static string GetFileName(string imagePath, Size box)
        {
            var file = new FileInfo(imagePath);
            var key = $"{file.FullName.ToUpperInvariant()}|{file.Length}|{file.LastWriteTimeUtc.Ticks}|{box.Width}x{box.Height}";
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + ".png";
        }

        // Null when there's none or it's damaged, and then it's made again.
        private static Bitmap? TryRead(string thumbnail)
        {
            if (!File.Exists(thumbnail))
                return null;

            try
            {
                // Copied, since the file stays open as long as the image read from it.
                using var image = Image.FromFile(thumbnail);
                return new Bitmap(image);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Without it the icon is only slower to load next time.
        private void TrySave(Bitmap icon, string thumbnail)
        {
            var temp = $"{thumbnail}.{Guid.NewGuid():N}.tmp";

            try
            {
                Directory.CreateDirectory(folder);
                icon.Save(temp, ImageFormat.Png);
                File.Move(temp, thumbnail, overwrite: true);
            }
            catch (Exception)
            {
                TempFileService.TryDelete(temp);
            }
        }
    }
}
