using Doomer.Options;

namespace Doomer.Services
{
    // One of the games' IWADs, listed by its game's name with the path it's launched from.
    public record NamedIWad(string Name, string Path)
    {
        public override string ToString() => $"{Name} ({Path})";
    }

    public static class IWadService
    {
        // The four games' IWADs, always these and in release order: each at the path set in the settings, or by
        // its file name when none is set, which the source port looks for in its own folders.
        public static List<NamedIWad> Configured(IWadsSettings settings) =>
            [
                Named("DOOM", settings.Doom, "doom.wad"),
                Named("Doom II", settings.Doom2, "doom2.wad"),
                Named("TNT", settings.Tnt, "tnt.wad"),
                Named("The Plutonia Experiment", settings.Plutonia, "plutonia.wad")
            ];

        // The configured IWAD of a game.
        public static NamedIWad For(IWadDetector.Game game, IReadOnlyList<NamedIWad> configured) =>
            configured[game == IWadDetector.Game.Doom ? 0 : 1];

        private static NamedIWad Named(string name, string path, string fileName) =>
            new(name, string.IsNullOrWhiteSpace(path) ? fileName : path.Trim());

        // The path to launch for what the IWAD box shows: a named IWAD's path, or the text as typed.
        public static string Resolve(string text, IEnumerable<NamedIWad> named) =>
            named.FirstOrDefault(i => i.ToString() == text.Trim())?.Path ?? text;

        // How the IWAD box shows a batch's IWAD: by name when it's one of the named ones.
        public static string Describe(string iwad, IEnumerable<NamedIWad> named) =>
            named.FirstOrDefault(i => SamePath(i.Path, iwad))?.ToString() ?? iwad;

        private static bool SamePath(string a, string b) =>
            string.Equals(a.Replace('/', '\\'), b.Replace('/', '\\'), StringComparison.OrdinalIgnoreCase);
    }
}
