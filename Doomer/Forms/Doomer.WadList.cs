using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

namespace Doomer.Forms
{
    // Loads the WADs and shows a button for each one.
    public partial class Doomer
    {
        // The batches with a Doom Wiki page, whose buttons show the globe that opens it. Kept by path too.
        private readonly HashSet<string> _wikiPages = new(StringComparer.OrdinalIgnoreCase);

        // The files each batch loads that weren't on disk when the list was loaded, by the batch's name.
        private readonly Dictionary<string, List<string>> _missingFiles = new(StringComparer.OrdinalIgnoreCase);

        private record WadEntry(string File, string Name, Bitmap? Icon, Color? IconColor, bool HasWikiPage, List<string> MissingFiles);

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
            var ports = _ports;
            var iconSize = new Size(_iconsSettings.Width, _iconsSettings.Height);

            List<WadEntry> entries;
            try
            {
                entries = await Task.Run(() => ReadWads(batches, images, ports, iconSize, cts.Token), cts.Token);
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

        private static List<WadEntry> ReadWads(BatchSettings batches, ImageSettings images, PortsSettings ports,
            Size iconSize, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(batches.Path))
                return [];

            var entries = new List<WadEntry>();
            var missingFiles = new MissingFilesService(ports);
            var thumbnails = new ThumbnailCache(AppConfiguration.ThumbnailsPath);
            try
            {
                foreach (var file in Directory.GetFiles(batches.Path, $"*{batches.Extension}"))
                {
                    token.ThrowIfCancellationRequested();
                    var icon = LoadIcon(BatchFileService.GetImagePath(file, images), iconSize, thumbnails);
                    entries.Add(new WadEntry(file, Path.GetFileNameWithoutExtension(file),
                        icon, icon is null ? null : DominantColorService.Find(icon), ReadWikiUrl(file) is not null,
                        FindMissingFiles(missingFiles, file)));
                }
            }
            catch
            {
                foreach (var entry in entries)
                    entry.Icon?.Dispose();
                throw;
            }

            thumbnails.RemoveUnused();
            return entries;
        }

        private static List<string> FindMissingFiles(MissingFilesService service, string file)
        {
            try
            {
                return service.Find(file, BatchFileService.ReadBatch(file));
            }
            // One that can't be read says so when it's opened.
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return [];
            }
        }

        private static Bitmap? LoadIcon(string? iconPath, Size size, ThumbnailCache thumbnails)
        {
            if (iconPath is null || !File.Exists(iconPath))
                return null;

            try
            {
                return thumbnails.Load(iconPath, size);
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
            _missingFiles.Clear();
            foreach (var entry in entries.Where(e => e.MissingFiles.Count > 0))
                _missingFiles[entry.Name] = entry.MissingFiles;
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

                if (_missingFiles.ContainsKey(boton.Name))
                    MissingFileNotice.Draw(e.Graphics, boton.ClientRectangle, Strings.MissingFileNotice, _wadButtonFont);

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
            EnableFileDrop(boton);
            return boton;
        }
    }
}
