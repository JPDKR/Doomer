using Doomer.Resources;
using Doomer.Services;

namespace Doomer.Forms
{
    // Which WADs are listed and in what order: the search, the View menu and the Sort menu.
    public partial class Doomer
    {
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
                control.Visible = NameSearch.Matches(control.Name, filter) && PassesFilters(control);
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
            sortByPlayTimeToolStripMenuItem.Checked = _library.SortOrder == WadSortOrder.PlayTime;
        }

        private void SortByNameToolStripMenuItem_Click(object sender, EventArgs e) => SetSortOrder(WadSortOrder.Name);

        private void SortByLastPlayedToolStripMenuItem_Click(object sender, EventArgs e) => SetSortOrder(WadSortOrder.LastPlayed);

        private void SortByPlayTimeToolStripMenuItem_Click(object? sender, EventArgs e) => SetSortOrder(WadSortOrder.PlayTime);

        private void SetSortOrder(WadSortOrder order)
        {
            // Reordered even if saving fails, so the choice still applies until the app closes.
            TrySaveLibrary(() => _library.SetSortOrder(order));
            UpdateSortMenu();
            ApplyOrder();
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
    }
}
