namespace Doomer.Services
{
    // A text file with the errors nothing else handled, newest last, to find out what went wrong on someone's computer.
    // It stays on it: nothing is sent anywhere.
    public sealed class ErrorLog(string filePath, long maxBytes = 1024 * 1024)
    {
        private readonly Lock _lock = new();

        public string FilePath => filePath;

        // Where a full log goes, replacing the one before it, so the two never take more than about twice maxBytes.
        public string OldFilePath => Path.ChangeExtension(filePath, ".old" + Path.GetExtension(filePath));

        // False when it couldn't be written. It never throws, since it's called when something already failed.
        public bool TryWrite(Exception error, Version version, DateTime when)
        {
            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);

                    if (File.Exists(filePath) && new FileInfo(filePath).Length >= maxBytes)
                        File.Move(filePath, OldFilePath, overwrite: true);

                    File.AppendAllText(filePath,
                        $"[{when:yyyy-MM-dd HH:mm:ss}] Doomer {version}, {Environment.OSVersion.VersionString}{Environment.NewLine}" +
                        $"{error}{Environment.NewLine}{Environment.NewLine}");
                }

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
