using NeuroTowersOfBabble.Core.Flow;

namespace NeuroTowersOfBabble.Game;

/// <summary>Where the Harmony patches report wave events.</summary>
public static class GameEvents
{
    public static WaveReporter? Reporter { get; set; }
}
