using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Flow;

/// <summary>Turns wave events into context messages, batching building losses so a bad wave isn't a flood.</summary>
public sealed class WaveReporter
{
    private readonly TimeSpan _batchWindow;
    private readonly List<(string Text, bool Silent)> _ready = new();
    private readonly List<string> _losses = new();
    private DateTime _firstLossAt;
    private bool _inWave;
    private bool _overtimeSent;
    private DateTime _lastStatusAt;

    public static readonly TimeSpan StatusEvery = TimeSpan.FromSeconds(10);

    private static readonly Regex WaveBanner = new(@"^Wave \d+$");

    public WaveReporter(TimeSpan batchWindow) => _batchWindow = batchWindow;

    public void WaveStarted(int wave, DateTime now)
    {
        FlushLosses();
        _inWave = true;
        _overtimeSent = false;
        _lastStatusAt = now;
        _ready.Add(($"Wave {wave} has started.", true));
    }

    public void BuildingDestroyed(string word, DateTime now)
    {
        if (_losses.Count == 0) _firstLossAt = now;
        _losses.Add(word);
    }

    public void WaveEnded(int wave, DateTime now)
    {
        FlushLosses();
        _inWave = false;
        _ready.Add(($"Wave {wave} cleared.", false));
    }

    public void LevelEnded(bool won, DateTime now)
    {
        FlushLosses();
        _inWave = false;
        _ready.Add((won ? "You won the level!" : "You lost the level.", false));
    }

    /// <summary>Ignored outside a wave: the adapter can read one frame after the wave has ended.</summary>
    public void Status(WaveStatus s, DateTime now)
    {
        if (!_inWave) return;
        if (s.Overtime && !_overtimeSent)
        {
            _overtimeSent = true;
            _ready.Add(("The wave clock ran out: overtime.", false));
        }
        if (now - _lastStatusAt < StatusEvery) return;
        _lastStatusAt = now;
        _ready.Add((Describe(s), true));
    }

    /// <summary>The game's own wave number banner is skipped: WaveStarted already reports it.</summary>
    public void Announcement(string text, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(text) || WaveBanner.IsMatch(text)) return;
        _ready.Add((text, false));
    }

    public static string Describe(WaveStatus s)
    {
        var wave = s.TotalWaves is int t ? $"Wave {s.Wave} of {t}" : $"Wave {s.Wave}";
        var clock = s.Overtime ? "overtime." : $"{s.SecondsLeft / 60}:{s.SecondsLeft % 60:00} left.";
        var enemies = s.Enemies switch
        {
            0 => "No enemies on the map.",
            1 => s.BusiestSectors.Count > 0 ? $"1 enemy on the map, in {s.BusiestSectors[0]}." : "1 enemy on the map.",
            _ => s.BusiestSectors.Count == 0 ? $"{s.Enemies} enemies on the map."
                : $"{s.Enemies} enemies on the map, most in {string.Join(" and ", s.BusiestSectors)}.",
        };
        var lines = new List<string> { $"{wave}: {clock} {enemies}" };
        if (s.Damaged.Count > 0)
            lines.Add("Damaged: " + string.Join(", ", s.Damaged.Select(d => $"{d.Label} {d.Hp}/{d.MaxHp} ({d.Sector})")) + ".");
        lines.Add("Resources: " + string.Join(", ", s.Resources.Select(r => $"{r.Name} {r.Amount}")) + ".");
        return string.Join("\n", lines);
    }

    public IReadOnlyList<(string Text, bool Silent)> Drain(DateTime now)
    {
        if (_losses.Count > 0 && now - _firstLossAt >= _batchWindow) FlushLosses();
        var due = _ready.ToArray();
        _ready.Clear();
        return due;
    }

    private void FlushLosses()
    {
        if (_losses.Count == 0) return;
        _ready.Add(($"Destroyed: {string.Join(", ", _losses)}.", false));
        _losses.Clear();
    }
}
