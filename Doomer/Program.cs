using Doomer.Resources;
using Doomer.Services;
using Doomer.UI;

namespace Doomer
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // Not from AppConfiguration, which loads the settings as soon as it's used and could be what fails.
            UnexpectedErrors.Handle(new ErrorLog(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Doomer", "errors.log")));

            SingleInstance? instance = null;

            // The running copy can be one this one has no access to (e.g. opened as administrator). It can't be asked
            // to show itself, so this one opens anyway rather than doing nothing.
            try
            {
                // This copy was just started by the user, so it's the one Windows lets hand over the front.
                ForegroundWindow.AllowAnyProcess();
                instance = SingleInstance.TryStart("Doomer-2F6E7B3A-8C1D-4F2A-9E4B-5A1C8D6E9F02");

                if (instance is null)
                    return;
            }
            catch (UnauthorizedAccessException)
            {
            }

            using var _ = instance;
            Localization.Apply(Options.AppConfiguration.Interface.Language);

            if (Options.AppConfiguration.LoadError is { } error)
                MessageBox.Show(string.Format(Strings.SettingsLoadError, Options.AppConfiguration.FilePath, error),
                    Strings.ErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            Application.Run(new Forms.Doomer(instance));
        }
    }
}