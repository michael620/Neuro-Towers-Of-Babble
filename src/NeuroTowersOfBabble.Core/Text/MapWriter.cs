using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Placement;

namespace NeuroTowersOfBabble.Core.Text;

public static class MapWriter
{
    public static string Write(MapView m)
    {
        var lines = new List<string>
        {
            "## Map",
            "Columns A–F west→east, rows 1–4 north→south.",
            "Enemy spawns: " + (m.SpawnSectors.Count == 0 ? "none" : string.Join(", ", m.SpawnSectors)) + ".",
            "### Resource nodes",
        };
        AddOrNone(lines, m.Nodes.Select(n =>
            $"- {n.Id}: {n.Sector}, {n.AmountLeft} left"));

        lines.Add("### Buildings");
        AddOrNone(lines, m.Buildings.Select(Building));

        lines.Add("### Lines" + (m.Mirrored ? " (mirrored relic: lines also read in reverse)" : ""));
        AddOrNone(lines, LineFinder.Find(m.Buildings.Select(b => b.Building).ToList()).Select(l => Line(l, m.MetaWords)));
        return string.Join("\n", lines);
    }

    private static string Building(BuildingDetail d)
    {
        var b = d.Building;
        var parts = new List<string> { $"- {b.Id} {b.Word} ({b.Kind}) at {b.Sector}" };
        var stats = d.StatsText.Trim().TrimEnd('.');
        if (stats.Length > 0) parts.Add(stats);
        var unlisted = d.Modifiers.Where(m => stats.IndexOf(m, StringComparison.OrdinalIgnoreCase) < 0).ToList();
        if (unlisted.Count > 0) parts.Add("Mods: " + string.Join(", ", unlisted));
        return string.Join(". ", parts);
    }

    private static string Line(BuildLine l, IReadOnlyList<MetaWordView> metaWords)
    {
        var active = metaWords.FirstOrDefault(w => Runs(l).Any(run => run.Count == w.MemberIds.Count && !w.MemberIds.Except(run).Any()));
        return $"- {(l.Vertical ? "Column" : "Row")}: {string.Join(" ", l.Letters.ToCharArray())} "
            + $"({string.Join(" ", l.MemberIds.Select(id => id ?? "gap"))})"
            + (active != null ? $", meta-word {active.Word} active" : "");
    }

    /// <summary>The whole line's buildings, plus each gapless run within it: a meta-word can be any one of them.</summary>
    private static IEnumerable<List<string>> Runs(BuildLine l)
    {
        yield return l.MemberIds.Where(id => id != null).Select(id => id!).ToList();
        var run = new List<string>();
        foreach (var id in l.MemberIds)
        {
            if (id != null)
            {
                run.Add(id);
                continue;
            }
            yield return run;
            run = [];
        }
        yield return run;
    }

    private static void AddOrNone(List<string> lines, IEnumerable<string> items)
    {
        var count = lines.Count;
        lines.AddRange(items);
        if (lines.Count == count) lines.Add("none");
    }
}
