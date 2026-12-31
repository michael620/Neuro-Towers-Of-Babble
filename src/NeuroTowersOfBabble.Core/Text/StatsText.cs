using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroTowersOfBabble.Core.Text;

/// <summary>Strips the game's stat panel down to what matters for play: no rules, no dictionary definition.</summary>
public static class StatsText
{
    public static IReadOnlyList<string> Clean(IEnumerable<string> lines, bool dropHeader)
    {
        var kept = lines
            .Select(l => l.Trim().TrimStart('\u25CF').TrimStart())
            .Where(l => l.Length > 0 && l != "==hr==")
            .TakeWhile(l => !l.Equals("DEFINITION", StringComparison.OrdinalIgnoreCase));
        return (dropHeader ? kept.Skip(1) : kept).ToList();
    }
}
