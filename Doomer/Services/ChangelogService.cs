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

        // The changes in the versions after one, newest first, as a list under each version's number. Past maxChanges, moreText
        // says how many were left out. Empty when there are none.
        public static string Describe(IEnumerable<ChangelogEntry> entries, Version after, int maxChanges, string moreText)
        {
            var lines = new List<string>();
            var shown = 0;
            var left = 0;

            foreach (var entry in entries.Where(e => e.Version > after && e.Changes.Count > 0))
            {
                var changes = entry.Changes.Take(maxChanges - shown).ToList();
                shown += changes.Count;
                left += entry.Changes.Count - changes.Count;

                if (changes.Count == 0)
                    continue;

                lines.Add($"v{entry.Version}");
                lines.AddRange(changes.Select(c => $"• {c}"));
            }

            if (left > 0)
                lines.Add(string.Format(moreText, left));

            return string.Join('\n', lines);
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
