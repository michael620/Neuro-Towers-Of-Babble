using System;
using System.Collections.Generic;
using System.Linq;
using NeuroSdk.Actions;
using NeuroSdk.Messages.Outgoing;
using NeuroSdk.Websocket;
using NeuroTowersOfBabble.Core;
using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Flow;
using NeuroTowersOfBabble.Core.Model;
using UnityEngine;

namespace NeuroTowersOfBabble.Neuro;

public enum RunMode { Play, Diagnostic }

/// <summary>
/// Ticks the FlowController every frame and mirrors its open decision as a single forced ActionWindow
/// (the SDK allows only one forced window at a time). In Diagnostic mode it only logs.
/// </summary>
public sealed class FlowRunner : MonoBehaviour
{
    private static readonly TimeSpan ErrorRepeat = TimeSpan.FromSeconds(10);

    private FlowController _flow = null!;
    private WaveReporter _waves = null!;
    private NeuroLog _log = null!;
    private RunMode _mode;
    private Action<float> _tickGame = _ => { };
    private Func<WaveStatus?> _readWaveStatus = () => null;
    private ActionWindow? _window;
    private readonly Dictionary<string, DateTime> _lastErrors = new();
    private int _connections;

    public void Init(IGame game, Action<float> tickGame, Func<WaveStatus?> readWaveStatus, WaveReporter waves, NeuroLog log, RunMode mode, TimeSpan placingDwell, bool strategyTips)
    {
        _tickGame = tickGame;
        _readWaveStatus = readWaveStatus;
        _log = log;
        _mode = mode;
        _waves = waves;
        _flow = new FlowController(game, log, autoDismiss: mode == RunMode.Play, placingDwell: placingDwell, sendTips: strategyTips);
        _log.Info($"FlowRunner started in {mode} mode; strategy tips {(strategyTips ? "on" : "off")}");
    }

    private void Start()
    {
        // The SDK sends startup only once and re-sends neither registrations nor the pending force after a reconnect.
        var ws = WebsocketConnection.Instance;
        if (ws == null)
        {
            _log.Warn("WebsocketConnection not found; reconnects won't re-force the open decision");
            return;
        }
        ws.onConnected ??= new UnityEngine.Events.UnityEvent();
        ws.onConnected.AddListener(() =>
        {
            if (++_connections > 1)
            {
                ws.Send(new Startup());
                _log.Info("[websocket] reconnected; sent startup");
            }
            _log.Info("[websocket] connected; re-opening the current decision");
            EndWindow();
            _flow.Abandon();
        });
    }

    private void Update()
    {
        if (_flow == null) return;
        var now = DateTime.UtcNow;
        Guard(now, "typing", () => _tickGame(Time.unscaledTime));
        Guard(now, "wave status", () =>
        {
            if (_readWaveStatus() is { } status) _waves.Status(status, now);
        });
        Guard(now, "waves", () => SendWaveUpdates(now));
        Guard(now, "tick", () =>
        {
            TrackWindow();
            var decision = _flow.Tick(now);
            SendMessages();
            if (decision != null) Open(decision);
        });
    }

    private void Open(IDecision decision)
    {
        if (_mode == RunMode.Diagnostic)
        {
            _log.Info($"[diagnostic] would force: {decision.ForceQuery}\nactions: "
                      + string.Join("; ", decision.Actions.Select(a =>
                          a.Name + "(" + string.Join(", ", a.Params.Select(p => p.Choices.Count > 0 ? $"{p.Name}: {string.Join("|", p.Choices)}" : p.Name)) + ")")));
            return;
        }

        EndWindow();
        var window = ActionWindow.Create(gameObject).SetForce(0, decision.ForceQuery, decision.Context, true);
        foreach (var spec in decision.Actions) window.AddAction(new SpecAction(spec, _flow, _log));
        window.Register();
        _window = window;
        _log.Info($"[window] registered {string.Join(", ", decision.Actions.Select(a => a.Name))}");
    }

    /// <summary>Keeps the SDK window and the controller's open decision in step.</summary>
    private void TrackWindow()
    {
        if (_window is null) return;
        var ended = _window == null || _window.CurrentState == ActionWindow.State.Ended;
        if (ended)
        {
            // A successful action ends the window and then executes, which already closed the decision.
            if (_flow.HasOpenDecision)
            {
                _log.Info("[window] ended without an action; abandoning decision");
                _flow.Abandon();
            }
            _window = null;
        }
        else if (!_flow.HasOpenDecision)
        {
            _log.Info("[window] decision closed; ending window");
            EndWindow();
        }
    }

    private void EndWindow()
    {
        if (_window != null && _window.CurrentState != ActionWindow.State.Ended) _window.End();
        _window = null;
    }

    private void SendWaveUpdates(DateTime now)
    {
        foreach (var (text, silent) in _waves.Drain(now))
        {
            _log.Info($"[context{(silent ? " silent" : "")}] {text}");
            if (_mode == RunMode.Play) Context.Send(text, silent);
        }
    }

    private void SendMessages()
    {
        foreach (var m in _flow.TakeMessages())
        {
            _log.Info($"[context{(m.Silent ? " silent" : "")}] {m.Text}");
            if (_mode == RunMode.Play) Context.Send(m.Text, m.Silent);
        }
    }

    private void Guard(DateTime now, string what, Action body)
    {
        try
        {
            body();
        }
        catch (Exception e)
        {
            // A broken reader would otherwise throw every frame and bury the log.
            var key = what + e.GetType().Name + e.Message;
            if (!_lastErrors.TryGetValue(key, out var last) || now - last >= ErrorRepeat)
            {
                _lastErrors[key] = now;
                _log.Error($"[{what}] {e}");
            }
            if (what == "tick")
            {
                EndWindow();
                _flow.Abandon();
            }
        }
    }
}
