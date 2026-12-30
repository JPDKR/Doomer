namespace Doomer.UI
{
    // Says on a WAD's button that a file it loads is missing, between the icons of its bottom corners.
    internal static class MissingFileNotice
    {
        // What a corner icon takes from the button's side, and its height.
        private const int SideSpace = 22;
        private const int Height = 18;

        public static void Draw(Graphics g, Rectangle button, string text, Font font)
        {
            var bounds = new Rectangle(button.Left + SideSpace, button.Bottom - Height - 3, button.Width - 2 * SideSpace, Height);

            if (bounds.Width <= 0)
                return;

            using (var shade = new SolidBrush(Theme.MissingFileShade))
                g.FillRectangle(shade, bounds);

            TextRenderer.DrawText(g, text, font, bounds, Theme.MissingFile,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}
