using System.Globalization;
using System.Text.RegularExpressions;

namespace Doomer.Services
{
    public record ChangelogEntry(Version Version, DateOnly Date, IReadOnlyList<string> Changes);

    // Reads what changed in each version from Resources/Changelog.md (English) or Changelog.<language>.md,
    // which are embedded in the app so they're there without a connection.
    public static partial class ChangelogService
    {
        [GeneratedRegex(@"^## (\d+\.\d+\.\d+) - (\d{4}-\d{2}-\d{2})$")]
        private static partial Regex VersionHeading();

        // In the order the file has them: newest first. A language without a translation gets the English one.
        public static IReadOnlyList<ChangelogEntry> Load(CultureInfo culture)
        {
            var assembly = typeof(ChangelogService).Assembly;
            using var stream = assembly.GetManifestResourceStream($"Changelog.{culture.TwoLetterISOLanguageName}.md")
                ?? assembly.GetManifestResourceStream("Changelog.md")!;
            using var reader = new StreamReader(stream);

            return Parse(reader.ReadToEnd());
        }

        // Each version is a "## 1.2.3 - 2026-01-31" heading followed by its "- change" lines. Anything else is skipped.
        public static IReadOnlyList<ChangelogEntry> Parse(string text)
        {
            var entries = new List<ChangelogEntry>();
            var changes = new List<string>();

            foreach (var line in text.Split('\n').Select(l => l.Trim()))
            {
                if (VersionHeading().Match(line) is { Success: true } heading)
                {
                    changes = [];
                    entries.Add(new ChangelogEntry(Version.Parse(heading.Groups[1].Value),
                        DateOnly.ParseExact(heading.Groups[2].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture), changes));
                }
                else if (line.StartsWith("- "))
                {
                    changes.Add(line[2..]);
                }
            }

            return entries;
        }
    }
}
