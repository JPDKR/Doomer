using Doomer.Services;
using System.Drawing;
using System.Drawing.Imaging;

namespace Doomer.Tests
{
    public class ImageFileServiceTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer images ").FullName;

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private string CreateImage(string name)
        {
            var path = Path.Combine(_folder, name);
            using var bmp = new Bitmap(4, 4);
            bmp.Save(path, path.EndsWith(".jpg") ? ImageFormat.Jpeg : ImageFormat.Png);
            return path;
        }

        [Theory]
        [InlineData(240, 100, 120, 50)]   // wider than the box: fills its width
        [InlineData(100, 200, 50, 100)]   // taller than the box: fills its height
        [InlineData(60, 50, 120, 100)]    // same proportions: fills the box
        [InlineData(1000, 1, 120, 1)]     // never shrinks a side to nothing
        public void FitWithin_KeepsTheImagesProportions(int width, int height, int expectedWidth, int expectedHeight)
        {
            Assert.Equal(new Size(expectedWidth, expectedHeight),
                ImageFileService.FitWithin(new Size(width, height), new Size(120, 100)));
        }

        // A 3 x 2 lossless image: red, half transparent on its left column.
        private string CreateWebP(string name)
        {
            using var pixels = new SkiaSharp.SKBitmap(new SkiaSharp.SKImageInfo(3, 2, SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Unpremul));
            for (var x = 0; x < 3; x++)
                for (var y = 0; y < 2; y++)
                    pixels.SetPixel(x, y, new SkiaSharp.SKColor(255, 0, 0, (byte)(x == 0 ? 128 : 255)));

            var path = Path.Combine(_folder, name);
            using var file = File.Create(path);
            using var pixmap = pixels.PeekPixels();
            Assert.True(pixmap.Encode(file, new SkiaSharp.SKWebpEncoderOptions(SkiaSharp.SKWebpEncoderCompression.Lossless, 100)));
            return path;
        }

        [Theory]
        [InlineData("icon.webp")]
        [InlineData("really webp.png")]
        public void Load_ReadsWebPWhateverItsExtension(string name)
        {
            var path = CreateWebP(name);
            Assert.True(ImageFileService.IsValidImage(path));

            using var image = (Bitmap)ImageFileService.Load(path);
            Assert.Equal(new Size(3, 2), image.Size);
            Assert.Equal(Color.FromArgb(255, 255, 0, 0).ToArgb(), image.GetPixel(2, 1).ToArgb());
            Assert.Equal(128, image.GetPixel(0, 0).A);

            // Nothing keeps the file open.
            File.Delete(path);
        }

        [Fact]
        public void Save_ConvertsWebPToTheConfiguredFormat()
        {
            var destination = Path.Combine(_folder, "Sigil.png");
            ImageFileService.Save(CreateWebP("icon.webp"), destination, move: true);

            using var image = Image.FromFile(destination);
            Assert.Equal(ImageFormat.Png, image.RawFormat);
            Assert.False(File.Exists(Path.Combine(_folder, "icon.webp")));
        }

        [Fact]
        public void IsValidImage_RejectsADamagedWebP()
        {
            var path = Path.Combine(_folder, "bad.webp");
            File.WriteAllBytes(path, [.. "RIFF"u8, 9, 0, 0, 0, .. "WEBPVP8 "u8, 1, 2, 3]);
            Assert.False(ImageFileService.IsValidImage(path));
        }

        [Fact]
        public void ResizeToFit_ReturnsAnImageOfTheFittedSize()
        {
            using var source = new Bitmap(400, 100);
            using var icon = ImageFileService.ResizeToFit(source, new Size(120, 100));
            Assert.Equal(new Size(120, 30), icon.Size);
        }

        [Fact]
        public void Save_Copy_KeepsTheSourceAndReplacesTheDestination()
        {
            var source = CreateImage("new.png");
            var destination = Path.Combine(_folder, "Sigil.png");
            File.WriteAllText(destination, "old icon");

            ImageFileService.Save(source, destination, move: false);

            Assert.True(File.Exists(source));
            Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(destination));
        }

        [Fact]
        public void Save_Move_ReencodesToTheDestinationsFormat()
        {
            var source = CreateImage("picked.jpg");
            var destination = Path.Combine(_folder, "Sigil.png");

            ImageFileService.Save(source, destination, move: true);

            Assert.False(File.Exists(source));
            using var saved = Image.FromFile(destination);
            Assert.Equal(ImageFormat.Png, saved.RawFormat);
        }

        [Fact]
        public void IsValidImage_RejectsNonImages()
        {
            var text = Path.Combine(_folder, "notes.png");
            File.WriteAllText(text, "not an image");

            Assert.True(ImageFileService.IsValidImage(CreateImage("ok.png")));
            Assert.False(ImageFileService.IsValidImage(text));
        }
    }
}
