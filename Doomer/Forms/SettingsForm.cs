using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

namespace Doomer.Forms
{
    public partial class SettingsForm : Form
    {
        // The proportions the icons' size is locked to, or null while both boxes can be edited.
        private AspectRatio? _iconsRatio;

        public SettingsForm()
        {
            InitializeComponent();
            ApplyTexts();
            Theme.ApplyToDialog(this, btnSave);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
            LoadSettings();
        }

        private void LoadSettings()
        {
            var ports = AppConfiguration.Ports;
            var folders = AppConfiguration.Folders;
            var icons = AppConfiguration.Interface.Icons;

            txtGZDoomLocation.Text = ports.GZDoom.Path;
            txtGZDoomPlugins.Text = ports.GZDoom.Plugins;
            txtDSDADoomLocation.Text = ports.DSDADoom.Path;
            txtBatchsLocation.Text = folders.Batches.Path;
            txtBatchsExtension.Text = folders.Batches.Extension;
            txtImagesLocation.Text = folders.Images.Path;
            txtImagesExtension.Text = folders.Images.Extension;
            txtWadsLocation.Text = folders.Wads.Path;

            var iwads = AppConfiguration.IWads;
            txtIWadDoom.Text = iwads.Doom;
            txtIWadDoom2.Text = iwads.Doom2;
            txtIWadTnt.Text = iwads.Tnt;
            txtIWadPlutonia.Text = iwads.Plutonia;

            chkKeepAspectRatio.Checked = icons.KeepAspectRatio;
            ShowIcons(icons);

            cmbLanguage.Items.Add(Strings.LanguageSystem);
            foreach (var (_, name) in Localization.Languages)
                cmbLanguage.Items.Add(name);

            var languageIndex = Localization.Languages
                .Select(l => l.Culture)
                .ToList()
                .FindIndex(c => string.Equals(c, AppConfiguration.Interface.Language, StringComparison.OrdinalIgnoreCase));
            cmbLanguage.SelectedIndex = languageIndex + 1;
        }

        private void ShowIcons(IconsSettings icons)
        {
            UnlockIconsRatio();
            nudWidth.Value = Math.Clamp(icons.Width, (int)nudWidth.Minimum, (int)nudWidth.Maximum);
            nudHeight.Value = Math.Clamp(icons.Height, (int)nudHeight.Minimum, (int)nudHeight.Maximum);
            nudPadding.Value = Math.Clamp(icons.Padding, (int)nudPadding.Minimum, (int)nudPadding.Maximum);

            if (chkKeepAspectRatio.Checked)
                LockIconsRatio();
        }

        // Locks the size to the proportions it has now: only the width can be edited, within the widths
        // whose height also fits its box.
        private void LockIconsRatio()
        {
            var ratio = new AspectRatio((int)nudWidth.Value, (int)nudHeight.Value);
            var (min, max) = ratio.WidthRange((int)nudHeight.Minimum, (int)nudHeight.Maximum);

            nudWidth.Minimum = min;
            nudWidth.Maximum = max;
            nudHeight.Enabled = false;
            _iconsRatio = ratio;
        }

        private void UnlockIconsRatio()
        {
            _iconsRatio = null;
            nudWidth.Minimum = nudHeight.Minimum;
            nudWidth.Maximum = nudHeight.Maximum;
            nudHeight.Enabled = true;
        }

        private void ChkKeepAspectRatio_CheckedChanged(object? sender, EventArgs e)
        {
            if (chkKeepAspectRatio.Checked)
                LockIconsRatio();
            else
                UnlockIconsRatio();
        }

        // Follows the text rather than the value, which only changes once the box loses the focus. A width
        // still being typed (the "1" of "150") is out of range and leaves the height as it is.
        private void NudWidth_TextChanged(object? sender, EventArgs e)
        {
            if (_iconsRatio is { } ratio && int.TryParse(nudWidth.Text, out var width) &&
                width >= nudWidth.Minimum && width <= nudWidth.Maximum)
                nudHeight.Value = ratio.HeightFor(width);
        }

        // Puts the icons' original size and padding back in the boxes; nothing is saved until Save.
        private void BtnResetIcons_Click(object? sender, EventArgs e) => ShowIcons(new IconsSettings());

        // Index 0 is "system default", saved as an empty language.
        private string SelectedLanguage =>
            cmbLanguage.SelectedIndex > 0 ? Localization.Languages[cmbLanguage.SelectedIndex - 1].Culture : string.Empty;

        private void ApplyTexts()
        {
            Text = Strings.SettingsTitle;
            lblGZDoomExe.Text = lblDSDADoomExe.Text = Strings.LabelExecutable;
            lblGZDoomPlugins.Text = Strings.LabelPluginsFolder;
            grpBatchs.Text = Strings.GroupBatchFiles;
            grpImages.Text = Strings.GroupImages;
            grpWads.Text = Strings.GroupWads;
            grpIWads.Text = Strings.GroupIWads;
            lblBatchsLocation.Text = lblImagesLocation.Text = lblWadsLocation.Text = Strings.LabelDirectory;
            lblBatchsExtension.Text = lblImagesExtension.Text = Strings.LabelExtension;
            grpIcons.Text = Strings.GroupIcons;
            lblIconsWidth.Text = Strings.LabelWidth;
            lblIconsHeight.Text = Strings.LabelHeight;
            lblIconsPadding.Text = Strings.LabelPadding;
            btnResetIcons.Text = Strings.ResetIconsButton;
            chkKeepAspectRatio.Text = Strings.KeepAspectRatioLabel;
            grpInterface.Text = Strings.GroupInterface;
            lblLanguage.Text = Strings.LabelLanguage;
            btnBrowseExe.Text = btnBrowseDSDAExe.Text = btnBrowseBatchs.Text =
                btnBrowseImages.Text = btnBrowseWads.Text = btnBrowseIWadDoom.Text = btnBrowseIWadDoom2.Text =
                btnBrowseIWadTnt.Text = btnBrowseIWadPlutonia.Text = Strings.BrowseButton;
            btnCancel.Text = Strings.CancelButton;
            btnSave.Text = Strings.SaveButton;
        }

        private void SaveSettings()
        {
            // Read before the height: reading it commits a width still being typed, which can change the height.
            var iconsWidth = (int)nudWidth.Value;

            var root = new AppSettingsRoot
            {
                Ports = new PortsSettings
                {
                    GZDoom = new GZDoomSettings
                    {
                        Path = txtGZDoomLocation.Text.Trim(),
                        Plugins = txtGZDoomPlugins.Text.Trim()
                    },
                    DSDADoom = new DSDADoomSettings
                    {
                        Path = txtDSDADoomLocation.Text.Trim()
                    }
                },
                Folders = new FoldersSettings
                {
                    Batches = new BatchSettings
                    {
                        Path = txtBatchsLocation.Text.Trim(),
                        Extension = txtBatchsExtension.Text.Trim()
                    },
                    Images = new ImageSettings
                    {
                        Path = txtImagesLocation.Text.Trim(),
                        Extension = txtImagesExtension.Text.Trim()
                    },
                    Wads = new WadSettings
                    {
                        Path = txtWadsLocation.Text.Trim()
                    }
                },
                IWads = new IWadsSettings
                {
                    Doom = txtIWadDoom.Text.Trim(),
                    Doom2 = txtIWadDoom2.Text.Trim(),
                    Tnt = txtIWadTnt.Text.Trim(),
                    Plutonia = txtIWadPlutonia.Text.Trim()
                },
                Interface = new InterfaceSettings
                {
                    Language = SelectedLanguage,
                    Icons = new IconsSettings
                    {
                        Width = iconsWidth,
                        Height = (int)nudHeight.Value,
                        Padding = (int)nudPadding.Value,
                        KeepAspectRatio = chkKeepAspectRatio.Checked
                    }
                }
            };

            AtomicFile.WriteAllText(AppConfiguration.FilePath, SettingsFile.Serialize(root));
            AppConfiguration.Load();
        }

        private void BtnBrowseExe_Click(object sender, EventArgs e)
        {
            BrowseExecutable(txtGZDoomLocation, string.Format(Strings.SelectExecutable, "GZDoom"), "GZDoom|gzdoom.exe");
        }

        private void BtnBrowseDSDAExe_Click(object sender, EventArgs e)
        {
            BrowseExecutable(txtDSDADoomLocation, string.Format(Strings.SelectExecutable, "DSDA Doom"), "DSDA Doom|dsda-doom.exe");
        }

        private static void BrowseExecutable(TextBox target, string title, string filter)
        {
            using var dlg = new OpenFileDialog
            {
                Title = title,
                Filter = $"{filter}|{Strings.FileFilterExecutables}|*.exe|{Strings.FileFilterAll}|*.*"
            };

            var dir = Path.GetDirectoryName(target.Text);
            if (Directory.Exists(dir))
                dlg.InitialDirectory = dir;

            if (dlg.ShowDialog() == DialogResult.OK)
                target.Text = dlg.FileName;
        }

        private void BtnBrowseBatchs_Click(object sender, EventArgs e)
        {
            BrowseFolder(txtBatchsLocation, Strings.SelectBatchsDir);
        }

        private void BtnBrowseImages_Click(object sender, EventArgs e)
        {
            BrowseFolder(txtImagesLocation, Strings.SelectImagesDir);
        }

        private void BtnBrowseWads_Click(object sender, EventArgs e)
        {
            BrowseFolder(txtWadsLocation, Strings.SelectWadsDir);
        }

        // Each game's row: its name, the path box and its Browse button.
        private (Label Name, TextBox Path, Button Browse)[] IWadRows =>
        [
            (lblIWadDoom, txtIWadDoom, btnBrowseIWadDoom),
            (lblIWadDoom2, txtIWadDoom2, btnBrowseIWadDoom2),
            (lblIWadTnt, txtIWadTnt, btnBrowseIWadTnt),
            (lblIWadPlutonia, txtIWadPlutonia, btnBrowseIWadPlutonia)
        ];

        private void BtnBrowseIWad_Click(object? sender, EventArgs e)
        {
            var (name, target, _) = IWadRows.First(r => r.Browse == sender);

            using var dlg = new OpenFileDialog
            {
                Title = $"{Strings.SelectIWad} - {name.Text}",
                Filter = $"IWAD|*.wad|{Strings.FileFilterAll}|*.*"
            };

            var dir = Path.GetDirectoryName(target.Text);
            if (Directory.Exists(dir))
                dlg.InitialDirectory = dir;
            else if (Directory.Exists(txtWadsLocation.Text))
                dlg.InitialDirectory = txtWadsLocation.Text;

            if (dlg.ShowDialog() == DialogResult.OK)
                target.Text = dlg.FileName;
        }

        private void BrowseFolder(TextBox target, string description)
        {
            using var dlg = new FolderBrowserDialog { Description = description, UseDescriptionForTitle = true };
            if (Directory.Exists(target.Text))
                dlg.InitialDirectory = target.Text;
            if (dlg.ShowDialog() == DialogResult.OK)
                target.Text = dlg.SelectedPath;
        }

        private static bool ExecutableExists(string path) =>
            File.Exists(path) || File.Exists(path + ".exe");

        // Shows the extension as it will be saved (e.g. "bat" becomes ".bat"), or says why it can't be used.
        private static bool NormalizeExtension(TextBox textBox, string group, string example)
        {
            if (SettingsFile.TryNormalizeExtension(textBox.Text, out var extension))
            {
                textBox.Text = extension;
                return true;
            }

            MessageBox.Show(string.Format(Strings.ExtensionInvalid, group, example), Strings.ValidationTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            textBox.Focus();
            return false;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var gzdoomLocation = txtGZDoomLocation.Text.Trim();
            var dsdaDoomLocation = txtDSDADoomLocation.Text.Trim();
            var batchsLocation = txtBatchsLocation.Text.Trim();
            var imagesLocation = txtImagesLocation.Text.Trim();
            var wadsLocation = txtWadsLocation.Text.Trim();

            if ((string.IsNullOrWhiteSpace(gzdoomLocation) && string.IsNullOrWhiteSpace(dsdaDoomLocation)) ||
                string.IsNullOrWhiteSpace(batchsLocation))
            {
                MessageBox.Show(Strings.SettingsRequired, Strings.ValidationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!NormalizeExtension(txtBatchsExtension, Strings.GroupBatchFiles, new BatchSettings().Extension) ||
                !NormalizeExtension(txtImagesExtension, Strings.GroupImages, new ImageSettings().Extension))
                return;

            if (!string.IsNullOrWhiteSpace(dsdaDoomLocation) && !ExecutableExists(dsdaDoomLocation))
            {
                MessageBox.Show(string.Format(Strings.ExecutableNotFound, "DSDA Doom", dsdaDoomLocation), Strings.ValidationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(gzdoomLocation) && !ExecutableExists(gzdoomLocation))
            {
                MessageBox.Show(string.Format(Strings.ExecutableNotFound, "GZDoom", gzdoomLocation), Strings.ValidationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Directory.Exists(batchsLocation))
            {
                MessageBox.Show(string.Format(Strings.BatchsDirNotFound, batchsLocation), Strings.ValidationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.IsNullOrWhiteSpace(wadsLocation) && !Directory.Exists(wadsLocation))
            {
                MessageBox.Show(string.Format(Strings.WadsDirNotFound, wadsLocation), Strings.ValidationTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            foreach (var (name, path, _) in IWadRows)
            {
                var iwad = path.Text.Trim();

                if (!string.IsNullOrWhiteSpace(iwad) && !File.Exists(iwad))
                {
                    MessageBox.Show(string.Format(Strings.IWadNotFound, name.Text, iwad), Strings.ValidationTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    path.Focus();
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(imagesLocation) && !Directory.Exists(imagesLocation))
            {
                var proceed = MessageBox.Show(
                    string.Format(Strings.ImagesDirNotFoundSaveAnyway, imagesLocation),
                    Strings.ValidationTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (proceed != DialogResult.Yes)
                    return;
            }

            try
            {
                SaveSettings();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Strings.SettingsSaveError, ex.Message), Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
