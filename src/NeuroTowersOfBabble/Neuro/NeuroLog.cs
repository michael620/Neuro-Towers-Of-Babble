using System;
using BepInEx.Logging;
using NeuroTowersOfBabble.Core;

namespace NeuroTowersOfBabble.Neuro;

public sealed class NeuroLog : ILog
{
    private readonly ManualLogSource _source;

    public NeuroLog(ManualLogSource source) => _source = source;

    public void Info(string m) => _source.LogInfo(Stamp(m));
    public void Warn(string m) => _source.LogWarning(Stamp(m));
    public void Error(string m) => _source.LogError(Stamp(m));

    /// <summary>BepInEx's log file has no timestamps, and wave timing can't be judged without them.</summary>
    private static string Stamp(string m) => $"{DateTime.Now:HH:mm:ss.fff} {m}";
}
