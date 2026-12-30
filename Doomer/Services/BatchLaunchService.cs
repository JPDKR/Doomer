using System.Diagnostics;

namespace Doomer.Services
{
    public static class BatchLaunchService
    {
        // Runs the batch through cmd with its window hidden, so no console stays open while playing
        // (cmd waits for the game to exit). It runs in the batch's own folder, like double-clicking it in Explorer,
        // so its relative paths resolve the same way and the game isn't left in Doomer's folder, which may be read-only.
        public static ProcessStartInfo CreateStartInfo(string batchPath) => new()
        {
            FileName = "cmd.exe",
            WorkingDirectory = GetWorkingDirectory(batchPath),
            // The outer quotes are stripped by cmd /c, which keeps the path's own quotes intact. A batch that ends in
            // "pause" would exit with pause's code (0), hiding that the game failed, so cmd exits with the error level
            // instead. The caret keeps it from being expanded before the batch runs; call expands it afterwards.
            Arguments = $"/d /c \"\"{batchPath}\" & call exit %^errorlevel%\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            // Closed as soon as it starts (see RunAsync).
            RedirectStandardInput = true,
            RedirectStandardError = true
        };

        // Empty, which means Doomer's own, for a network path: cmd can't work in one, and would complain and use
        // Windows' folder instead.
        private static string GetWorkingDirectory(string batchPath)
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(batchPath)) ?? string.Empty;
            return folder.StartsWith(@"\\") ? string.Empty : folder;
        }

        private const int MaxErrorLines = 15;
        private const int MaxErrorLength = 1500;

        // The end of a long error output, where what made the game close is, so the message fits on the screen: some
        // source ports write their whole log there.
        public static string ShortenErrors(string errors)
        {
            var lines = errors.Split('\n');
            var end = string.Join('\n', lines.TakeLast(MaxErrorLines));

            if (end.Length > MaxErrorLength)
                end = end[^MaxErrorLength..];

            return end.Length == errors.Length ? errors : "...\n" + end;
        }

        // Waits for the batch (and so the game) to finish. Returns cmd's error output when it failed,
        // e.g. because the executable isn't there, or null when it ran fine.
        public static async Task<string?> RunAsync(string batchPath)
        {
            using var process = Process.Start(CreateStartInfo(batchPath))
                ?? throw new InvalidOperationException(batchPath);

            // Nobody can press a key in a hidden console, so a "pause" would wait forever. With no input, it goes on.
            process.StandardInput.Close();

            // Read as bytes, since cmd writes its errors in UTF-8 after a batch switched to it and in the OEM
            // code page otherwise.
            using var stderr = new MemoryStream();
            await process.StandardError.BaseStream.CopyToAsync(stderr);
            await process.WaitForExitAsync();

            var errors = ConsoleText.Decode(stderr.ToArray());
            return process.ExitCode != 0 && !string.IsNullOrWhiteSpace(errors) ? errors.Trim() : null;
        }
    }
}
