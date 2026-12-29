using Doomer.Services;

namespace Doomer.Tests
{
    public class NameSearchTests
    {
        [Theory]
        [InlineData("Música", "musica", true)]
        [InlineData("Musica", "MÚSI", true)]
        [InlineData("Año Cero", "ano", true)]
        [InlineData("D.O.O.M", "o.o", true)]
        [InlineData("Sigil (2)", "(2)", true)]
        [InlineData("Back-to-Saturn X", "-to-", true)]
        [InlineData("Sigil", "", true)]
        [InlineData("Sigil", "sigils", false)]
        [InlineData("Sigil", "-", false)]
        [InlineData("Ancient Aliens", "ancientaliens", false)]
        public void Matches_IgnoresCaseAndAccents(string name, string text, bool expected) =>
            Assert.Equal(expected, NameSearch.Matches(name, text));
    }
}
