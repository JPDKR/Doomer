using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;
using System.Runtime.InteropServices;

namespace Doomer.Forms
{
    public partial class BatchCreatorForm : Form
    {
        private static string WadFileFilter => $"{Strings.FileFilterDoom}|*.wad;*.pk3;*.pk7;*.zip;*.deh;*.bex|{Strings.FileFilterAll}|*.*";
        private static string ArchiveFileFilter => $"{Strings.FileFilterArchives}|{ArchiveService.FilePatterns}|{Strings.FileFilterAll}|*.*";

        private readonly PortsSettings _ports = AppConfiguration.Ports;
        private readonly FoldersSettings _folders = AppConfiguration.Folders;
        // The four games' IWADs, the only ones listed, each at the path set up in the settings.
        private readonly List<NamedIWad> _namedIWads = IWadService.Configured(AppConfiguration.IWads);
        private readonly string? _editingFilePath;

        // The batch being edited as it was read, so saving keeps the lines Doomer doesn't write itself.
        private string? _originalBatch;
        // The edited batch's icon, shown in the Image box. Leaving it there keeps it; picking another replaces it.
        private string? _existingImagePath;
        // Set once an edited batch is saved under a new name, so the main window can carry over its favorite and history.
        public (string OldName, string NewName)? Renamed { get; private set; }

        // Set once a new batch is saved, so the main window can drop the favorite and history an earlier batch left
        // under its name: the one it replaced, or one deleted outside Doomer.
        public string? CreatedName { get; private set; }

        // The folder this form extracted an archive into, when it created it. Deleted if the form closes without
        // saving or another archive is imported, so a cancelled import leaves nothing behind.
        private string? _extractedFolder;

        // The temp file a Ctrl+V'd image was saved to, which is moved into the images folder instead of copied.
        private string? _pastedImagePath;

        // Every pasted or downloaded image this form saved to the temp folder. The one used gets moved into the
        // images folder; the rest (pasted over, or left by a cancel or failed save) are deleted when it closes.
        private readonly List<string> _tempFiles = [];

        // The extras and plugins lists grow a row per file up to this many, then scroll.
        private const int MaxVisibleListRows = 8;
        private int _baseClientHeight;
        // Where every control sits before the lists grow, so they can move back when the lists shrink.
        private Dictionary<Control, int>? _baseTops;
        private readonly Dictionary<ListBox, (int MinHeight, int BaseHeight, int BaseBottom)> _growingLists = [];

        // An archive dropped on the main window, extracted as soon as the form shows.
        private string? _archiveToImport;

        public BatchCreatorForm() : this(null) { }

        // A new batch filled in from an archive, as if it had been picked with "From archive...".
        public static BatchCreatorForm FromArchive(string archivePath, Func<string, bool> isRunning) =>
            new(null, isRunning) { _archiveToImport = archivePath };

        // A new batch for a WAD, as if it had been picked with Browse.
        public static BatchCreatorForm FromWad(string wadPath, Func<string, bool> isRunning)
        {
            var form = new BatchCreatorForm(null, isRunning);
            form.txtFileName.Text = ArchiveService.GetFolderName(wadPath);
            form.txtWad.Text = BatchFileService.StripWadExtension(wadPath);
            form.SwitchToGZDoomIfNeeded();
            form.SuggestIWad();
            return form;
        }

        // Whether a batch's game is open, so a new one isn't saved over it.
        private readonly Func<string, bool>? _isRunning;

        public BatchCreatorForm(string? existingFilePath, Func<string, bool>? isRunning = null)
        {
            _isRunning = isRunning;
            InitializeComponent();
            ApplyTexts();
            _editingFilePath = existingFilePath;

            foreach (var port in Enum.GetValues<SourcePort>())
                cmbSourcePort.Items.Add(BatchFileService.GetDisplayName(port));

            SelectedPort = string.IsNullOrWhiteSpace(_ports.GZDoom.Path) && !string.IsNullOrWhiteSpace(_ports.DSDADoom.Path)
                ? SourcePort.DSDADoom
                : SourcePort.GZDoom;

            ApplyDarkTheme();

            // Enter creates (or saves) from any field. Typing starts at the name, even though "From archive..."
            // comes first in the tab order since it's at the top.
            AcceptButton = btnCreate;
            ActiveControl = txtFileName;
            txtWad.Leave += (s, e) => SuggestIWad();

            if (_editingFilePath is not null)
                LoadExistingBatch(_editingFilePath);
        }

        // What the form held when it opened, to tell whether closing it would lose anything.
        private string? _initialContent;

        private string Content => string.Join('\n', [txtFileName.Text, cmbSourcePort.Text, cmbIWad.Text, txtWad.Text,
            .. ExtraFiles, "", .. Plugins, "", txtArguments.Text, txtImage.Text, txtWikiUrl.Text]);

        // Asks before closing without saving what was filled in. Not when Windows or the app is closing.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK && e.CloseReason is CloseReason.UserClosing or CloseReason.None &&
                _initialContent is not null && Content != _initialContent)
            {
                var question = _extractedFolder is null
                    ? Strings.DiscardBatchConfirm
                    : string.Format(Strings.DiscardBatchAndFolderConfirm, _extractedFolder);

                e.Cancel = MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes;
            }

            base.OnFormClosing(e);
        }

        // There's no Cancel button, so Escape closes the form like its X does. An open dropdown takes the Escape
        // itself, so it only closes that.
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Escape)
                return base.ProcessDialogKey(keyData);

            DialogResult = DialogResult.Cancel;
            Close();
            return true;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // TextBoxes size their height to the font after DPI scaling, so match the buttons at runtime.
            AlignToTextBox(btnBrowseIWad, cmbIWad);
            AlignToTextBox(btnBrowseWad, txtWad);
            AlignToTextBox(btnBrowseImage, txtImage);
            AlignListButtons(lstExtraFiles, btnAddExtraFile, btnRemoveExtraFile);
            AlignListButtons(lstPlugins, btnAddPlugin, btnRemovePlugin);

            _baseClientHeight = ClientSize.Height;
            _baseTops = Controls.Cast<Control>().ToDictionary(c => c, c => c.Top);

            UpdateListsLayout();
            ListIWads();
            _initialContent = Content;
        }

        // Lists the four games' IWADs by name. Any other IWAD can still be typed or picked with Browse.
        private void ListIWads()
        {
            object[] items = [.. _namedIWads];
            cmbIWad.Items.AddRange(items);

            // Full paths are long, so the list widens to show them whole.
            var widest = items.Select(i => TextRenderer.MeasureText(i.ToString(), cmbIWad.Font).Width).DefaultIfEmpty(0).Max();
            cmbIWad.DropDownWidth = Math.Max(cmbIWad.Width, widest + SystemInformation.VerticalScrollBarWidth);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var file in _tempFiles)
                TempFileService.TryDelete(file);

            if (DialogResult != DialogResult.OK)
                DeleteExtractedFolder();

            base.OnFormClosed(e);
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (_archiveToImport is not null)
                await ImportArchiveAsync(_archiveToImport);
        }

        // An empty list is as tall as its two buttons; everything below it moves along as it grows.
        private void AlignListButtons(ListBox list, Button add, Button remove)
        {
            // A text box's height cuts off the bottom of letters like the "g" in "Agregar...".
            add.Height = Math.Max(txtWad.Height, add.GetPreferredSize(Size.Empty).Height);
            add.Top = list.Top;
            remove.Height = add.Height;
            remove.Top = add.Bottom + 6;
            _growingLists[list] = (remove.Bottom - list.Top, list.Height, list.Bottom);
        }

        private static void AlignToTextBox(Button button, Control textBox)
        {
            button.Top = textBox.Top;
            button.Height = textBox.Height;
        }

        private SourcePort SelectedPort
        {
            get => (SourcePort)cmbSourcePort.SelectedIndex;
            set => cmbSourcePort.SelectedIndex = (int)value;
        }

        private void LoadExistingBatch(string path)
        {
            Text = Strings.BatchFormEditTitle;
            btnCreate.Text = Strings.SaveButton;
            txtFileName.Text = Path.GetFileNameWithoutExtension(path);

            var imagePath = GetImagePath(path);

            if (imagePath is not null && File.Exists(imagePath))
            {
                _existingImagePath = imagePath;
                txtImage.Text = imagePath;
            }

            string command;

            try
            {
                command = BatchFileService.ReadBatch(path);
                _originalBatch = command;
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.CantReadBatch, ex.Message), Strings.EditBatchTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!BatchFileService.TryParseCommand(command, _ports.GZDoom.Plugins, out var port, out var iwad, out var wad,
                    out var extraFiles, out var plugins, out var arguments))
            {
                MessageBox.Show(Strings.CantParseBatch,
                    Strings.EditBatchTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SelectedPort = port;
            cmbIWad.Text = IWadService.Describe(BatchFileService.EnsureWadExtension(iwad), _namedIWads);
            txtWad.Text = wad;
            SetItems(lstExtraFiles, extraFiles);
            SetItems(lstPlugins, plugins);
            txtArguments.Text = arguments;
            txtWikiUrl.Text = BatchFileService.GetWikiUrl(command) ?? string.Empty;
        }

        private void ApplyTexts()
        {
            Text = Strings.BatchFormAddTitle;
            btnFromArchive.Text = Strings.FromArchiveButton;
            lblFromArchive.Text = Strings.FromArchiveHint;
            lblFileName.Text = Strings.LabelFileName;
            lblSourcePort.Text = Strings.LabelSourcePort;
            lblExtraFiles.Text = Strings.LabelExtraFiles;
            lblArguments.Text = Strings.LabelArguments;
            lblImage.Text = Strings.LabelImage;
            lblWikiUrl.Text = Strings.LabelWikiUrl;
            btnBrowseIWad.Text = btnBrowseWad.Text = btnBrowseImage.Text = Strings.BrowseButton;
            btnAddExtraFile.Text = btnAddPlugin.Text = Strings.AddButton;
            btnRemoveExtraFile.Text = btnRemovePlugin.Text = Strings.RemoveButton;
            btnCreate.Text = Strings.CreateButton;

            txtFileName.PlaceholderText = Strings.PlaceholderFileName;
            txtWad.PlaceholderText = Strings.PlaceholderWad;
            txtArguments.PlaceholderText = Strings.PlaceholderArguments;
            txtImage.PlaceholderText = Strings.PlaceholderImage;
            txtWikiUrl.PlaceholderText = Strings.PlaceholderWikiUrl;
            txtPluginsUnsupported.PlaceholderText = Strings.PlaceholderPluginsUnsupported;
            SetCueBanner(cmbIWad, Strings.PlaceholderIWad);
        }

        private void ApplyDarkTheme()
        {
            Theme.ApplyToDialog(this, btnCreate);
            lblArchiveSeparator.BackColor = Theme.Separator;
            UpdatePluginsState();
        }

        private bool SupportsPlugins => SelectedPort == SourcePort.GZDoom;

        // DSDA Doom batches only take an IWAD and a WAD; plugins are a GZDoom-only feature.
        // A disabled list ignores the dark theme, so DSDA Doom shows a disabled text box in its place.
        private void UpdatePluginsState()
        {
            var supportsPlugins = SupportsPlugins;
            lstPlugins.Visible = btnAddPlugin.Visible = btnRemovePlugin.Visible = supportsPlugins;
            txtPluginsUnsupported.Visible = !supportsPlugins;

            if (!supportsPlugins)
                lstPlugins.Items.Clear();

            UpdateListsLayout();
        }

        private const int CB_SETCUEBANNER = 0x1703;

        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
        private static extern nint SendMessage(nint hWnd, int msg, nint wParam, string lParam);

        // ComboBox has no PlaceholderText, but Windows draws one for its text box when asked.
        private static void SetCueBanner(ComboBox comboBox, string text) =>
            SendMessage(comboBox.Handle, CB_SETCUEBANNER, 0, text);

        private void CmbSourcePort_SelectedIndexChanged(object? sender, EventArgs e) => UpdatePluginsState();

        // IWADs keep their .wad, like the ones in the list.
        private void BtnBrowseIWad_Click(object sender, EventArgs e) => BrowseFile(cmbIWad, Strings.SelectIWad, stripWadExtension: false);

        private void BtnBrowseWad_Click(object sender, EventArgs e)
        {
            BrowseFile(txtWad, Strings.SelectWad);
            SwitchToGZDoomIfNeeded();
            SuggestIWad();
        }

        // The IWAD filled in for the WAD, to tell it from one the user chose.
        private string? _suggestedIWad;

        // Fills in the IWAD by the WAD's maps, unless the user chose one.
        private void SuggestIWad()
        {
            var current = cmbIWad.Text.Trim();

            if (current.Length > 0 && current != _suggestedIWad)
                return;

            var wad = txtWad.Text.Trim();
            var executable = SelectedPort == SourcePort.DSDADoom ? _ports.DSDADoom.Path : _ports.GZDoom.Path;
            var game = wad.Length > 0 && BatchFileService.ResolveWadPath(wad, executable) is { } path ? IWadDetector.Detect(path) : null;

            _suggestedIWad = game is { } known ? IWadService.For(known, _namedIWads).ToString() : null;
            cmbIWad.Text = _suggestedIWad ?? string.Empty;
        }

        private List<string> ExtraFiles => Items(lstExtraFiles);

        // In the order GZDoom loads them.
        private List<string> Plugins => Items(lstPlugins);

        private static List<string> Items(ListBox list) => [.. list.Items.Cast<string>()];

        private void SetItems(ListBox list, IEnumerable<string> items)
        {
            list.Items.Clear();
            AddItems(list, items);
        }

        private void AddItems(ListBox list, IEnumerable<string> items)
        {
            foreach (var item in items.Select(i => i.Trim()).Where(i => i.Length > 0))
            {
                if (!Items(list).Contains(item, StringComparer.OrdinalIgnoreCase))
                    list.Items.Add(item);
            }

            UpdateListsLayout();
        }

        private void RemoveSelectedItems(ListBox list)
        {
            var index = list.SelectedIndices.Count > 0 ? list.SelectedIndices[0] : -1;

            foreach (var i in list.SelectedIndices.Cast<int>().OrderDescending().ToList())
                list.Items.RemoveAt(i);

            // Keep a selection where the removed items were, so Delete can be pressed repeatedly.
            if (index >= 0 && list.Items.Count > 0)
                list.SelectedIndex = Math.Min(index, list.Items.Count - 1);

            UpdateListsLayout();
        }

        // Sizes each list to its items (between its buttons' height and MaxVisibleListRows rows) and moves
        // every control below a list, and the form's bottom edge, by how much the lists above it grew.
        private void UpdateListsLayout()
        {
            btnRemoveExtraFile.Enabled = lstExtraFiles.SelectedIndices.Count > 0;
            btnRemovePlugin.Enabled = lstPlugins.SelectedIndices.Count > 0;

            if (_baseTops is null)
                return;

            var deltas = _growingLists.ToDictionary(l => l.Key, l => GetListHeight(l.Key, l.Value.MinHeight) - l.Value.BaseHeight);

            SuspendLayout();
            foreach (var (list, delta) in deltas)
                list.Height = _growingLists[list].BaseHeight + delta;
            foreach (var (control, top) in _baseTops)
                control.Top = top + _growingLists.Where(l => l.Value.BaseBottom <= top).Sum(l => deltas[l.Key]);
            ClientSize = new Size(ClientSize.Width, _baseClientHeight + deltas.Values.Sum());
            ResumeLayout();
        }

        private int GetListHeight(ListBox list, int minHeight)
        {
            // Without plugins, only the one-line "not used" box takes the list's place.
            if (list == lstPlugins && !SupportsPlugins)
                return txtPluginsUnsupported.Height;

            var border = list.Height - list.ClientSize.Height;
            var rows = Math.Min(list.Items.Count, MaxVisibleListRows);
            var height = rows * list.ItemHeight + border;

            // An item wider than the list brings up a horizontal scrollbar, which would hide the last row.
            var widest = Items(list).Select(i => TextRenderer.MeasureText(i, list.Font).Width).DefaultIfEmpty(0).Max();
            if (widest > list.Width - border)
                height += SystemInformation.HorizontalScrollBarHeight;

            return Math.Max(minHeight, height);
        }

        // Offers the plugins folder's files that aren't in the batch yet.
        private void BtnAddPlugin_Click(object sender, EventArgs e)
        {
            var directory = BatchFileService.GetPluginsDirectory(_ports.GZDoom.Plugins, _ports.GZDoom.Path);
            var available = BatchFileService.FindPlugins(directory)
                .Where(p => !Plugins.Contains(p, StringComparer.OrdinalIgnoreCase))
                .ToList();

            var menu = new ContextMenuStrip { Renderer = new DarkMenuRenderer() };
            menu.Closed += (s, args) => BeginInvoke(menu.Dispose);

            if (available.Count == 0)
            {
                var message = Directory.Exists(directory)
                    ? string.Format(Strings.NoMorePlugins, directory)
                    : string.Format(Strings.PluginsFolderNotFound, directory ?? _ports.GZDoom.Plugins);
                menu.Items.Add(new ToolStripMenuItem(message) { Enabled = false });
            }

            foreach (var plugin in available)
                menu.Items.Add(plugin, null, (s, args) => AddItems(lstPlugins, [plugin]));

            menu.Show(btnAddPlugin, new Point(0, btnAddPlugin.Height));
        }

        private void BtnRemovePlugin_Click(object sender, EventArgs e) => RemoveSelectedItems(lstPlugins);

        private void LstPlugins_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Delete)
                return;

            e.Handled = true;
            RemoveSelectedItems(lstPlugins);
        }

        private void LstPlugins_SelectedIndexChanged(object? sender, EventArgs e) =>
            btnRemovePlugin.Enabled = lstPlugins.SelectedIndices.Count > 0;

        private void BtnAddExtraFile_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog { Title = Strings.SelectExtraFiles, Filter = WadFileFilter, Multiselect = true };

            var wad = BatchFileService.EnsureWadExtension(txtWad.Text.Trim());
            var dir = Path.IsPathRooted(wad) ? Path.GetDirectoryName(wad) : null;
            if (Directory.Exists(dir))
                dlg.InitialDirectory = dir;

            if (dlg.ShowDialog() != DialogResult.OK)
                return;

            AddItems(lstExtraFiles, dlg.FileNames);
            SwitchToGZDoomIfNeeded();
        }

        // Files dragged from Explorer onto the list are added like ones picked with Add...; folders aren't.
        private static List<string> DroppedFiles(DragEventArgs e) =>
            e.Data?.GetData(DataFormats.FileDrop) is string[] paths ? [.. paths.Where(File.Exists)] : [];

        private void LstExtraFiles_DragEnter(object? sender, DragEventArgs e) =>
            e.Effect = DroppedFiles(e).Count > 0 ? DragDropEffects.Copy : DragDropEffects.None;

        private void LstExtraFiles_DragDrop(object? sender, DragEventArgs e)
        {
            AddItems(lstExtraFiles, DroppedFiles(e));
            SwitchToGZDoomIfNeeded();
        }

        private void BtnRemoveExtraFile_Click(object sender, EventArgs e) => RemoveSelectedItems(lstExtraFiles);

        private void LstExtraFiles_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Delete)
                return;

            e.Handled = true;
            RemoveSelectedItems(lstExtraFiles);
        }

        private void LstExtraFiles_SelectedIndexChanged(object? sender, EventArgs e) =>
            btnRemoveExtraFile.Enabled = lstExtraFiles.SelectedIndices.Count > 0;

        // DSDA Doom can't run .pk3/.pk7 files, so picking one switches the batch to GZDoom.
        private void SwitchToGZDoomIfNeeded()
        {
            if (BatchFileService.RequiresGZDoom(txtWad.Text.Trim(), ExtraFiles))
                SelectedPort = SourcePort.GZDoom;
        }

        private static void BrowseFile(Control target, string title, bool stripWadExtension = true)
        {
            using var dlg = new OpenFileDialog { Title = title, Filter = WadFileFilter };

            var current = BatchFileService.EnsureWadExtension(target.Text.Trim());
            var dir = Path.IsPathRooted(current) ? Path.GetDirectoryName(current) : null;
            if (Directory.Exists(dir))
                dlg.InitialDirectory = dir;

            if (dlg.ShowDialog() == DialogResult.OK)
                target.Text = stripWadExtension ? BatchFileService.StripWadExtension(dlg.FileName) : dlg.FileName;
        }

        private async void BtnFromArchive_Click(object sender, EventArgs e)
        {
            if (!CheckWadsLocation())
                return;

            using var dlg = new OpenFileDialog { Title = Strings.SelectArchive, Filter = ArchiveFileFilter };

            if (dlg.ShowDialog() == DialogResult.OK)
                await ImportArchiveAsync(dlg.FileName);
        }

        private bool CheckWadsLocation()
        {
            var wadsLocation = _folders.Wads.Path;

            if (!string.IsNullOrWhiteSpace(wadsLocation) && Directory.Exists(wadsLocation))
                return true;

            MessageBox.Show(string.Format(Strings.WadsDirNotFoundFixInSettings, wadsLocation),
                Strings.ExtractArchiveTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // Extracts a downloaded archive into its own folder in the WADs directory and fills
        // in the WAD (and the file name, for a new batch) from what's inside.
        private async Task ImportArchiveAsync(string archivePath)
        {
            if (!CheckWadsLocation())
                return;

            var wadsLocation = _folders.Wads.Path;
            var folderName = AskForWadName(ArchiveService.GetFolderName(archivePath));

            if (folderName is null)
                return;

            var destination = Path.Combine(wadsLocation, folderName);

            if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any())
            {
                var proceed = MessageBox.Show(
                    string.Format(Strings.FolderExistsOverwrite, folderName),
                    Strings.ExtractArchiveTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (proceed != DialogResult.Yes)
                    return;
            }

            List<string> files;
            var created = !Directory.Exists(destination);
            Enabled = false;
            UseWaitCursor = true;

            try
            {
                files = await Task.Run(() => ArchiveService.Extract(archivePath, destination));
            }
            catch (Exception ex)
            {
                if (created)
                    TryDeleteFolder(destination);

                MessageBox.Show(string.Format(Strings.ExtractError, ex.Message), Strings.ExtractArchiveTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                UseWaitCursor = false;
                Enabled = true;
            }

            var wad = PickWad(ArchiveService.FindWadCandidates(files), destination);

            if (wad is null)
            {
                if (created)
                    TryDeleteFolder(destination);

                return;
            }

            // The archive imported before this one isn't used anymore.
            if (!string.Equals(_extractedFolder, destination, StringComparison.OrdinalIgnoreCase))
                DeleteExtractedFolder();

            if (created)
                _extractedFolder = destination;

            txtWad.Text = BatchFileService.StripWadExtension(wad);
            SetItems(lstExtraFiles, ArchiveService.FindExtraFiles(files, wad));
            SwitchToGZDoomIfNeeded();
            SuggestIWad();

            // A new batch is named after the folder unless the user already typed a name for it (e.g. the folder
            // "DBP47 Dreamcatcher Apparatus" for the batch "Dreamcatcher Apparatus"). A name filled in by an
            // earlier import is replaced too. An edited batch keeps its name; it can still be renamed by hand.
            var fileName = txtFileName.Text.Trim();
            if (_editingFilePath is null && (fileName.Length == 0 || fileName == _fileNameFromArchive))
            {
                txtFileName.Text = folderName;
                _fileNameFromArchive = folderName;
            }
        }

        // The name the last import filled in, so a later one can tell it from a name the user typed.
        private string? _fileNameFromArchive;

        // Lets the user keep the folder name taken from the archive or type another one, until it's valid.
        // Returns null if they cancel.
        private string? AskForWadName(string suggestion)
        {
            var prompt = Strings.AskFolderName;
            var name = suggestion;

            while (true)
            {
                using var dlg = new NamePromptForm(Strings.ExtractArchiveTitle, prompt, name);

                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return null;

                // Windows drops trailing dots and spaces from folder names, so do it up front.
                name = dlg.EnteredName.TrimEnd('.', ' ');

                if (BatchFileService.IsValidFileName(name, out var error))
                    return name;

                MessageBox.Show(error, Strings.ExtractArchiveTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string? PickWad(List<string> candidates, string folder)
        {
            if (candidates.Count == 1)
                return candidates[0];

            if (candidates.Count == 0)
            {
                MessageBox.Show(string.Format(Strings.NoWadInArchive, folder),
                    Strings.ExtractArchiveTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            using var dlg = new OpenFileDialog
            {
                Title = Strings.PickWadTitle,
                Filter = WadFileFilter,
                InitialDirectory = folder
            };

            return dlg.ShowDialog() == DialogResult.OK ? dlg.FileName : null;
        }

        private void BtnBrowseImage_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_folders.Images.Path))
            {
                MessageBox.Show(Strings.ImagesDirNotConfigured,
                    Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new OpenFileDialog { Title = Strings.SelectImage, Filter = ImageFileService.FileFilter };

            if (dlg.ShowDialog() != DialogResult.OK)
                return;

            if (!ImageFileService.IsValidImage(dlg.FileName))
            {
                MessageBox.Show(Strings.InvalidImageSelected, Strings.BatchCreationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            txtImage.Text = dlg.FileName;
        }

        // Ctrl+V with a copied image (e.g. "Copy image" in a browser) saves it to a temp file and uses that.
        // Sites like Doom Wiki block downloads from apps, but the browser has already fetched the image.
        private void TxtImage_KeyDown(object? sender, KeyEventArgs e)
        {
            if (!e.Control || e.KeyCode != Keys.V || !Clipboard.ContainsImage())
                return;

            e.SuppressKeyPress = true;

            using var image = GetClipboardImage();

            if (image is null)
            {
                MessageBox.Show(Strings.ClipboardImageUnreadable, Strings.BatchCreationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var path = TempFileService.NewPastedImagePath();
            _tempFiles.Add(path);

            try
            {
                image.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.PastedImageSaveError, ex.Message), Strings.BatchCreationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _pastedImagePath = path;
            txtImage.Text = path;
        }

        // Browsers also put a PNG copy on the clipboard, which keeps transparency; the plain bitmap one doesn't.
        private static Image? GetClipboardImage()
        {
            if (Clipboard.TryGetData<MemoryStream>("PNG", out var png))
            {
                try
                {
                    using (png)
                    using (var image = Image.FromStream(png))
                        return new Bitmap(image);
                }
                catch (Exception)
                {
                    // Fall back to the bitmap copy below.
                }
            }

            return Clipboard.GetImage();
        }

        // Downloads the image at url to a temp file, or returns null (after telling the user why) if it fails.
        private async Task<string?> DownloadImageAsync(string url)
        {
            string path;
            Enabled = false;
            UseWaitCursor = true;

            try
            {
                path = await ImageDownloadService.DownloadAsync(url);
            }
            catch (Exception ex)
            {
                var message = ex is TaskCanceledException ? Strings.DownloadTimedOut : ex.Message;
                MessageBox.Show(string.Format(Strings.ImageDownloadError, message), Strings.BatchCreationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            finally
            {
                UseWaitCursor = false;
                Enabled = true;
            }

            if (ImageFileService.IsValidImage(path))
                return path;

            File.Delete(path);
            MessageBox.Show(Strings.UrlNotAnImage,
                Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }

        private string? GetImagePath(string batchPath) => BatchFileService.GetImagePath(batchPath, _folders.Images);

        private async void BtnCreate_Click(object sender, EventArgs e)
        {
            // A named IWAD is saved as its path.
            var iwad = IWadService.Resolve(cmbIWad.Text, _namedIWads);
            var draft = new BatchDraft(SelectedPort, txtFileName.Text, iwad, txtWad.Text, ExtraFiles, Plugins,
                txtArguments.Text, txtImage.Text, _editingFilePath, _existingImagePath, txtWikiUrl.Text);

            if (!BatchPlanService.TryPlan(draft, _ports, _folders, out var plan, out var error, _isRunning))
            {
                MessageBox.Show(error, Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            foreach (var question in plan.Confirmations)
            {
                if (MessageBox.Show(question, Strings.BatchCreationTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            var (path, renaming, command, moves, imageSource, imageDestination, _) = plan;

            if (_originalBatch is not null)
                command = BatchFileService.MergeIntoBatch(_originalBatch, command);

            // Only the app's own temp files (a download or a pasted image) are moved; an image picked from
            // the user's files is copied, so it stays where they keep it.
            var imageIsTemporary = string.Equals(imageSource, _pastedImagePath, StringComparison.OrdinalIgnoreCase);

            // Downloaded last, once everything else is checked, so nothing is saved if it fails.
            if (ImageDownloadService.IsUrl(imageSource))
            {
                var downloaded = await DownloadImageAsync(imageSource);

                if (downloaded is null)
                    return;

                imageSource = downloaded;
                imageIsTemporary = true;
                _tempFiles.Add(downloaded);
            }

            var appliedMoves = new AppliedMoves();

            try
            {
                if (moves.Count > 0)
                    await MoveFilesAsync(() => appliedMoves = WadMoveService.Apply(moves));
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.MoveWadError, ex.Message), Strings.BatchCreationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var batchMoved = false;
            var replacing = _editingFilePath is null && File.Exists(path);

            try
            {
                // Moved rather than written anew, so a rename that only changes the case takes effect.
                if (renaming)
                {
                    File.Move(_editingFilePath!, path);
                    batchMoved = true;
                }

                BatchFileService.WriteBatch(path, command);
            }
            catch (Exception ex)
            {
                // Everything goes back, so the form's paths still point to the files for another try.
                if (batchMoved)
                    TryMove(path, _editingFilePath!);

                if (moves.Count > 0)
                    await MoveFilesAsync(appliedMoves.Undo);

                MessageBox.Show(string.Format(Strings.SaveBatchError, ex.Message), Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            appliedMoves.Commit();

            if (_editingFilePath is null)
                CreatedName = Path.GetFileNameWithoutExtension(path);

            if (renaming)
                Renamed = (Path.GetFileNameWithoutExtension(_editingFilePath!), Path.GetFileNameWithoutExtension(path));

            UpdateOtherBatches(path, moves);

            var imageSaved = true;

            try
            {
                if (imageDestination is not null)
                    ImageFileService.Save(imageSource, imageDestination, move: imageIsTemporary);
                // The batch it replaced had its own icon, which isn't this one's.
                else if (replacing && GetImagePath(path) is { } replacedImage && File.Exists(replacedImage))
                    File.Delete(replacedImage);

                // The old icon goes along with a renamed batch, or away once a new one took its place.
                if (renaming && _existingImagePath is not null && GetImagePath(path) is { } renamedImage)
                {
                    if (imageDestination is null)
                        File.Move(_existingImagePath, renamedImage, overwrite: true);
                    else if (!string.Equals(_existingImagePath, renamedImage, StringComparison.OrdinalIgnoreCase))
                        File.Delete(_existingImagePath);
                }
            }
            catch (Exception ex)
            {
                imageSaved = false;
                MessageBox.Show(string.Format(Strings.ImageSaveError, ex.Message),
                    Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (_editingFilePath is null && imageDestination is null)
                await UseTitleScreenAsync(path, command);

            if (imageSaved)
                MessageBox.Show(_editingFilePath is null ? Strings.BatchCreated : Strings.BatchUpdated,
                    Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        // A new batch without an image gets its WAD's title screen, if it has one. Nobody asked for it, so nothing is said when
        // it can't be done.
        private async Task UseTitleScreenAsync(string batchPath, string command)
        {
            if (GetImagePath(batchPath) is not { } iconPath || !Directory.Exists(_folders.Images.Path) || File.Exists(iconPath))
                return;

            var iwads = AppConfiguration.IWads;
            Enabled = false;
            UseWaitCursor = true;

            try
            {
                await Task.Run(() =>
                {
                    using var title = TitleScreenService.Find(command, _ports, iwads);

                    if (title is not null)
                        TitleScreenService.Save(title, iconPath);
                });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
            {
            }
            finally
            {
                UseWaitCursor = false;
                Enabled = true;
            }
        }

        // Moving to another drive copies the files whole, which can take a while, so it's done in the background with
        // the form disabled meanwhile.
        private async Task MoveFilesAsync(Action move)
        {
            var buttonText = btnCreate.Text;
            btnCreate.Text = Strings.MovingFiles;
            Enabled = false;
            UseWaitCursor = true;

            try
            {
                await Task.Run(move);
            }
            finally
            {
                UseWaitCursor = false;
                Enabled = true;
                btnCreate.Text = buttonText;
            }
        }

        private void DeleteExtractedFolder()
        {
            if (_extractedFolder is not null)
                TryDeleteFolder(_extractedFolder);

            _extractedFolder = null;
        }

        private static void TryDeleteFolder(string folder)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        // Only called when something already failed, so there's nothing more to do if this fails too.
        private static void TryMove(string source, string destination)
        {
            try
            {
                File.Move(source, destination);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        // Other batches that loaded the moved files would stop working, so they're pointed to the new place too.
        private void UpdateOtherBatches(string savedBatchPath, IReadOnlyList<FileMove> moves)
        {
            if (moves.Count == 0)
                return;

            BatchesUpdate result;

            try
            {
                result = WadMoveService.UpdateBatches(_folders.Batches, _ports, savedBatchPath, moves);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result = new BatchesUpdate([], [ex.Message]);
            }

            if (result.Updated.Count > 0)
                MessageBox.Show(string.Format(Strings.OtherBatchesUpdated, string.Join(Environment.NewLine, result.Updated)),
                    Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (result.Failed.Count > 0)
                MessageBox.Show(string.Format(Strings.OtherBatchesUpdateError, string.Join(Environment.NewLine, result.Failed)),
                    Strings.BatchCreationTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
