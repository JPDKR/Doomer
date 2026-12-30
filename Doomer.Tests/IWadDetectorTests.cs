using Doomer.Options;
using Doomer.Services;
using System.IO.Compression;
using System.Text;

namespace Doomer.Tests
{
    public class IWadDetectorTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer iwad ").FullName;

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private string WriteWad(params string[] lumps)
        {
            var path = Path.Combine(_folder, "test.wad");
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write("PWAD"u8);
            writer.Write(lumps.Length);
            writer.Write(12);
            foreach (var lump in lumps)
            {
                writer.Write(0L);
                writer.Write(Encoding.ASCII.GetBytes(lump.PadRight(8, '\0')));
            }

            return path;
        }

        private string WritePk3(params string[] entries)
        {
            var path = Path.Combine(_folder, "test.pk3");
            using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
            foreach (var entry in entries)
                using (var stream = zip.CreateEntry(entry).Open())
                    stream.WriteByte(1);

            return path;
        }

        [Fact]
        public void Detect_TellsTheGameByAWadsMaps()
        {
            Assert.Equal(IWadDetector.Game.Doom, IWadDetector.Detect(WriteWad("TITLEPIC", "E2M1", "THINGS")));
            Assert.Equal(IWadDetector.Game.Doom2, IWadDetector.Detect(WriteWad("MAP01", "THINGS", "MAP32")));
        }

        [Fact]
        public void Detect_IsNull_WithoutMapsOrWithBothKinds()
        {
            Assert.Null(IWadDetector.Detect(WriteWad("D_E1M1", "MAPINFO", "MAP01A")));
            Assert.Null(IWadDetector.Detect(WriteWad("E1M1", "MAP01")));
            Assert.Null(IWadDetector.Detect(WriteWad()));
        }

        [Fact]
        public void Detect_ReadsThePk3sMapsFolder() =>
            Assert.Equal(IWadDetector.Game.Doom2, IWadDetector.Detect(WritePk3("music/e1m1.ogg", "maps/map01.wad", "zscript.txt")));

        [Fact]
        public void Detect_IsNull_ForAFileThatIsntAWad()
        {
            var path = Path.Combine(_folder, "bad.wad");
            Assert.Null(IWadDetector.Detect(path));

            foreach (var content in new[] { "", "PWAD", "PWAD\u007f\u007f\u007f\u007f\u007f\u007f\u007f\u007f", "just some text, long enough to have a header" })
            {
                File.WriteAllText(path, content);
                Assert.Null(IWadDetector.Detect(path));
            }
        }

        [Fact]
        public void For_ReturnsTheGamesConfiguredIWad()
        {
            var configured = IWadService.Configured(new IWadsSettings { Doom2 = "D:\\DOOM2.WAD" });

            Assert.Equal("doom.wad", IWadService.For(IWadDetector.Game.Doom, configured).Path);
            Assert.Equal("D:\\DOOM2.WAD", IWadService.For(IWadDetector.Game.Doom2, configured).Path);
        }
    }
}
