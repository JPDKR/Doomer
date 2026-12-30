using Doomer.Resources;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Doomer.Services
{
    // Sha256 is the installer's hash as GitHub publishes it (lowercase hex), or null when the release has none.
    // Tag is the release's tag as written, and Changelog the versions it lists, or empty when it couldn't be read.
    public record UpdateInfo(Version Version, string InstallerUrl, string InstallerName, string? Sha256, string? Tag = null)
    {
        public IReadOnlyList<ChangelogEntry> Changelog { get; init; } = [];
    }

    // Reached is whether GitHub answered; Update is null when there's nothing newer (or it didn't answer).
    public record UpdateCheck(bool Reached, UpdateInfo? Update);

    public static class UpdateService
    {
        private const string LatestReleaseUrl = "https://api.github.com/repos/JPDKR/Doomer/releases/latest";
        private const string ChangelogUrl = "https://raw.githubusercontent.com/JPDKR/Doomer/{0}/Doomer/Resources/{1}";
        private const string InstallerPrefix = "DoomerSetup-";

        private static readonly HttpClient Http = CreateClient();

        public static Version CurrentVersion =>
            Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

        // Never throws: an update check should never get in the way of launching the app.
        public static async Task<UpdateCheck> CheckForUpdateAsync(CultureInfo culture)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await using var stream = await Http.GetStreamAsync(LatestReleaseUrl, cts.Token);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cts.Token);

                var update = ParseRelease(doc.RootElement, CurrentVersion);

                return new UpdateCheck(true, update is null ? null : update with { Changelog = await ReadChangelogAsync(update, culture) });
            }
            // A connection dropped mid-answer surfaces as an IOException, and an answer in an unexpected shape as
            // InvalidOperationException or KeyNotFoundException.
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or
                IOException or InvalidOperationException or KeyNotFoundException)
            {
                return new UpdateCheck(false, null);
            }
        }

        // The changelog as it is in the release, since the installed one doesn't have its changes. In English when there's
        // no translation, and empty when it can't be read: the update is offered just the same.
        private static async Task<IReadOnlyList<ChangelogEntry>> ReadChangelogAsync(UpdateInfo update, CultureInfo culture)
        {
            if (update.Tag is null)
                return [];

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            foreach (var file in new[] { $"Changelog.{culture.TwoLetterISOLanguageName}.md", "Changelog.md" })
            {
                try
                {
                    var url = string.Format(ChangelogUrl, Uri.EscapeDataString(update.Tag), file);
                    return ChangelogService.Parse(await Http.GetStringAsync(url, cts.Token));
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or
                    InvalidOperationException or FormatException)
                {
                }
            }

            return [];
        }

        public static UpdateInfo? ParseRelease(JsonElement release, Version currentVersion)
        {
            if (!release.TryGetProperty("tag_name", out var tag) || !TryParseVersion(tag.GetString(), out var latest))
                return null;

            if (latest <= currentVersion || !release.TryGetProperty("assets", out var assets))
                return null;

            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? string.Empty;
                if (name.StartsWith(InstallerPrefix, StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    var digest = asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
                    return new UpdateInfo(latest, asset.GetProperty("browser_download_url").GetString()!, name,
                        ParseSha256Digest(digest), tag.GetString());
                }
            }

            return null;
        }

        public static bool TryParseVersion(string? tag, out Version version)
        {
            version = default!;
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            if (!Version.TryParse(tag.Trim().TrimStart('v', 'V'), out var parsed))
                return false;

            version = Normalize(parsed);
            return true;
        }

        // GitHub publishes each asset's hash as "sha256:<64 hex digits>"; anything else counts as no hash.
        public static string? ParseSha256Digest(string? digest)
        {
            const string prefix = "sha256:";

            if (digest is null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            var hex = digest[prefix.Length..];
            return hex.Length == 64 && hex.All(char.IsAsciiHexDigit) ? hex.ToLowerInvariant() : null;
        }

        public static bool HasSha256(string path, string expectedSha256)
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexStringLower(SHA256.HashData(stream)) == expectedSha256;
        }

        // The installer runs silently with the user's rights, so it's only handed over once its hash matches
        // the one GitHub published for it; a release without one isn't installed at all. This catches a
        // corrupted or tampered download, not a bad release uploaded to the repository itself.
        private static readonly TimeSpan InstallerStallTimeout = TimeSpan.FromMinutes(1);

        // progress gets the percentage downloaded each time it changes, if the server says how big the file is.
        public static async Task<string> DownloadInstallerAsync(UpdateInfo update, IProgress<int>? progress = null)
        {
            if (update.Sha256 is null)
                throw new InvalidDataException(Strings.UpdateChecksumMissing);

            // A folder of its own, so a file left over in the temp folder with the same name is never run.
            var folder = TempFileService.CreateUpdateFolder();
            var path = Path.Combine(folder, Path.GetFileName(update.InstallerName));

            try
            {
                // A whole minute without a byte means the connection stalled, rather than waiting on it forever.
                using var stall = new CancellationTokenSource(InstallerStallTimeout);
                using var response = await Http.GetAsync(update.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, stall.Token);
                response.EnsureSuccessStatusCode();
                var length = response.Content.Headers.ContentLength;
                await using var source = await response.Content.ReadAsStreamAsync(stall.Token);
                await using var target = File.Create(path);
                var buffer = new byte[81920];
                long total = 0;
                var percentage = -1;
                int read;

                while ((read = await source.ReadAsync(buffer, stall.Token)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), stall.Token);
                    stall.CancelAfter(InstallerStallTimeout);
                    total += read;

                    if (length > 0 && (int)Math.Min(total * 100 / length.Value, 100) is var current && current != percentage)
                        progress?.Report(percentage = current);
                }
            }
            catch
            {
                TempFileService.TryDeleteFolder(folder);
                throw;
            }

            if (HasSha256(path, update.Sha256))
                return path;

            Directory.Delete(folder, recursive: true);
            throw new InvalidDataException(Strings.UpdateChecksumMismatch);
        }

        // The version the user chose to skip, or null. Only that version is skipped: a newer one is offered again.
        public static Version? GetSkippedVersion(string filePath)
        {
            try
            {
                return File.Exists(filePath) && TryParseVersion(File.ReadAllText(filePath), out var version) ? version : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static void SkipVersion(string filePath, Version version)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, version.ToString());
        }

        public static bool IsSkipped(UpdateInfo update, Version? skippedVersion) => update.Version == skippedVersion;

        // The installer closes this app, replaces the files and relaunches it (see installer/Doomer.iss).
        public static void RunInstaller(string installerPath)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS",
                UseShellExecute = true
            });
        }

        // "1.2" and "1.2.0.0" should compare as equal.
        private static Version Normalize(Version v) =>
            new(v.Major, v.Minor, Math.Max(v.Build, 0));

        private static HttpClient CreateClient()
        {
            var client = new HttpClient();
            // GitHub's API rejects requests without a User-Agent.
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Doomer", CurrentVersion.ToString()));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return client;
        }
    }
}
