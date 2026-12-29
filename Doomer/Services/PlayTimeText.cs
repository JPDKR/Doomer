using Doomer.Resources;

namespace Doomer.Services
{
    public static class PlayTimeText
    {
        // "12 h 5 min", "5 min" or "less than a minute". Days are left as hours, the way games usually show it.
        public static string Format(TimeSpan time) =>
            time.TotalHours >= 1 ? string.Format(Strings.PlayTimeHours, (long)time.TotalHours, time.Minutes)
            : time.TotalMinutes >= 1 ? string.Format(Strings.PlayTimeMinutes, time.Minutes)
            : Strings.PlayTimeUnderAMinute;
    }
}
