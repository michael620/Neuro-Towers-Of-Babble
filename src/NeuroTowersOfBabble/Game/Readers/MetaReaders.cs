using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using SticksAndStones.Data;
using SticksAndStones.Meta;
using SticksAndStones.Sim;

namespace NeuroTowersOfBabble.Game.Readers;

internal sealed class MetaReaders
{
    public const string FirstRunPrompt =
        "Welcome! Spell your first level: type a three-letter tower or harvester word that is an easy level.";

    private readonly Instances _i;

    public MetaReaders(Instances i) => _i = i;

    public LevelSelectSnapshot ReadLevelSelect()
    {
        if (FirstTimeExperienceUI.Active) return new LevelSelectSnapshot(FirstRunPrompt, null, []);

        var suggestions = new List<LevelOption>();
        foreach (var w in new[] { RankUI.Suggestion(0), RankUI.FinderWord })
        {
            if (string.IsNullOrEmpty(w)) continue;
            var word = w.ToUpperInvariant();
            if (suggestions.Any(s => s.Word == word)) continue;
            suggestions.Add(new LevelOption(word, Tier(w), MetaProgress.IsUnlocked(w.ToLowerInvariant())));
        }
        var rank = $"Rank {PlayerRank.Rank}. You can play levels up to {PlayerRank.TierName(PlayerRank.MaxPlayableTier)}.";
        return new LevelSelectSnapshot(null, rank, suggestions);
    }

    public LoadoutSnapshot ReadLoadout()
    {
        var meta = _i.RequireMeta();
        var level = meta.PreviewDef?.word?.ToUpperInvariant() ?? "";
        var mods = Refl.Prop<LevelMods?>(meta, "PreviewMods");

        string? info = null;
        var slots = meta.OpenSlots;
        if (mods != null)
        {
            var lines = new List<string> { $"Difficulty: {PlayerRank.TierName(mods.Difficulty)}. Waves: {WaveManager.DisplayWaveOf(mods.TotalWaves)}." };
            lines.AddRange(mods.Descriptions.Select(RichText.OneLine).Where(s => s.Length > 0));
            info = string.Join("\n", lines);
            if (mods.LoadoutLimit > 0 && mods.LoadoutLimit < slots) slots = mods.LoadoutLimit;
        }

        var inLoadout = new HashSet<string>();
        for (var i = 0; i < meta.SlotCap; i++)
        {
            var w = meta.LoadoutAt(i);
            if (!string.IsNullOrEmpty(w)) inLoadout.Add(w.ToUpperInvariant());
        }

        return new LoadoutSnapshot(level, info, Collection().Select(w => new CollectionItem(w, inLoadout.Contains(w))).ToList(), slots);
    }

    /// <summary>The same filter as the loadout picker (MetaController.EnsurePickerEntries).</summary>
    public static IEnumerable<string> Collection() =>
        MetaProgress.Unlocked
            .Where(w => TobWords.Lookup(w, out var def) && (def.kind == "TOWER" || def.kind == "HARVESTER") && !DemoGate.WordLocked(w))
            .Select(w => w.ToUpperInvariant())
            .Distinct()
            .OrderBy(w => w);

    private static string Tier(string word) =>
        PlayerRank.TierName(LevelMods.DifficultyOf(LevelMods.DifficultyScore(word.ToLowerInvariant())));
}
