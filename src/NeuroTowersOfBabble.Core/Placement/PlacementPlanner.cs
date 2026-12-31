using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Placement;

public static class PlacementPlanner
{
    /// <summary>Buildings are 2×2, so the next touching slot is two cells away.</summary>
    public const int Stride = 2;

    public static PlacementPlan Plan(
        IReadOnlyList<PlacedBuilding> buildings,
        IReadOnlyList<PlacementCandidate> nodeCandidates,
        IReadOnlyList<PlacementCandidate> sectorCandidates,
        Func<Cell, bool> canPlace,
        GridContext ctx)
    {
        var groups = GridPlanner.Build(buildings, canPlace, ctx);
        var options = groups.SelectMany(g => g.Slots).ToList();
        var taken = new HashSet<Cell>(options.Select(o => o.Anchor));
        // A beside-node id is kept even on a grid slot: its absence would say the harvester can't reach that node.
        var nodeAnchors = new HashSet<Cell>();
        foreach (var c in nodeCandidates)
            if (nodeAnchors.Add(c.Anchor) && canPlace(c.Anchor))
                options.Add(new PlacementOption(c.Id, c.Anchor, c.Label));
        taken.UnionWith(nodeAnchors);
        foreach (var c in sectorCandidates)
            if (!taken.Contains(c.Anchor) && canPlace(c.Anchor))
            {
                taken.Add(c.Anchor);
                options.Add(new PlacementOption(c.Id, c.Anchor, c.Label));
            }
        return new PlacementPlan(groups, options);
    }
}
