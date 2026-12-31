using SticksAndStones.Game;
using SticksAndStones.Meta;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game;

/// <summary>Scene singletons, re-found after every scene reload (the game reloads its one scene on each transition).</summary>
internal sealed class Instances
{
    private GameController? _gc;
    private WaveManager? _waves;
    private MetaController? _meta;

    public GameController? Gc => _gc != null ? _gc : _gc = Object.FindFirstObjectByType<GameController>();
    public WaveManager? Waves => _waves != null ? _waves : _waves = Object.FindFirstObjectByType<WaveManager>();
    public MetaController? Meta => _meta != null ? _meta : _meta = Object.FindFirstObjectByType<MetaController>();

    public GameController RequireGc() => Gc ?? throw new System.InvalidOperationException("GameController not found");
    public WaveManager RequireWaves() => Waves ?? throw new System.InvalidOperationException("WaveManager not found");
    public MetaController RequireMeta() => Meta ?? throw new System.InvalidOperationException("MetaController not found");
}
