using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Doomer.Services
{
    // Finds the color that stands out the most in an image, to use as the background of its button.
    public static class DominantColorService
    {
        private const int HueBins = 24;

        // Of the image's visible pixels, how much color there has to be for it not to count as black and white.
        private const double MinColorfulness = 0.02;

        // The hue with the most color in it, averaged over its pixels, or null for an image without color (or fully
        // transparent). Pixels weigh by how colorful they are: most icons are largely black or gray, which would
        // win if every pixel counted the same.
        public static Color? Find(Bitmap image)
        {
            var weights = new double[HueBins];
            var reds = new double[HueBins];
            var greens = new double[HueBins];
            var blues = new double[HueBins];
            double visible = 0;
            double colorfulness = 0;

            foreach (var argb in ReadPixels(image))
            {
                var color = Color.FromArgb(argb);
                var alpha = color.A / 255.0;
                var chroma = (Math.Max(color.R, Math.Max(color.G, color.B)) - Math.Min(color.R, Math.Min(color.G, color.B))) / 255.0;
                visible += alpha;
                colorfulness += alpha * chroma * chroma;

                // Cubed, so vivid pixels outweigh the more numerous dark or barely tinted ones: a sun's orange
                // over the dark red smoke around it.
                var weight = alpha * chroma * chroma * chroma;
                if (weight == 0)
                    continue;

                var bin = (int)(color.GetHue() / 360 * HueBins) % HueBins;
                weights[bin] += weight;
                reds[bin] += weight * color.R;
                greens[bin] += weight * color.G;
                blues[bin] += weight * color.B;
            }

            if (visible == 0 || colorfulness / visible < MinColorfulness)
                return null;

            // Each hue counts with its neighbors, so a color that falls between two bins isn't split. Hues go in a circle.
            static double Around(double[] values, int bin) =>
                values[(bin + HueBins - 1) % HueBins] + values[bin] + values[(bin + 1) % HueBins];

            var best = Enumerable.Range(0, HueBins).MaxBy(bin => Around(weights, bin));
            var total = Around(weights, best);

            return Color.FromArgb((int)Math.Round(Around(reds, best) / total),
                                  (int)Math.Round(Around(greens, best) / total),
                                  (int)Math.Round(Around(blues, best) / total));
        }

        private static int[] ReadPixels(Bitmap image)
        {
            var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                // At 32 bits per pixel the rows have no padding between them.
                var pixels = new int[image.Width * image.Height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                return pixels;
            }
            finally
            {
                image.UnlockBits(data);
            }
        }
    }
}
