using Doomer.Services;

namespace Doomer.Tests
{
    public class RandomPickTests
    {
        [Fact]
        public void Next_ReturnsNull_WithoutNames() => Assert.Null(RandomPick.Next([], null, new Random(1)));

        [Fact]
        public void Next_RepeatsTheOnlyOne() => Assert.Equal("Sigil", RandomPick.Next(["Sigil"], "Sigil", new Random(1)));

        [Fact]
        public void Next_NeverRepeatsTheLastOneAndReachesTheRest()
        {
            var random = new Random(1);
            var picked = Enumerable.Range(0, 200).Select(_ => RandomPick.Next(["Sigil", "Sunlust", "Eviternity"], "sigil", random)).ToHashSet();

            Assert.Equal(["Eviternity", "Sunlust"], picked.Order());
        }
    }
}
