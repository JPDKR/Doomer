namespace Doomer.Forms
{
    partial class Doomer
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                _wadButtonFont?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Doomer));
            flowLayoutPanel1 = new FlowLayoutPanel();
            menuStrip1 = new MenuStrip();
            addBatchFileToolStripMenuItem = new ToolStripMenuItem();
            libraryToolStripMenuItem = new ToolStripMenuItem();
            refreshListToolStripMenuItem = new ToolStripMenuItem();
            playRandomToolStripMenuItem = new ToolStripMenuItem();
            libraryToolStripSeparator = new ToolStripSeparator();
            sortToolStripMenuItem = new ToolStripMenuItem();
            sortByNameToolStripMenuItem = new ToolStripMenuItem();
            sortByLastPlayedToolStripMenuItem = new ToolStripMenuItem();
            sortByPlayTimeToolStripMenuItem = new ToolStripMenuItem();
            viewToolStripMenuItem = new ToolStripMenuItem();
            favoritesOnlyToolStripMenuItem = new ToolStripMenuItem();
            hideCompletedToolStripMenuItem = new ToolStripMenuItem();
            wikiOnlyToolStripMenuItem = new ToolStripMenuItem();
            markAllFavoritesToolStripMenuItem = new ToolStripMenuItem();
            markAllCompletedToolStripMenuItem = new ToolStripMenuItem();
            helpToolStripMenuItem = new ToolStripMenuItem();
            shortcutsToolStripMenuItem = new ToolStripMenuItem();
            checkForUpdatesToolStripMenuItem = new ToolStripMenuItem();
            aboutToolStripMenuItem = new ToolStripMenuItem();
            settingsToolStripMenuItem = new ToolStripMenuItem();
            txtSearch = new ToolStripTextBox();
            clearSearchToolStripMenuItem = new ToolStripMenuItem();
            statusStrip1 = new StatusStrip();
            lblStatus = new ToolStripStatusLabel();
            loadingPanel = new TableLayoutPanel();
            lblLoading = new Label();
            progressLoading = new ProgressBar();
            lblEmpty = new Label();
            lblVersion = new ToolStripStatusLabel();
            menuStrip1.SuspendLayout();
            statusStrip1.SuspendLayout();
            loadingPanel.SuspendLayout();
            SuspendLayout();
            //
            // flowLayoutPanel1
            //
            flowLayoutPanel1.AutoScroll = true;
            flowLayoutPanel1.Dock = DockStyle.Fill;
            flowLayoutPanel1.Location = new Point(0, 27);
            flowLayoutPanel1.Margin = new Padding(3, 2, 3, 2);
            flowLayoutPanel1.Name = "flowLayoutPanel1";
            flowLayoutPanel1.Padding = new Padding(5);
            flowLayoutPanel1.Size = new Size(908, 407);
            flowLayoutPanel1.TabIndex = 0;
            //
            // menuStrip1
            //
            menuStrip1.ImageScalingSize = new Size(20, 20);
            menuStrip1.Items.AddRange(new ToolStripItem[] { addBatchFileToolStripMenuItem, libraryToolStripMenuItem, viewToolStripMenuItem, sortToolStripMenuItem, helpToolStripMenuItem, settingsToolStripMenuItem, txtSearch, clearSearchToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.Name = "menuStrip1";
            menuStrip1.ShowItemToolTips = true;
            menuStrip1.Padding = new Padding(5, 2, 0, 2);
            menuStrip1.Size = new Size(908, 27);
            menuStrip1.TabIndex = 1;
            menuStrip1.Text = "menuStrip1";
            //
            // addBatchFileToolStripMenuItem
            //
            addBatchFileToolStripMenuItem.Name = "addBatchFileToolStripMenuItem";
            addBatchFileToolStripMenuItem.Size = new Size(95, 23);
            addBatchFileToolStripMenuItem.Text = "Add Batch File";
            addBatchFileToolStripMenuItem.Click += AddBatchFileToolStripMenuItem_Click;
            //
            // libraryToolStripMenuItem
            //
            libraryToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { playRandomToolStripMenuItem, refreshListToolStripMenuItem, libraryToolStripSeparator, markAllFavoritesToolStripMenuItem, markAllCompletedToolStripMenuItem });
            libraryToolStripMenuItem.Name = "libraryToolStripMenuItem";
            libraryToolStripMenuItem.Size = new Size(55, 23);
            libraryToolStripMenuItem.Text = "Library";
            libraryToolStripMenuItem.DropDownOpening += LibraryToolStripMenuItem_DropDownOpening;
            //
            // playRandomToolStripMenuItem
            // 
            playRandomToolStripMenuItem.Name = "playRandomToolStripMenuItem";
            playRandomToolStripMenuItem.ShortcutKeyDisplayString = "Ctrl+R";
            playRandomToolStripMenuItem.Size = new Size(180, 24);
            playRandomToolStripMenuItem.Text = "Play a random one...";
            playRandomToolStripMenuItem.Click += PlayRandomToolStripMenuItem_Click;
            // 
            // refreshListToolStripMenuItem
            //
            refreshListToolStripMenuItem.Name = "refreshListToolStripMenuItem";
            refreshListToolStripMenuItem.ShortcutKeyDisplayString = "F5";
            refreshListToolStripMenuItem.Size = new Size(180, 24);
            refreshListToolStripMenuItem.Text = "Refresh List";
            refreshListToolStripMenuItem.Click += RefreshListToolStripMenuItem_Click;
            //
            // sortToolStripMenuItem
            //
            sortToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { sortByNameToolStripMenuItem, sortByLastPlayedToolStripMenuItem, sortByPlayTimeToolStripMenuItem });
            sortToolStripMenuItem.Name = "sortToolStripMenuItem";
            sortToolStripMenuItem.Size = new Size(44, 23);
            sortToolStripMenuItem.Text = "Sort";
            //
            // sortByNameToolStripMenuItem
            //
            sortByNameToolStripMenuItem.Name = "sortByNameToolStripMenuItem";
            sortByNameToolStripMenuItem.Size = new Size(180, 24);
            sortByNameToolStripMenuItem.Text = "By name";
            sortByNameToolStripMenuItem.Click += SortByNameToolStripMenuItem_Click;
            //
            // sortByLastPlayedToolStripMenuItem
            //
            sortByLastPlayedToolStripMenuItem.Name = "sortByLastPlayedToolStripMenuItem";
            sortByLastPlayedToolStripMenuItem.Size = new Size(180, 24);
            sortByLastPlayedToolStripMenuItem.Text = "By last played";
            sortByLastPlayedToolStripMenuItem.Click += SortByLastPlayedToolStripMenuItem_Click;
            //
            // sortByPlayTimeToolStripMenuItem
            //
            sortByPlayTimeToolStripMenuItem.Name = "sortByPlayTimeToolStripMenuItem";
            sortByPlayTimeToolStripMenuItem.Size = new Size(180, 24);
            sortByPlayTimeToolStripMenuItem.Text = "By time played";
            sortByPlayTimeToolStripMenuItem.Click += SortByPlayTimeToolStripMenuItem_Click;
            //
            // viewToolStripMenuItem
            // 
            viewToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { favoritesOnlyToolStripMenuItem, wikiOnlyToolStripMenuItem, hideCompletedToolStripMenuItem });
            viewToolStripMenuItem.Name = "viewToolStripMenuItem";
            viewToolStripMenuItem.Size = new Size(44, 23);
            viewToolStripMenuItem.Text = "View";
            // 
            // favoritesOnlyToolStripMenuItem
            //
            favoritesOnlyToolStripMenuItem.Name = "favoritesOnlyToolStripMenuItem";
            favoritesOnlyToolStripMenuItem.Size = new Size(180, 24);
            favoritesOnlyToolStripMenuItem.Text = "Favorites";
            favoritesOnlyToolStripMenuItem.Click += FavoritesOnlyToolStripMenuItem_Click;
            //
            // wikiOnlyToolStripMenuItem
            //
            wikiOnlyToolStripMenuItem.Name = "wikiOnlyToolStripMenuItem";
            wikiOnlyToolStripMenuItem.Size = new Size(180, 24);
            wikiOnlyToolStripMenuItem.Text = "With Doom Wiki page";
            wikiOnlyToolStripMenuItem.Click += WikiOnlyToolStripMenuItem_Click;
            //
            // hideCompletedToolStripMenuItem
            //
            hideCompletedToolStripMenuItem.Name = "hideCompletedToolStripMenuItem";
            hideCompletedToolStripMenuItem.Size = new Size(180, 24);
            hideCompletedToolStripMenuItem.Text = "Hide completed";
            hideCompletedToolStripMenuItem.Click += HideCompletedToolStripMenuItem_Click;
            //
            // libraryToolStripSeparator
            // 
            libraryToolStripSeparator.Name = "libraryToolStripSeparator";
            libraryToolStripSeparator.Size = new Size(177, 6);
            // 
            // markAllFavoritesToolStripMenuItem
            // 
            markAllFavoritesToolStripMenuItem.Name = "markAllFavoritesToolStripMenuItem";
            markAllFavoritesToolStripMenuItem.Size = new Size(180, 24);
            markAllFavoritesToolStripMenuItem.Text = "Mark all as favorites";
            markAllFavoritesToolStripMenuItem.Click += MarkAllFavoritesToolStripMenuItem_Click;
            // 
            // markAllCompletedToolStripMenuItem
            // 
            markAllCompletedToolStripMenuItem.Name = "markAllCompletedToolStripMenuItem";
            markAllCompletedToolStripMenuItem.Size = new Size(180, 24);
            markAllCompletedToolStripMenuItem.Text = "Mark all as completed";
            markAllCompletedToolStripMenuItem.Click += MarkAllCompletedToolStripMenuItem_Click;
            // 
            // helpToolStripMenuItem
            //
            helpToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { shortcutsToolStripMenuItem, checkForUpdatesToolStripMenuItem, aboutToolStripMenuItem });
            helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            helpToolStripMenuItem.Size = new Size(44, 23);
            helpToolStripMenuItem.Text = "Help";
            //
            // shortcutsToolStripMenuItem
            //
            shortcutsToolStripMenuItem.Name = "shortcutsToolStripMenuItem";
            shortcutsToolStripMenuItem.ShortcutKeyDisplayString = "F1";
            shortcutsToolStripMenuItem.Size = new Size(180, 24);
            shortcutsToolStripMenuItem.Text = "Keyboard shortcuts";
            shortcutsToolStripMenuItem.Click += ShortcutsToolStripMenuItem_Click;
            //
            // checkForUpdatesToolStripMenuItem
            // 
            checkForUpdatesToolStripMenuItem.Name = "checkForUpdatesToolStripMenuItem";
            checkForUpdatesToolStripMenuItem.Size = new Size(180, 24);
            checkForUpdatesToolStripMenuItem.Text = "Check for updates";
            checkForUpdatesToolStripMenuItem.Click += CheckForUpdatesToolStripMenuItem_Click;
            // 
            // aboutToolStripMenuItem
            //
            aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            aboutToolStripMenuItem.Size = new Size(180, 24);
            aboutToolStripMenuItem.Text = "About Doomer";
            aboutToolStripMenuItem.Click += AboutToolStripMenuItem_Click;
            //
            // settingsToolStripMenuItem
            //
            settingsToolStripMenuItem.Name = "settingsToolStripMenuItem";
            settingsToolStripMenuItem.AccessibleName = "Settings";
            settingsToolStripMenuItem.Font = new Font("Segoe MDL2 Assets", 11F);
            settingsToolStripMenuItem.Size = new Size(32, 23);
            settingsToolStripMenuItem.Text = "\uE713"; // Gear glyph
            settingsToolStripMenuItem.ToolTipText = "Settings";
            settingsToolStripMenuItem.Click += SettingsToolStripMenuItem_Click;
            //
            // txtSearch
            //
            txtSearch.Name = "txtSearch";
            txtSearch.Size = new Size(200, 23);
            txtSearch.TextChanged += SearchWad;
            txtSearch.KeyDown += TxtSearch_KeyDown;
            //
            // clearSearchToolStripMenuItem
            //
            clearSearchToolStripMenuItem.Name = "clearSearchToolStripMenuItem";
            clearSearchToolStripMenuItem.AccessibleName = "Clear search";
            clearSearchToolStripMenuItem.Font = new Font("Segoe MDL2 Assets", 9F);
            clearSearchToolStripMenuItem.Size = new Size(28, 23);
            clearSearchToolStripMenuItem.Text = "\uE711"; // Cancel (X) glyph
            clearSearchToolStripMenuItem.ToolTipText = "Clear search";
            clearSearchToolStripMenuItem.Visible = false;
            clearSearchToolStripMenuItem.Click += ClearSearchToolStripMenuItem_Click;
            //
            // statusStrip1
            //
            statusStrip1.Items.AddRange(new ToolStripItem[] { lblStatus, lblVersion });
            statusStrip1.Location = new Point(0, 434);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new Size(908, 22);
            statusStrip1.TabIndex = 2;
            //
            // lblStatus
            //
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(0, 17);
            lblStatus.Spring = true;
            lblStatus.Text = "";
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            //
            // lblVersion
            //
            lblVersion.Name = "lblVersion";
            lblVersion.Size = new Size(0, 17);
            lblVersion.Text = "";
            //
            // loadingPanel
            //
            loadingPanel.ColumnCount = 1;
            loadingPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            loadingPanel.Controls.Add(lblLoading, 0, 1);
            loadingPanel.Controls.Add(progressLoading, 0, 2);
            loadingPanel.Dock = DockStyle.Fill;
            loadingPanel.Location = new Point(0, 27);
            loadingPanel.Name = "loadingPanel";
            loadingPanel.RowCount = 4;
            loadingPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            loadingPanel.RowStyles.Add(new RowStyle());
            loadingPanel.RowStyles.Add(new RowStyle());
            loadingPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            loadingPanel.Size = new Size(908, 407);
            loadingPanel.TabIndex = 3;
            loadingPanel.Visible = false;
            //
            // lblLoading
            //
            lblLoading.Anchor = AnchorStyles.None;
            lblLoading.AutoSize = true;
            lblLoading.Font = new Font("Segoe UI", 11F);
            lblLoading.Margin = new Padding(3, 0, 3, 8);
            lblLoading.Name = "lblLoading";
            lblLoading.Text = "Loading WADs...";
            //
            // progressLoading
            //
            progressLoading.Anchor = AnchorStyles.None;
            progressLoading.MarqueeAnimationSpeed = 30;
            progressLoading.Name = "progressLoading";
            progressLoading.Size = new Size(220, 6);
            progressLoading.Style = ProgressBarStyle.Marquee;
            //
            // lblEmpty
            //
            lblEmpty.Dock = DockStyle.Fill;
            lblEmpty.Font = new Font("Segoe UI", 11F);
            lblEmpty.Name = "lblEmpty";
            lblEmpty.Padding = new Padding(20);
            lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblEmpty.Visible = false;
            //
            // Doomer
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(908, 456);
            MinimumSize = new Size(600, 350);
            Controls.Add(loadingPanel);
            Controls.Add(lblEmpty);
            Controls.Add(flowLayoutPanel1);
            Controls.Add(statusStrip1);
            Controls.Add(menuStrip1);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MainMenuStrip = menuStrip1;
            Margin = new Padding(3, 2, 3, 2);
            Name = "Doomer";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Doomer";
            Load += MainForm_Load;
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            loadingPanel.ResumeLayout(false);
            loadingPanel.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private FlowLayoutPanel flowLayoutPanel1;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem addBatchFileToolStripMenuItem;
        private ToolStripMenuItem libraryToolStripMenuItem;
        private ToolStripMenuItem refreshListToolStripMenuItem;
        private ToolStripMenuItem playRandomToolStripMenuItem;
        private ToolStripSeparator libraryToolStripSeparator;
        private ToolStripMenuItem sortToolStripMenuItem;
        private ToolStripMenuItem sortByNameToolStripMenuItem;
        private ToolStripMenuItem sortByLastPlayedToolStripMenuItem;
        private ToolStripMenuItem sortByPlayTimeToolStripMenuItem;
        private ToolStripMenuItem viewToolStripMenuItem;
        private ToolStripMenuItem favoritesOnlyToolStripMenuItem;
        private ToolStripMenuItem hideCompletedToolStripMenuItem;
        private ToolStripMenuItem wikiOnlyToolStripMenuItem;
        private ToolStripMenuItem markAllFavoritesToolStripMenuItem;
        private ToolStripMenuItem markAllCompletedToolStripMenuItem;
        private ToolStripMenuItem helpToolStripMenuItem;
        private ToolStripMenuItem shortcutsToolStripMenuItem;
        private ToolStripMenuItem checkForUpdatesToolStripMenuItem;
        private ToolStripMenuItem aboutToolStripMenuItem;
        private ToolStripMenuItem settingsToolStripMenuItem;
        private ToolStripTextBox txtSearch;
        private ToolStripMenuItem clearSearchToolStripMenuItem;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel lblStatus;
        private TableLayoutPanel loadingPanel;
        private Label lblLoading;
        private ProgressBar progressLoading;
        private Label lblEmpty;
        private ToolStripStatusLabel lblVersion;
    }
}
