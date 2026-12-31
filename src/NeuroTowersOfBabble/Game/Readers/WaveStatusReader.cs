using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using SticksAndStones.Map;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game.Readers;

/// <summary>What the wave HUD and the map show during combat.</summary>
internal sealed class WaveStatusReader
{
    private readonly Instances _i;
    private readonly BuildPhaseReader _build;

    public WaveStatusReader(Instances i, BuildPhaseReader build)
    {
        _i = i;
        _build = build;
    }

    public WaveStatus? Read()
    {
        if (WaveState.Current != WaveState.Phase.Combat) return null;
        var gc = _i.Gc;
        var waves = _i.Waves;
        var grid = MapGrid.Active;
        if (gc == null || waves == null || grid == null) return null;

        var enemies = Enemy.All.Where(e => e != null && !e.IsDead).ToList();
        var busiest = enemies
            .Select(e => _build.SectorOf(grid, grid.WorldToCell(e.transform.position)))
            .GroupBy(s => s)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key[1])
            .ThenBy(g => g.Key[0])
            .Take(2)
            .Select(g => g.Key)
            .ToList();

        var damaged = Building.All
            .Where(b => b != null && b.Base != null && b.Health < b.MaxHealth)
            .Select(b => (Id: _build.BuildingId(b), Building: b))
            .OrderBy(x => x.Id == null ? int.MaxValue : int.Parse(x.Id.Substring(1)))
            .Select(x => new DamagedBuilding(
                $"{x.Id ?? ""} {x.Building.Base.word.ToUpperInvariant()}".Trim(),
                Mathf.CeilToInt(x.Building.Health),
                Mathf.CeilToInt(x.Building.MaxHealth),
                _build.SectorOf(grid, x.Building.Anchor)))
            .ToList();

        return new WaveStatus(
            waves.DisplayWave,
            waves.Endless ? null : waves.TotalWaves,
            Mathf.CeilToInt(waves.CombatRemaining),
            waves.InOvertime,
            enemies.Count,
            busiest,
            damaged,
            new[] { "wood", "ore", "crystal" }.Select(r => new ResourceAmount(r, gc.ResourceCount(r))).ToList());
    }
}
