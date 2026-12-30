using Doomer.Services;
using System.Drawing;

namespace Doomer.Tests
{
    public class WindowPlacementTests
    {
        private static readonly Rectangle[] Screens = [new(0, 0, 1920, 1040), new(1920, 0, 1280, 1000)];

        [Theory]
        [InlineData(100, 100, true)]
        [InlineData(-7, 0, true)]      // Snapped to the left: its invisible border is off the screen.
        [InlineData(2500, 200, true)]  // On the second screen.
        [InlineData(-1500, 100, false)] // On a screen to the left that isn't there anymore.
        [InlineData(3150, 100, false)] // Only a sliver shows.
        [InlineData(100, -200, false)] // The title bar is above the screen.
        [InlineData(100, 1035, false)] // The title bar is below it.
        public void IsReachable_NeedsTheTitleBarOnAScreen(int x, int y, bool expected) =>
            Assert.Equal(expected, new WindowPlacement(x, y, 900, 500, false).IsReachable(Screens));
    }
}
