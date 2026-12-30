using Doomer.Services;

namespace Doomer.Forms
{
    // Opens the window where it was closed.
    public partial class Doomer
    {
        protected override void OnLoad(EventArgs e)
        {
            // On a screen that isn't there anymore, it opens centered like the first time.
            if (_library.Window is { } window && window.IsReachable(Screen.AllScreens.Select(s => s.WorkingArea)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = new Rectangle(window.X, window.Y, window.Width, window.Height);

                if (window.Maximized)
                    WindowState = FormWindowState.Maximized;
            }

            base.OnLoad(e);
        }

        private void SaveWindowPlacement()
        {
            // Nothing the user did, so it's no reason to write over a library that couldn't be read.
            if (_library.LoadError is not null)
                return;

            var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            var maximized = (_minimizedForGame ? _stateBeforeGame : WindowState) == FormWindowState.Maximized;

            // Not worth interrupting the user, who's closing the app, if it can't be saved.
            try
            {
                _library.SetWindow(new(bounds.X, bounds.Y, bounds.Width, bounds.Height, maximized));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
