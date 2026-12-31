using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;
using NeuroTowersOfBabble.Core.Text;
using SticksAndStones.Data;
using SticksAndStones.Game;
using SticksAndStones.Map;
using SticksAndStones.Meta;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game.Readers;

/// <summary>Reads the held word on the cursor and the spots it can go.</summary>
internal sealed class PlacementReader
{
    private const int FootSize = 2;

    private readonly Instances _i;
    private readonly BuildPhaseReader _build;
    private readonly Func<UnitDef, List<string>> _unplacedCard =
        Refl.Delegate<Func<UnitDef, List<string>>>(typeof(GameController), "UnplacedCard");

    public PlacementReader(Instances i, BuildPhaseReader build)
    {
        _i = i;
        _build = build;
    }

    /// <summary>Anchor for each placement option id from the last read; used to execute a place.</summary>
    public Dictionary<string, Vector2Int> Anchors { get; } = new();

    public PlacementSnapshot Read()
    {
        var gc = _i.RequireGc();
        var grid = MapGrid.Active ?? throw new InvalidOperationException("MapGrid.Active is null");
        var def = Pending(gc) ?? throw new InvalidOperationException("Nothing is on the cursor");
        var map = _build.ReadMap(gc, grid);
        var stats = string.Join("\n", StatsText.Clean(_unplacedCard(def).Select(RichText.Strip), dropHeader: false));

        Anchors.Clear();
        if (!def.IsStructure)
        {
            var targets = _build.Buildings
                .Where(kv => kv.Value != null && !kv.Value.IsCivilian && kv.Value.CanAttach(def))
                .Select(kv => kv.Key)
                .OrderBy(id => int.Parse(id.Substring(1)))
                .ToList();
            return new PlacementSnapshot(def.word.ToUpperInvariant(), WordKind.Modifier, stats, map, [], targets);
        }

        var blocked = WholePlacementFail(def);
        if (blocked != null)
            return new PlacementSnapshot(def.word.ToUpperInvariant(), WordKind.Building, stats, map, [], []) { BlockedReason = blocked };

        bool CanPlace(Cell c) => _build.CanPlace(gc, def, new Vector2Int(c.X, c.Y));
        var sectors = _build.SectorAnchors(grid, a => _build.CanPlace(gc, def, a))
            .Select(s => new PlacementCandidate(s.Id, ToCell(s.Anchor), $"Sector {s.Id}"))
            .ToList();
        var ctx = new GridContext(
            char.ToUpperInvariant(def.word[0]),
            new GridBounds(0, 0, grid.cols - FootSize, grid.rows - FootSize),
            TobWords.IsMetaWord,
            Relics.Has(Relics.Mirrored),
            c => _build.SectorOf(grid, new Vector2Int(c.X, c.Y)));
        var plan = PlacementPlanner.Plan(map.Buildings.Select(b => b.Building).ToList(), NodeCandidates(gc, grid, def), sectors, CanPlace, ctx);
        foreach (var o in plan.Options) Anchors[o.Id] = new Vector2Int(o.Anchor.X, o.Anchor.Y);
        return new PlacementSnapshot(def.word.ToUpperInvariant(), WordKind.Building, stats, map, plan.Options, []) { Groups = plan.Groups };
    }

    public bool CanPlaceHeldAt(Cell anchor)
    {
        var gc = _i.Gc;
        var def = gc != null ? Pending(gc) : null;
        return def != null && def.IsStructure && _build.CanPlace(gc!, def, new Vector2Int(anchor.X, anchor.Y));
    }

    /// <summary>The checks TryPlaceStructure makes before looking at the spot, with its messages; null when none fails.</summary>
    private static string? WholePlacementFail(UnitDef def)
    {
        if (Refl.StaticProp<int>(typeof(GameController), "StructureCount") >= Refl.StaticProp<int>(typeof(GameController), "BuildLimit"))
            return "You have reached your building limit";
        if (def.kind != "TOWER") return null;

        var mods = LevelMods.Active;
        var mine = Building.All.Where(b => b != null && !b.IsCivilian && b.Base != null).ToList();
        var c = char.ToUpperInvariant(def.word[0]);
        if (mods.UniqueTowerFirstLetter && mine.Any(b => b.Base.kind == "TOWER" && char.ToUpperInvariant(b.Base.word[0]) == c))
            return $"You already have a tower starting with {c}";
        if (mods.UniqueTowerWordLength && !def.isStarter
            && mine.Any(b => b.Base.kind == "TOWER" && !b.Base.isStarter && b.Base.word.Length == def.word.Length))
            return $"You already have a {def.word.Length}-letter tower";
        if (mods.TowersCappedByHarvesters
            && mine.Count(b => b.Base.kind == "TOWER") + 1 > mine.Count(b => b.Base.kind == "HARVESTER"))
            return "You cannot have more towers than harvesters this level";
        return null;
    }

    /// <summary>For a harvester: the valid anchor nearest each free node it can gather, within its range.</summary>
    private List<PlacementCandidate> NodeCandidates(GameController gc, MapGrid grid, UnitDef def)
    {
        var result = new List<PlacementCandidate>();
        var types = def.harvestResources;
        if (def.kind != "HARVESTER" || types == null || types.Length == 0) return result;

        // The game's harvest loop clamps range to at least 1 world unit.
        var range = Mathf.Max(1f, Building.WorldRange(Building.PreviewRangeStat(def)));
        var radius = Mathf.CeilToInt(range / grid.cellSize) + FootSize;
        foreach (var node in ResourceNode.All.Where(n => n != null && n.amount > 0 && n.minedBy == null && types.Contains(n.resourceType)))
        {
            var id = _build.NodeId(node);
            if (id == null) continue;
            var at = node.transform.position;
            var center = new Vector2(node.anchor.x, node.anchor.y);
            var anchor = BuildPhaseReader.NearestValid(center,
                node.anchor.x - radius, node.anchor.x + radius, node.anchor.y - radius, node.anchor.y + radius,
                a => (grid.FootprintCenter(a, FootSize) - at).sqrMagnitude <= range * range && _build.CanPlace(gc, def, a));
            if (anchor == null) continue;
            result.Add(new PlacementCandidate($"beside-{id}", ToCell(anchor.Value), $"beside {id} ({node.resourceType}, {node.amount} left)"));
        }
        return result;
    }

    private static Cell ToCell(Vector2Int v) => new(v.x, v.y);

    private static UnitDef? Pending(GameController gc) => Refl.Get<UnitDef?>(gc, "_pending");
}
