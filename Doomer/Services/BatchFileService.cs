using Doomer.Options;
using Doomer.Resources;
using System.Text.RegularExpressions;

namespace Doomer.Services
{
    public enum SourcePort
    {
        GZDoom,
        DSDADoom
    }

    public static class BatchFileService
    {
        private const string WadExtension = ".wad";

        // ZDoom-format packages, which DSDA Doom can't load.
        private static readonly string[] GZDoomOnlyExtensions = [".pk3", ".pk7"];

        // The same kinds of files the WAD pickers offer.
        private static readonly string[] PluginExtensions = [".wad", ".pk3", ".pk7", ".zip", ".deh", ".bex"];

        // What source ports load besides .wad, so a path ending in one of these isn't given ".wad".
        private static readonly string[] LoadableExtensions =
            [".wad", ".iwad", ".pk3", ".pk7", ".ipk3", ".ipk7", ".pke", ".zip", ".deh", ".bex", ".hhe", ".lmp"];

        // cmd reads a batch in the console's OEM code page, which can't hold every character a path may have,
        // so a batch with any non-ASCII text switches the console to UTF-8 (how it's saved) before running it.
        private const string Utf8CodePageLine = "@chcp 65001>nul";

        private static readonly Regex Utf8CodePagePattern = new(
            "^" + Regex.Escape(Utf8CodePageLine) + "[ \\t]*(?:\\r?\\n|$)",
            RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);

        // "<exe>" -iwad "<iwad>" -file "<wad>" ["<extra file>"...] ["<plugin>"] [<arguments>]. DSDA Doom takes these
        // options too, so a batch written by hand that way is told apart by its executable's name.
        private static readonly Regex GZDoomPattern = new(
            "(?:(?<exe>\"[^\"]*\"|[^\\s\"]+)[ \\t]+)?-iwad \"(?<iwad>[^\"]*)\" -file \"(?<wad>[^\"]*)\"(?: \"(?<file>[^\"]*)\")*(?<arguments>[^\\r\\n]*)",
            RegexOptions.Compiled);

        // <exe> "<iwad>" "<wad>" ["<extra file>"...] [<arguments>] — the executable may or may not be quoted. On any
        // line, so one written by hand can have others before it (@echo off, cd /d...).
        private static readonly Regex DSDADoomPattern = new(
            "^[ \\t]*(?:\"[^\"]*\"|\\S+)[ \\t]+\"(?<iwad>[^\"]*)\"[ \\t]+\"(?<wad>[^\"]*)\"(?:[ \\t]+\"(?<file>[^\"]*)\")*(?<arguments>[^\\r\\n]*)",
            RegexOptions.Compiled | RegexOptions.Multiline);

        // The lines Doomer writes before the command, which it writes anew on every save.
        private static readonly string[] MarkerLines = [Utf8CodePageLine, PluginsFolderMarker, WikiUrlMarker];

        // Written before a GZDoom command that has plugins, so they can be told apart from the extra files
        // even after the plugins folder is changed in the settings. cmd skips it. It goes first because a
        // line after the command would reset the exit code the launcher checks to report a failed batch.
        private const string PluginsFolderMarker = "rem Doomer plugins folder: ";

        private static readonly Regex PluginsFolderPattern = new(
            "^" + Regex.Escape(PluginsFolderMarker) + "(?<folder>.+?)\\s*$",
            RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);

        // Written first when the batch has a Doom Wiki page, so the main window can open it. cmd skips it.
        private const string WikiUrlMarker = "rem Doomer wiki: ";

        private static readonly Regex WikiUrlPattern = new(
            "^" + Regex.Escape(WikiUrlMarker) + "(?<url>[^\\r\\n]*?)[ \\t]*(?:\\r?\\n|$)",
            RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);

        private static readonly Regex DuplicateNamePattern = new("^(?<base>.+) \\((?<n>\\d{1,6})\\)$", RegexOptions.Compiled);

        public static string GetDisplayName(SourcePort port) => port switch
        {
            SourcePort.DSDADoom => "DSDA Doom",
            _ => "GZDoom"
        };

        // Appends ".wad" unless the path already ends in something a source port loads (.wad, .pk3, .zip...) or names
        // a file that exists. A dot in the name alone isn't an extension: "eviternity.v1.1" is "eviternity.v1.1.wad".
        public static string EnsureWadExtension(string path)
        {
            var extension = Path.GetExtension(path.Trim());

            return LoadableExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase) ||
                (extension.Length > 0 && File.Exists(path))
                ? path
                : path + WadExtension;
        }

        public static string StripWadExtension(string path) =>
            path.EndsWith(WadExtension, StringComparison.OrdinalIgnoreCase) ? path[..^WadExtension.Length] : path;

        // Whether the batch loads a .pk3/.pk7, so only GZDoom can launch it.
        public static bool RequiresGZDoom(string wad, IEnumerable<string> extraFiles) =>
            extraFiles.Prepend(wad).Any(f =>
                GZDoomOnlyExtensions.Contains(Path.GetExtension(f.Trim()), StringComparer.OrdinalIgnoreCase));

        // Where a WAD should be moved inside the WADs directory, or null when it's already in it
        // (subfolders included) or isn't an absolute path we can locate.
        public static string? GetWadDestination(string wadFile, string wadsDirectory)
        {
            if (!Path.IsPathRooted(wadFile) || string.IsNullOrWhiteSpace(wadsDirectory))
                return null;

            var source = Path.GetFullPath(wadFile);
            var directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(wadsDirectory)) + Path.DirectorySeparatorChar;

            return source.StartsWith(directory, StringComparison.OrdinalIgnoreCase)
                ? null
                : Path.Combine(directory, Path.GetFileName(source));
        }

        // GZDoom also looks for relative -file paths in its own folder, so a relative plugins folder
        // lives in the GZDoom install. Null when there's no plugins folder or GZDoom location to go by.
        public static string? GetPluginsDirectory(string pluginsFolder, string gzdoomExecutable)
        {
            if (string.IsNullOrWhiteSpace(pluginsFolder))
                return null;

            if (Path.IsPathRooted(pluginsFolder))
                return pluginsFolder;

            if (string.IsNullOrWhiteSpace(gzdoomExecutable) || !Path.IsPathRooted(gzdoomExecutable))
                return null;

            return Path.Combine(Path.GetDirectoryName(gzdoomExecutable)!, pluginsFolder);
        }

        // The file names of the plugins in the plugins folder, or none if it doesn't exist.
        public static List<string> FindPlugins(string? pluginsDirectory)
        {
            if (!Directory.Exists(pluginsDirectory))
                return [];

            return [.. Directory.EnumerateFiles(pluginsDirectory)
                .Where(f => PluginExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Select(f => Path.GetFileName(f))
                .Order(StringComparer.OrdinalIgnoreCase)];
        }

        // Where a batch's WAD is on disk. Source ports look for relative paths in their own folder,
        // so those resolve from the executable's. Null when it's relative and there's no executable to go by.
        public static string? ResolveWadPath(string wad, string? executable)
        {
            var path = EnsureWadExtension(wad);

            if (Path.IsPathRooted(path))
                return Path.GetFullPath(path);

            if (string.IsNullOrWhiteSpace(executable) || !Path.IsPathRooted(executable))
                return null;

            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable)!, path));
        }

        // "Sigil" -> "Sigil (2)", "Sigil (2)" -> "Sigil (3)", skipping names already taken.
        public static string GetDuplicateName(string name, Func<string, bool> isTaken)
        {
            var match = DuplicateNamePattern.Match(name);
            var baseName = match.Success ? match.Groups["base"].Value : name;
            var number = match.Success ? int.Parse(match.Groups["n"].Value) + 1 : 2;

            while (isTaken($"{baseName} ({number})"))
                number++;

            return $"{baseName} ({number})";
        }

        // A batch's icon is the image named exactly like the batch file. Both the main window and the
        // batch form go through here, so a saved image is always the one the button looks for.
        // Null when there's no images folder, rather than a path relative to wherever the app was started from.
        public static string? GetImagePath(string batchPath, ImageSettings images) =>
            string.IsNullOrWhiteSpace(images.Path)
                ? null
                : Path.Combine(images.Path, Path.GetFileNameWithoutExtension(batchPath) + images.Extension);

        public static bool IsValidFileName(string fileName, out string error)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                error = Strings.FileNameEmpty;
                return false;
            }

            if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                error = Strings.FileNameInvalidChars;
                return false;
            }

            error = string.Empty;
            return true;
        }

        // Extra files (DEH/BEX patches, other WADs...) are loaded right after the WAD, then the plugins,
        // in the order given, each under the plugins folder. The arguments (e.g. -skill 4) go last, as typed.
        public static string BuildGZDoomCommand(string executable, string pluginsFolder, string iwad, string wad,
            IReadOnlyList<string> plugins, IReadOnlyList<string>? extraFiles = null, string? arguments = null)
        {
            extraFiles ??= [];
            plugins = [.. plugins.Where(p => !string.IsNullOrWhiteSpace(p))];

            if (ContainsQuote(executable) || ContainsQuote(pluginsFolder) ||
                ContainsQuote(iwad) || ContainsQuote(wad) || plugins.Any(ContainsQuote) || extraFiles.Any(ContainsQuote))
                throw new ArgumentException(Strings.GZDoomPathsWithQuotes);

            var command = $"\"{EscapePercent(executable)}\" -iwad \"{EscapePercent(EnsureWadExtension(iwad))}\" " +
                $"-file \"{EscapePercent(EnsureWadExtension(wad))}\"{QuoteFiles(extraFiles)}" +
                string.Concat(plugins.Select(p => $" \"{EscapePercent($"{pluginsFolder}/{p}")}\"")) + FormatArguments(arguments);

            return plugins.Count == 0 ? command : $"{PluginsFolderMarker}{pluginsFolder}\r\n" + command;
        }

        // DSDA Doom tells loose files apart by extension, so DEH/BEX patches can be passed like WADs.
        public static string BuildDSDADoomCommand(string executable, string iwad, string wad, IReadOnlyList<string>? extraFiles = null,
            string? arguments = null)
        {
            extraFiles ??= [];

            if (ContainsQuote(executable) || ContainsQuote(iwad) || ContainsQuote(wad) || extraFiles.Any(ContainsQuote))
                throw new ArgumentException(Strings.DSDADoomPathsWithQuotes);

            return $"\"{EscapePercent(executable)}\" \"{EscapePercent(EnsureWadExtension(iwad))}\" " +
                $"\"{EscapePercent(EnsureWadExtension(wad))}\"{QuoteFiles(extraFiles)}" + FormatArguments(arguments);
        }

        private static string QuoteFiles(IReadOnlyList<string> files) =>
            string.Concat(files.Select(f => $" \"{EscapePercent(EnsureWadExtension(f))}\""));

        // cmd expands %...% in a batch even inside quotes, so a literal "%" (as in "100%.wad") is written "%%".
        public static string EscapePercent(string text) => text.Replace("%", "%%");

        public static string UnescapePercent(string text) => text.Replace("%%", "%");

        // Reads a batch as UTF-8, or in the OEM code page cmd reads it in when it isn't valid UTF-8 (one written
        // by hand in an older editor), so its accented paths aren't lost when Doomer saves it again.
        public static string ReadBatch(string path) => ConsoleText.Decode(File.ReadAllBytes(path));

        // Saves a batch atomically as UTF-8 without a BOM (cmd would run the BOM as part of the first command),
        // starting with the switch to UTF-8 when it has any non-ASCII text.
        public static void WriteBatch(string path, string batch)
        {
            batch = Utf8CodePagePattern.Replace(batch, string.Empty);

            if (batch.Any(c => c > 127))
                batch = Utf8CodePageLine + "\r\n" + batch;

            AtomicFile.WriteAllText(path, batch);
        }

        // Written as typed, quotes included, so they only have to stay on the command's line.
        private static string FormatArguments(string? arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return string.Empty;

            if (arguments.AsSpan().IndexOfAny('\r', '\n') >= 0)
                throw new ArgumentException(Strings.ArgumentsWithLineBreaks);

            return " " + EscapePercent(arguments.Trim());
        }

        // The batch's Doom Wiki page as written in it, or null when it has none.
        public static string? GetWikiUrl(string batch)
        {
            var match = WikiUrlPattern.Match(batch);
            return match.Success && match.Groups["url"].Length > 0 ? match.Groups["url"].Value : null;
        }

        // Replaces the batch's Doom Wiki page with url, or removes it when url is empty. It goes on the first line,
        // since a line after the command would reset the exit code the launcher checks.
        public static string SetWikiUrl(string batch, string? url)
        {
            var command = WikiUrlPattern.Replace(batch, string.Empty);
            return string.IsNullOrWhiteSpace(url) ? command : $"{WikiUrlMarker}{url}\r\n" + command;
        }

        // An empty text means no page. Anything else has to be a web address; one typed without
        // "https://" (e.g. doomwiki.org/wiki/Sigil) gets it. Spaces become underscores, the way Doom Wiki names
        // its pages ("Ancient Aliens" -> "Ancient_Aliens"). Only http and https are taken, so opening it
        // can never run a file, even from a batch edited by hand.
        public static bool TryNormalizeWikiUrl(string? text, out string url)
        {
            url = string.Empty;
            text = text?.Trim().Replace(' ', '_') ?? string.Empty;

            if (text.Length == 0)
                return true;

            if (text.Any(char.IsWhiteSpace) || text.Contains('"'))
                return false;

            if (!text.Contains("://"))
                text = "https://" + text;

            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || string.IsNullOrEmpty(uri.Host))
                return false;

            url = uri.AbsoluteUri;
            return true;
        }

        // The plugins are the last paths, under the plugins folder: the one the batch was written with, or
        // pluginsFolder (the current setting) for batches from before that was written down. Whatever follows
        // the paths on the command's line (e.g. -skill 4 added by hand) comes back as the arguments.
        public static bool TryParseCommand(string command, string pluginsFolder, out SourcePort port, out string iwad,
            out string wad, out List<string> extraFiles, out List<string> plugins, out string arguments)
        {
            // Taken out first, so they're never mistaken for the command.
            command = Utf8CodePagePattern.Replace(WikiUrlPattern.Replace(command, string.Empty), string.Empty);
            var match = GZDoomPattern.Match(command);

            if (match.Success)
            {
                port = IsDSDADoom(match.Groups["exe"].Value) ? SourcePort.DSDADoom : SourcePort.GZDoom;
                iwad = StripWadExtension(UnescapePercent(match.Groups["iwad"].Value));
                wad = StripWadExtension(UnescapePercent(match.Groups["wad"].Value));
                extraFiles = [.. match.Groups["file"].Captures.Select(c => UnescapePercent(c.Value))];
                plugins = [];
                arguments = UnescapePercent(match.Groups["arguments"].Value.Trim());

                // DSDA Doom has no plugins: everything after the WAD is an extra file.
                if (port == SourcePort.DSDADoom)
                    return true;

                var written = PluginsFolderPattern.Match(command);
                var prefix = (written.Success ? written.Groups["folder"].Value : pluginsFolder) + "/";
                while (extraFiles.Count > 0 && extraFiles[^1].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    plugins.Insert(0, extraFiles[^1][prefix.Length..]);
                    extraFiles.RemoveAt(extraFiles.Count - 1);
                }

                return true;
            }

            match = DSDADoomPattern.Match(command);

            if (match.Success)
            {
                port = SourcePort.DSDADoom;
                iwad = StripWadExtension(UnescapePercent(match.Groups["iwad"].Value));
                wad = StripWadExtension(UnescapePercent(match.Groups["wad"].Value));
                extraFiles = [.. match.Groups["file"].Captures.Select(c => UnescapePercent(c.Value))];
                plugins = [];
                arguments = UnescapePercent(match.Groups["arguments"].Value.Trim());
                return true;
            }

            port = SourcePort.GZDoom;
            iwad = wad = arguments = string.Empty;
            extraFiles = [];
            plugins = [];
            return false;
        }

        // "E:\dsda\dsda-doom.exe", "dsda-doom", "C:\Games\DSDA Doom\dsda-doom-0.29.exe"...
        private static bool IsDSDADoom(string executable)
        {
            var name = Path.GetFileName(executable.Trim('"'));
            return name.Contains("dsda", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("prboom", StringComparison.OrdinalIgnoreCase);
        }

        // Puts a rebuilt batch in place of the one it was edited from, keeping the lines Doomer doesn't write itself
        // (@echo off, cd /d, pause...) where they were around the command. Doomer's own lines (wiki page, plugins
        // folder, code page) come from the rebuilt batch, since they may have changed. An original without a
        // command Doomer recognizes is replaced whole.
        public static string MergeIntoBatch(string original, string rebuilt)
        {
            var kept = original.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => !IsMarkerLine(l)).ToList();
            var commandIndex = kept.FindIndex(l => GZDoomPattern.IsMatch(l) || DSDADoomPattern.IsMatch(l));

            if (commandIndex < 0)
                return rebuilt;

            var lines = rebuilt.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
            var newCommandIndex = lines.FindIndex(l => !IsMarkerLine(l));

            if (newCommandIndex < 0)
                return rebuilt;

            kept[commandIndex] = lines[newCommandIndex];
            return string.Join("\r\n", lines.Where(IsMarkerLine).Concat(kept));
        }

        private static bool IsMarkerLine(string line) =>
            MarkerLines.Any(m => line.TrimStart().StartsWith(m.Trim(), StringComparison.OrdinalIgnoreCase));

        private static bool ContainsQuote(string value) => value.Contains('"');
    }
}
