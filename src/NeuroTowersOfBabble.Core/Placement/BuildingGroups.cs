using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Placement;

/// <summary>Buildings on the same 2-cell lattice form one group while the groups' bounding boxes are within 4 slots of each other on both axes.</summary>
public static class BuildingGroups
{
    public const int MergeDistance = 4;

    public static IReadOnlyList<IReadOnlyList<PlacedBuilding>> Find(IReadOnlyList<PlacedBuilding> buildings)
    {
        var groups = buildings
            .OrderBy(b => IdNumber(b.Id)).ThenBy(b => b.Id, StringComparer.Ordinal)
            .Select(b => new List<PlacedBuilding> { b })
            .ToList();

        // Merging on the groups' bounding boxes, not just building pairs, keeps any two grids
        // (each the box plus its margin) from covering the same slot.
        for (var merged = true; merged;)
        {
            merged = false;
            for (var a = 0; a < groups.Count && !merged; a++)
                for (var b = a + 1; b < groups.Count && !merged; b++)
                {
                    if (!Linked(groups[a], groups[b])) continue;
                    groups[a].AddRange(groups[b]);
                    groups.RemoveAt(b);
                    merged = true;
                }
        }

        return groups
            .Select(g => (IReadOnlyList<PlacedBuilding>)g.OrderBy(x => IdNumber(x.Id)).ThenBy(x => x.Id, StringComparer.Ordinal).ToList())
            .OrderBy(g => IdNumber(g[0].Id)).ThenBy(g => g[0].Id, StringComparer.Ordinal)
            .ToList();
    }

    public static int IdNumber(string id)
    {
        var digits = new string(id.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var n) ? n : int.MaxValue;
    }

    private static bool Linked(List<PlacedBuilding> a, List<PlacedBuilding> b)
    {
        const int s = PlacementPlanner.Stride;
        int dx = b[0].Anchor.X - a[0].Anchor.X, dy = b[0].Anchor.Y - a[0].Anchor.Y;
        if (dx % s != 0 || dy % s != 0) return false;
        return Gap(a.Select(x => x.Anchor.X), b.Select(x => x.Anchor.X)) <= MergeDistance * s
            && Gap(a.Select(x => x.Anchor.Y), b.Select(x => x.Anchor.Y)) <= MergeDistance * s;
    }

    private static int Gap(IEnumerable<int> a, IEnumerable<int> b)
    {
        int aMin = a.Min(), aMax = a.Max(), bMin = b.Min(), bMax = b.Max();
        return Math.Max(0, Math.Max(bMin - aMax, aMin - bMax));
    }
}
