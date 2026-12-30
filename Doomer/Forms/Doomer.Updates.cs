using Doomer.Options;
using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;
using System.Globalization;

namespace Doomer.Forms
{
    // Offers new versions, on startup and from the version in the status bar.
    public partial class Doomer
    {
        // A newer version the user didn't install when asked; the status bar's version offers it until then.
        private UpdateInfo? _pendingUpdate;
        private bool _installingUpdate;
        private bool _checkingForUpdate;

        // Whether the user was already asked about an update, so the check on startup doesn't ask again.
        private bool _askedToUpdate;

        private static CultureInfo Culture => Strings.Culture ?? CultureInfo.CurrentUICulture;

        // Whether the user is in the middle of something an update shouldn't interrupt: a game or a dialog.
        private bool IsBusy => _runningBatches.Count > 0 || !ForegroundWindow.HasNoDialog(this);

        private async Task WaitWhileBusyAsync()
        {
            while (!IsDisposed && IsBusy)
                await Task.Delay(500);
        }

        private async Task CheckForUpdateAsync()
        {
            if ((await UpdateService.CheckForUpdateAsync(Culture)).Update is not { } update)
                return;

            // Whatever the answer, the version in the status bar offers the update until it's installed.
            // Skipping a version only stops the dialog from asking again.
            ShowPendingUpdate(update);

            if (UpdateService.IsSkipped(update, UpdateService.GetSkippedVersion(AppConfiguration.SkippedUpdateFilePath)))
                return;

            // The answer from GitHub can take a while, and a game or a dialog may have been opened by then.
            await WaitWhileBusyAsync();

            // Already answered, from the status bar or the Help menu.
            if (IsDisposed || _installingUpdate || _askedToUpdate)
                return;

            var answer = AskToUpdate(update, offerSkip: true);

            if (answer == UpdateAnswer.Skip)
            {
                // If it can't be saved, the worst case is being asked again on the next start.
                try
                {
                    UpdateService.SkipVersion(AppConfiguration.SkippedUpdateFilePath, update.Version);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            if (answer == UpdateAnswer.Update)
                await InstallUpdateAsync(update);
        }

        // Help > Check for updates. Unlike the check on startup, it says so when there's nothing new or GitHub can't be reached.
        private async void CheckForUpdatesToolStripMenuItem_Click(object? sender, EventArgs e)
        {
            if (_checkingForUpdate || _installingUpdate)
                return;

            _checkingForUpdate = true;
            lblStatus.Text = "  " + Strings.UpdateChecking;

            try
            {
                var check = await UpdateService.CheckForUpdateAsync(Culture);

                // Something may have been opened meanwhile.
                await WaitWhileBusyAsync();

                if (IsDisposed || _installingUpdate)
                    return;

                ApplyFilter();

                if (check.Update is { } update)
                {
                    ShowPendingUpdate(update);

                    if (AskToUpdate(update, offerSkip: false) == UpdateAnswer.Update)
                        await InstallUpdateAsync(update);
                }
                else
                {
                    MessageBox.Show(this, check.Reached ? string.Format(Strings.UpdateNone, UpdateService.CurrentVersion) : Strings.UpdateCheckFailed,
                        Strings.UpdateCheckTitle, MessageBoxButtons.OK, check.Reached ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
            }
            finally
            {
                _checkingForUpdate = false;
            }
        }

        // Past this many, the dialog wouldn't fit on a small screen.
        private const int MaxChangesShown = 10;

        private enum UpdateAnswer { Update, Later, Skip }

        private UpdateAnswer AskToUpdate(UpdateInfo update, bool offerSkip)
        {
            // MessageBox can't name its buttons, so this uses Windows' task dialog for the third choice.
            _askedToUpdate = true;
            var updateButton = new TaskDialogButton(Strings.UpdateNowButton);
            var skipButton = new TaskDialogButton(Strings.UpdateSkipButton);
            var page = new TaskDialogPage
            {
                Caption = Strings.UpdateAvailableTitle,
                Text = string.Format(Strings.UpdateAvailableMessage, update.Version, UpdateService.CurrentVersion),
                Icon = TaskDialogIcon.Information,
                Buttons = { updateButton, new TaskDialogButton(Strings.UpdateLaterButton) },
                DefaultButton = updateButton
            };

            if (offerSkip)
                page.Buttons.Add(skipButton);

            var changes = ChangelogService.Describe(update.Changelog, UpdateService.CurrentVersion, MaxChangesShown, Strings.UpdateMoreChanges);

            if (changes.Length > 0)
                page.Expander = new TaskDialogExpander(changes)
                {
                    Expanded = true,
                    CollapsedButtonText = Strings.UpdateShowChanges,
                    ExpandedButtonText = Strings.UpdateHideChanges
                };

            var answer = TaskDialog.ShowDialog(this, page);
            return answer == updateButton ? UpdateAnswer.Update
                : answer == skipButton ? UpdateAnswer.Skip
                : UpdateAnswer.Later;
        }

        private void ShowPendingUpdate(UpdateInfo update)
        {
            _pendingUpdate = update;
            lblVersion.Text = string.Format(Strings.UpdateIndicator, update.Version);
            lblVersion.ToolTipText = string.Format(Strings.UpdateIndicatorTooltip, update.Version, UpdateService.CurrentVersion) + " (Ctrl+U)";
            lblVersion.Tag = Theme.UpdateAvailable;
            statusStrip1.ShowItemToolTips = true;
        }

        private void lblVersion_Click(object? sender, EventArgs e) => OfferPendingUpdate();

        private async void OfferPendingUpdate()
        {
            if (_pendingUpdate is not { } update || _installingUpdate)
                return;

            if (AskToUpdate(update, offerSkip: false) == UpdateAnswer.Update)
                await InstallUpdateAsync(update);
        }

        // The hand shows the version can be clicked, but only while it offers an update.
        private void lblVersion_MouseEnter(object? sender, EventArgs e)
        {
            if (_pendingUpdate is not null)
                statusStrip1.Cursor = Cursors.Hand;
        }

        private void lblVersion_MouseLeave(object? sender, EventArgs e) => statusStrip1.Cursor = Cursors.Default;

        private async Task InstallUpdateAsync(UpdateInfo update)
        {
            if (_installingUpdate)
                return;

            _installingUpdate = true;
            var previousStatus = lblStatus.Text;
            var downloading = true;
            try
            {
                lblStatus.Text = "  " + string.Format(Strings.UpdateDownloading, update.Version);
                UseWaitCursor = true;

                var progress = new Progress<int>(percentage =>
                {
                    // The last ones arrive once the download is over, when the status says something else.
                    if (downloading)
                        lblStatus.Text = "  " + string.Format(Strings.UpdateDownloading, update.Version) + $" {percentage}%";
                });
                var installerPath = await UpdateService.DownloadInstallerAsync(update, progress);
                downloading = false;

                // Updating closes Doomer, which would lose what's typed in a form or stop counting a game's time.
                if (IsBusy)
                {
                    UseWaitCursor = false;
                    lblStatus.Text = "  " + string.Format(Strings.UpdateWaiting, update.Version);
                    await WaitWhileBusyAsync();
                }

                if (IsDisposed)
                    return;

                UpdateService.RunInstaller(installerPath);
                Close();
            }
            catch (Exception ex)
            {
                downloading = false;
                UseWaitCursor = false;
                lblStatus.Text = previousStatus;
                MessageBox.Show(string.Format(Strings.UpdateFailedMessage, ex.Message), Strings.UpdateFailedTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _installingUpdate = false;
            }
        }
    }
}
