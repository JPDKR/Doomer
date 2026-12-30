using System.Text;

namespace Doomer.Services
{
    // Reads what's in a .wad: a list of named blocks of data called lumps.
    public sealed class WadFile : IDisposable
    {
        private record Lump(string Name, int Offset, int Size);

        private readonly FileStream _file;
        private readonly List<Lump> _lumps;

        private WadFile(FileStream file, List<Lump> lumps)
        {
            _file = file;
            _lumps = lumps;
        }

        public IEnumerable<string> LumpNames => _lumps.Select(l => l.Name);

        // Null when it isn't a WAD (e.g. a .pk3). Throws InvalidDataException when it's a damaged one.
        public static WadFile? TryOpen(string path)
        {
            const int EntrySize = 16;

            var file = File.OpenRead(path);

            try
            {
                Span<byte> header = stackalloc byte[12];

                if (file.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) < header.Length ||
                    (!header[..4].SequenceEqual("PWAD"u8) && !header[..4].SequenceEqual("IWAD"u8)))
                {
                    file.Dispose();
                    return null;
                }

                // How many lumps it has and where their directory is: each one's place, its size and its name.
                var count = BitConverter.ToInt32(header[4..]);
                var offset = BitConverter.ToInt32(header[8..]);

                if (count < 0 || offset < 0 || offset + (long)count * EntrySize > file.Length)
                    throw new InvalidDataException();

                file.Position = offset;
                var directory = new byte[count * EntrySize];
                file.ReadExactly(directory);

                return new WadFile(file, [.. Enumerable.Range(0, count).Select(i => i * EntrySize).Select(at => new Lump(
                    Encoding.ASCII.GetString(directory, at + 8, 8).Split('\0')[0],
                    BitConverter.ToInt32(directory, at), BitConverter.ToInt32(directory, at + 4)))]);
            }
            catch
            {
                file.Dispose();
                throw;
            }
        }

        // The lump with that name, or null when there's none. Source ports use the last one when it's repeated.
        public byte[]? Read(string name)
        {
            if (_lumps.LastOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && l.Size > 0) is not { } lump)
                return null;

            if (lump.Offset < 0 || (long)lump.Offset + lump.Size > _file.Length)
                throw new InvalidDataException();

            _file.Position = lump.Offset;
            var data = new byte[lump.Size];
            _file.ReadExactly(data);
            return data;
        }

        public void Dispose() => _file.Dispose();
    }
}
