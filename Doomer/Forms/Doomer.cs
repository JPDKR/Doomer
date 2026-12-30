using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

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
            EnableFileDrop(this);
            EnableFileDrop(flowLayoutPanel1);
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
            playRandomToolStripMenuItem.Text = Strings.MenuPlayRandom;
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
            sortByPlayTimeToolStripMenuItem.Text = Strings.MenuSortByPlayTime;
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
            checkForUpdatesToolStripMenuItem.Text = Strings.MenuCheckForUpdates;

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

        private async void AddBatchFileToolStripMenuItem_Click(object sender, EventArgs e) =>
            await AddBatchAsync(new BatchCreatorForm(null, _runningBatches.Contains));

        private async Task AddBatchAsync(BatchCreatorForm form)
        {
            using (form)
            {
                if (form.ShowDialog() != DialogResult.OK)
                    return;

                // A new batch starts without the favorite, completion and history an earlier one left under its name.
                if (form.CreatedName is { } name)
                    TrySaveLibrary(() => _library.Forget(name));
            }

            await LoadButtonsBatchAsync();
        }

        // Dropping a downloaded .zip/.rar/.7z anywhere on the window opens Add Batch File
        // with it already extracted, like "From archive...", and a .wad/.pk3/.pk7 opens it with that WAD.
        // Drag events only reach the control under the cursor, so the WAD buttons take drops too.
        private void EnableFileDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += File_DragEnter;
            control.DragDrop += File_DragDrop;
        }

        // Only a single file is taken; anything else isn't something to make one batch from.
        private static string? DroppedFile(DragEventArgs e) =>
            e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } paths &&
            (ArchiveService.IsArchive(paths[0]) || ArchiveService.IsWad(paths[0])) && File.Exists(paths[0])
                ? paths[0]
                : null;

        // Not while a game loads, when the window can't be used.
        private void File_DragEnter(object? sender, DragEventArgs e) =>
            e.Effect = !UseWaitCursor && DroppedFile(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;

        private void File_DragDrop(object? sender, DragEventArgs e)
        {
            if (DroppedFile(e) is not { } file)
                return;

            // Explorer waits for the drop to return, so the form opens after it instead of during it.
            BeginInvoke(async () => await AddBatchAsync(ArchiveService.IsArchive(file)
                ? BatchCreatorForm.FromArchive(file, _runningBatches.Contains)
                : BatchCreatorForm.FromWad(file, _runningBatches.Contains)));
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
    }
}
