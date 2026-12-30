using Doomer.Options;
using SharpCompress.Archives;

namespace Doomer.Services
{
    // Finds the title screen a batch's WAD comes with, to use it as its icon.
    public static class TitleScreenService
    {
        private const string TitleName = "TITLEPIC";
        private const string PaletteName = "PLAYPAL";

        // Null when none of the batch's files has one, or it needs a palette none of them, nor the known IWADs, has.
        public static Bitmap? Find(string batch, PortsSettings ports, IWadsSettings iwads)
        {
            if (!BatchFileService.TryParseCommand(batch, ports.GZDoom.Plugins, out var port, out var iwad, out var wad,
                    out var extraFiles, out _, out _))
                return null;

            var executable = port == SourcePort.DSDADoom ? ports.DSDADoom.Path : ports.GZDoom.Path;
            string[] files = [wad, .. extraFiles];
            // The games' palettes are the same but for a color or two, so any IWAD does if the batch's isn't found.
            string[] palettes = [.. files, iwad, .. IWadService.Configured(iwads).Select(i => i.Path)];

            return Find(Resolve(files, executable), Resolve(palettes, executable));
        }

        private static IEnumerable<string> Resolve(IEnumerable<string> files, string executable) =>
            files.Select(f => BatchFileService.ResolveWadPath(f, executable)).OfType<string>().Where(File.Exists);

        // The first title screen in the files, with the first palette in the palette files if it needs one.
        public static Bitmap? Find(IEnumerable<string> files, IEnumerable<string> paletteFiles)
        {
            if (files.Select(f => TryRead(f, TitleName)).FirstOrDefault(d => d is not null) is not { } title)
                return null;

            byte[]? palette = null;

            if (DoomGraphics.IsDoomFormat(title))
            {
                palette = paletteFiles.Select(f => TryRead(f, PaletteName)).FirstOrDefault(d => d?.Length >= DoomGraphics.PaletteSize);

                if (palette is null)
                    return null;
            }

            try
            {
                return DoomGraphics.Decode(title, palette);
            }
            // A damaged image, which Windows reports in more than one way.
            catch (Exception)
            {
                return null;
            }
        }

        private static byte[]? TryRead(string path, string name)
        {
            try
            {
                using var wad = WadFile.TryOpen(path);
                return wad is null ? ReadFromArchive(path, name) : wad.Read(name);
            }
            // Whatever is wrong with the file (the archive reader has many errors of its own), it just has no title screen.
            catch (Exception)
            {
                return null;
            }
        }

        // In a .pk3 or .pk7 it's a file with that name and any extension, at the top or in the "graphics" folder.
        private static byte[]? ReadFromArchive(string path, string name)
        {
            if (!ArchiveService.IsWad(path) && !ArchiveService.IsArchive(path))
                return null;

            using var archive = ArchiveFactory.OpenArchive(path, null);

            var entry = archive.Entries.FirstOrDefault(e => !e.IsDirectory && e.Key is { } key &&
                Path.GetFileNameWithoutExtension(key).Equals(name, StringComparison.OrdinalIgnoreCase) &&
                (Path.GetDirectoryName(key) ?? "").ToLowerInvariant() is "" or "graphics");

            if (entry is null)
                return null;

            using var input = entry.OpenEntryStream();
            using var output = new MemoryStream();
            input.CopyTo(output);
            return output.ToArray();
        }

        // Saves it as a batch's icon, in the format the icons have.
        public static void Save(Bitmap title, string iconPath)
        {
            var temp = TempFileService.NewPastedImagePath();

            try
            {
                title.Save(temp, System.Drawing.Imaging.ImageFormat.Png);
                ImageFileService.Save(temp, iconPath, move: true);
            }
            finally
            {
                TempFileService.TryDelete(temp);
            }
        }
    }
}
