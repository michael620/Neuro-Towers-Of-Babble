using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Placement;

/// <summary>Draws each building group as a small text grid of slots, one slot per 2×2 footprint.</summary>
public static class GridPlanner
{
    public const int Margin = 2;

    public static IReadOnlyList<GroupGrid> Build(IReadOnlyList<PlacedBuilding> buildings, Func<Cell, bool> canPlace, GridContext ctx)
        => BuildingGroups.Find(buildings).Select((g, n) => BuildGroup(g, n + 1, canPlace, ctx)).ToList();

    private static GroupGrid BuildGroup(IReadOnlyList<PlacedBuilding> group, int n, Func<Cell, bool> canPlace, GridContext ctx)
    {
        const int s = PlacementPlanner.Stride;
        var origin = group[0].Anchor;
        IReadOnlyDictionary<(int I, int J), char> letters = group.ToDictionary(
            b => (I: (b.Anchor.X - origin.X) / s, J: (b.Anchor.Y - origin.Y) / s),
            b => char.ToUpperInvariant(b.Word[0]));
        Cell AnchorOf(int i, int j) => new(origin.X + s * i, origin.Y + s * j);

        int minI = letters.Keys.Min(k => k.I), maxI = letters.Keys.Max(k => k.I);
        int minJ = letters.Keys.Min(k => k.J), maxJ = letters.Keys.Max(k => k.J);
        int loI = minI - Margin, hiI = maxI + Margin, loJ = minJ - Margin, hiJ = maxJ + Margin;
        while (AnchorOf(loI, 0).X < ctx.Bounds.MinX) loI++;
        while (AnchorOf(hiI, 0).X > ctx.Bounds.MaxX) hiI--;
        while (AnchorOf(0, loJ).Y < ctx.Bounds.MinY) loJ++;
        while (AnchorOf(0, hiJ).Y > ctx.Bounds.MaxY) hiJ--;

        var id = $"g{n}";
        var cols = hiI - loI + 1;
        var w = cols.ToString().Length;
        var lines = new List<string> { "     " + string.Join(" ", Enumerable.Range(1, cols).Select(c => c.ToString().PadLeft(w))) };
        var slots = new List<PlacementOption>();
        var notes = new List<(SlotNote Note, int Rank)>();
        for (var j = hiJ; j >= loJ; j--)
        {
            var row = (char)('a' + (hiJ - j));
            var cells = new List<string>();
            for (var i = loI; i <= hiI; i++)
            {
                var anchor = AnchorOf(i, j);
                string cell;
                if (letters.TryGetValue((i, j), out var letter)) cell = letter.ToString();
                else if (canPlace(anchor))
                {
                    cell = ".";
                    var slotId = $"{id}-{row}{i - loI + 1}";
                    slots.Add(new PlacementOption(slotId, anchor, ""));
                    var near = NearestInLine(letters, i, j);
                    var text = near is 1 or 2 ? SlotReadings.Describe(letters, (i, j), ctx) : null;
                    if (text != null) notes.Add((new SlotNote(slotId, text), text.Contains(", spells ") ? 0 : near));
                }
                else cell = "#";
                cells.Add(cell.PadLeft(w));
            }
            lines.Add($"  {row}  " + string.Join(" ", cells));
        }

        var centre = new Cell(
            (group.Min(b => b.Anchor.X) + group.Max(b => b.Anchor.X)) / 2,
            (group.Min(b => b.Anchor.Y) + group.Max(b => b.Anchor.Y)) / 2);
        var edges = new List<string>();
        if (hiJ - maxJ < Margin) edges.Add("north");
        if (minJ - loJ < Margin) edges.Add("south");
        if (hiI - maxI < Margin) edges.Add("east");
        if (minI - loI < Margin) edges.Add("west");
        var header = $"### Group {n}, around {ctx.SectorOf(centre)}" + (edges.Count > 0 ? $" (map edge to the {JoinAnd(edges)})" : "");
        var key = "Key: " + string.Join(", ", group.Select(b => $"{char.ToUpperInvariant(b.Word[0])} = {b.Id} {b.Word}")) + ".";

        var ordered = notes.Select((n, k) => (n.Note, n.Rank, k)).OrderBy(n => n.Rank).ThenBy(n => n.k).Select(n => n.Note).ToList();
        return new GroupGrid(id, header, lines, key, ordered, slots);
    }

    /// <summary>Slot distance to the closest building in the same row or column, or 0 when there is none.</summary>
    private static int NearestInLine(IReadOnlyDictionary<(int I, int J), char> letters, int i, int j)
    {
        var distances = letters.Keys
            .Where(k => k.I == i || k.J == j)
            .Select(k => System.Math.Abs(k.I - i) + System.Math.Abs(k.J - j))
            .ToList();
        return distances.Count == 0 ? 0 : distances.Min();
    }

    private static string JoinAnd(IReadOnlyList<string> items)
        => items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1];
}
