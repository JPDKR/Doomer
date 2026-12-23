using Doomer.Services;

namespace Doomer.Tests
{
    public class AspectRatioTests
    {
        [Theory]
        [InlineData(120, 100, 240, 200)]
        [InlineData(120, 100, 120, 100)]
        [InlineData(100, 100, 77, 77)]
        [InlineData(100, 150, 50, 75)]
        [InlineData(120, 100, 40, 33)]
        public void HeightFor_KeepsTheProportions(int width, int height, int newWidth, int expected)
        {
            Assert.Equal(expected, new AspectRatio(width, height).HeightFor(newWidth));
        }

        [Theory]
        [InlineData(120, 100)]
        [InlineData(100, 120)]
        [InlineData(100, 100)]
        [InlineData(500, 32)]
        [InlineData(32, 500)]
        [InlineData(333, 77)]
        public void WidthRange_KeepsBothSidesWithinTheLimits(int width, int height)
        {
            var ratio = new AspectRatio(width, height);
            var (min, max) = ratio.WidthRange(32, 500);

            Assert.InRange(width, min, max);
            Assert.InRange(min, 32, 500);
            Assert.InRange(max, 32, 500);
            Assert.InRange(ratio.HeightFor(min), 32, 500);
            Assert.InRange(ratio.HeightFor(max), 32, 500);
        }
    }
}
