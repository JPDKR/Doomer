using SharpCompress.Archives;
using SharpCompress.Common;
using System.Text;
using System.Text.RegularExpressions;

namespace Doomer.Services
{
    // Tells which game a WAD was made for by the names of its maps: E1M1 in DOOM, MAP01 in Doom II (and in TNT and
    // Plutonia, which it can't tell apart).
    public static partial class IWadDetector
    {
        public enum Game
        {
            Doom,
            Doom2
        }

        // Null when it has no maps, has both kinds, or can't be read.
        public static Game? Detect(string path)
        {
            try
            {
                using var file = File.OpenRead(path);
                Span<byte> magic = stackalloc byte[4];

                if (file.ReadAtLeast(magic, magic.Length, throwOnEndOfStream: false) < magic.Length)
                    return null;

                var names = magic.SequenceEqual("PWAD"u8) || magic.SequenceEqual("IWAD"u8) ? ReadLumpNames(file) : ReadMapFileNames(path);
                var doom = names.Any(n => DoomMap().IsMatch(n));
                var doom2 = names.Any(n => Doom2Map().IsMatch(n));

                return doom == doom2 ? null : doom ? Game.Doom : Game.Doom2;
            }
            // Whatever is wrong with the file, it only means nothing can be suggested. The archive reader has many errors
            // of its own.
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or
                InvalidOperationException or InvalidDataException or SharpCompressException)
            {
                return null;
            }
        }

        // A WAD's header says how many lumps it has and where their directory is: 16 bytes each, the last 8 its name.
        private static List<string> ReadLumpNames(FileStream file)
        {
            const int EntrySize = 16;

            using var reader = new BinaryReader(file);
            var count = reader.ReadInt32();
            var offset = reader.ReadInt32();

            if (count < 0 || offset < 0 || offset + (long)count * EntrySize > file.Length)
                throw new InvalidDataException();

            file.Position = offset;
            var directory = reader.ReadBytes(count * EntrySize);

            return [.. Enumerable.Range(0, count).Select(i => Encoding.ASCII.GetString(directory, i * EntrySize + 8, 8).TrimEnd('\0'))];
        }

        // A .pk3 or .pk7 is an archive with a file per map in its "maps" folder.
        private static List<string> ReadMapFileNames(string path)
        {
            using var archive = ArchiveFactory.OpenArchive(path, null);

            return [.. archive.Entries
                .Select(e => e.Key?.Replace('\\', '/') ?? string.Empty)
                .Where(k => k.StartsWith("maps/", StringComparison.OrdinalIgnoreCase))
                .Select(k => Path.GetFileNameWithoutExtension(k))];
        }

        [GeneratedRegex(@"^E\dM\d$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex DoomMap();

        [GeneratedRegex(@"^MAP\d\d$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Doom2Map();
    }
}
