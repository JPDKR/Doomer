using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

namespace Doomer.Forms
{
    // Runs a WAD and keeps out of the way until its game closes.
    public partial class Doomer
    {
        // The batches whose game is still open, so a double click or a second click doesn't launch it again.
        // Kept by path, so it survives the buttons being rebuilt.
        private readonly HashSet<string> _runningBatches = new(StringComparer.OrdinalIgnoreCase);

        // How long each open game has been running, by its WAD's name.
        private readonly Dictionary<string, PlayTimer> _playing = new(StringComparer.OrdinalIgnoreCase);

        // How long a game's button shows it's loading when its window never takes the focus.
        private static readonly TimeSpan LoadingTimeout = TimeSpan.FromSeconds(20);

        // Keeps the window from being used while a game loads.
        private readonly InputBlocker _inputBlocker;

        // Set while the window is minimized because a game started, so it comes back when the last one closes.
        private bool _minimizedForGame;
        private FormWindowState _stateBeforeGame;

        private async void Boton_Click(object sender, EventArgs e)
        {
            if (sender is not Button boton || boton.Tag is not string path)
                return;

            var alreadyRunning = "  " + string.Format(Strings.StatusAlreadyRunning, boton.Name);

            if (!_runningBatches.Add(path))
            {
                lblStatus.Text = alreadyRunning;
                return;
            }

            var launching = "  " + string.Format(Strings.StatusLaunching, boton.Name);
            var overlay = new LoadingOverlay(boton, Strings.LoadingGame);
            var loading = true;
            var started = false;
            var launchedAt = DateTime.Now;
            using var watch = new System.Windows.Forms.Timer { Interval = 250 };
            lblStatus.Text = launching;
            _inputBlocker.Block();

            // The batch only returns once the game is closed, so the loading lasts until the game's window is in
            // front, or a while if it never is (e.g. it opens behind another window). Either way the game is running
            // by then, so Doomer gets out of its way. Switching to a window that was already open doesn't count.
            void StopLoading(bool gameStarted)
            {
                if (!loading)
                    return;

                loading = false;
                started = gameStarted;
                watch.Stop();
                overlay.Dispose();
                _inputBlocker.Unblock();

                if (IsDisposed)
                    return;

                if (lblStatus.Text == launching)
                    ApplyFilter();

                if (gameStarted && WindowState != FormWindowState.Minimized)
                {
                    _stateBeforeGame = WindowState;
                    _minimizedForGame = true;
                    WindowState = FormWindowState.Minimized;
                }
            }

            var closed = false;

            // Called as soon as the game closes, before any error about it is shown, so the window is back for it.
            // Called again in the finally, so it only counts the first time: otherwise, after the user launched
            // the same WAD again while an error about this run was shown, it would mark that new run as closed.
            void GameClosed()
            {
                if (closed)
                    return;

                closed = true;
                StopLoading(gameStarted: false);
                _runningBatches.Remove(path);

                if (_runningBatches.Count == 0)
                    RestoreAfterGame();
            }

            watch.Tick += (s, e) =>
            {
                if (ForegroundWindow.IsFromProcessStartedSince(launchedAt))
                    StopLoading(gameStarted: true);
            };
            watch.Start();
            _ = Task.Delay(LoadingTimeout).ContinueWith(_ => StopLoading(gameStarted: true),
                TaskScheduler.FromCurrentSynchronizationContext());

            try
            {
                await LaunchAsync(boton.Name, path, GameClosed, () => started);
            }
            finally
            {
                GameClosed();

                // The notice was about this game, which isn't running anymore.
                if (!IsDisposed && lblStatus.Text == alreadyRunning)
                    ApplyFilter();
            }
        }

        // Brings the window back as it was before a game minimized it, unless the user already did.
        private void RestoreAfterGame()
        {
            if (!_minimizedForGame || IsDisposed)
                return;

            _minimizedForGame = false;

            if (WindowState != FormWindowState.Minimized)
                return;

            WindowState = _stateBeforeGame;
            Activate();
        }

        private void AddPlayTime(string name, TimeSpan time)
        {
            // Like the date it was played, not worth interrupting the user if it can't be saved.
            try
            {
                _library.AddPlayTime(name, time);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            if (IsDisposed)
                return;

            if (flowLayoutPanel1.Controls[name] is Button boton)
                ApplyMarkStyle(boton);

            if (_library.SortOrder == WadSortOrder.PlayTime)
                ApplyOrder();
        }

        // Closed with a game still open, Doomer can't tell when it ends, so it keeps the time until now.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var (name, playing) in _playing)
                AddPlayTime(name, playing.Elapsed);

            _playing.Clear();
            SaveWindowPlacement();
            base.OnFormClosed(e);
        }

        // Puts back when a WAD was last played, and its count, after a launch that failed.
        private void ForgetFailedLaunch(string name, (DateTime? LastPlayed, int? PlayCount) before)
        {
            try
            {
                _library.RestorePlayed(name, before);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            if (IsDisposed)
                return;

            flowLayoutPanel1.Controls[name]?.Invalidate();

            if (_library.SortOrder == WadSortOrder.LastPlayed)
                ApplyOrder();
        }

        private async Task LaunchAsync(string name, string path, Action gameClosed, Func<bool> gameStarted)
        {
            var before = _library.GetPlayed(name);

            // Recorded before launching, since RunAsync only returns once the game is closed.
            // Not being able to save it is no reason to keep the user from playing.
            try
            {
                _library.MarkPlayed(name, DateTime.UtcNow);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            // A count of 0 has just gone up to 1.
            flowLayoutPanel1.Controls[name]?.Invalidate();

            if (_library.SortOrder == WadSortOrder.LastPlayed)
                ApplyOrder();

            var playing = new PlayTimer();
            _playing[name] = playing;
            string? errors;

            try
            {
                errors = await BatchLaunchService.RunAsync(path);
            }
            catch (Exception ex)
            {
                _playing.Remove(name);
                gameClosed();
                ForgetFailedLaunch(name, before);
                MessageBox.Show(this, string.Format(Strings.CantExecuteFile, ex.Message), Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Before gameClosed, after which it can be launched again.
            _playing.Remove(name);
            gameClosed();

            // A game that closed with an error after it was up was still played.
            if (errors is not null && !gameStarted())
                ForgetFailedLaunch(name, before);
            else
                AddPlayTime(name, playing.Elapsed);

            // The console is hidden, so whatever went wrong would otherwise go unseen.
            if (errors is not null && !IsDisposed)
                MessageBox.Show(this, string.Format(Strings.BatchFailed, Path.GetFileNameWithoutExtension(path),
                        BatchLaunchService.ShortenErrors(errors)),
                    Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
