using Doomer.Services;
using System.Drawing;

namespace Doomer.Tests
{
    public class ThumbnailCacheTests : IDisposable
    {
        private static readonly Size Box = new(120, 90);

        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer thumbnails ").FullName;

        private string Thumbnails => Path.Combine(_folder, "thumbnails");

        private string ImagePath => Path.Combine(_folder, "Sigil.png");

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private static void WriteImage(string path, Color color, int width = 400, int height = 300)
        {
            using var image = new Bitmap(width, height);
            using (var graphics = Graphics.FromImage(image))
                graphics.Clear(color);
            image.Save(path);
        }

        private (Size Size, int Color) Load(Size? box = null)
        {
            using var icon = new ThumbnailCache(Thumbnails).Load(ImagePath, box ?? Box);
            return (icon.Size, icon.GetPixel(icon.Width / 2, icon.Height / 2).ToArgb());
        }

        [Fact]
        public void Load_ScalesTheImage_TheSameFromItsThumbnail()
        {
            WriteImage(ImagePath, Color.Red);

            Assert.Equal((Box, Color.Red.ToArgb()), Load());
            Assert.Single(Directory.GetFiles(Thumbnails));
            Assert.Equal((Box, Color.Red.ToArgb()), Load());
        }

        [Fact]
        public void Load_ReadsTheThumbnailInsteadOfTheImage()
        {
            WriteImage(ImagePath, Color.Red);
            Load();
            WriteImage(Directory.GetFiles(Thumbnails).Single(), Color.Blue, 120, 90);

            Assert.Equal(Color.Blue.ToArgb(), Load().Color);
        }

        [Fact]
        public void Load_ReadsAChangedImageAgain()
        {
            WriteImage(ImagePath, Color.Red);
            Load();
            WriteImage(ImagePath, Color.Lime);
            File.SetLastWriteTimeUtc(ImagePath, DateTime.UtcNow.AddMinutes(1));

            Assert.Equal(Color.Lime.ToArgb(), Load().Color);
        }

        [Fact]
        public void Load_MakesADamagedThumbnailAgain()
        {
            WriteImage(ImagePath, Color.Red);
            Load();
            File.WriteAllText(Directory.GetFiles(Thumbnails).Single(), "not an image");

            Assert.Equal(Color.Red.ToArgb(), Load().Color);
            Assert.Equal(Color.Red.ToArgb(), Load().Color);
        }

        [Fact]
        public void Load_WorksWhenThumbnailsCantBeSaved()
        {
            WriteImage(ImagePath, Color.Red);
            File.WriteAllText(Thumbnails, "a file where the folder should be");

            Assert.Equal(Color.Red.ToArgb(), Load().Color);
        }

        [Fact]
        public void Load_Throws_WhenItIsntAnImage()
        {
            File.WriteAllText(ImagePath, "not an image");

            Assert.ThrowsAny<Exception>(() => Load());
        }

        [Fact]
        public void RemoveUnused_KeepsOnlyWhatWasLoaded()
        {
            WriteImage(ImagePath, Color.Red);
            Load(new Size(60, 45));

            var cache = new ThumbnailCache(Thumbnails);
            cache.Load(ImagePath, Box).Dispose();
            cache.RemoveUnused();

            using var left = Image.FromFile(Directory.GetFiles(Thumbnails).Single());
            Assert.Equal(Box, left.Size);
        }
    }
}
