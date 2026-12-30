using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Doomer.Services
{
    // Measures how long a game has been open. Unlike Stopwatch, it leaves out the time the computer was asleep.
    public sealed class PlayTimer
    {
        private readonly Func<TimeSpan> _clock;
        private readonly TimeSpan _start;

        public PlayTimer() : this(GetAwakeTime) { }

        public PlayTimer(Func<TimeSpan> clock)
        {
            _clock = clock;
            _start = clock();
        }

        public TimeSpan Elapsed => _clock() - _start;

        // How long Windows has been running since it started, without the time asleep or hibernating.
        public static TimeSpan GetAwakeTime() =>
            QueryUnbiasedInterruptTime(out var ticks) ? TimeSpan.FromTicks((long)ticks) : throw new Win32Exception();

        // In units of 100 ns, the same as a TimeSpan's ticks.
        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryUnbiasedInterruptTime(out ulong time);
    }
}
