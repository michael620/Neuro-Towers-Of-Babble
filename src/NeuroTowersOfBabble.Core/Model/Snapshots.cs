using System.Collections.Generic;

namespace NeuroTowersOfBabble.Core.Model;

public record ResourceAmount(string Name, int Amount);

public record UpgradeOffer(string Id, string Name, string CostText, bool Affordable);

public record BuildPhaseSnapshot(
    string LevelWord,
    int LevelSerial,
    int Wave,
    int? TotalWaves,
    IReadOnlyList<char> Rack,
    IReadOnlyList<string> Inventory,
    IReadOnlyList<string> LevelRules,
    IReadOnlyList<ResourceAmount> Resources,
    MapView Map,
    IReadOnlyList<UpgradeOffer> Upgrades,
    bool CanStartWave)
{
    /// <summary>Letters typed but not yet submitted, in order; empty when none.</summary>
    public string Typed { get; init; } = "";

    /// <summary>The game's "will make" card for <see cref="Typed"/>; null when the game shows none.</summary>
    public string? TypedPreview { get; init; }
}

public record LevelOption(string Word, string DifficultyText, bool Cleared);

public record LevelSelectSnapshot(string? PromptText, string? RankText, IReadOnlyList<LevelOption> Suggestions);

public record CollectionItem(string Word, bool InLoadout);

public record LoadoutSnapshot(string LevelWord, string? LevelInfoText, IReadOnlyList<CollectionItem> Collection, int Slots);

public record MenuOption(string Id, string Label);

/// <summary>Used for the Popup, LevelWon and LevelLost screens.</summary>
public record MenuSnapshot(string Title, string? BodyText, IReadOnlyList<MenuOption> Options);

public record ResourceNodeView(string Id, string Type, string Sector, int AmountLeft);

public record BuildingDetail(PlacedBuilding Building, string StatsText, IReadOnlyList<string> Modifiers);

public record MetaWordView(string Word, IReadOnlyList<string> MemberIds);

public record MapView(
    IReadOnlyList<string> SpawnSectors,
    IReadOnlyList<ResourceNodeView> Nodes,
    IReadOnlyList<BuildingDetail> Buildings,
    IReadOnlyList<MetaWordView> MetaWords,
    bool Mirrored);

/// <summary>The held word on the cursor, as the stats panel shows it.</summary>
public record PlacementSnapshot(
    string Word,
    WordKind Kind,
    string StatsText,
    MapView Map,
    IReadOnlyList<PlacementOption> Options,
    IReadOnlyList<string> AttachTargets)
{
    /// <summary>Why the game would refuse this word anywhere right now (build limit, level rules); null when it can be placed.</summary>
    public string? BlockedReason { get; init; }

    public IReadOnlyList<GroupGrid> Groups { get; init; } = [];
}

/// <summary><paramref name="Label"/> is the building id and word, like "b3 HAND".</summary>
public record DamagedBuilding(string Label, int Hp, int MaxHp, string Sector);

public record WaveStatus(
    int Wave,
    int? TotalWaves,
    int SecondsLeft,
    bool Overtime,
    int Enemies,
    IReadOnlyList<string> BusiestSectors,
    IReadOnlyList<DamagedBuilding> Damaged,
    IReadOnlyList<ResourceAmount> Resources);
