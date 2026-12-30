using Doomer.Options;
using Doomer.Services;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text;

namespace Doomer.Tests
{
    public class TitleScreenServiceTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer title ").FullName;

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        // Color 1 is red, 2 is green and the rest are black.
        private static byte[] Palette()
        {
            var palette = new byte[768 * 14];
            palette[3] = 255;
            palette[7] = 255;
            return palette;
        }

        // Every column has one post per color, of up to 100 rows each, from the top.
        private static byte[] Picture(int width, int height, params byte[] colors)
        {
            var column = new List<byte>();
            for (var i = 0; i < colors.Length; i++)
                column.AddRange([(byte)(i * 100), 100, 0, .. Enumerable.Repeat(colors[i], 100), 0]);
            column.Add(255);

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write((ushort)width);
            writer.Write((ushort)height);
            writer.Write(0);
            for (var x = 0; x < width; x++)
                writer.Write(8 + width * 4);
            writer.Write(column.ToArray());
            return stream.ToArray();
        }

        private static byte[] Png(int width, int height, Color color)
        {
            using var image = new Bitmap(width, height);
            using (var graphics = Graphics.FromImage(image))
                graphics.Clear(color);
            using var stream = new MemoryStream();
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }

        private string WriteWad(string name, params (string Name, byte[] Data)[] lumps)
        {
            var path = Path.Combine(_folder, name);
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write("PWAD"u8);
            writer.Write(lumps.Length);
            writer.Write(12 + lumps.Sum(l => l.Data.Length));
            foreach (var lump in lumps)
                writer.Write(lump.Data);
            var offset = 12;
            foreach (var lump in lumps)
            {
                writer.Write(offset);
                writer.Write(lump.Data.Length);
                writer.Write(Encoding.ASCII.GetBytes(lump.Name.PadRight(8, '\0')));
                offset += lump.Data.Length;
            }

            return path;
        }

        [Fact]
        public void Find_DecodesDoomsFormat_AsTallAsTheGameShowsIt()
        {
            var wad = WriteWad("a.wad", ("PLAYPAL", Palette()), ("TITLEPIC", Picture(320, 200, 1, 2)));

            using var title = TitleScreenService.Find([wad], [wad]);

            Assert.NotNull(title);
            Assert.Equal(new Size(320, 240), title.Size);
            Assert.Equal(Color.Red.ToArgb(), title.GetPixel(160, 50).ToArgb());
            Assert.Equal(Color.Lime.ToArgb(), title.GetPixel(160, 190).ToArgb());
        }

        [Fact]
        public void Find_TakesThePaletteFromAnotherFile_AndNeedsOne()
        {
            var wad = WriteWad("a.wad", ("TITLEPIC", Picture(320, 200, 1, 2)));
            var iwad = WriteWad("doom2.wad", ("PLAYPAL", Palette()));

            Assert.Null(TitleScreenService.Find([wad], [wad]));

            using var title = TitleScreenService.Find([wad], [wad, iwad]);
            Assert.NotNull(title);
        }

        [Fact]
        public void Find_LeavesWhatThePictureDoesntCoverTransparent()
        {
            var wad = WriteWad("a.wad", ("PLAYPAL", Palette()), ("TITLEPIC", Picture(64, 128, 1)));

            using var title = TitleScreenService.Find([wad], [wad]);

            Assert.Equal(new Size(64, 128), title!.Size);
            Assert.Equal(Color.Red.ToArgb(), title.GetPixel(10, 99).ToArgb());
            Assert.Equal(0, title.GetPixel(10, 100).A);
        }

        [Fact]
        public void Find_ReadsAPngWithoutAPalette()
        {
            var wad = WriteWad("a.wad", ("TITLEPIC", Png(640, 480, Color.Blue)));

            using var title = TitleScreenService.Find([wad], []);

            Assert.Equal(new Size(640, 480), title!.Size);
            Assert.Equal(Color.Blue.ToArgb(), title.GetPixel(5, 5).ToArgb());
        }

        [Theory]
        [InlineData("TITLEPIC.png", true)]
        [InlineData("graphics/titlepic.png", true)]
        [InlineData("textures/titlepic.png", false)]
        public void Find_ReadsAPk3(string entry, bool found)
        {
            var path = Path.Combine(_folder, "a.pk3");
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            using (var stream = zip.CreateEntry(entry).Open())
                stream.Write(Png(320, 200, Color.Blue));

            using var title = TitleScreenService.Find([path], []);

            Assert.Equal(found, title is not null);
        }

        [Fact]
        public void Find_IsNull_WithoutATitleScreenOrWithADamagedOne()
        {
            var truncated = Picture(320, 200, 1, 2)[..1400];
            var none = WriteWad("none.wad", ("PLAYPAL", Palette()), ("MAP01", []));

            Assert.Null(TitleScreenService.Find([none, Path.Combine(_folder, "gone.wad")], [none]));

            foreach (var data in new[] { truncated, [1, 2, 3], [0, 0, 0, 0, 0, 0, 0, 0, 0], [0x89, 0x50, 0x4E, 0x47, 1, 2] })
                Assert.Null(TitleScreenService.Find([WriteWad("bad.wad", ("PLAYPAL", Palette()), ("TITLEPIC", data))], [none]));
        }

        [Fact]
        public void Find_UsesTheBatchsFilesAndTheConfiguredIWads()
        {
            WriteWad("a.wad", ("TITLEPIC", Picture(320, 200, 1, 2)));
            var ports = new PortsSettings { GZDoom = new GZDoomSettings { Path = Path.Combine(_folder, "gzdoom.exe") } };
            var batch = BatchFileService.BuildGZDoomCommand(ports.GZDoom.Path, "plugins", "missing", "a", []);

            Assert.Null(TitleScreenService.Find(batch, ports, new IWadsSettings()));

            using var title = TitleScreenService.Find(batch, ports,
                new IWadsSettings { Doom = WriteWad("doom.wad", ("PLAYPAL", Palette())) });
            Assert.NotNull(title);
        }

        [Fact]
        public void Save_WritesTheIconInItsFormat()
        {
            using var title = new Bitmap(320, 240);
            var icon = Path.Combine(_folder, "a.jpg");

            TitleScreenService.Save(title, icon);

            using var saved = Image.FromFile(icon);
            Assert.Equal(ImageFormat.Jpeg, saved.RawFormat);
        }
    }
}
