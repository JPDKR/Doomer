using System.Globalization;

namespace Doomer.Services
{
    public static class NameSearch
    {
        // Whether a name has the text in it, whatever its case and accents: "musica" finds "Música".
        public static bool Matches(string name, string text) =>
            CultureInfo.InvariantCulture.CompareInfo.IndexOf(name, text, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
