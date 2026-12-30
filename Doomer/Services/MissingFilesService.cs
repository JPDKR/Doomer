using Doomer.Options;

namespace Doomer.Services
{
    // Finds the files a batch loads that aren't on disk anymore. Only the ones it can be sure about: a batch it doesn't
    // understand, or a path with a variable in it, has nothing missing.
    // One instance is used per load of the list, so a drive that isn't there is only looked for once.
    public class MissingFilesService(PortsSettings ports)
    {
        private readonly Dictionary<string, bool> _roots = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Find(string batchPath, string batch)
        {
            var lines = batch.Split('\n').Select(l => l.TrimEnd('\r')).ToList();

            if (BatchCommand.Find(lines) is not { } command)
                return [];

            // After a "cd", there's no telling where a relative path starts from.
            var changesFolder = lines.Any(l => l.TrimStart(' ', '\t', '@').Split(' ', '\t', '\\', '/')[0].ToLowerInvariant() is "cd" or "chdir" or "pushd");
            var folders = changesFolder ? [] : SearchFolders(batchPath, command.Executable);

            var missing = command.Files.Where(f => IsMissing(f, folders)).ToList();

            // A source port looks for a relative IWAD in more places (Steam, its own settings...), so only a full path counts.
            if (IsMissing(command.IWad, []))
                missing.Insert(0, command.IWad);

            List<string> found = [.. missing.Select(BatchFileService.UnescapePercent).Select(BatchFileService.EnsureWadExtension)];
            var executable = BatchFileService.UnescapePercent(command.Executable);

            // Like the IWAD: one without a full path can be anywhere in the PATH. The .exe can be left out.
            if (IsMissing(command.Executable, []) && IsMissing(command.Executable + ".exe", []))
                found.Insert(0, executable);

            return found;
        }

        // Where a relative path is looked for: the batch's folder, the source port's and the ones in Doom's own variables.
        private List<string> SearchFolders(string batchPath, string executable)
        {
            string?[] folders =
            [
                Path.GetDirectoryName(batchPath),
                FolderOf(BatchFileService.UnescapePercent(executable)),
                FolderOf(ports.GZDoom.Path),
                FolderOf(ports.DSDADoom.Path),
                Environment.GetEnvironmentVariable("DOOMWADDIR"),
                .. Environment.GetEnvironmentVariable("DOOMWADPATH")?.Split(';') ?? []
            ];

            return [.. folders.OfType<string>().Where(f => Path.IsPathRooted(f)).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static string? FolderOf(string executable) => Path.IsPathRooted(executable) ? Path.GetDirectoryName(executable) : null;

        private bool IsMissing(string written, List<string> folders)
        {
            // A single "%" is a variable; a literal one is doubled.
            if (written.Replace("%%", "").Contains('%') || written.IndexOfAny(['*', '?']) >= 0)
                return false;

            var path = BatchFileService.UnescapePercent(written);

            if (Path.IsPathRooted(path))
                return !Exists(path);

            return folders.Count > 0 && !folders.Any(f => Exists(Path.Combine(f, path)));
        }

        // Source ports add the .wad when it's left out, and GZDoom also loads a folder.
        private bool Exists(string path)
        {
            var root = Path.GetPathRoot(path) ?? string.Empty;

            if (!_roots.TryGetValue(root, out var available))
                _roots[root] = available = Directory.Exists(root);

            return available && (Path.Exists(path) || File.Exists(BatchFileService.EnsureWadExtension(path)));
        }
    }
}
