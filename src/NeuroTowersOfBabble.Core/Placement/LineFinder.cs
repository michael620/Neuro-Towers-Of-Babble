using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Placement;

/// <summary>Finds rows (read west→east) and columns (read north→south) of touching buildings, allowing one one-slot gap per line.</summary>
public static class LineFinder
{
    private const int Step = PlacementPlanner.Stride;

    public static IReadOnlyList<BuildLine> Find(IReadOnlyList<PlacedBuilding> buildings)
    {
        var lines = new List<BuildLine>();
        foreach (var row in buildings.GroupBy(b => b.Anchor.Y).OrderByDescending(g => g.Key))
            lines.AddRange(InOneLine(row.OrderBy(b => b.Anchor.X).Select(b => (b.Anchor.X, b)).ToList(), vertical: false));
        foreach (var column in buildings.GroupBy(b => b.Anchor.X).OrderBy(g => g.Key))
            lines.AddRange(InOneLine(column.OrderByDescending(b => b.Anchor.Y).Select(b => (-b.Anchor.Y, b)).ToList(), vertical: true));
        return lines;
    }

    /// <param name="ordered">Buildings sharing a row or column, with their position along reading order, ascending.</param>
    private static IEnumerable<BuildLine> InOneLine(List<(int Pos, PlacedBuilding B)> ordered, bool vertical)
    {
        var segments = new List<List<(int Pos, PlacedBuilding B)>>();
        foreach (var item in ordered)
        {
            if (segments.Count > 0 && item.Pos == LastPos(segments[segments.Count - 1]) + Step)
                segments[segments.Count - 1].Add(item);
            else
                segments.Add([item]);
        }

        var joined = new bool[segments.Count];
        for (var i = 0; i < segments.Count; i++)
        {
            var gapAfter = i + 1 < segments.Count && segments[i + 1][0].Pos == LastPos(segments[i]) + 2 * Step;
            if (gapAfter)
            {
                joined[i] = joined[i + 1] = true;
                yield return Make(vertical, segments[i].Select(x => (PlacedBuilding?)x.B).Append(null).Concat(segments[i + 1].Select(x => x.B)));
            }
            else if (!joined[i] && segments[i].Count >= 2)
            {
                yield return Make(vertical, segments[i].Select(x => x.B));
            }
        }
    }

    private static int LastPos(List<(int Pos, PlacedBuilding B)> segment) => segment[segment.Count - 1].Pos;

    private static BuildLine Make(bool vertical, IEnumerable<PlacedBuilding?> members)
    {
        var list = members.ToList();
        return new BuildLine(vertical,
            list.Select(b => b?.Id).ToList(),
            new string(list.Select(b => b == null ? '_' : char.ToUpperInvariant(b.Word[0])).ToArray()));
    }
}
