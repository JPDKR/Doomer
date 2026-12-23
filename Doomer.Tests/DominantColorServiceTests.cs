using Doomer.Services;
using System.Drawing;

namespace Doomer.Tests
{
    public class DominantColorServiceTests
    {
        // An image made of vertical stripes, each as wide as its share.
        private static Bitmap Stripes(params (Color Color, int Width)[] stripes)
        {
            var bitmap = new Bitmap(stripes.Sum(s => s.Width), 10);
            using var graphics = Graphics.FromImage(bitmap);
            var x = 0;
            foreach (var (color, width) in stripes)
            {
                using var brush = new SolidBrush(color);
                graphics.FillRectangle(brush, x, 0, width, 10);
                x += width;
            }
            return bitmap;
        }

        private static readonly Color Orange = Color.FromArgb(230, 120, 20);
        private static readonly Color Blue = Color.FromArgb(20, 60, 230);

        [Fact]
        public void Find_IgnoresBlackWhiteAndGrayEvenWhenTheyCoverMore()
        {
            using var image = Stripes((Color.Black, 50), (Color.White, 15), (Color.Gray, 15), (Orange, 20));
            Assert.Equal(Orange, DominantColorService.Find(image));
        }

        [Fact]
        public void Find_PicksTheColorThatCoversMore()
        {
            using var image = Stripes((Orange, 60), (Blue, 40));
            Assert.Equal(Orange, DominantColorService.Find(image));
        }

        [Fact]
        public void Find_JoinsRedsFromBothEndsOfTheHueCircle()
        {
            using var image = Stripes((Color.FromArgb(230, 0, 20), 30), (Color.FromArgb(230, 20, 0), 30), (Blue, 40));
            Assert.Equal(Color.FromArgb(230, 10, 10), DominantColorService.Find(image));
        }

        [Fact]
        public void Find_ReturnsNullWithoutColor()
        {
            using var gray = Stripes((Color.Black, 50), (Color.Gray, 30), (Color.White, 20));
            using var transparent = new Bitmap(10, 10);
            Assert.Null(DominantColorService.Find(gray));
            Assert.Null(DominantColorService.Find(transparent));
        }
    }
}
