using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Flow;

/// <summary>Decides when a decision opens for the current screen, and guards execution against stale state.</summary>
public sealed class FlowController
{
    public static readonly TimeSpan StableFor = TimeSpan.FromSeconds(0.5);
    public static readonly TimeSpan DismissEvery = TimeSpan.FromSeconds(2);

    /// <summary>Long enough for viewers to read the held word's stats panel before she decides.</summary>
    public static readonly TimeSpan DefaultPlacingDwell = TimeSpan.FromSeconds(1.5);
    private const string NoLongerAvailable = "That choice is no longer available.";

    private readonly IGame _game;
    private readonly ILog _log;
    private readonly bool _autoDismiss;
    private readonly TimeSpan _placingDwell;
    private readonly bool _sendTips;

    private Screen _screen = Screen.Unknown;
    private DateTime? _screenSince;
    private bool _restartStability;
    private bool _warnedThisScreen;
    private DateTime? _lastDismissAt;

    private IDecision? _open;
    private Screen _openScreen;
    private readonly List<ContextMessage> _outbox = [];
    private bool _guideSent;
    private readonly HashSet<int> _notedLevels = [];

    /// <param name="autoDismiss">False when a human is playing and the mod only observes: tutorials are logged, not dismissed.</param>
    public FlowController(IGame game, ILog log, bool autoDismiss = true, TimeSpan? placingDwell = null, bool sendTips = false)
    {
        _sendTips = sendTips;
        _placingDwell = placingDwell ?? DefaultPlacingDwell;
        _game = game;
        _log = log;
        _autoDismiss = autoDismiss;
    }

    public bool HasOpenDecision => _open != null;

    public IReadOnlyList<ContextMessage> TakeMessages()
    {
        var messages = _outbox.ToArray();
        _outbox.Clear();
        return messages;
    }

    public IDecision? Tick(DateTime now)
    {
        var outcome = _game.TakeOutcome();
        if (outcome != null) _outbox.Add(new ContextMessage(outcome, false));

        var screen = _game.CurrentScreen;
        if (screen != _screen || _screenSince == null)
        {
            if (_screenSince != null) _log.Info($"[screen] {_screen} -> {screen}");
            if (_open != null) Close($"screen changed to {screen}");
            _screen = screen;
            _screenSince = now;
            _warnedThisScreen = false;
            _lastDismissAt = null;
        }
        if (_game.Busy)
        {
            if (_open != null) Close("busy");
            _restartStability = true;
            return null;
        }
        if (_restartStability)
        {
            _screenSince = now;
            _restartStability = false;
        }

        if (_open != null || now - _screenSince.Value < (screen == Screen.Placing ? _placingDwell : StableFor)) return null;

        switch (screen)
        {
            case Screen.Unknown:
                WarnOnce("Unknown screen; no decision opened");
                return null;
            case Screen.Tutorial:
                if (!_autoDismiss)
                {
                    if (_lastDismissAt == null) _log.Info($"[diagnostic] would dismiss {screen}");
                    _lastDismissAt = now;
                }
                else if (_lastDismissAt == null || now - _lastDismissAt.Value >= DismissEvery)
                {
                    _lastDismissAt = now;
                    var r = _game.Execute(new DismissCommand());
                    _log.Info($"[dismiss] {screen}: {(r.Ok ? "ok" : r.Reason)}");
                }
                return null;
        }

        var decision = BuildDecision(screen);
        if (decision == null) return null;
        if (decision.Actions.Count == 0)
        {
            WarnOnce($"{screen} has no actions; no decision opened");
            return null;
        }

        if (!_guideSent && screen is Screen.LevelSelect or Screen.BuildPhase)
        {
            _guideSent = true;
            _outbox.Add(new ContextMessage(Guide.Text, true));
            if (_sendTips) _outbox.Add(new ContextMessage(Guide.Tips, true));
        }
        if (decision is BuildPhaseDecision build && _notedLevels.Add(build.Snapshot.LevelSerial))
            _outbox.Add(new ContextMessage(Guide.LevelNote(build.Snapshot), true));

        _open = decision;
        _openScreen = screen;
        _log.Info($"[decision] {screen} actions: {string.Join(", ", decision.Actions.Select(a => a.Name))}\n{decision.Context}");
        return decision;
    }

    public Validation Validate(string action, IReadOnlyDictionary<string, string?> args)
    {
        var available = _open != null && _game.CurrentScreen == _openScreen;
        var v = available ? _open!.Validate(action, args) : Validation.Fail(NoLongerAvailable);
        _log.Info($"[validate] {action} {FormatArgs(args)} -> {v.Error ?? v.Command!.ToString()}");
        if (available && v.Error != null) _game.ShowRejection(v.Error);
        return v;
    }

    public void Execute(GameCommand command)
    {
        var screen = _game.CurrentScreen;
        if (_open == null || screen != _openScreen)
        {
            _log.Warn($"Dropped stale command {command}: no open decision for {screen}");
            Close("stale");
            return;
        }

        var (action, args) = ToAction(command);
        var fresh = BuildDecision(screen);
        var v = fresh?.Validate(action, args) ?? Validation.Fail("no decision for screen");
        if (command is PlaceCommand place && !(v.Command != null && v.Command.Equals(command)
                && fresh is PlacementDecision pd && pd.AnchorOf(place.OptionId) is Cell anchor && _game.CanPlaceHeldAt(anchor)))
        {
            _log.Warn($"Dropped stale command {command}: spot no longer free");
            _outbox.Add(new ContextMessage("That spot is no longer free.", false));
            _game.ShowRejection("That spot is no longer free.");
            Close("stale");
            return;
        }
        if (v.Command == null || !v.Command.Equals(command))
        {
            _log.Warn($"Dropped stale command {command}: {v.Error ?? v.Command!.ToString()}");
            if (v.Error != null) Rejected(v.Error);
            Close("stale");
            return;
        }

        var result = _game.Execute(command);
        _log.Info($"[execute] {command} -> {(result.Ok ? "ok" : "rejected: " + result.Reason)}");
        if (!result.Ok) Rejected(result.Reason ?? "the game rejected it.");
        Close("executed");
    }

    public void Abandon() => Close("abandoned");

    private void Rejected(string reason)
    {
        _outbox.Add(new ContextMessage("That didn't work: " + reason, false));
        _game.ShowRejection(reason);
    }

    private void Close(string why)
    {
        if (_open != null) _log.Info($"[close] {_openScreen}: {why}");
        _open = null;
        _restartStability = true;
    }

    private void WarnOnce(string message)
    {
        if (_warnedThisScreen) return;
        _warnedThisScreen = true;
        _log.Warn(message);
    }

    private IDecision? BuildDecision(Screen screen) => screen switch
    {
        Screen.BuildPhase => new BuildPhaseDecision(_game.ReadBuildPhase()),
        Screen.Placing => new PlacementDecision(_game.ReadPlacement()),
        Screen.LevelSelect => new LevelSelectDecision(_game.ReadLevelSelect()),
        Screen.Loadout => new LoadoutDecision(_game.ReadLoadout()),
        Screen.MainMenu or Screen.Popup or Screen.LevelWon or Screen.LevelLost => new MenuDecision(_game.ReadMenu()),
        _ => null,
    };

    private static (string Action, IReadOnlyDictionary<string, string?> Args) ToAction(GameCommand command) => command switch
    {
        TypeWordCommand c => ("type_word", new Dictionary<string, string?> { ["word"] = c.Word }),
        SubmitWordCommand => ("submit_word", new Dictionary<string, string?>()),
        ClearWordCommand => ("clear_word", new Dictionary<string, string?>()),
        PickUpCommand c => ("pick_up", new Dictionary<string, string?> { ["word"] = c.Word }),
        PlaceCommand c => ("place", new Dictionary<string, string?> { ["target"] = c.OptionId }),
        AttachCommand c => ("attach", new Dictionary<string, string?> { ["building"] = c.BuildingId }),
        KeepHeldCommand => ("keep_held", new Dictionary<string, string?>()),
        BuyUpgradeCommand c => ("buy_upgrade", new Dictionary<string, string?> { ["upgrade"] = c.UpgradeId }),
        StartWaveCommand => ("start_wave", new Dictionary<string, string?>()),
        ChooseLevelCommand c => ("choose_level", new Dictionary<string, string?> { ["word"] = c.Word }),
        LoadoutAddCommand c => ("add_to_loadout", new Dictionary<string, string?> { ["word"] = c.Word }),
        LoadoutRemoveCommand c => ("remove_from_loadout", new Dictionary<string, string?> { ["word"] = c.Word }),
        LoadoutConfirmCommand => ("confirm_loadout", new Dictionary<string, string?>()),
        MenuChooseCommand c => ("choose_option", new Dictionary<string, string?> { ["option"] = c.OptionId }),
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, "not a Neuro action"),
    };

    private static string FormatArgs(IReadOnlyDictionary<string, string?> args) =>
        "{" + string.Join(", ", args.Select(kv => $"{kv.Key}={kv.Value ?? "null"}")) + "}";
}
