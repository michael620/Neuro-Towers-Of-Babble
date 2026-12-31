using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;
using SticksAndStones.Build;
using SticksAndStones.Data;
using SticksAndStones.Game;
using SticksAndStones.Map;
using SticksAndStones.Meta;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game.Readers;

/// <summary>Reads what the build-phase HUD and map show.</summary>
internal sealed class BuildPhaseReader
{
    public const int SectorCols = 6;
    public const int SectorRows = 4;
    private const int FootSize = 2;

    private readonly Instances _i;
    private readonly Func<GameController, Vector2Int, int, bool> _footprintValid =
        Refl.Delegate<Func<GameController, Vector2Int, int, bool>>(typeof(GameController), "FootprintValid");

    private readonly Func<GameController, UnitDef, float, Vector2Int, Building?, string?> _cursePlacementFail =
        Refl.Delegate<Func<GameController, UnitDef, float, Vector2Int, Building?, string?>>(typeof(GameController), "CursePlacementFail");

    private static readonly Regex MetaKey = new(@"^([a-z]+?)[hv]r?-?\d+,-?\d+$", RegexOptions.IgnoreCase);

    private readonly Dictionary<int, string> _buildingIds = new();
    private int _nextBuildingId = 1;
    private readonly Dictionary<ResourceNode, string> _nodeIds = new();
    private readonly Dictionary<string, int> _nodeCounts = new();
    private int _gcId;

    /// <summary>Changes on every level load, retries included; ids restart with it.</summary>
    public int LevelSerial { get; private set; }

    /// <summary>Building for each building id from the last read.</summary>
    public Dictionary<string, Building> Buildings { get; } = new();

    public BuildPhaseReader(Instances i) => _i = i;

    public BuildPhaseSnapshot Read()
    {
        var gc = _i.RequireGc();
        var waves = _i.RequireWaves();
        var grid = MapGrid.Active ?? throw new InvalidOperationException("MapGrid.Active is null");
        // LevelSerial is read below, before ReadMap would track a new level.
        TrackLevel(gc);

        return new BuildPhaseSnapshot(
            LevelWord: LevelContext.SeedWord.ToUpperInvariant(),
            LevelSerial: LevelSerial,
            Wave: waves.DisplayWave,
            TotalWaves: waves.Endless ? null : waves.TotalWaves,
            Rack: gc.RackTiles.Select(char.ToUpperInvariant).ToList(),
            Inventory: Inventory(gc).Select(d => d.word.ToUpperInvariant()).ToList(),
            LevelRules: LevelMods.Active.InLevelDescriptions.Select(RichText.OneLine).Where(s => s.Length > 0).ToList(),
            Resources: new[] { "wood", "ore", "crystal" }.Select(r => new ResourceAmount(r, gc.ResourceCount(r))).ToList(),
            Map: ReadMap(gc, grid),
            Upgrades: ReadUpgrades(gc),
            CanStartWave: waves.CanStartWave)
        {
            Typed = new string(gc.StagedLetters.Select(char.ToUpperInvariant).ToArray()),
            TypedPreview = TypedPreview(gc),
        };
    }

    /// <summary>The "will make" card GameController.DrawWordPreview draws for the typed letters, minus its "will make:" label.</summary>
    private static string? TypedPreview(GameController gc)
    {
        var text = new string(gc.StagedLetters.ToArray()).ToLowerInvariant();
        if (text.Length < 3) return null;
        List<string> lines;
        if (CursedWords.Contains(text))
            lines = Building.Describe(WordMastery.Boosted(CursedWords.MakePreviewDef(text)));
        else if (!UnitDatabase.TryGet(text, out var def))
            return null;
        else if (!KnownWords.Contains(text))
        {
            lines = [$"{text.ToUpperInvariant()} ({PreviewKind(def.kind)})"];
            if (def.kind == "HARVESTER" && def.harvestResources is { Length: > 0 })
                lines.Add(Building.HarvestsLine(def.harvestResources));
            lines.Add("???? (stats stay hidden until you've made this word once)");
        }
        else
        {
            var boosted = WordMastery.Boosted(def);
            lines = boosted.IsModifier || GameplayPrefs.DetailedWordPreview ? Building.Describe(boosted) : Building.DescribeBonuses(boosted);
        }
        return string.Join("\n", StatsText.Clean(lines.Select(RichText.Strip), dropHeader: false));
    }

    private static string PreviewKind(string kind) => kind switch
    {
        "TOWER" => "Tower",
        "HARVESTER" => "Harvester",
        _ when kind.StartsWith("MODIFIER", StringComparison.Ordinal) => "Mod",
        _ => "?",
    };

    public MapView ReadMap(GameController gc, MapGrid grid)
    {
        TrackLevel(gc);
        var buildings = ReadBuildings(grid);
        return new MapView(
            ActiveSpawns().Select(p => SectorOf(grid, grid.WorldToCell(p))).Distinct().ToList(),
            ReadNodes(grid),
            buildings,
            ReadMetaWords(),
            Relics.Has(Relics.Mirrored));
    }

    /// <summary>The anchor-dependent checks TryPlaceStructure makes for the held word.</summary>
    public bool CanPlace(GameController gc, UnitDef def, Vector2Int anchor) =>
        _footprintValid(gc, anchor, FootSize)
        && _cursePlacementFail(gc, def, Building.WorldRange(Building.PreviewRangeStat(def)), anchor, null) == null;

    /// <summary>Each sector's id with the valid anchor nearest its centre.</summary>
    public IEnumerable<(string Id, Vector2Int Anchor)> SectorAnchors(MapGrid grid, Func<Vector2Int, bool> canPlace)
    {
        for (var sy = SectorRows - 1; sy >= 0; sy--)
        for (var sx = 0; sx < SectorCols; sx++)
        {
            int x0 = sx * grid.cols / SectorCols, x1 = (sx + 1) * grid.cols / SectorCols;
            int y0 = sy * grid.rows / SectorRows, y1 = (sy + 1) * grid.rows / SectorRows;
            var center = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
            var anchor = NearestValid(center, x0, x1 - FootSize, y0, y1 - FootSize, canPlace);
            if (anchor != null) yield return ($"{(char)('A' + sx)}{SectorRows - sy}", anchor.Value);
        }
    }

    public string? NodeId(ResourceNode node) => _nodeIds.TryGetValue(node, out var id) ? id : null;

    public string? BuildingId(Building? b) => b != null && _buildingIds.TryGetValue(b.GetInstanceID(), out var id) ? id : null;

    private void TrackLevel(GameController gc)
    {
        var id = gc.GetInstanceID();
        if (id == _gcId) return;
        _gcId = id;
        LevelSerial++;
        _buildingIds.Clear();
        _nextBuildingId = 1;
        _nodeIds.Clear();
        _nodeCounts.Clear();
    }

    private IReadOnlyList<ResourceNodeView> ReadNodes(MapGrid grid)
    {
        var views = new List<ResourceNodeView>();
        foreach (var node in ResourceNode.All.Where(n => n != null))
        {
            if (!_nodeIds.TryGetValue(node, out var id))
            {
                _nodeCounts.TryGetValue(node.resourceType, out var n);
                _nodeCounts[node.resourceType] = ++n;
                _nodeIds[node] = id = $"{node.resourceType}-{n}";
            }
            if (node.amount <= 0) continue;
            views.Add(new ResourceNodeView(id, node.resourceType, SectorOf(grid, node.anchor), node.amount));
        }
        return views;
    }

    private IReadOnlyList<MetaWordView> ReadMetaWords()
    {
        var views = new List<MetaWordView>();
        foreach (var kv in Refl.GetStatic<Dictionary<string, Building[]>>(typeof(MetaWords), "_members"))
        {
            var m = MetaKey.Match(kv.Key);
            if (!m.Success) continue;
            var ids = kv.Value.Select(BuildingId).ToList();
            if (ids.Any(i => i == null)) continue;
            views.Add(new MetaWordView(m.Groups[1].Value.ToUpperInvariant(), ids.Select(i => i!).ToList()));
        }
        return views;
    }

    public static List<UnitDef> Inventory(GameController gc) => Refl.Get<List<UnitDef>>(gc, "_inventory");

    public string SectorOf(MapGrid grid, Vector2Int cell)
    {
        var sx = Mathf.Clamp(cell.x * SectorCols / grid.cols, 0, SectorCols - 1);
        var sy = Mathf.Clamp(cell.y * SectorRows / grid.rows, 0, SectorRows - 1);
        return $"{(char)('A' + sx)}{SectorRows - sy}";
    }

    private IReadOnlyList<BuildingDetail> ReadBuildings(MapGrid grid)
    {
        Buildings.Clear();
        var views = new List<BuildingDetail>();
        // Building.All is appended to as buildings are placed, so new ids follow placement order.
        foreach (var b in Building.All.Where(b => b != null && b.Base != null))
        {
            if (!_buildingIds.TryGetValue(b.GetInstanceID(), out var id))
                _buildingIds[b.GetInstanceID()] = id = $"b{_nextBuildingId++}";
            Buildings[id] = b;
            var stats = string.Join("; ", StatsText.Clean(b.DescribeStats().Select(RichText.OneLine), dropHeader: true));
            views.Add(new BuildingDetail(
                new PlacedBuilding(
                    id,
                    b.Base.word.ToUpperInvariant(),
                    b.IsCivilian ? "civilian" : b.Base.kind.ToLowerInvariant(),
                    new Cell(b.Anchor.x, b.Anchor.y),
                    SectorOf(grid, b.Anchor)),
                stats,
                b.AttachedMods.Select(m => m.word.ToUpperInvariant()).ToList()));
        }
        return views.OrderBy(v => int.Parse(v.Building.Id.Substring(1))).ToList();
    }

    public static Vector2Int? NearestValid(Vector2 center, int xMin, int xMax, int yMin, int yMax, Func<Vector2Int, bool> canPlace)
    {
        Vector2Int? best = null;
        var bestDist = float.MaxValue;
        for (var x = xMin; x <= xMax; x++)
        for (var y = yMin; y <= yMax; y++)
        {
            var d = (new Vector2(x, y) - center).sqrMagnitude;
            if (d >= bestDist) continue;
            var a = new Vector2Int(x, y);
            if (!canPlace(a)) continue;
            best = a;
            bestDist = d;
        }
        return best;
    }

    /// <summary>Spawn indicators shown as active (not greyed with a countdown) for the upcoming wave.</summary>
    private IReadOnlyList<Vector3> ActiveSpawns()
    {
        var field = _i.Waves?.Spawns;
        if (field == null) return Array.Empty<Vector3>();
        var shown = _i.RequireWaves().DisplayWave;
        var result = new List<Vector3>();
        foreach (var p in Refl.Get<System.Collections.IList>(field, "_points"))
        {
            var activate = Refl.Get<int>(p, "activateWave");
            if (WaveManager.DisplayWaveOf(activate) <= shown) result.Add(Refl.Get<Vector3>(p, "indicatorPos"));
        }
        return result;
    }

    private static IReadOnlyList<UpgradeOffer> ReadUpgrades(GameController gc)
    {
        var offers = new List<UpgradeOffer>();
        void Add(string id, string name, string uiText, string resource, bool affordable)
        {
            var cost = LeadingNumber(RichText.OneLine(uiText));
            if (cost == null) return;
            offers.Add(new UpgradeOffer(id, name, $"{cost} {resource}", affordable));
        }

        Add("rack", "Rack upgrade: more rack slots", gc.RackUpgradeText, "wood", gc.CanBuyRackUpgrade);
        Add("harvest", "Harvest upgrade: every harvester gathers more", gc.HarvestUpgradeText, "wood", gc.CanBuyHarvestUpgrade);
        Add("relic", "Buy a relic (pick one of three)", gc.RelicBuyText, "ore", gc.CanBuyRelic);
        Add("letters", "Upgrade letters (pick one letter upgrade card)", gc.CrystalUpgradeText, "crystal", gc.CanBuyCrystalUpgrade);
        if (gc.RackTiles.Count > 0)
            offers.Add(new UpgradeOffer("reroll", "Reroll your rack for new letters", $"{gc.RackRerollCost} ore", gc.CanRerollRack));
        return offers;
    }

    private static string? LeadingNumber(string text)
    {
        var digits = new string(text.TakeWhile(char.IsDigit).ToArray());
        return digits.Length > 0 ? digits : null;
    }

}
