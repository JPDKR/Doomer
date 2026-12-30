using Doomer.Resources;
using Doomer.Services;
using System.Globalization;

namespace Doomer.Tests
{
    public class ChangelogServiceTests
    {
        private const string Sample = "## 1.2.0 - 2026-03-01\n- a\n- b\n## 1.1.0 - 2026-02-01\n- c\n- d\n## 1.0.0 - 2026-01-01\n- e\n";

        [Theory]
        [InlineData("1.0.0", 10, "v1.2.0|• a|• b|v1.1.0|• c|• d")]
        [InlineData("1.1.0", 10, "v1.2.0|• a|• b")]
        [InlineData("1.0.0", 3, "v1.2.0|• a|• b|v1.1.0|• c|1 more")]
        [InlineData("1.0.0", 2, "v1.2.0|• a|• b|2 more")]
        [InlineData("1.2.0", 10, "")]
        public void Describe_ListsTheChangesAfterAVersion(string after, int max, string expected) =>
            Assert.Equal(expected.Replace('|', '\n'),
                ChangelogService.Describe(ChangelogService.Parse(Sample), Version.Parse(after), max, "{0} more"));

        [Fact]
        public void Parse_ReadsEachVersionWithItsChanges()
        {
            var entries = ChangelogService.Parse("# Title\r\n\r\nIntro\r\n\r\n## 1.2.0 - 2026-01-31\r\n- One\r\n- Two\r\n\r\n## 1.1.0 - 2026-01-02\r\n- Three\r\n");

            Assert.Equal(2, entries.Count);
            Assert.Equal(new Version(1, 2, 0), entries[0].Version);
            Assert.Equal(new DateOnly(2026, 1, 31), entries[0].Date);
            Assert.Equal(["One", "Two"], entries[0].Changes);
            Assert.Equal(["Three"], entries[1].Changes);
        }

        [Fact]
        public void Load_ListsEveryVersionNewestFirst()
        {
            var entries = ChangelogService.Load(CultureInfo.GetCultureInfo("en"));

            Assert.NotEmpty(entries);
            Assert.All(entries, e => Assert.NotEmpty(e.Changes));
            Assert.Equal(entries.Select(e => e.Version).Distinct().OrderDescending(), entries.Select(e => e.Version));
        }

        [Fact]
        public void Load_EveryLanguageHasTheSameVersionsAndNumberOfChanges()
        {
            var english = ChangelogService.Load(CultureInfo.GetCultureInfo("en"));

            foreach (var (culture, _) in Localization.Languages.Where(l => l.Culture != "en"))
            {
                var translated = ChangelogService.Load(CultureInfo.GetCultureInfo(culture));

                Assert.Equal(english.Select(e => (e.Version, e.Date, e.Changes.Count)),
                    translated.Select(e => (e.Version, e.Date, e.Changes.Count)));
                Assert.NotEqual(english[0].Changes[0], translated[0].Changes[0]);
            }
        }

        [Fact]
        public void Load_FallsBackToEnglish()
        {
            var english = ChangelogService.Load(CultureInfo.GetCultureInfo("en"));

            Assert.Equal(english[0].Changes, ChangelogService.Load(CultureInfo.GetCultureInfo("fr"))[0].Changes);
        }
    }
}
