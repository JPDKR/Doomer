namespace Doomer.Services
{
    public static class RandomPick
    {
        // One of the names, other than the last one picked unless it's the only one. Null when there are none.
        public static string? Next(IReadOnlyList<string> names, string? last, Random random)
        {
            var others = names.Where(n => !string.Equals(n, last, StringComparison.OrdinalIgnoreCase)).ToList();
            var from = others.Count > 0 ? others : names;
            return from.Count > 0 ? from[random.Next(from.Count)] : null;
        }
    }
}
