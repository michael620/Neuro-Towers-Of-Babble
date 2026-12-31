using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Tests;

public sealed class FakeGame : IGame
{
    public Screen CurrentScreen { get; set; } = Screen.Unknown;

    public BuildPhaseSnapshot BuildPhase { get; set; } = Snap.Build();
    public LevelSelectSnapshot LevelSelect { get; set; } = new(null, null, []);
    public LoadoutSnapshot Loadout { get; set; } = new("FIRE", null, [], 1);
    public MenuSnapshot Menu { get; set; } = new("Menu", null, []);
    public PlacementSnapshot Placement { get; set; } = Snap.Placing();
    public HashSet<Cell> Blocked { get; } = [];

    public bool Busy { get; set; }
    public string? Outcome { get; set; }
    public List<string> Rejections { get; } = [];

    public List<GameCommand> Executed { get; } = [];
    public CommandResult NextResult { get; set; } = new(true, null);

    public BuildPhaseSnapshot ReadBuildPhase() => BuildPhase;
    public LevelSelectSnapshot ReadLevelSelect() => LevelSelect;
    public LoadoutSnapshot ReadLoadout() => Loadout;
    public MenuSnapshot ReadMenu() => Menu;
    public PlacementSnapshot ReadPlacement() => Placement;
    public bool CanPlaceHeldAt(Cell anchor) => !Blocked.Contains(anchor);

    public string? TakeOutcome()
    {
        var o = Outcome;
        Outcome = null;
        return o;
    }

    public void ShowRejection(string reason) => Rejections.Add(reason);

    public CommandResult Execute(GameCommand command)
    {
        Executed.Add(command);
        return NextResult;
    }
}

public sealed class FakeLog : ILog
{
    public List<string> Infos { get; } = [];
    public List<string> Warns { get; } = [];
    public void Info(string m) => Infos.Add(m);
    public void Warn(string m) => Warns.Add(m);
}

public static class Snap
{
    public static readonly MapView EmptyMap = new([], [], [], [], false);

    public static BuildPhaseSnapshot Build(
        string rack = "FIRE",
        IReadOnlyList<string>? inventory = null,
        IReadOnlyList<string>? rules = null,
        IReadOnlyList<ResourceAmount>? resources = null,
        MapView? map = null,
        IReadOnlyList<UpgradeOffer>? upgrades = null,
        int wave = 1,
        int? totalWaves = 5,
        bool canStartWave = true,
        int serial = 1,
        string typed = "",
        string? preview = null) =>
        new("STONE", serial, wave, totalWaves, rack.ToList(), inventory ?? [], rules ?? [],
            resources ?? [new("wood", 12)], map ?? EmptyMap, upgrades ?? [], canStartWave)
        { Typed = typed, TypedPreview = preview };

    public static PlacementSnapshot Placing(
        string word = "PUG",
        WordKind kind = WordKind.Building,
        IReadOnlyList<PlacementOption>? options = null,
        IReadOnlyList<string>? attach = null) =>
        new(word, kind, "Tower. Damage 3.", EmptyMap,
            options ?? [new("g1-c4", new Cell(12, 10), ""), new("A1", new Cell(2, 30), "Sector A1")],
            attach ?? []);
}
