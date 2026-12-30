using SharpCompress.Archives;
using SharpCompress.Common;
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
                using var wad = WadFile.TryOpen(path);
                List<string> names = wad is null ? ReadMapFileNames(path) : [.. wad.LumpNames];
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
