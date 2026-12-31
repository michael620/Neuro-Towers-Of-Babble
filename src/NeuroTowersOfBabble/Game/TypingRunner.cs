using System;
using System.Collections.Generic;
using NeuroTowersOfBabble.Core;

namespace NeuroTowersOfBabble.Game;

/// <summary>Plays a command out one step at a time so viewers can watch it, then reports exactly one outcome.</summary>
internal sealed class TypingRunner
{
    public const float DefaultLettersPerSecond = 8f;

    private readonly ILog _log;
    private readonly float _letterSeconds;
    private IEnumerator<Func<bool>>? _steps;
    private Func<string>? _finish;
    private float _nextAt;
    private string? _outcome;

    public TypingRunner(ILog log, float lettersPerSecond = DefaultLettersPerSecond)
    {
        _log = log;
        _letterSeconds = 1f / (lettersPerSecond > 0 ? lettersPerSecond : DefaultLettersPerSecond);
    }

    public bool Busy => _steps != null;

    public void Start(IEnumerable<Func<bool>> steps, Func<string> finish)
    {
        if (Busy) Abort("Interrupted by another action.");
        _steps = steps.GetEnumerator();
        _finish = finish;
        _nextAt = float.MinValue;
    }

    public void Tick(float now)
    {
        if (_steps == null || now < _nextAt) return;
        _nextAt = now + _letterSeconds;
        bool done;
        try
        {
            done = !_steps.MoveNext() || !_steps.Current();
        }
        catch (Exception e)
        {
            _log.Warn($"[typing] step threw: {e}");
            done = true;
        }
        if (done) Finish();
    }

    /// <summary>Records an outcome for a command that finished at once.</summary>
    public void Report(string outcome) => _outcome = outcome;

    public string? TakeOutcome()
    {
        var o = _outcome;
        _outcome = null;
        return o;
    }

    public void Abort(string outcome)
    {
        _steps = null;
        _finish = null;
        _outcome = outcome;
    }

    private void Finish()
    {
        var finish = _finish;
        _steps = null;
        _finish = null;
        try
        {
            _outcome = finish?.Invoke() ?? "Done.";
        }
        catch (Exception e)
        {
            _log.Warn($"[typing] finish threw: {e}");
            _outcome = "The typing was interrupted.";
        }
    }
}
