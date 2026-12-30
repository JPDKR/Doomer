namespace Doomer.Services
{
    // Where the main window was when it was closed. The bounds are the ones it has when it isn't maximized.
    public record WindowPlacement(int X, int Y, int Width, int Height, bool Maximized)
    {
        // Enough of the title bar to drag the window by.
        private const int GripWidth = 100;
        private const int GripHeight = 30;

        // Whether the window can be reached on these screens, which may not be the ones it was closed on.
        public bool IsReachable(IEnumerable<Rectangle> screens)
        {
            var titleBar = new Rectangle(X, Y, Width, GripHeight);

            return screens.Select(s => Rectangle.Intersect(s, titleBar)).Any(r => r.Width >= GripWidth && r.Height >= GripHeight / 2);
        }
    }
}
