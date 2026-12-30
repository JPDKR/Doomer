using Doomer.Services;

namespace Doomer.Tests
{
    public class PlayTimerTests
    {
        [Fact]
        public void Elapsed_CountsFromWhenItWasCreated()
        {
            var now = TimeSpan.FromHours(5);
            var timer = new PlayTimer(() => now);

            now += TimeSpan.FromMinutes(90);

            Assert.Equal(TimeSpan.FromMinutes(90), timer.Elapsed);
        }

        [Fact]
        public async Task GetAwakeTime_AdvancesWithTheClock()
        {
            var timer = new PlayTimer();

            await Task.Delay(300);

            Assert.InRange(timer.Elapsed, TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(30));
        }
    }
}
