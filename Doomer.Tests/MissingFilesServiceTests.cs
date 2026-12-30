using Doomer.Options;
using Doomer.Services;

namespace Doomer.Tests
{
    public class MissingFilesServiceTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer missing ").FullName;
        private readonly PortsSettings _ports;

        public MissingFilesServiceTests()
        {
            Directory.CreateDirectory(Path.Combine(_folder, "port", "wads"));
            Directory.CreateDirectory(Path.Combine(_folder, "batches"));
            _ports = new PortsSettings { GZDoom = new GZDoomSettings { Path = Path.Combine(_folder, "port", "gzdoom.exe") } };
            Touch("port", "gzdoom.exe");
            Touch("port", "wads", "sigil.wad");
            Touch("batches", "local.wad");
            Touch("100%.wad");
        }

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private string Touch(params string[] parts)
        {
            var path = Path.Combine([_folder, .. parts]);
            File.WriteAllText(path, "");
            return path;
        }

        private List<string> Find(string batch) => new MissingFilesService(_ports).Find(Path.Combine(_folder, "batches", "a.bat"), batch);

        private string Command(string wad, params string[] extras) =>
            BatchFileService.BuildGZDoomCommand(_ports.GZDoom.Path, "plugins", "doom2", wad, [], extras);

        [Fact]
        public void Find_ReturnsNothing_WhenEveryFileIsThere() =>
            Assert.Empty(Find(Command("wads/sigil", "local.wad", Path.Combine(_folder, "100%.wad"))));

        // GZDoom loads a folder too, though only a batch written by hand has one.
        [Fact]
        public void Find_TakesAFolder() => Assert.Empty(Find("gzdoom.exe -iwad doom2.wad -file wads"));

        [Fact]
        public void Find_ReturnsTheMissingFiles()
        {
            var gone = Path.Combine(_folder, "gone");

            Assert.Equal([gone + ".wad", "wads/other.wad"], Find(Command(gone, "local.wad", "wads/other")));
        }

        [Fact]
        public void Find_ChecksAnIWadOnlyWithAFullPath()
        {
            var iwad = Path.Combine(_folder, "doom2.wad");

            Assert.Equal([iwad], Find($"gzdoom.exe -iwad \"{iwad}\" -file wads/sigil.wad"));
        }

        [Fact]
        public void Find_ReturnsAMissingExecutable()
        {
            var port = Path.Combine(_folder, "port", "gzdoom");

            Assert.Empty(Find($"\"{port}\" -iwad doom2.wad -file wads/sigil.wad"));
            Assert.Equal([port + "-old.exe"], Find($"\"{port}-old.exe\" -iwad doom2.wad -file wads/sigil.wad"));
        }

        [Theory]
        [InlineData("echo hello")]
        [InlineData("gzdoom.exe -iwad doom2.wad -file \"%USERPROFILE%\\gone.wad\"")]
        [InlineData("cd /d D:\\wads\r\ngzdoom.exe -iwad doom2.wad -file gone.wad")]
        [InlineData("@pushd wads\r\ngzdoom.exe -iwad doom2.wad -file gone.wad")]
        [InlineData("gzdoom.exe -iwad doom2.wad -file mods\\*.wad")]
        public void Find_ReturnsNothing_WhenItCantBeSure(string batch) => Assert.Empty(Find(batch));

        [Fact]
        public void Find_ReturnsAFileOnADriveThatIsntThere()
        {
            var free = Enumerable.Range('A', 26).Select(c => (char)c + ":\\").First(d => !Directory.Exists(d));

            Assert.Equal([free + "gone.wad"], Find(Command(free + "gone.wad")));
        }
    }
}
