using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;
using System.Diagnostics;

namespace Doomer.Forms
{
    public partial class Doomer : Form
    {
        private PortsSettings _ports = default!;
        private FoldersSettings _folders = default!;
        private IconsSettings _iconsSettings = default!;
        private readonly ToolTip _wadTooltip = new();
        private readonly Font _wadButtonFont = new("Segoe UI", 8.5f);
        private CancellationTokenSource? _loadCts;
        private readonly LibraryService _library = new(AppConfiguration.LibraryFilePath);

        // The batches whose game is still open, so a double click or a second click doesn't launch it again.
        // Kept by path, so it survives the buttons being rebuilt.
        private readonly HashSet<string> _runningBatches = new(StringComparer.OrdinalIgnoreCase);

        // The batches with a Doom Wiki page, whose buttons show the globe that opens it. Kept by path too.
        private readonly HashSet<string> _wikiPages = new(StringComparer.OrdinalIgnoreCase);

        // How long a game's button shows it's loading when its window never takes the focus.
        private static readonly TimeSpan LoadingTimeout = TimeSpan.FromSeconds(20);

        // Keeps the window from being used while a game loads.
        private readonly InputBlocker _inputBlocker;

        // Set while the window is minimized because a game started, so it comes back when the last one closes.
        private bool _minimizedForGame;
        private FormWindowState _stateBeforeGame;

        // A newer version the user didn't install when asked; the status bar's version offers it until then.
        private UpdateInfo? _pendingUpdate;
        private bool _installingUpdate;

        // Whether the focused WAD shows its ring: only once the keyboard is used, and not after a click, like
        // Windows' own focus cues.
        private bool _showFocusRing;

        // The WAD the keyboard was on, so coming back from the search box lands there again.
        private string? _lastFocusedWad;

        private readonly SingleInstance? _instance;

        public Doomer(SingleInstance? instance = null)
        {
            _instance = instance;
            InitializeComponent();
            _inputBlocker = new(this);
            components?.Add(_wadTooltip);
            ApplyTexts();
            lblVersion.Text = $"v{UpdateService.CurrentVersion}";
            lblVersion.Click += lblVersion_Click;
            lblVersion.MouseEnter += lblVersion_MouseEnter;
            lblVersion.MouseLeave += lblVersion_MouseLeave;
            LoadConfiguration();
            ApplyDarkTheme();
            EnableArchiveDrop(this);
            EnableArchiveDrop(flowLayoutPanel1);
        }

        private void LoadConfiguration()
        {
            _ports = AppConfiguration.Ports;
            _folders = AppConfiguration.Folders;
            _iconsSettings = AppConfiguration.Interface.Icons;
        }

        private void ApplyDarkTheme()
        {
            BackColor = Theme.Background;
            ForeColor = Theme.Text;

            menuStrip1.BackColor = Theme.Bar;
            menuStrip1.ForeColor = Theme.Text;
            menuStrip1.Renderer = new DarkMenuRenderer();

            sortToolStripMenuItem.DropDown.Renderer = menuStrip1.Renderer;
            UpdateSortMenu();

            libraryToolStripMenuItem.DropDown.Renderer = menuStrip1.Renderer;
            viewToolStripMenuItem.DropDown.Renderer = menuStrip1.Renderer;
            helpToolStripMenuItem.DropDown.Renderer = menuStrip1.Renderer;
            UpdateViewMenu();

            foreach (ToolStripItem item in menuStrip1.Items)
                item.ForeColor = Theme.Text;

            txtSearch.BackColor = Theme.SearchBox;
            txtSearch.ForeColor = Theme.Text;

            flowLayoutPanel1.BackColor = Theme.Background;

            statusStrip1.BackColor = Theme.Bar;
            statusStrip1.Renderer = new DarkMenuRenderer();
            lblStatus.ForeColor = Theme.MutedText;

            loadingPanel.BackColor = Theme.Background;
            lblLoading.ForeColor = Theme.MutedText;
            lblVersion.ForeColor = Theme.MutedText;

            lblEmpty.BackColor = Theme.Background;
            lblEmpty.ForeColor = Theme.MutedText;
        }

        private void ApplyTexts()
        {
            addBatchFileToolStripMenuItem.Text = Strings.MenuAddBatch;
            addBatchFileToolStripMenuItem.ToolTipText = $"{Strings.MenuAddBatch} (Ctrl+N)";
            libraryToolStripMenuItem.Text = Strings.MenuLibrary;
            refreshListToolStripMenuItem.Text = Strings.MenuRefresh;
            settingsToolStripMenuItem.ToolTipText = $"{Strings.MenuSettings} (Ctrl+,)";
            settingsToolStripMenuItem.AccessibleName = Strings.MenuSettings;
            txtSearch.TextBox.PlaceholderText = Strings.SearchPlaceholder;
            txtSearch.ToolTipText = $"{Strings.SearchPlaceholder} (Ctrl+F)";
            clearSearchToolStripMenuItem.ToolTipText = Strings.ClearSearch;
            clearSearchToolStripMenuItem.AccessibleName = Strings.ClearSearch;
            lblLoading.Text = Strings.LoadingWads;
            sortToolStripMenuItem.Text = Strings.MenuSort;
            sortByNameToolStripMenuItem.Text = Strings.MenuSortByName;
            sortByLastPlayedToolStripMenuItem.Text = Strings.MenuSortByLastPlayed;
            viewToolStripMenuItem.Text = Strings.MenuView;
            favoritesOnlyToolStripMenuItem.Text = Strings.MenuFavoritesOnly;
            favoritesOnlyToolStripMenuItem.ToolTipText = Strings.MenuFavoritesOnlyTooltip;
            wikiOnlyToolStripMenuItem.Text = Strings.MenuWikiOnly;
            wikiOnlyToolStripMenuItem.ToolTipText = Strings.MenuWikiOnlyTooltip;
            hideCompletedToolStripMenuItem.Text = Strings.MenuHideCompleted;
            hideCompletedToolStripMenuItem.ToolTipText = Strings.MenuHideCompletedTooltip;
            helpToolStripMenuItem.Text = Strings.MenuHelp;
            shortcutsToolStripMenuItem.Text = Strings.ShortcutsTitle;
            aboutToolStripMenuItem.Text = Strings.AboutTitle;

            if (_pendingUpdate is not null)
                ShowPendingUpdate(_pendingUpdate);
        }

        // Starting Doomer again shows this window instead of opening a second one.
        private void ShowFromAnotherCopy()
        {
            try
            {
                BeginInvoke(() => ForegroundWindow.Show(this));
            }
            // It's closing.
            catch (InvalidOperationException)
            {
            }
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            _instance?.OnShowRequested(ShowFromAnotherCopy);

            // Images a crash left in the temp folder, and past updates' installers. It never fails, so it runs on its own in the background.
            _ = Task.Run(() => TempFileService.DeleteLeftovers(Path.GetTempPath(), TimeSpan.FromDays(1), DateTime.UtcNow));

            await LoadButtonsBatchAsync();

            // So the arrows and Enter work from the start, unless the search was already being typed in.
            if (!txtSearch.Focused)
                FocusWads();

            if (_library.LoadError is { } error)
                MessageBox.Show(this, string.Format(Strings.LibraryLoadError, AppConfiguration.LibraryFilePath, error, _library.BackupFilePath),
                    Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            await CheckForUpdateAsync();
        }

        private async Task CheckForUpdateAsync()
        {
            var update = await UpdateService.CheckForUpdateAsync();
            if (update is null)
                return;

            // Whatever the answer, the version in the status bar offers the update until it's installed.
            // Skipping a version only stops the dialog from asking again.
            ShowPendingUpdate(update);

            if (UpdateService.IsSkipped(update, UpdateService.GetSkippedVersion(AppConfiguration.SkippedUpdateFilePath)))
                return;

            var answer = AskToUpdate(update, offerSkip: true);

            if (answer == UpdateAnswer.Skip)
            {
                // If it can't be saved, the worst case is being asked again on the next start.
                try
                {
                    UpdateService.SkipVersion(AppConfiguration.SkippedUpdateFilePath, update.Version);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            if (answer == UpdateAnswer.Update)
                await InstallUpdateAsync(update);
        }

        private enum UpdateAnswer { Update, Later, Skip }

        private UpdateAnswer AskToUpdate(UpdateInfo update, bool offerSkip)
        {
            // MessageBox can't name its buttons, so this uses Windows' task dialog for the third choice.
            var updateButton = new TaskDialogButton(Strings.UpdateNowButton);
            var skipButton = new TaskDialogButton(Strings.UpdateSkipButton);
            var page = new TaskDialogPage
            {
                Caption = Strings.UpdateAvailableTitle,
                Text = string.Format(Strings.UpdateAvailableMessage, update.Version, UpdateService.CurrentVersion),
                Icon = TaskDialogIcon.Information,
                Buttons = { updateButton, new TaskDialogButton(Strings.UpdateLaterButton) },
                DefaultButton = updateButton
            };

            if (offerSkip)
                page.Buttons.Add(skipButton);

            var answer = TaskDialog.ShowDialog(this, page);
            return answer == updateButton ? UpdateAnswer.Update
                : answer == skipButton ? UpdateAnswer.Skip
                : UpdateAnswer.Later;
        }

        private void ShowPendingUpdate(UpdateInfo update)
        {
            _pendingUpdate = update;
            lblVersion.Text = string.Format(Strings.UpdateIndicator, update.Version);
            lblVersion.ToolTipText = string.Format(Strings.UpdateIndicatorTooltip, update.Version, UpdateService.CurrentVersion) + " (Ctrl+U)";
            lblVersion.Tag = Theme.UpdateAvailable;
            statusStrip1.ShowItemToolTips = true;
        }

        private void lblVersion_Click(object? sender, EventArgs e) => OfferPendingUpdate();

        private async void OfferPendingUpdate()
        {
            if (_pendingUpdate is not { } update || _installingUpdate)
                return;

            if (AskToUpdate(update, offerSkip: false) == UpdateAnswer.Update)
                await InstallUpdateAsync(update);
        }

        // The hand shows the version can be clicked, but only while it offers an update.
        private void lblVersion_MouseEnter(object? sender, EventArgs e)
        {
            if (_pendingUpdate is not null)
                statusStrip1.Cursor = Cursors.Hand;
        }

        private void lblVersion_MouseLeave(object? sender, EventArgs e) => statusStrip1.Cursor = Cursors.Default;

        private async Task InstallUpdateAsync(UpdateInfo update)
        {
            if (_installingUpdate)
                return;

            _installingUpdate = true;
            var previousStatus = lblStatus.Text;
            try
            {
                lblStatus.Text = "  " + string.Format(Strings.UpdateDownloading, update.Version);
                UseWaitCursor = true;

                var installerPath = await UpdateService.DownloadInstallerAsync(update);
                UpdateService.RunInstaller(installerPath);
                Close();
            }
            catch (Exception ex)
            {
                UseWaitCursor = false;
                lblStatus.Text = previousStatus;
                MessageBox.Show(string.Format(Strings.UpdateFailedMessage, ex.Message), Strings.UpdateFailedTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _installingUpdate = false;
            }
        }

        private record WadEntry(string File, string Name, Bitmap? Icon, Color? IconColor, bool HasWikiPage);

        // Reads the batch files and decodes their icons off the UI thread, then builds the buttons.
        // A newer call cancels an older one still running, so only the latest result is shown.
        private async Task LoadButtonsBatchAsync()
        {
            _loadCts?.Cancel();
            var cts = new CancellationTokenSource();
            _loadCts = cts;

            loadingPanel.Visible = true;
            loadingPanel.BringToFront();

            var batches = _folders.Batches;
            var images = _folders.Images;
            var iconSize = new Size(_iconsSettings.Width, _iconsSettings.Height);

            List<WadEntry> entries;
            try
            {
                entries = await Task.Run(() => ReadWads(batches, images, iconSize, cts.Token), cts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            // A missing or unreadable folder (a disconnected network drive, no permission) is reported like a
            // missing one, so the list doesn't stay stuck on "Loading".
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                if (_loadCts != cts || IsDisposed)
                    return;

                ShowButtons([]);
                MessageBox.Show(string.Format(Strings.BatchsDirNotFoundOpenSettings, ex.Message),
                    Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (_loadCts != cts || IsDisposed)
            {
                foreach (var entry in entries)
                    entry.Icon?.Dispose();
                return;
            }

            ShowButtons(entries);
        }

        private static List<WadEntry> ReadWads(BatchSettings batches, ImageSettings images, Size iconSize, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(batches.Path))
                return [];

            var entries = new List<WadEntry>();
            try
            {
                foreach (var file in Directory.GetFiles(batches.Path, $"*{batches.Extension}"))
                {
                    token.ThrowIfCancellationRequested();
                    var icon = LoadIcon(BatchFileService.GetImagePath(file, images), iconSize);
                    entries.Add(new WadEntry(file, Path.GetFileNameWithoutExtension(file),
                        icon, icon is null ? null : DominantColorService.Find(icon), ReadWikiUrl(file) is not null));
                }
            }
            catch
            {
                foreach (var entry in entries)
                    entry.Icon?.Dispose();
                throw;
            }

            return entries;
        }

        private static Bitmap? LoadIcon(string? iconPath, Size size)
        {
            if (iconPath is null || !File.Exists(iconPath))
                return null;

            try
            {
                using var img = Image.FromFile(iconPath);
                return ImageFileService.ResizeToFit(img, size);
            }
            catch
            {
                return null;
            }
        }

        private void ShowButtons(List<WadEntry> entries)
        {
            // The list is rebuilt after a change (an edit, a refresh...), and the keyboard should stay on the same WAD.
            var focusedWad = FocusedWad()?.Name;
            flowLayoutPanel1.SuspendLayout();

            // A copy, since disposing a button takes it out of the collection and would skip the next one.
            foreach (var control in flowLayoutPanel1.Controls.Cast<Control>().ToList())
            {
                if (control is Button boton)
                {
                    boton.Image?.Dispose();
                    boton.ContextMenuStrip?.Dispose();
                }

                control.Dispose();
            }

            flowLayoutPanel1.Controls.Clear();
            // It keeps the buttons it has a text for, even disposed ones.
            _wadTooltip.RemoveAll();
            _wikiPages.Clear();
            _wikiPages.UnionWith(entries.Where(e => e.HasWikiPage).Select(e => e.File));
            var order = _library.Sort(entries.Select(e => e.Name));
            flowLayoutPanel1.Controls.AddRange([.. entries.OrderBy(e => order.IndexOf(e.Name)).Select(CreateWadButton)]);
            ApplyFilter();

            flowLayoutPanel1.ResumeLayout();
            loadingPanel.Visible = false;

            if (focusedWad is not null)
                FocusWad(VisibleWads().FirstOrDefault(b => b.Name == focusedWad) ?? VisibleWads().FirstOrDefault());
        }

        private Button CreateWadButton(WadEntry entry)
        {
            Button boton = new()
            {
                Width = _iconsSettings.Width + 10,
                Height = _iconsSettings.Height + 10,
                Tag = entry.File,
                Name = entry.Name,
                // A button showing only its image has no text for a screen reader to say.
                AccessibleName = entry.Name,
                Margin = new Padding(_iconsSettings.Padding),
                FlatStyle = FlatStyle.Flat,
                // The icon's main color fills what the image leaves free.
                BackColor = entry.IconColor ?? Theme.Input,
                ForeColor = Theme.Text,
                Cursor = Cursors.Hand,
            };

            boton.FlatAppearance.MouseOverBackColor = entry.IconColor is { } color ? Theme.Lighten(color) : Theme.WadButtonHover;
            ApplyMarkStyle(boton);
            boton.ContextMenuStrip = BuildWadContextMenu(boton);

            if (entry.Icon is not null)
            {
                boton.Image = entry.Icon;
                boton.ImageAlign = ContentAlignment.MiddleCenter;
            }
            else
            {
                boton.Text = entry.Name;
                boton.Font = _wadButtonFont;
            }

            // A completed WAD is shaded, and the one with the keyboard focus gets a ring that the flat style's
            // dotted line can't give it over an image. Both go under the corner icons, since they paint after.
            boton.Paint += (s, e) =>
            {
                if (_library.IsCompleted(boton.Name))
                {
                    using var shade = new SolidBrush(Theme.CompletedShade);
                    e.Graphics.FillRectangle(shade, boton.ClientRectangle);
                }

                if (boton.Focused && _showFocusRing)
                {
                    using var ring = new Pen(Theme.Focus, 3) { Alignment = System.Drawing.Drawing2D.PenAlignment.Inset };
                    e.Graphics.DrawRectangle(ring, 0, 0, boton.Width - 1, boton.Height - 1);
                }
            };
            boton.MouseDown += (s, e) => _showFocusRing = false;
            boton.GotFocus += (s, e) => _lastFocusedWad = boton.Name;

            var star = new FavoriteStar(boton, () => _library.IsFavorite(boton.Name));
            var check = new CompletedCheck(boton, () => _library.IsCompleted(boton.Name));
            var wiki = new WikiIcon(boton, () => _wikiPages.Contains(entry.File));
            var playCount = new PlayCountBadge(boton, () => _library.GetPlayCount(boton.Name));
            playCount.RightClicked += () => ChangePlayCount(boton, _ => 0);
            boton.Click += (s, e) =>
            {
                if (star.Pressed)
                    ToggleFavorite(boton);
                else if (check.Pressed)
                    ToggleCompleted(boton);
                else if (wiki.Pressed)
                    OpenWikiPage(entry.File);
                else if (playCount.Pressed)
                    ChangePlayCount(boton, count => Math.Min(count + 1, MaxPlayCount));
                else if (!star.WentDownOnIcon && !check.WentDownOnIcon && !wiki.WentDownOnIcon && !playCount.WentDownOnIcon)
                    Boton_Click(s!, e);
            };
            EnableArchiveDrop(boton);
            return boton;
        }

        // Filters the already loaded buttons in place, so searching never touches the disk.
        private void ApplyFilter()
        {
            var filter = txtSearch.Text;
            var favoritesOnly = _library.FavoritesOnly;
            var hideCompleted = _library.HideCompleted;
            var wikiOnly = _library.WikiOnly;
            int count = 0;

            bool HasWikiPage(Control c) => c.Tag is string path && _wikiPages.Contains(path);

            // Whether a WAD gets past the View menu's filters, regardless of the search.
            bool PassesFilters(Control c) =>
                (!favoritesOnly || _library.IsFavorite(c.Name)) && (!hideCompleted || !_library.IsCompleted(c.Name)) &&
                (!wikiOnly || HasWikiPage(c));

            flowLayoutPanel1.SuspendLayout();
            foreach (Control control in flowLayoutPanel1.Controls)
            {
                control.Visible = control.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) && PassesFilters(control);
                if (control.Visible)
                    count++;
            }
            flowLayoutPanel1.ResumeLayout();

            var loaded = string.Format(count == 1 ? Strings.StatusWadCountOne : Strings.StatusWadCountMany, count);
            var filters = new List<string>();
            if (favoritesOnly)
                filters.Add(Strings.StatusFavoritesOnly);
            if (wikiOnly)
                filters.Add(Strings.StatusWikiOnly);
            if (hideCompleted)
                filters.Add(Strings.StatusCompletedHidden);
            if (filters.Count > 0)
                loaded += $" ({string.Join(", ", filters)})";
            lblStatus.Text = $"  {loaded}   |   {_folders.Batches.Path}";

            // With a filter on, an empty window says why and how to get out of it. In an empty list, though, hiding
            // the completed WADs or those without a page has nothing to explain.
            var wads = flowLayoutPanel1.Controls.Cast<Control>().ToList();
            lblEmpty.Visible = count == 0 && (favoritesOnly || ((hideCompleted || wikiOnly) && wads.Count > 0));
            if (lblEmpty.Visible && wikiOnly && wads.Count > 0)
            {
                lblEmpty.Text = wads.Any(HasWikiPage) ? Strings.NoWikiWadMatches : Strings.NoWikiPagesYet;
            }
            else if (lblEmpty.Visible)
            {
                var anyPasses = wads.Any(PassesFilters);
                var anyFavorite = wads.Any(c => _library.IsFavorite(c.Name));
                lblEmpty.Text = (favoritesOnly, hideCompleted, anyPasses) switch
                {
                    (true, false, true) => Strings.NoFavoriteMatchesSearch,
                    (true, true, true) => Strings.NoPendingFavoriteMatchesSearch,
                    (false, _, true) => Strings.NoPendingMatchesSearch,
                    (true, _, false) when !anyFavorite => Strings.NoFavoritesYet,
                    (true, _, false) => Strings.AllFavoritesCompleted,
                    (false, _, false) => Strings.AllCompleted
                };
            }
        }

        // A favorite gets a gold border; the tooltip shows whether it's a favorite and whether it's completed.
        private void ApplyMarkStyle(Button boton)
        {
            var favorite = _library.IsFavorite(boton.Name);
            var completed = _library.IsCompleted(boton.Name);
            boton.FlatAppearance.BorderColor = favorite ? Theme.Favorite : Theme.Accent;
            boton.FlatAppearance.BorderSize = favorite ? 2 : 1;
            boton.Invalidate();
            _wadTooltip.SetToolTip(boton, (favorite ? "★ " : "") + (completed ? "✓ " : "") + boton.Name);
        }

        // Reorders the buttons already shown (after a WAD is played or the sort
        // changes), so their icons don't have to be loaded again.
        private void ApplyOrder()
        {
            var buttons = flowLayoutPanel1.Controls.Cast<Control>().ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
            var order = _library.Sort(buttons.Keys);

            flowLayoutPanel1.SuspendLayout();
            for (var i = 0; i < order.Count; i++)
                flowLayoutPanel1.Controls.SetChildIndex(buttons[order[i]], i);
            flowLayoutPanel1.ResumeLayout();
        }

        private void UpdateSortMenu()
        {
            sortByNameToolStripMenuItem.Checked = _library.SortOrder == WadSortOrder.Name;
            sortByLastPlayedToolStripMenuItem.Checked = _library.SortOrder == WadSortOrder.LastPlayed;
        }

        private void SortByNameToolStripMenuItem_Click(object sender, EventArgs e) => SetSortOrder(WadSortOrder.Name);

        private void SortByLastPlayedToolStripMenuItem_Click(object sender, EventArgs e) => SetSortOrder(WadSortOrder.LastPlayed);

        private void SetSortOrder(WadSortOrder order)
        {
            // Reordered even if saving fails, so the choice still applies until the app closes.
            TrySaveLibrary(() => _library.SetSortOrder(order));
            UpdateSortMenu();
            ApplyOrder();
        }

        private void ToggleFavorite(Button boton)
        {
            TrySaveLibrary(() => _library.SetFavorite(boton.Name, !_library.IsFavorite(boton.Name)));
            ApplyMarkStyle(boton);

            // A WAD unmarked while only the favorites are listed goes away.
            if (_library.FavoritesOnly)
                ApplyFilter();
        }

        // Enough for any real count, and keeps the badge from growing over the rest of the button.
        private const int MaxPlayCount = 9999;

        // Asks how many times the WAD was played, so the count can include the times before Doomer kept it.
        private void SetPlayCount(Button boton)
        {
            var text = _library.GetPlayCount(boton.Name).ToString();
            int count;

            while (true)
            {
                using var dlg = new NamePromptForm(Strings.PlayCountTitle, string.Format(Strings.PlayCountPrompt, boton.Name), text);

                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                text = dlg.EnteredName;

                if (int.TryParse(text, out count) && count is >= 0 and <= MaxPlayCount)
                    break;

                MessageBox.Show(string.Format(Strings.PlayCountInvalid, MaxPlayCount), Strings.PlayCountTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            TrySaveLibrary(() => _library.SetPlayCount(boton.Name, count));
            boton.Invalidate();
        }

        // What clicking the count does: one more with the left button, back to 0 with the right one.
        private void ChangePlayCount(Button boton, Func<int, int> change)
        {
            var count = change(_library.GetPlayCount(boton.Name));
            TrySaveLibrary(() => _library.SetPlayCount(boton.Name, count));
            boton.Invalidate();
        }

        private void ToggleCompleted(Button boton)
        {
            TrySaveLibrary(() => _library.SetCompleted(boton.Name, !_library.IsCompleted(boton.Name)));
            ApplyMarkStyle(boton);

            // A WAD marked while the completed ones are hidden goes away.
            if (_library.HideCompleted)
                ApplyFilter();
        }

        private void FavoritesOnlyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Applied even if saving fails, like the sort order.
            TrySaveLibrary(() => _library.SetFavoritesOnly(!_library.FavoritesOnly));
            UpdateViewMenu();
            ApplyFilter();
        }

        // View itself is checked (which turns it gold) while any filter is on, so it shows with the menu closed.
        private void UpdateViewMenu()
        {
            favoritesOnlyToolStripMenuItem.Checked = _library.FavoritesOnly;
            hideCompletedToolStripMenuItem.Checked = _library.HideCompleted;
            viewToolStripMenuItem.Checked = _library.FavoritesOnly || _library.WikiOnly || _library.HideCompleted;
            wikiOnlyToolStripMenuItem.Checked = _library.WikiOnly;
        }

        private void HideCompletedToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Applied even if saving fails, like the favorites filter.
            TrySaveLibrary(() => _library.SetHideCompleted(!_library.HideCompleted));
            UpdateViewMenu();
            ApplyFilter();
        }

        private void WikiOnlyToolStripMenuItem_Click(object? sender, EventArgs e)
        {
            // Applied even if saving fails, like the favorites filter.
            TrySaveLibrary(() => _library.SetWikiOnly(!_library.WikiOnly));
            UpdateViewMenu();
            ApplyFilter();
        }

        // Every WAD loaded, including those the search or a filter hides.
        private List<string> AllWadNames() => [.. flowLayoutPanel1.Controls.Cast<Control>().Select(c => c.Name)];

        // Once every WAD is marked, the option unmarks them all instead.
        private void LibraryToolStripMenuItem_DropDownOpening(object? sender, EventArgs e)
        {
            var names = AllWadNames();
            var any = names.Count > 0;

            markAllFavoritesToolStripMenuItem.Enabled = any;
            markAllFavoritesToolStripMenuItem.Text = any && names.All(_library.IsFavorite)
                ? Strings.MenuUnmarkAllFavorites : Strings.MenuMarkAllFavorites;
            markAllCompletedToolStripMenuItem.Enabled = any;
            markAllCompletedToolStripMenuItem.Text = any && names.All(_library.IsCompleted)
                ? Strings.MenuUnmarkAllCompleted : Strings.MenuMarkAllCompleted;
        }

        private void MarkAllFavoritesToolStripMenuItem_Click(object? sender, EventArgs e)
        {
            var names = AllWadNames();
            var mark = !names.All(_library.IsFavorite);

            if (ConfirmMarkAll(mark ? Strings.MarkAllFavoritesConfirm : Strings.UnmarkAllFavoritesConfirm, names.Count))
                MarkAll(() => _library.SetFavorites(names, mark));
        }

        private void MarkAllCompletedToolStripMenuItem_Click(object? sender, EventArgs e)
        {
            var names = AllWadNames();
            var mark = !names.All(_library.IsCompleted);

            if (ConfirmMarkAll(mark ? Strings.MarkAllCompletedConfirm : Strings.UnmarkAllCompletedConfirm, names.Count))
                MarkAll(() => _library.SetCompleted(names, mark));
        }

        // Asked first, since the marks each WAD had before can't be brought back.
        private bool ConfirmMarkAll(string question, int count) =>
            MessageBox.Show(this, string.Format(question, count), Strings.MarkAllTitle, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        private void MarkAll(Action change)
        {
            TrySaveLibrary(change);

            foreach (var boton in flowLayoutPanel1.Controls.OfType<Button>())
                ApplyMarkStyle(boton);

            ApplyFilter();
        }

        // The library changes in memory before it's written, so a failed save only loses it on restart.
        private static void TrySaveLibrary(Action change)
        {
            try
            {
                change();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(string.Format(Strings.LibrarySaveError, ex.Message), Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private ContextMenuStrip BuildWadContextMenu(Button boton)
        {
            var filePath = (string)boton.Tag!;
            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer() };

            var favoriteItem = new ToolStripMenuItem(Strings.MenuFavorite);
            favoriteItem.Click += (s, e) => ToggleFavorite(boton);
            // Checked when it opens, since the same menu stays with the button while favorites change.
            menu.Opening += (s, e) => favoriteItem.Checked = _library.IsFavorite(boton.Name);

            var completedItem = new ToolStripMenuItem(Strings.MenuCompleted);
            completedItem.Click += (s, e) => ToggleCompleted(boton);
            menu.Opening += (s, e) => completedItem.Checked = _library.IsCompleted(boton.Name);

            var playCountItem = new ToolStripMenuItem(Strings.MenuPlayCount);
            playCountItem.Click += (s, e) => SetPlayCount(boton);

            var editItem = new ToolStripMenuItem(Strings.MenuEdit);
            editItem.Click += (s, e) => EditBatch(filePath);

            var changeImageItem = new ToolStripMenuItem(Strings.MenuChangeImage);
            changeImageItem.Click += (s, e) => ChangeImage(filePath);

            var openFolderItem = new ToolStripMenuItem(Strings.MenuOpenWadFolder);
            openFolderItem.Click += (s, e) => OpenWadFolder(filePath);

            var openWikiItem = new ToolStripMenuItem(Strings.MenuOpenWiki);
            openWikiItem.Click += (s, e) => OpenWikiPage(filePath);
            // Read when it opens, since the page can be set from here or from Edit while the menu stays the same.
            menu.Opening += (s, e) => openWikiItem.Enabled = ReadWikiUrl(filePath) is not null;

            var setWikiItem = new ToolStripMenuItem(Strings.MenuSetWikiUrl);
            setWikiItem.Click += (s, e) => SetWikiUrl(boton);

            var duplicateItem = new ToolStripMenuItem(Strings.MenuDuplicate);
            duplicateItem.Click += (s, e) => DuplicateBatch(filePath);

            var deleteItem = new ToolStripMenuItem(Strings.MenuDelete);
            deleteItem.Click += (s, e) => DeleteBatch(filePath);

            // The keys that do the same on the selected WAD (see ProcessCmdKey), shown the way Windows menus do.
            favoriteItem.ShortcutKeyDisplayString = "F";
            completedItem.ShortcutKeyDisplayString = "C";
            editItem.ShortcutKeyDisplayString = "F2";
            openWikiItem.ShortcutKeyDisplayString = "W";
            duplicateItem.ShortcutKeyDisplayString = "Ctrl+D";
            deleteItem.ShortcutKeyDisplayString = Strings.KeyDelete;

            menu.Items.Add(favoriteItem);
            menu.Items.Add(completedItem);
            menu.Items.Add(playCountItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(editItem);
            menu.Items.Add(changeImageItem);
            menu.Items.Add(openFolderItem);
            menu.Items.Add(openWikiItem);
            menu.Items.Add(setWikiItem);
            menu.Items.Add(duplicateItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(deleteItem);

            return menu;
        }

        // cmd keeps reading a batch while its game runs and picks up where it left off once the game closes, so
        // changing or deleting it meanwhile would make cmd run the wrong text (and report the batch as failed).
        private bool RefuseWhileRunning(string filePath, string title)
        {
            if (!_runningBatches.Contains(filePath))
                return false;

            MessageBox.Show(string.Format(Strings.BatchInUse, Path.GetFileNameWithoutExtension(filePath)), title,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private async void EditBatch(string filePath)
        {
            if (RefuseWhileRunning(filePath, Strings.EditBatchTitle))
                return;

            using var form = new BatchCreatorForm(filePath);

            if (form.ShowDialog() != DialogResult.OK)
                return;

            // The library knows WADs by name, so a renamed one keeps its favorite, completion and history.
            if (form.Renamed is var (oldName, newName))
                TrySaveLibrary(() => _library.Rename(oldName, newName));

            await LoadButtonsBatchAsync();
        }

        // Like the batch form does with a picked image, this copies it, so replacing an icon never
        // takes a file away from where the user keeps it.
        private async void ChangeImage(string filePath)
        {
            var images = _folders.Images;

            if (string.IsNullOrWhiteSpace(images.Path))
            {
                MessageBox.Show(Strings.ImagesDirNotConfigured, Strings.ChangeImageTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Directory.Exists(images.Path))
            {
                MessageBox.Show(string.Format(Strings.ImagesDirNotFoundFixInSettings, images.Path), Strings.ChangeImageTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new OpenFileDialog { Title = Strings.SelectImage, Filter = ImageFileService.FileFilter };

            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;

            if (!ImageFileService.IsValidImage(dlg.FileName))
            {
                MessageBox.Show(Strings.InvalidImageSelected, Strings.ChangeImageTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ImageFileService.Save(dlg.FileName, BatchFileService.GetImagePath(filePath, images)!, move: false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.ChangeImageError, ex.Message), Strings.ChangeImageTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await LoadButtonsBatchAsync();
        }

        // Opens Explorer with the batch's WAD selected.
        private void OpenWadFolder(string filePath)
        {
            string command;

            try
            {
                command = BatchFileService.ReadBatch(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantReadBatch, ex.Message), Strings.OpenWadFolderTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!BatchFileService.TryParseCommand(command, _ports.GZDoom.Plugins, out var port, out _, out var wad, out _, out _, out _))
            {
                MessageBox.Show(Strings.WadNotInBatch, Strings.OpenWadFolderTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var executable = port == SourcePort.DSDADoom ? _ports.DSDADoom.Path : _ports.GZDoom.Path;
            var path = BatchFileService.ResolveWadPath(wad, executable);

            if (path is null || !File.Exists(path))
            {
                MessageBox.Show(string.Format(Strings.WadFileNotFound, path ?? BatchFileService.EnsureWadExtension(wad)),
                    Strings.OpenWadFolderTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Batch paths can't contain quotes, so quoting it is enough.
                Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantExecuteFile, ex.Message), Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // The batch's Doom Wiki page, or null when it has none, it isn't a web address or the batch can't be read.
        private static string? ReadWikiUrl(string filePath)
        {
            try
            {
                return BatchFileService.TryNormalizeWikiUrl(BatchFileService.GetWikiUrl(BatchFileService.ReadBatch(filePath)), out var url) &&
                    url.Length > 0 ? url : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private void OpenWikiPage(string filePath)
        {
            if (ReadWikiUrl(filePath) is not { } url)
                return;

            try
            {
                // Only ever an http or https address, so this opens the browser and nothing else.
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantOpenWikiPage, ex.Message), Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Writes the page into the batch file, so it goes along when the batch is renamed or duplicated.
        private void SetWikiUrl(Button boton)
        {
            var filePath = (string)boton.Tag!;
            string batch;

            if (RefuseWhileRunning(filePath, Strings.WikiUrlTitle))
                return;

            try
            {
                batch = BatchFileService.ReadBatch(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantReadBatch, ex.Message), Strings.WikiUrlTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var text = BatchFileService.GetWikiUrl(batch) ?? string.Empty;
            string url;

            while (true)
            {
                using var dlg = new NamePromptForm(Strings.WikiUrlTitle, Strings.WikiUrlPrompt, text);

                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                text = dlg.EnteredName;

                if (BatchFileService.TryNormalizeWikiUrl(text, out url))
                    break;

                MessageBox.Show(Strings.WikiUrlInvalid, Strings.WikiUrlTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            try
            {
                BatchFileService.WriteBatch(filePath, BatchFileService.SetWikiUrl(batch, url));
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.WikiUrlSaveError, ex.Message), Strings.WikiUrlTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (url.Length > 0)
                _wikiPages.Add(filePath);
            else
                _wikiPages.Remove(filePath);

            boton.Invalidate();

            // A WAD whose page is removed while only the ones with a page are listed goes away.
            if (_library.WikiOnly)
                ApplyFilter();
        }

        // Copies the batch, and its icon if it has one, under a new name, e.g. to try the same WAD
        // with another plugin or source port.
        private async void DuplicateBatch(string filePath)
        {
            var directory = Path.GetDirectoryName(filePath)!;
            var extension = Path.GetExtension(filePath);
            var name = BatchFileService.GetDuplicateName(Path.GetFileNameWithoutExtension(filePath),
                n => File.Exists(Path.Combine(directory, n + extension)));
            string newPath;

            while (true)
            {
                using var dlg = new NamePromptForm(Strings.DuplicateBatchTitle, Strings.DuplicateBatchPrompt, name);

                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                // Windows drops trailing dots and spaces from file names, so do it up front.
                name = dlg.EnteredName.TrimEnd('.', ' ');

                if (!BatchFileService.IsValidFileName(name, out var error))
                {
                    MessageBox.Show(error, Strings.DuplicateBatchTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    continue;
                }

                newPath = Path.Combine(directory, name + extension);

                if (!File.Exists(newPath))
                    break;

                MessageBox.Show(string.Format(Strings.BatchNameTaken, name), Strings.DuplicateBatchTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            try
            {
                File.Copy(filePath, newPath);

                // An image left over with the new name would become its icon anyway, so the copy replaces it.
                if (BatchFileService.GetImagePath(filePath, _folders.Images) is { } imagePath && File.Exists(imagePath))
                    File.Copy(imagePath, BatchFileService.GetImagePath(newPath, _folders.Images)!, overwrite: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.DuplicateBatchError, ex.Message), Strings.DuplicateBatchTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            await LoadButtonsBatchAsync();
        }

        private async void DeleteBatch(string filePath)
        {
            if (RefuseWhileRunning(filePath, Strings.DeleteBatchTitle))
                return;

            var name = Path.GetFileNameWithoutExtension(filePath);
            var imagePath = BatchFileService.GetImagePath(filePath, _folders.Images);

            var confirm = MessageBox.Show(
                string.Format(Strings.DeleteBatchConfirm, name),
                Strings.DeleteBatchTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
                return;

            try
            {
                File.Delete(filePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantDeleteFile, ex.Message), Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // The batch is gone by now, so the list is refreshed and its history dropped even if its icon stays.
            try
            {
                if (imagePath is not null && File.Exists(imagePath))
                    File.Delete(imagePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantDeleteImage, ex.Message), Strings.DeleteBatchTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // A batch made later with the same name starts without this one's history.
            try
            {
                _library.Forget(name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }

            await LoadButtonsBatchAsync();
        }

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
                await LaunchAsync(boton.Name, path, GameClosed);
            }
            finally
            {
                GameClosed();

                // The notice was about this game, which isn't running anymore.
                if (!IsDisposed && lblStatus.Text == alreadyRunning)
                    ApplyFilter();
            }
        }

        // Whether the WAD list's layout is held while the window is minimized.
        private bool _layoutHeldWhileMinimized;

        // Minimized, the list shrinks to nothing and would stack every WAD in a column of its own, leaving a
        // scroll range far taller than the list once the window comes back (blank below the last WAD). So its
        // layout is held while minimized, and redone at the real size once it's restored or maximized.
        protected override void OnResize(EventArgs e)
        {
            var minimized = WindowState == FormWindowState.Minimized;
            if (minimized && !_layoutHeldWhileMinimized)
            {
                _layoutHeldWhileMinimized = true;
                flowLayoutPanel1.SuspendLayout();
            }

            // Docks the list to the window's new size, so it's laid out at that size once it's resumed.
            base.OnResize(e);

            if (!minimized && _layoutHeldWhileMinimized)
            {
                _layoutHeldWhileMinimized = false;
                flowLayoutPanel1.ResumeLayout(true);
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

        private async Task LaunchAsync(string name, string path, Action gameClosed)
        {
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

            string? errors;

            try
            {
                errors = await BatchLaunchService.RunAsync(path);
            }
            catch (Exception ex)
            {
                gameClosed();
                MessageBox.Show(this, string.Format(Strings.CantExecuteFile, ex.Message), Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            gameClosed();

            // The console is hidden, so whatever went wrong would otherwise go unseen.
            if (errors is not null && !IsDisposed)
                MessageBox.Show(this, string.Format(Strings.BatchFailed, Path.GetFileNameWithoutExtension(path), errors),
                    Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private async void AddBatchFileToolStripMenuItem_Click(object sender, EventArgs e) =>
            await AddBatchAsync(new BatchCreatorForm(null, _runningBatches.Contains));

        private async Task AddBatchAsync(BatchCreatorForm form)
        {
            using (form)
            {
                if (form.ShowDialog() != DialogResult.OK)
                    return;

                // A new batch saved over another starts without that one's favorite, completion and history.
                if (form.Replaced is { } name)
                    TrySaveLibrary(() => _library.Forget(name));
            }

            await LoadButtonsBatchAsync();
        }

        // Dropping a downloaded .zip/.rar/.7z anywhere on the window opens Add Batch File
        // with it already extracted, like "From archive...". Drag events only reach the control
        // under the cursor, so the WAD buttons take drops too.
        private void EnableArchiveDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += Archive_DragEnter;
            control.DragDrop += Archive_DragDrop;
        }

        // Only a single archive is taken; anything else isn't something to make one batch from.
        private static string? DroppedArchive(DragEventArgs e) =>
            e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths &&
            ArchiveService.IsArchive(paths[0]) && File.Exists(paths[0])
                ? paths[0]
                : null;

        // Not while a game loads, when the window can't be used.
        private void Archive_DragEnter(object? sender, DragEventArgs e) =>
            e.Effect = !UseWaitCursor && DroppedArchive(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;

        private void Archive_DragDrop(object? sender, DragEventArgs e)
        {
            if (DroppedArchive(e) is not { } archive)
                return;

            // Explorer waits for the drop to return, so the form opens after it instead of during it.
            BeginInvoke(async () => await AddBatchAsync(BatchCreatorForm.FromArchive(archive, _runningBatches.Contains)));
        }

        private async void RefreshListToolStripMenuItem_Click(object sender, EventArgs e)
        {
            await LoadButtonsBatchAsync();
        }

        private async void SettingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var form = new SettingsForm();
            if (form.ShowDialog() == DialogResult.OK)
            {
                // The language may have changed; the buttons' menus pick it up when they're rebuilt.
                Localization.Apply(AppConfiguration.Interface.Language);
                ApplyTexts();
                LoadConfiguration();
                await LoadButtonsBatchAsync();
            }
        }

        private void ShortcutsToolStripMenuItem_Click(object? sender, EventArgs e) =>
            MessageBox.Show(this, Strings.ShortcutsHelp, Strings.ShortcutsTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void AboutToolStripMenuItem_Click(object? sender, EventArgs e)
        {
            using var form = new AboutForm(Icon);
            form.ShowDialog(this);
        }

        private void SearchWad(object sender, EventArgs e)
        {
            clearSearchToolStripMenuItem.Visible = txtSearch.Text.Length > 0;
            ApplyFilter();
        }

        private void ClearSearchToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ClearSearch();
        }

        // Escape in the search box empties it, like the clear button. Once it's empty, Escape goes back to the
        // WADs instead (see ProcessCmdKey).
        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Escape || txtSearch.Text.Length == 0)
                return;

            ClearSearch();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void ClearSearch()
        {
            txtSearch.Clear();
            txtSearch.Focus();
        }

        // The keyboard shortcuts (F1 lists them). The ones for a WAD act on the focused one, so they never fire
        // while typing in the search box.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!_showFocusRing)
            {
                _showFocusRing = true;
                FocusedWad()?.Invalidate();
            }

            if (HandleShortcut(keyData))
                return true;

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool HandleShortcut(Keys keyData)
        {
            // Not while an update downloads: the app is about to close.
            if (_installingUpdate)
                return false;

            switch (keyData)
            {
                case Keys.Control | Keys.N:
                    AddBatchFileToolStripMenuItem_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.F:
                    txtSearch.Focus();
                    txtSearch.SelectAll();
                    return true;
                case Keys.F5:
                    RefreshListToolStripMenuItem_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.Oemcomma:
                    SettingsToolStripMenuItem_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.U when _pendingUpdate is not null:
                    OfferPendingUpdate();
                    return true;
                case Keys.F1:
                    ShortcutsToolStripMenuItem_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Escape or Keys.Down when txtSearch.Focused && (keyData == Keys.Down || txtSearch.Text.Length == 0):
                    FocusWads();
                    return true;
            }

            return FocusedWad() is { } wad && HandleWadShortcut(wad, keyData);
        }

        private bool HandleWadShortcut(Button wad, Keys keyData)
        {
            var filePath = (string)wad.Tag!;

            switch (keyData)
            {
                case Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End:
                    FocusWad(NextWad(wad, keyData));
                    return true;
                case Keys.F2:
                    EditBatch(filePath);
                    return true;
                case Keys.Delete:
                    DeleteBatch(filePath);
                    return true;
                case Keys.Control | Keys.D:
                    DuplicateBatch(filePath);
                    return true;
                case Keys.F:
                    ToggleFavorite(wad);
                    return true;
                case Keys.C:
                    ToggleCompleted(wad);
                    return true;
                case Keys.Oemplus or Keys.Add:
                    ChangePlayCount(wad, count => Math.Min(count + 1, MaxPlayCount));
                    return true;
                case Keys.OemMinus or Keys.Subtract:
                    ChangePlayCount(wad, count => Math.Max(count - 1, 0));
                    return true;
                case Keys.W when _wikiPages.Contains(filePath):
                    OpenWikiPage(filePath);
                    return true;
                default:
                    return false;
            }
        }

        private Button? FocusedWad() => ActiveControl is Button wad && wad.Parent == flowLayoutPanel1 ? wad : null;

        private IEnumerable<Button> VisibleWads() => flowLayoutPanel1.Controls.OfType<Button>().Where(b => b.Visible);

        // The last WAD the keyboard was on if it's still listed, or else the first one.
        private void FocusWads()
        {
            var wads = VisibleWads().ToList();
            FocusWad(wads.FirstOrDefault(b => b.Name == _lastFocusedWad) ?? wads.FirstOrDefault());
        }

        private void FocusWad(Button? wad)
        {
            if (wad is null)
                return;

            wad.Focus();
            flowLayoutPanel1.ScrollControlIntoView(wad);
        }

        // Where an arrow, Home or End goes from a WAD. Left and Right follow the list's order, so they wrap
        // from one row to the next; Up and Down go to the nearest WAD of the row above or below.
        private Button NextWad(Button from, Keys key)
        {
            var wads = VisibleWads().ToList();
            var index = wads.IndexOf(from);

            switch (key)
            {
                case Keys.Home:
                    return wads[0];
                case Keys.End:
                    return wads[^1];
                case Keys.Left:
                    return wads[Math.Max(index - 1, 0)];
                case Keys.Right:
                    return wads[Math.Min(index + 1, wads.Count - 1)];
            }

            var row = key == Keys.Up
                ? wads.Where(b => b.Top < from.Top).Select(b => b.Top).DefaultIfEmpty(from.Top).Max()
                : wads.Where(b => b.Top > from.Top).Select(b => b.Top).DefaultIfEmpty(from.Top).Min();

            if (row == from.Top)
                return from;

            var center = from.Left + from.Width / 2;
            return wads.Where(b => b.Top == row).MinBy(b => Math.Abs(b.Left + b.Width / 2 - center))!;
        }
    }
}
