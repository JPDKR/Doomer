using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Doomer.UI
{
    internal static class ForegroundWindow
    {
        // Whether the window in front belongs to another app that started at or after since: a game just launched,
        // rather than a window the user switched to or one of Doomer's own dialogs.
        public static bool IsFromProcessStartedSince(DateTime since)
        {
            var window = GetForegroundWindow();

            if (window == IntPtr.Zero)
                return false;

            GetWindowThreadProcessId(window, out var processId);

            if (processId == 0 || processId == Environment.ProcessId)
                return false;

            try
            {
                using var process = Process.GetProcessById((int)processId);
                return process.StartTime >= since;
            }
            // Gone already, or one Doomer isn't allowed to look at (e.g. running as administrator).
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                return false;
            }
        }

        // Lets another process bring its window to the front, which Windows only allows from the one in use.
        public static void AllowAnyProcess() => AllowSetForegroundWindow(ASFW_ANY);

        // Brings a window to the front, the size it was (maximized included) if it's minimized.
        public static void Show(Form form)
        {
            if (form.WindowState == FormWindowState.Minimized)
                ShowWindow(form.Handle, SW_RESTORE);

            // The dialog open over it, if any, is the one that can be used.
            SetForegroundWindow(GetLastActivePopup(form.Handle));
        }

        // Whether no dialog is open over a window. Windows disables the window under any of them (a form, a message, a
        // file picker), which Form.Enabled doesn't tell.
        public static bool HasNoDialog(Form form) => IsWindowEnabled(form.Handle);

        private const int ASFW_ANY = -1;
        private const int SW_RESTORE = 9;

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetLastActivePopup(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    }
}
