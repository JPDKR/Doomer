using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;
using System.Diagnostics;
using System.Globalization;

namespace Doomer.Forms
{
    // The app's name, version and author, and what changed in each version.
    public class AboutForm : Form
    {
        private const string Author = "Dekar";
        private const string RepositoryUrl = "https://github.com/JPDKR/Doomer";

        private readonly Font _titleFont = new("Segoe UI", 16F, FontStyle.Bold);
        private readonly Font _versionFont = new("Segoe UI", 10F, FontStyle.Bold);
        private readonly Bitmap? _logo;

        public AboutForm(Icon? icon)
        {
            Text = Strings.AboutTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(560, 520);

            if (icon is not null)
            {
                using var large = new Icon(icon, 256, 256);
                _logo = large.ToBitmap();
            }

            var picLogo = new PictureBox
            {
                Image = _logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(16, 16),
                Size = new Size(80, 80)
            };

            var lblName = new Label
            {
                Text = "Doomer",
                Font = _titleFont,
                AutoSize = true,
                Location = new Point(108, 10)
            };

            var lblVersion = new Label
            {
                Text = string.Format(Strings.AboutVersion, UpdateService.CurrentVersion, Author),
                AutoSize = true,
                Location = new Point(112, 50)
            };

            var lnkRepository = new LinkLabel
            {
                Text = RepositoryUrl,
                AutoSize = true,
                Location = new Point(112, 74),
                LinkColor = Theme.Favorite,
                ActiveLinkColor = Theme.FavoriteHover
            };
            lnkRepository.LinkClicked += (_, _) => OpenRepository();

            var lblChangelog = new Label
            {
                Text = Strings.AboutChangelog,
                AutoSize = true,
                Location = new Point(12, 112)
            };

            var txtChangelog = new RichTextBox
            {
                AccessibleName = Strings.AboutChangelog,
                ReadOnly = true,
                DetectUrls = false,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Input,
                ForeColor = Theme.Text,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                Location = new Point(16, 138),
                Size = new Size(528, 326)
            };

            var btnClose = new Button
            {
                Text = Strings.CloseButton,
                DialogResult = DialogResult.OK,
                Location = new Point(444, 476),
                Size = new Size(100, 30)
            };

            AcceptButton = btnClose;
            CancelButton = btnClose;
            Controls.AddRange([picLogo, lblName, lblVersion, lnkRepository, lblChangelog, txtChangelog, btnClose]);
            Theme.ApplyToDialog(this, btnClose);
            lblName.ForeColor = Theme.Text;

            WriteChangelog(txtChangelog);
            ActiveControl = btnClose;
        }

        private void WriteChangelog(RichTextBox box)
        {
            var culture = Strings.Culture ?? CultureInfo.CurrentUICulture;

            foreach (var entry in ChangelogService.Load(culture))
            {
                if (box.TextLength > 0)
                    box.AppendText("\n");

                box.SelectionBullet = false;
                box.SelectionFont = _versionFont;
                box.SelectionColor = Theme.Favorite;
                box.AppendText($"v{entry.Version}");
                box.SelectionFont = box.Font;
                box.SelectionColor = Theme.MutedText;
                box.AppendText($"   {entry.Date.ToString("d", culture)}\n");

                box.SelectionColor = Theme.Text;
                box.SelectionBullet = true;
                foreach (var change in entry.Changes)
                    box.AppendText(change + "\n");
                box.SelectionBullet = false;
            }

            box.Select(0, 0);
        }

        private void OpenRepository()
        {
            try
            {
                Process.Start(new ProcessStartInfo(RepositoryUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(Strings.CantOpenWebPage, ex.Message), Strings.ErrorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                _titleFont.Dispose();
                _versionFont.Dispose();
                _logo?.Dispose();
            }
        }
    }
}
