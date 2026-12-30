using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

namespace Doomer.Forms
{
    // What the user keeps about each WAD: favorite, completed and times played.
    public partial class Doomer
    {
        // A favorite gets a gold border; the tooltip shows whether it's a favorite and completed, the time played
        // and the files it's missing.
        private void ApplyMarkStyle(Button boton)
        {
            var favorite = _library.IsFavorite(boton.Name);
            var completed = _library.IsCompleted(boton.Name);
            boton.FlatAppearance.BorderColor = favorite ? Theme.Favorite : Theme.Accent;
            boton.FlatAppearance.BorderSize = favorite ? 2 : 1;
            boton.Invalidate();

            var time = _library.GetPlayTime(boton.Name);
            _wadTooltip.SetToolTip(boton, (favorite ? "★ " : "") + (completed ? "✓ " : "") + boton.Name +
                (time > TimeSpan.Zero ? "\n" + string.Format(Strings.PlayTimeTooltip, PlayTimeText.Format(time)) : "") +
                (_missingFiles.TryGetValue(boton.Name, out var missing)
                    ? "\n" + string.Format(Strings.MissingFilesTooltip, string.Join("\n", missing)) : ""));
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

        // Every WAD loaded, including those the search or a filter hides.
        private List<string> AllWadNames() => [.. flowLayoutPanel1.Controls.Cast<Control>().Select(c => c.Name)];

        // Once every WAD is marked, the option unmarks them all instead.
        private void LibraryToolStripMenuItem_DropDownOpening(object? sender, EventArgs e)
        {
            var names = AllWadNames();
            var any = names.Count > 0;

            playRandomToolStripMenuItem.Enabled = PlayableWads().Count > 0;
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
    }
}
