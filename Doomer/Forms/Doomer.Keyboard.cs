namespace Doomer.Forms
{
    // The keyboard shortcuts and moving around the WADs with them.
    public partial class Doomer
    {
        // Whether the focused WAD shows its ring: only once the keyboard is used, and not after a click, like
        // Windows' own focus cues.
        private bool _showFocusRing;

        // The WAD the keyboard was on, so coming back from the search box lands there again.
        private string? _lastFocusedWad;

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
                case Keys.Control | Keys.R:
                    PlayRandom();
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
                // With Shift too, since that's how + is typed on an English keyboard.
                case Keys.Oemplus or (Keys.Shift | Keys.Oemplus) or Keys.Add:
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
