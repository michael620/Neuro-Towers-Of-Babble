using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Text;

/// <summary>Plain-text context for each screen. Only states what the snapshot (that is, the UI) holds.</summary>
public static class ContextWriter
{
    public const string DefaultLevelSelectHeader =
        "Choose your next level. Any building noun from the dictionary can be played as a level.";

    public static string BuildPhase(BuildPhaseSnapshot s)
    {
        var lines = new List<string>
        {
            $"## Level {s.LevelWord}",
            s.TotalWaves is int total ? $"Wave {s.Wave} of {total}" : $"Wave {s.Wave}",
            "Rack: " + string.Join(" ", s.Rack),
        };
        if (s.Typed.Length > 0)
        {
            lines.Add($"Typed (not submitted): {s.Typed}");
            lines.Add(s.Typed.Length < 3 ? "The game doesn't preview words under 3 letters."
                : s.TypedPreview != null
                ? "The game previews what it will make:\n" + s.TypedPreview
                : "The game shows no preview: it isn't a word the game knows.");
        }
        if (s.Inventory.Count > 0)
            lines.Add("Held words: " + string.Join(", ", s.Inventory));
        if (s.LevelRules.Count > 0)
        {
            lines.Add("Level rules:");
            lines.AddRange(s.LevelRules.Select(r => $"- {r}"));
        }
        lines.Add("Resources: " + string.Join(", ", s.Resources.Select(r => $"{r.Name} {r.Amount}")));
        lines.Add(MapWriter.Write(s.Map));

        lines.Add("## Upgrades");
        lines.AddRange(s.Upgrades.Count == 0
            ? ["none"]
            : s.Upgrades.Select(u => $"- {u.Id}: {u.Name}, {u.CostText}" + (u.Affordable ? "" : " (can't afford)")));
        return string.Join("\n", lines);
    }

    public static string Placement(PlacementSnapshot s)
    {
        var lines = new List<string> { $"## Holding {s.Word}", s.StatsText, "", MapWriter.Write(s.Map) };
        if (s.Kind == WordKind.Modifier)
        {
            lines.Add("## Attach targets");
            lines.AddRange(s.AttachTargets.Count == 0 ? ["none"] : s.AttachTargets.Select(t => $"- {t}"));
        }
        else
        {
            lines.Add("## Placement");
            if (s.BlockedReason != null) lines.Add("none: " + s.BlockedReason);
            else if (s.Options.Count == 0) lines.Add("none");
            else lines.AddRange(PlacementLines(s));
        }
        return string.Join("\n", lines);
    }

    private static readonly Regex SectorId = new("^[A-F][1-4]$");

    private static IEnumerable<string> PlacementLines(PlacementSnapshot s)
    {
        foreach (var g in s.Groups)
        {
            yield return g.Header;
            foreach (var l in g.Lines) yield return l;
            yield return g.Key;
            if (g.Notes.Count > 0)
            {
                yield return "Slots next to your buildings:";
                foreach (var n in g.Notes) yield return $"- {n.SlotId}: {n.Text}";
            }
            yield return "Any other \".\" in the grid works too.";
        }

        var slotIds = new HashSet<string>(s.Groups.SelectMany(g => g.Slots).Select(o => o.Id));
        var others = s.Options.Where(o => !slotIds.Contains(o.Id)).ToList();
        var sectors = others.Where(o => SectorId.IsMatch(o.Id)).Select(o => o.Id).ToList();
        var spots = others.Where(o => !SectorId.IsMatch(o.Id)).Select(o => $"- {o.Id}: {o.Label}").ToList();
        if (sectors.Count > 0) spots.Add("- Sectors: " + string.Join(", ", sectors));
        if (spots.Count == 0) yield break;
        yield return "### Other spots";
        foreach (var l in spots) yield return l;
    }

    public static string LevelSelect(LevelSelectSnapshot s)
    {
        var lines = new List<string> { s.PromptText ?? DefaultLevelSelectHeader };
        if (s.RankText != null)
            lines.Add($"Rank: {s.RankText}");
        if (s.Suggestions.Count > 0)
        {
            lines.Add("Suggested levels:");
            lines.AddRange(s.Suggestions.Select(o =>
                $"- {o.Word}: {o.DifficultyText}" + (o.Cleared ? " (cleared)" : "")));
        }
        return string.Join("\n", lines);
    }

    public static string Loadout(LoadoutSnapshot s)
    {
        var lines = new List<string> { $"Level: {s.LevelWord}" };
        if (s.LevelInfoText != null)
            lines.Add(s.LevelInfoText);
        lines.Add($"Loadout slots: {s.Slots}");
        lines.Add("Collection: " + (s.Collection.Count == 0
            ? "none"
            : string.Join(", ", s.Collection.Select(c => c.Word + (c.InLoadout ? " (in loadout)" : "")))));
        return string.Join("\n", lines);
    }

    public static string Menu(MenuSnapshot s)
    {
        var lines = new List<string> { s.Title };
        if (s.BodyText != null)
            lines.Add(s.BodyText);
        lines.Add("Options:");
        lines.AddRange(s.Options.Select(o => $"- {o.Id}: {o.Label}"));
        return string.Join("\n", lines);
    }
}
