using Doomer.Resources;
using Doomer.Services;

namespace Doomer.UI
{
    // Logs the errors nothing else handled and tells the user, instead of Windows Forms' own dialog or closing
    // without a word.
    internal sealed class UnexpectedErrors
    {
        private readonly ErrorLog _log;

        // Whether the message is open. An error that repeats meanwhile (e.g. while painting) is only logged, so
        // messages don't pile up.
        private bool _showing;

        private UnexpectedErrors(ErrorLog log) => _log = log;

        // Has to be called before any window is created.
        public static void Handle(ErrorLog log)
        {
            var errors = new UnexpectedErrors(log);

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => errors.OnWindowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => errors.OnFatalError(e.ExceptionObject);

            // From a background task nobody waited for. Nothing the user did failed, so it's only logged.
            TaskScheduler.UnobservedTaskException += (_, e) => errors.Log(e.Exception);
        }

        // In the window's own thread, async event handlers included. The app can go on, but the user may prefer to
        // close it, e.g. if the error keeps coming back.
        private void OnWindowError(Exception error)
        {
            var logged = Log(error);

            if (_showing)
                return;

            _showing = true;

            try
            {
                if (MessageBox.Show(Describe(Strings.UnexpectedError, error, logged), Strings.ErrorTitle,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.No)
                    Application.Exit();
            }
            finally
            {
                _showing = false;
            }
        }

        // Anywhere else, .NET closes the app as soon as this returns.
        private void OnFatalError(object thrown)
        {
            var error = thrown as Exception ?? new InvalidOperationException(thrown.ToString());
            var logged = Log(error);
            MessageBox.Show(Describe(Strings.FatalError, error, logged), Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private bool Log(Exception error) => _log.TryWrite(error, UpdateService.CurrentVersion, DateTime.Now);

        private string Describe(string message, Exception error, bool logged) =>
            string.Format(message, error.Message,
                string.Format(logged ? Strings.ErrorLogged : Strings.ErrorNotLogged, _log.FilePath));
    }
}
