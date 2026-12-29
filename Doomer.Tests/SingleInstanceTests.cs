using Doomer.Services;

namespace Doomer.Tests
{
    public class SingleInstanceTests
    {
        private readonly string _name = "Doomer tests " + Guid.NewGuid().ToString("N");

        [Fact]
        public void TryStart_ReturnsNull_WhileAnotherCopyRuns()
        {
            using (var first = SingleInstance.TryStart(_name))
            {
                Assert.NotNull(first);
                Assert.Null(SingleInstance.TryStart(_name));
            }

            using var afterClosing = SingleInstance.TryStart(_name);
            Assert.NotNull(afterClosing);
        }

        [Fact]
        public void TryStart_AsksTheRunningCopyToShowItself_EveryTime()
        {
            using var first = SingleInstance.TryStart(_name)!;
            using var shown = new SemaphoreSlim(0);

            // Asked before the first copy is ready to show itself.
            SingleInstance.TryStart(_name);
            first.OnShowRequested(() => shown.Release());
            Assert.True(shown.Wait(TimeSpan.FromSeconds(10)));

            SingleInstance.TryStart(_name);
            Assert.True(shown.Wait(TimeSpan.FromSeconds(10)));
        }
    }
}
