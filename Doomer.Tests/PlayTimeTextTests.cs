using Doomer.Services;
using System.Resources;

namespace Doomer.Tests
{
    public class PlayTimeTextTests
    {
        // The app's texts are internal, so they're read the way LocalizationTests does.
        private static readonly ResourceManager Resources = new("Doomer.Resources.Strings", typeof(PlayTimeText).Assembly);

        [Theory]
        [InlineData(59, "PlayTimeUnderAMinute", 0, 0)]
        [InlineData(60, "PlayTimeMinutes", 1, 0)]
        [InlineData(3599, "PlayTimeMinutes", 59, 0)]
        [InlineData(3600, "PlayTimeHours", 1, 0)]
        [InlineData(30 * 3600 + 5 * 60 + 59, "PlayTimeHours", 30, 5)]
        public void Format_ShowsHoursAndMinutes(int seconds, string text, int first, int second) =>
            Assert.Equal(string.Format(Resources.GetString(text)!, first, second), PlayTimeText.Format(TimeSpan.FromSeconds(seconds)));
    }
}
