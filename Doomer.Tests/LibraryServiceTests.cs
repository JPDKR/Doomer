using Doomer.Services;

namespace Doomer.Tests
{
    public class LibraryServiceTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer library ").FullName;

        private string FilePath => Path.Combine(_folder, "library.json");

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private static readonly string[] Wads = ["Sunlust", "ancient aliens", "Eviternity", "Sigil"];

        [Fact]
        public void Sort_ByName_LeavesFavoritesInPlace()
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("Sigil", true);
            library.SetFavorite("eviternity", true);

            Assert.Equal(["ancient aliens", "Eviternity", "Sigil", "Sunlust"], library.Sort(Wads));
        }

        [Fact]
        public void Sort_ByLastPlayed_PutsTheMostRecentFirstAndNeverPlayedLast()
        {
            var library = new LibraryService(FilePath);
            library.SetSortOrder(WadSortOrder.LastPlayed);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 1));
            library.MarkPlayed("Sigil", new DateTime(2026, 10, 20));

            Assert.Equal(["Sigil", "Sunlust", "ancient aliens", "Eviternity"], library.Sort(Wads));

            library.SetFavorite("Eviternity", true);

            Assert.Equal(["Sigil", "Sunlust", "ancient aliens", "Eviternity"], library.Sort(Wads));
        }

        [Fact]
        public void RestorePlayed_LeavesAWadAsItWasBeforeItsLaunch()
        {
            var library = new LibraryService(FilePath);
            library.SetPlayCount("Sigil", 0);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 1));
            library.SetPlayCount("Sunlust", 5);

            foreach (var name in new[] { "Never", "Sigil", "Sunlust" })
            {
                var before = library.GetPlayed(name);
                library.MarkPlayed(name, new DateTime(2026, 12, 1));
                library.RestorePlayed(name, before);
            }

            var reloaded = new LibraryService(FilePath);
            Assert.Equal((null, null), reloaded.GetPlayed("Never"));
            Assert.Equal((null, 0), reloaded.GetPlayed("Sigil"));
            Assert.Equal((new DateTime(2026, 10, 1), 5), reloaded.GetPlayed("Sunlust"));
        }

        [Fact]
        public void PlayTime_AddsUpAndFollowsTheWad()
        {
            var library = new LibraryService(FilePath);
            library.AddPlayTime("Sigil", TimeSpan.FromMinutes(50));
            library.AddPlayTime("sigil", TimeSpan.FromMinutes(40.5));
            library.AddPlayTime("Sunlust", TimeSpan.FromSeconds(0.9));
            library.AddPlayTime("Eviternity", TimeSpan.FromHours(2));
            library.Rename("Sigil", "Sigil II");
            library.Forget("Eviternity");

            var reloaded = new LibraryService(FilePath);
            Assert.Equal(new TimeSpan(1, 30, 30), reloaded.GetPlayTime("SIGIL II"));
            Assert.All(["Sigil", "Sunlust", "Eviternity"], name => Assert.Equal(TimeSpan.Zero, reloaded.GetPlayTime(name)));
        }

        [Fact]
        public void PlayTime_IgnoresValuesThatArentATime()
        {
            File.WriteAllText(FilePath, $"{{\"PlaySeconds\": {{\"Sigil\": -5, \"Sunlust\": {long.MaxValue}, \"Eviternity\": 60}}}}");

            var library = new LibraryService(FilePath);

            Assert.Equal(TimeSpan.Zero, library.GetPlayTime("Sigil"));
            Assert.Equal(TimeSpan.Zero, library.GetPlayTime("Sunlust"));
            Assert.Equal(TimeSpan.FromMinutes(1), library.GetPlayTime("Eviternity"));
        }

        [Fact]
        public void Sort_ByPlayTime_PutsTheMostPlayedFirstAndNeverPlayedLast()
        {
            var library = new LibraryService(FilePath);
            library.SetSortOrder(WadSortOrder.PlayTime);
            library.AddPlayTime("Sunlust", TimeSpan.FromHours(1));
            library.AddPlayTime("Sigil", TimeSpan.FromHours(30));

            Assert.Equal(["Sigil", "Sunlust", "ancient aliens", "Eviternity"], new LibraryService(FilePath).Sort(Wads));
        }

        [Fact]
        public void DamagedFile_IsCopiedBeforeItsSavedOver()
        {
            const string damaged = "{ \"Favorites\": [\"Sunlust\"], ";
            File.WriteAllText(FilePath, damaged);

            var library = new LibraryService(FilePath);
            Assert.NotNull(library.LoadError);
            Assert.False(File.Exists(library.BackupFilePath));

            library.SetFavorite("Sigil", true);
            library.SetFavorite("Eviternity", true);

            Assert.Equal(damaged, File.ReadAllText(library.BackupFilePath));
            Assert.Null(new LibraryService(FilePath).LoadError);
            Assert.True(new LibraryService(FilePath).IsFavorite("Sigil"));
        }

        [Fact]
        public void LockedFile_IsNeverSavedOverWithoutACopy()
        {
            new LibraryService(FilePath).SetFavorite("Sunlust", true);
            var original = File.ReadAllText(FilePath);
            LibraryService library;

            using (File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                library = new LibraryService(FilePath);
                Assert.NotNull(library.LoadError);
                Assert.Throws<IOException>(() => library.SetFavorite("Sigil", true));
            }

            Assert.Equal(original, File.ReadAllText(FilePath));

            library.SetFavorite("Sigil", true);
            Assert.Equal(original, File.ReadAllText(library.BackupFilePath));
        }

        [Fact]
        public void MissingFile_IsNotAnError() => Assert.Null(new LibraryService(FilePath).LoadError);

        [Fact]
        public void Changes_AreKeptAcrossRestarts()
        {
            var library = new LibraryService(FilePath);
            library.SetSortOrder(WadSortOrder.LastPlayed);
            library.SetFavoritesOnly(true);
            library.SetHideCompleted(true);
            library.SetWikiOnly(true);
            library.SetFavorite("Sigil", true);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 21, 18, 30, 0, DateTimeKind.Utc));

            var reloaded = new LibraryService(FilePath);

            Assert.Equal(WadSortOrder.LastPlayed, reloaded.SortOrder);
            Assert.True(reloaded.FavoritesOnly);
            Assert.True(reloaded.HideCompleted);
            Assert.True(reloaded.WikiOnly);
            Assert.True(reloaded.IsFavorite("SIGIL"));
            Assert.Equal(new DateTime(2026, 10, 21, 18, 30, 0, DateTimeKind.Utc), reloaded.GetLastPlayed("sunlust"));
            Assert.False(File.Exists(FilePath + ".tmp"));
        }

        [Fact]
        public void Rename_KeepsTheFavoriteAndHistoryUnderTheNewName()
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("Sigil", true);
            library.MarkPlayed("Sigil", new DateTime(2026, 10, 20));

            library.Rename("sigil", "Sigil II");

            var reloaded = new LibraryService(FilePath);
            Assert.True(reloaded.IsFavorite("Sigil II"));
            Assert.Equal(new DateTime(2026, 10, 20), reloaded.GetLastPlayed("Sigil II"));
            Assert.False(reloaded.IsFavorite("Sigil"));
            Assert.Null(reloaded.GetLastPlayed("Sigil"));
        }

        [Fact]
        public void Rename_ChangingOnlyTheCaseKeepsTheWad()
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("sigil", true);

            library.Rename("sigil", "Sigil");

            Assert.True(new LibraryService(FilePath).IsFavorite("Sigil"));
            Assert.Contains("\"Sigil\"", File.ReadAllText(FilePath));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Rename_DropsWhatAnotherWadLeftUnderTheNewName(bool renamedHasHistory)
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("Sunlust", true);
            library.SetCompleted("Sunlust", true);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 20));
            library.AddPlayTime("Sunlust", TimeSpan.FromHours(1));

            if (renamedHasHistory)
                library.SetPlayCount("Sigil", 3);

            library.Rename("Sigil", "sunlust");

            var reloaded = new LibraryService(FilePath);
            Assert.False(reloaded.IsFavorite("Sunlust"));
            Assert.False(reloaded.IsCompleted("Sunlust"));
            Assert.Null(reloaded.GetLastPlayed("Sunlust"));
            Assert.Equal(TimeSpan.Zero, reloaded.GetPlayTime("Sunlust"));
            Assert.Equal(renamedHasHistory ? 3 : 0, reloaded.GetPlayCount("Sunlust"));
        }

        [Fact]
        public void Window_IsKeptAcrossRestarts()
        {
            Assert.Null(new LibraryService(FilePath).Window);

            var window = new WindowPlacement(-1500, 40, 1000, 700, Maximized: true);
            new LibraryService(FilePath).SetWindow(window);

            Assert.Equal(window, new LibraryService(FilePath).Window);
        }

        [Fact]
        public void Rename_WithoutHistoryWritesNothing()
        {
            new LibraryService(FilePath).Rename("Sigil", "Sigil II");

            Assert.False(File.Exists(FilePath));
        }

        [Fact]
        public void MarkingManyWads_IsKeptAcrossRestartsAndCanBeUnmarked()
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("Another", true);
            library.SetFavorites(Wads, true);
            library.SetCompleted(Wads, true);

            var reloaded = new LibraryService(FilePath);

            Assert.All(Wads, w => Assert.True(reloaded.IsFavorite(w) && reloaded.IsCompleted(w)));
            Assert.All(Wads, w => Assert.Equal(0, reloaded.GetPlayCount(w)));

            reloaded.SetFavorites(Wads, false);
            reloaded.SetCompleted(Wads, false);
            reloaded = new LibraryService(FilePath);

            Assert.All(Wads, w => Assert.False(reloaded.IsFavorite(w) || reloaded.IsCompleted(w)));
            Assert.True(reloaded.IsFavorite("Another"));
        }

        [Fact]
        public void Completed_IsKeptAcrossRestartsAndRenames()
        {
            var library = new LibraryService(FilePath);
            library.SetCompleted("Sigil", true);
            library.SetCompleted("Sunlust", true);
            library.SetCompleted("sunlust", false);

            library.Rename("Sigil", "Sigil II");
            var reloaded = new LibraryService(FilePath);

            Assert.True(reloaded.IsCompleted("SIGIL II"));
            Assert.False(reloaded.IsCompleted("Sigil"));
            Assert.False(reloaded.IsCompleted("Sunlust"));

            reloaded.Forget("Sigil II");

            Assert.False(new LibraryService(FilePath).IsCompleted("Sigil II"));
        }

        [Fact]
        public void PlayCount_GoesFrom0To1WhenPlayedAndFollowsRenames()
        {
            var library = new LibraryService(FilePath);
            Assert.Equal(0, library.GetPlayCount("Sigil"));

            library.MarkPlayed("Sigil", new DateTime(2026, 10, 1));
            Assert.Equal(1, new LibraryService(FilePath).GetPlayCount("Sigil"));

            library.MarkPlayed("Sigil", new DateTime(2026, 10, 1));
            Assert.Equal(1, library.GetPlayCount("Sigil"));

            // Set back to 0 by hand, the next launch counts it again.
            library.SetPlayCount("Sigil", 0);
            library.MarkPlayed("Sigil", new DateTime(2026, 10, 1));
            Assert.Equal(1, library.GetPlayCount("Sigil"));

            library.SetPlayCount("sigil", 3);
            library.MarkPlayed("SIGIL", new DateTime(2026, 10, 2));
            library.Rename("Sigil", "Sigil II");

            var reloaded = new LibraryService(FilePath);
            Assert.Equal(3, reloaded.GetPlayCount("Sigil II"));
            Assert.Equal(0, reloaded.GetPlayCount("Sigil"));

            reloaded.Forget("Sigil II");

            Assert.Equal(0, new LibraryService(FilePath).GetPlayCount("Sigil II"));
        }

        [Fact]
        public void AWadPlayedBeforeTheCountWasKept_CountsAsPlayedOnce()
        {
            File.WriteAllText(FilePath, "{\"LastPlayed\": {\"Sigil\": \"2026-10-01T00:00:00Z\"}}");

            var library = new LibraryService(FilePath);
            Assert.Equal(1, library.GetPlayCount("Sigil"));

            library.MarkPlayed("Sigil", new DateTime(2026, 10, 2));

            Assert.Equal(1, new LibraryService(FilePath).GetPlayCount("Sigil"));
        }

        [Fact]
        public void SetPlayCount_ReplacesTheCountAndPlaysLeaveItAlone()
        {
            var library = new LibraryService(FilePath);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 1));

            library.SetPlayCount("sunlust", 4);
            library.MarkPlayed("Sunlust", new DateTime(2026, 10, 2));

            Assert.Equal(4, new LibraryService(FilePath).GetPlayCount("Sunlust"));

            library.SetPlayCount("Sunlust", 0);

            Assert.Equal(0, new LibraryService(FilePath).GetPlayCount("Sunlust"));
            Assert.Throws<ArgumentOutOfRangeException>(() => library.SetPlayCount("Sunlust", -1));
        }

        [Fact]
        public void Forget_DropsTheWadsHistory()
        {
            var library = new LibraryService(FilePath);
            library.SetFavorite("Sigil", true);
            library.MarkPlayed("Sigil", DateTime.UtcNow);

            library.Forget("sigil");
            var reloaded = new LibraryService(FilePath);

            Assert.False(reloaded.IsFavorite("Sigil"));
            Assert.Null(reloaded.GetLastPlayed("Sigil"));
        }

        [Theory]
        [InlineData("not json at all")]
        [InlineData("{\"SortOrder\": \"Sideways\"}")]
        [InlineData("")]
        public void ADamagedFile_StartsAnEmptyLibrary(string content)
        {
            File.WriteAllText(FilePath, content);

            var library = new LibraryService(FilePath);

            Assert.Equal(WadSortOrder.Name, library.SortOrder);
            Assert.False(library.FavoritesOnly);
            Assert.False(library.IsFavorite("Sigil"));
        }

        [Fact]
        public void AFileFromBeforeTheFavoritesFilter_ListsEveryWad()
        {
            File.WriteAllText(FilePath, "{\"SortOrder\": \"LastPlayed\", \"Favorites\": [\"Sigil\"]}");

            var library = new LibraryService(FilePath);

            Assert.False(library.FavoritesOnly);
            Assert.False(library.HideCompleted);
            Assert.False(library.WikiOnly);
            Assert.True(library.IsFavorite("Sigil"));
        }

        [Fact]
        public void AMissingFile_StartsAnEmptyLibraryWithoutCreatingIt()
        {
            var library = new LibraryService(FilePath);

            Assert.Equal(WadSortOrder.Name, library.SortOrder);
            Assert.False(File.Exists(FilePath));
        }
    }
}
