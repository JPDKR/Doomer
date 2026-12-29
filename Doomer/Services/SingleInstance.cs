namespace Doomer.Services
{
    // Keeps a second copy of the app from running: each one holds the library in memory and saves it whole, so two
    // would erase each other's changes. The second one asks the first to show its window instead.
    public sealed class SingleInstance : IDisposable
    {
        private readonly EventWaitHandle _shown;
        private RegisteredWaitHandle? _wait;

        private SingleInstance(EventWaitHandle shown) => _shown = shown;

        // Null when another copy with that name is already running, after asking it to show itself. The request isn't
        // lost if that copy is still starting: it gets it as soon as it calls OnShowRequested.
        public static SingleInstance? TryStart(string name)
        {
            // Local: one copy per Windows session, since each user has their own library.
            var shown = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\" + name, out var first);

            if (first)
                return new SingleInstance(shown);

            using (shown)
                shown.Set();

            return null;
        }

        // Called from a thread pool thread every time another copy is started.
        public void OnShowRequested(Action show) =>
            _wait = ThreadPool.RegisterWaitForSingleObject(_shown, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);

        public void Dispose()
        {
            _wait?.Unregister(null);
            _shown.Dispose();
        }
    }
}
