using System.Text.Json;
using System.Text.Json.Serialization;

namespace Doomer.Services
{
    public enum WadSortOrder
    {
        Name,
        LastPlayed,
        PlayTime
    }

    // What the user does with their WADs (favorites, which ones they finished, when each was last played,
    // how many times and for how long, how the list is sorted), kept apart from the settings in its own file. WADs are known by their batch file's name.
    public class LibraryService
    {
        private readonly string _filePath;
        private readonly HashSet<string> _favorites = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _completed = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _lastPlayed = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _playCount = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, long> _playSeconds = new(StringComparer.OrdinalIgnoreCase);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public WadSortOrder SortOrder { get; private set; }

        // Whether the main window lists only the favorites.
        public bool FavoritesOnly { get; private set; }

        // Whether the main window leaves out the completed WADs.
        public bool HideCompleted { get; private set; }

        // Whether the main window lists only the WADs with a Doom Wiki page.
        public bool WikiOnly { get; private set; }

        // Where the main window was when it was last closed; null until then.
        public WindowPlacement? Window { get; private set; }

        // Why the file couldn't be read, so the library started empty instead; null when it was (or there was none).
        public string? LoadError { get; }

        // Where a file that couldn't be read is copied before anything is saved over it.
        public string BackupFilePath { get; }

        private bool _backUpBeforeSaving;

        // A missing or unreadable file just starts an empty library, so it never stops the app from opening.
        public LibraryService(string filePath)
        {
            _filePath = filePath;
            // Dated, so a second damaged file doesn't replace the copy of the first.
            BackupFilePath = Path.ChangeExtension(filePath, $".damaged-{DateTime.Now:yyyyMMdd-HHmmss}.json");

            LibraryData? data = null;

            try
            {
                if (File.Exists(filePath))
                    data = JsonSerializer.Deserialize<LibraryData>(File.ReadAllText(filePath), JsonOptions);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                LoadError = ex.Message;
                _backUpBeforeSaving = true;
            }

            if (data is null)
                return;

            SortOrder = Enum.IsDefined(data.SortOrder) ? data.SortOrder : WadSortOrder.Name;
            FavoritesOnly = data.FavoritesOnly;
            HideCompleted = data.HideCompleted;
            WikiOnly = data.WikiOnly;
            Window = data.Window;
            _favorites.UnionWith(data.Favorites ?? []);
            _completed.UnionWith(data.Completed ?? []);

            foreach (var (name, when) in data.LastPlayed ?? [])
                _lastPlayed[name] = when;

            foreach (var (name, count) in data.PlayCount ?? [])
                if (count >= 0)
                    _playCount[name] = count;

            foreach (var (name, seconds) in data.PlaySeconds ?? [])
                if (seconds is > 0 and <= MaxPlaySeconds)
                    _playSeconds[name] = seconds;
        }

        // A hundred years: past it, the file was edited by hand to something that isn't a time.
        private const long MaxPlaySeconds = 100L * 365 * 24 * 3600;

        public bool IsFavorite(string name) => _favorites.Contains(name);

        public bool IsCompleted(string name) => _completed.Contains(name);

        public DateTime? GetLastPlayed(string name) => _lastPlayed.TryGetValue(name, out var when) ? when : null;

        // A WAD played back when launching it added to the count, but before the count was kept, counts as
        // played once.
        public int GetPlayCount(string name) =>
            _playCount.TryGetValue(name, out var count) ? count : _lastPlayed.ContainsKey(name) ? 1 : 0;

        // The time its game has been open, added up since Doomer keeps it.
        public TimeSpan GetPlayTime(string name) =>
            _playSeconds.TryGetValue(name, out var seconds) ? TimeSpan.FromSeconds(seconds) : TimeSpan.Zero;

        // The setters save right away and throw if the file can't be written.
        public void SetSortOrder(WadSortOrder order)
        {
            SortOrder = order;
            Save();
        }

        public void SetFavoritesOnly(bool favoritesOnly)
        {
            FavoritesOnly = favoritesOnly;
            Save();
        }

        public void SetHideCompleted(bool hideCompleted)
        {
            HideCompleted = hideCompleted;
            Save();
        }

        public void SetWikiOnly(bool wikiOnly)
        {
            WikiOnly = wikiOnly;
            Save();
        }

        public void SetWindow(WindowPlacement window)
        {
            if (window == Window)
                return;

            Window = window;
            Save();
        }

        public void SetFavorite(string name, bool favorite)
        {
            if (favorite)
                _favorites.Add(name);
            else
                _favorites.Remove(name);

            Save();
        }

        public void SetCompleted(string name, bool completed)
        {
            if (completed)
                _completed.Add(name);
            else
                _completed.Remove(name);

            Save();
        }

        // Many WADs at once, saving a single time.
        public void SetFavorites(IEnumerable<string> names, bool favorite)
        {
            if (favorite)
                _favorites.UnionWith(names);
            else
                _favorites.ExceptWith(names);

            Save();
        }

        public void SetCompleted(IEnumerable<string> names, bool completed)
        {
            if (completed)
                _completed.UnionWith(names);
            else
                _completed.ExceptWith(names);

            Save();
        }

        // Records when it was played. A WAD whose count is 0 starts at 1, since it's now been played at least
        // once; any other count is left for the user to set by hand.
        public void MarkPlayed(string name, DateTime when)
        {
            _playCount[name] = Math.Max(GetPlayCount(name), 1);
            _lastPlayed[name] = when;
            Save();
        }

        // What MarkPlayed changes, taken before it so RestorePlayed can put it back.
        public (DateTime? LastPlayed, int? PlayCount) GetPlayed(string name) =>
            (GetLastPlayed(name), _playCount.TryGetValue(name, out var count) ? count : null);

        // For a launch that failed, so it doesn't count as having played it.
        public void RestorePlayed(string name, (DateTime? LastPlayed, int? PlayCount) before)
        {
            if (before.LastPlayed is { } when)
                _lastPlayed[name] = when;
            else
                _lastPlayed.Remove(name);

            if (before.PlayCount is { } count)
                _playCount[name] = count;
            else
                _playCount.Remove(name);

            Save();
        }

        public void AddPlayTime(string name, TimeSpan time)
        {
            var seconds = (long)time.TotalSeconds;

            if (seconds <= 0)
                return;

            _playSeconds[name] = Math.Min(_playSeconds.GetValueOrDefault(name) + seconds, MaxPlaySeconds);
            Save();
        }

        // Past the first launch, the only way the count changes: the user enters it by hand.
        public void SetPlayCount(string name, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            _playCount[name] = count;
            Save();
        }

        // For a renamed batch, so it's still a favorite (or completed) and keeps its history under the new name. What a
        // batch deleted outside Doomer left under that name is dropped, since it's another WAD's.
        public void Rename(string oldName, string newName)
        {
            var favorite = _favorites.Remove(oldName);
            var completed = _completed.Remove(oldName);
            var played = _lastPlayed.Remove(oldName, out var when);
            var counted = _playCount.Remove(oldName, out var count);
            var timed = _playSeconds.Remove(oldName, out var seconds);

            // After taking the old name out, so a rename that only changes the case loses nothing.
            var leftover = Remove(newName);

            if (!favorite && !completed && !played && !counted && !timed && !leftover)
                return;

            if (favorite)
                _favorites.Add(newName);

            if (completed)
                _completed.Add(newName);

            if (played)
                _lastPlayed[newName] = when;

            if (counted)
                _playCount[newName] = count;

            if (timed)
                _playSeconds[newName] = seconds;

            Save();
        }

        // For a deleted batch or a name a new one takes, so the new one doesn't inherit another's history.
        public void Forget(string name)
        {
            if (Remove(name))
                Save();
        }

        // Whether there was anything to remove.
        private bool Remove(string name) =>
            _favorites.Remove(name) | _completed.Remove(name) | _lastPlayed.Remove(name) | _playCount.Remove(name) |
            _playSeconds.Remove(name);

        // In the chosen order, favorites included. WADs never played come last when sorting by last or time
        // played, and ties fall back to the name.
        public List<string> Sort(IEnumerable<string> names)
        {
            var ordered = SortOrder switch
            {
                WadSortOrder.LastPlayed => names.OrderByDescending(n => GetLastPlayed(n) ?? DateTime.MinValue)
                    .ThenBy(n => n, StringComparer.OrdinalIgnoreCase),
                WadSortOrder.PlayTime => names.OrderByDescending(GetPlayTime).ThenBy(n => n, StringComparer.OrdinalIgnoreCase),
                _ => names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            };

            return [.. ordered];
        }

        private void Save()
        {
            // If it can't be copied, this throws and nothing is saved, rather than losing what the file has.
            if (_backUpBeforeSaving)
            {
                if (File.Exists(_filePath))
                    File.Copy(_filePath, BackupFilePath, overwrite: true);

                _backUpBeforeSaving = false;
            }

            var data = new LibraryData
            {
                SortOrder = SortOrder,
                FavoritesOnly = FavoritesOnly,
                HideCompleted = HideCompleted,
                WikiOnly = WikiOnly,
                Window = Window,
                Favorites = [.. _favorites.Order(StringComparer.OrdinalIgnoreCase)],
                Completed = [.. _completed.Order(StringComparer.OrdinalIgnoreCase)],
                LastPlayed = new(_lastPlayed, StringComparer.OrdinalIgnoreCase),
                PlayCount = new(_playCount, StringComparer.OrdinalIgnoreCase),
                PlaySeconds = new(_playSeconds, StringComparer.OrdinalIgnoreCase)
            };

            AtomicFile.WriteAllText(_filePath, JsonSerializer.Serialize(data, JsonOptions));
        }

        private class LibraryData
        {
            public WadSortOrder SortOrder { get; set; }
            public bool FavoritesOnly { get; set; }
            public bool HideCompleted { get; set; }
            public bool WikiOnly { get; set; }
            public WindowPlacement? Window { get; set; }
            public List<string>? Favorites { get; set; }
            public List<string>? Completed { get; set; }
            public Dictionary<string, DateTime>? LastPlayed { get; set; }
            public Dictionary<string, int>? PlayCount { get; set; }
            public Dictionary<string, long>? PlaySeconds { get; set; }
        }
    }
}
