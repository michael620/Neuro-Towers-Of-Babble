using System.Collections.Generic;
using System.Globalization;

namespace NeuroTowersOfBabble.Core.Words;

public static class WordCheck
{
    public static string Normalize(string raw) => raw.Trim().ToUpper(CultureInfo.InvariantCulture);

    /// <summary>The game's typing ignores non-letters and treats a space as submit, so only A–Z can be typed.</summary>
    public static string? UntypeableError(string normalizedWord)
    {
        foreach (var c in normalizedWord)
            if (c < 'A' || c > 'Z') return $"'{normalizedWord}' can't be typed: use letters A to Z only.";
        return null;
    }

    public static IReadOnlyList<char> Missing(string normalizedWord, IReadOnlyList<char> rack)
    {
        var available = new Dictionary<char, int>();
        foreach (var c in rack)
        {
            var u = char.ToUpperInvariant(c);
            available[u] = available.TryGetValue(u, out var n) ? n + 1 : 1;
        }

        var missing = new List<char>();
        foreach (var c in normalizedWord)
        {
            if (available.TryGetValue(c, out var n) && n > 0)
                available[c] = n - 1;
            else
                missing.Add(c);
        }
        return missing;
    }
}
