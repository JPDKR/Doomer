using System.Buffers.Binary;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Doomer.Services
{
    // Decodes the images in a WAD: Doom's own format, whose pixels are positions in a palette, or a PNG or JPG.
    public static class DoomGraphics
    {
        private const int MaxSide = 4096;

        // 256 colors of 3 bytes. A PLAYPAL has 14 palettes; the first is the normal one.
        public const int PaletteSize = 768;

        // Doom's screen is 200 pixels tall, shown on a 4:3 monitor, so its pixels are taller than they're wide.
        private const int ScreenHeight = 200;
        private const int ShownHeight = 240;

        public static bool IsDoomFormat(byte[] data) => !data.AsSpan().StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47]) &&
            !data.AsSpan().StartsWith((byte[])[0xFF, 0xD8, 0xFF]);

        // The image as it looks in the game. palette is only needed for Doom's format. Throws when it can't be read.
        public static Bitmap Decode(byte[] data, byte[]? palette)
        {
            using var image = IsDoomFormat(data)
                ? DecodePicture(data, palette ?? throw new ArgumentNullException(nameof(palette)))
                : DecodeFile(data);

            return image.Height == ScreenHeight
                ? ImageFileService.Resize(image, new Size(image.Width, ShownHeight))
                : new Bitmap(image);
        }

        private static Bitmap DecodeFile(byte[] data)
        {
            using var stream = new MemoryStream(data);
            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }

        // The width and height, two offsets that don't matter here, and where each column starts. A column is a run of
        // "posts": the row it starts at, its length, an unused byte, its pixels and another unused byte. 255 ends it. What no
        // post covers is transparent.
        private static Bitmap DecodePicture(byte[] data, byte[] palette)
        {
            if (data.Length < 8 || palette.Length < PaletteSize)
                throw new InvalidDataException();

            int width = BinaryPrimitives.ReadUInt16LittleEndian(data);
            int height = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2));

            if (width is 0 or > MaxSide || height is 0 or > MaxSide || data.Length < 8 + width * 4)
                throw new InvalidDataException();

            var pixels = new int[width * height];

            for (var x = 0; x < width; x++)
            {
                var at = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8 + x * 4));
                var top = -1;

                while (Byte(at) is var start && start != 255)
                {
                    // Past row 254, a start that doesn't go down counts from the previous one.
                    top = start <= top ? top + start : start;
                    var length = Byte(at + 1);

                    for (var i = 0; i < length; i++)
                    {
                        var color = Byte(at + 3 + i) * 3;

                        if (top + i < height)
                            pixels[(top + i) * width + x] = 255 << 24 | palette[color] << 16 | palette[color + 1] << 8 | palette[color + 2];
                    }

                    at += (uint)length + 4;
                }
            }

            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            var bits = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length);
            bitmap.UnlockBits(bits);
            return bitmap;

            int Byte(long position) => position < data.Length ? data[position] : throw new InvalidDataException();
        }
    }
}
