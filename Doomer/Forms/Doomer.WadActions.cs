using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;
using System.Diagnostics;

namespace Doomer.Forms
{
    // What a WAD's right-click menu does with its batch file.
    public partial class Doomer
    {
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

            var titleScreenItem = new ToolStripMenuItem(Strings.MenuUseTitleScreen);
            titleScreenItem.Click += (s, e) => UseTitleScreen(filePath);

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
            menu.Items.Add(titleScreenItem);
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
            if (!CheckImagesFolder())
                return;

            using var dlg = new OpenFileDialog { Title = Strings.SelectImage, Filter = ImageFileService.FileFilter };

            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;

            if (!ImageFileService.IsValidImage(dlg.FileName))
            {
                MessageBox.Show(Strings.InvalidImageSelected, Strings.ChangeImageTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await SaveIconAsync(() => ImageFileService.Save(dlg.FileName, BatchFileService.GetImagePath(filePath, _folders.Images)!, move: false));
        }

        // Makes the WAD's own title screen its icon.
        private async void UseTitleScreen(string filePath)
        {
            if (!CheckImagesFolder())
                return;

            var ports = _ports;
            var iwads = AppConfiguration.IWads;
            Bitmap? title;
            UseWaitCursor = true;

            try
            {
                title = await Task.Run(() => TitleScreenService.Find(BatchFileService.ReadBatch(filePath), ports, iwads));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(string.Format(Strings.CantReadBatch, ex.Message), Strings.ChangeImageTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                UseWaitCursor = false;
            }

            using (title)
            {
                if (title is null)
                {
                    MessageBox.Show(Strings.NoTitleScreen, Strings.ChangeImageTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var iconPath = BatchFileService.GetImagePath(filePath, _folders.Images)!;

                if (File.Exists(iconPath) && MessageBox.Show(string.Format(Strings.TitleScreenReplaceConfirm, Path.GetFileNameWithoutExtension(filePath)),
                        Strings.ChangeImageTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                await SaveIconAsync(() => TitleScreenService.Save(title, iconPath));
            }
        }

        // Tells the user when there's nowhere to save an icon.
        private bool CheckImagesFolder()
        {
            var images = _folders.Images;

            if (string.IsNullOrWhiteSpace(images.Path))
            {
                MessageBox.Show(Strings.ImagesDirNotConfigured, Strings.ChangeImageTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!Directory.Exists(images.Path))
            {
                MessageBox.Show(string.Format(Strings.ImagesDirNotFoundFixInSettings, images.Path), Strings.ChangeImageTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private async Task SaveIconAsync(Action save)
        {
            try
            {
                save();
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
                // Like any new batch, without what one deleted outside Doomer left under its name.
                TrySaveLibrary(() => _library.Forget(name));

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
                RecycleBin.Delete(filePath);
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
                    RecycleBin.Delete(imagePath);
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
    }
}
