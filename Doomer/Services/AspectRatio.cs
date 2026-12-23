namespace Doomer.Services
{
    // The proportions of a size, to work out its height from a new width.
    public readonly record struct AspectRatio(int Width, int Height)
    {
        public int HeightFor(int width) =>
            (int)Math.Round((double)width * Height / Width, MidpointRounding.AwayFromZero);

        // The widths that, like their heights, are between min and max. Width and Height have to be too.
        public (int Min, int Max) WidthRange(int min, int max) =>
            (Math.Max(min, (int)Math.Ceiling((double)min * Width / Height)),
             Math.Min(max, (int)Math.Floor((double)max * Width / Height)));
    }
}
