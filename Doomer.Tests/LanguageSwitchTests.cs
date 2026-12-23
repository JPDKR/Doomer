using Doomer.Resources;
using Doomer.Services;

namespace Doomer.Tests
{
    // The language is the same for the whole app, so this can't run along with tests that check messages.
    [CollectionDefinition(nameof(LanguageSwitchTests), DisableParallelization = true)]
    [Collection(nameof(LanguageSwitchTests))]
    public class LanguageSwitchTests : IDisposable
    {
        // Back to the system's language, which the other tests use.
        public void Dispose() => Localization.Apply(null);

        // Settings applies the language from an async event handler, whose changes to the current culture are
        // undone once it returns.
        [Fact]
        public async Task Apply_InsideAnAsyncMethod_KeepsTheLanguageAfterItReturns()
        {
            // Applied here first, like Program does, so this method has a culture of its own to go back to.
            Localization.Apply("en");
            var english = InvalidNameMessage();

            await ApplyAsync("es");
            var spanish = InvalidNameMessage();

            await ApplyAsync("en");

            Assert.NotEqual(english, spanish);
            Assert.Equal(english, InvalidNameMessage());
        }

        private static async Task ApplyAsync(string language)
        {
            Localization.Apply(language);
            await Task.Yield();
        }

        // Any text the app takes from its resources.
        private static string InvalidNameMessage()
        {
            Assert.False(BatchFileService.IsValidFileName("a?b", out var error));
            return error!;
        }
    }
}
