using NeuroTowersOfBabble.Core.Decisions;
using NeuroTowersOfBabble.Core.Flow;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;
using static NeuroTowersOfBabble.Core.Tests.TestArgs;

namespace NeuroTowersOfBabble.Core.Tests;

public class FlowControllerTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static DateTime At(double s) => T0.AddSeconds(s);

    private readonly FakeGame _game = new();
    private readonly FakeLog _log = new();
    private readonly FlowController _flow;

    public FlowControllerTests() => _flow = new FlowController(_game, _log);

    private IDecision OpenBuild()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        _flow.Tick(At(0));
        var d = _flow.Tick(At(0.6))!;
        _flow.TakeMessages();
        return d;
    }

    [Fact]
    public void Screen_MustBeStableBeforeOpening()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        Assert.Null(_flow.Tick(At(0)));
        Assert.Null(_flow.Tick(At(0.4)));
        Assert.IsType<BuildPhaseDecision>(_flow.Tick(At(0.6)));
        Assert.True(_flow.HasOpenDecision);
    }

    [Fact]
    public void Screen_FlickerRestartsStability()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        _flow.Tick(At(0));
        _game.CurrentScreen = Screen.Loading;
        _flow.Tick(At(0.3));
        _game.CurrentScreen = Screen.BuildPhase;
        _flow.Tick(At(0.4));
        Assert.Null(_flow.Tick(At(0.7)));
        Assert.NotNull(_flow.Tick(At(0.95)));
    }

    [Theory]
    [InlineData(Screen.LevelSelect, typeof(LevelSelectDecision))]
    [InlineData(Screen.Loadout, typeof(LoadoutDecision))]
    [InlineData(Screen.LevelWon, typeof(MenuDecision))]
    [InlineData(Screen.LevelLost, typeof(MenuDecision))]
    [InlineData(Screen.Popup, typeof(MenuDecision))]
    [InlineData(Screen.MainMenu, typeof(MenuDecision))]
    public void Screens_MapToDecisions(Screen screen, Type expected)
    {
        _game.Menu = new("Menu", null, [new("ok", "OK")]);
        _game.CurrentScreen = screen;
        _flow.Tick(At(0));
        Assert.IsType(expected, _flow.Tick(At(1)));
    }

    [Fact]
    public void NoSecondDecisionWhileOpen()
    {
        OpenBuild();
        Assert.Null(_flow.Tick(At(2)));
    }

    [Theory]
    [InlineData(Screen.Wave)]
    [InlineData(Screen.Loading)]
    [InlineData(Screen.Paused)]
    public void NonDecisionScreens_OpenNothing(Screen screen)
    {
        _game.CurrentScreen = screen;
        _flow.Tick(At(0));
        Assert.Null(_flow.Tick(At(5)));
        Assert.Empty(_log.Warns);
        Assert.Empty(_game.Executed);
    }

    [Fact]
    public void UnknownScreen_WarnsOncePerOccurrence()
    {
        _game.CurrentScreen = Screen.Unknown;
        _flow.Tick(At(0));
        _flow.Tick(At(1));
        _flow.Tick(At(2));
        Assert.Equal(new[] { "Unknown screen; no decision opened" }, _log.Warns);
        _game.CurrentScreen = Screen.Wave;
        _flow.Tick(At(3));
        _game.CurrentScreen = Screen.Unknown;
        _flow.Tick(At(4));
        _flow.Tick(At(5));
        Assert.Equal(2, _log.Warns.Count);
    }

    [Fact]
    public void Tutorial_DismissedWhenStableAndRetriedEvery2s()
    {
        _game.CurrentScreen = Screen.Tutorial;
        Assert.Null(_flow.Tick(At(0)));
        Assert.Null(_flow.Tick(At(0.6)));
        Assert.Equal(new GameCommand[] { new DismissCommand() }, _game.Executed);
        _flow.Tick(At(1.5));
        Assert.Single(_game.Executed);
        _flow.Tick(At(2.7));
        Assert.Equal(2, _game.Executed.Count);
    }

    [Fact]
    public void MenuWithNoOptions_NotOpenedAndWarned()
    {
        _game.Menu = new("Empty", null, []);
        _game.CurrentScreen = Screen.Popup;
        _flow.Tick(At(0));
        Assert.Null(_flow.Tick(At(1)));
        Assert.False(_flow.HasOpenDecision);
        Assert.Single(_log.Warns);
    }

    [Fact]
    public void ScreenChange_DropsOpenDecision()
    {
        OpenBuild();
        _game.CurrentScreen = Screen.Wave;
        _flow.Tick(At(1));
        Assert.False(_flow.HasOpenDecision);
        AssertError("That choice is no longer available.", _flow.Validate("start_wave", Of()));
    }

    [Fact]
    public void Validate_DelegatesToOpenDecision()
    {
        OpenBuild();
        Assert.Equal(new StartWaveCommand(), _flow.Validate("start_wave", Of()).Command);
        AssertError("Unknown action 'x'.", _flow.Validate("x", Of()));
    }


    [Fact]
    public void Execute_ClosesAndReopensWithFreshState()
    {
        OpenBuild();
        _flow.Execute(new TypeWordCommand("FIRE"));
        Assert.Equal(new GameCommand[] { new TypeWordCommand("FIRE") }, _game.Executed);
        Assert.False(_flow.HasOpenDecision);

        _game.BuildPhase = Snap.Build(rack: "QUICK");
        Assert.Null(_flow.Tick(At(1.0)));
        var next = _flow.Tick(At(1.6));
        Assert.NotNull(next);
        Assert.Contains("Rack: Q U I C K", next!.Context);
    }

    [Fact]
    public void Stale_ActionIsDroppedAfterRevalidation()
    {
        OpenBuild();
        var v = _flow.Validate("type_word", Of(("word", "FIRE")));
        Assert.NotNull(v.Command);
        _game.BuildPhase = Snap.Build(rack: "FIR");
        _flow.Execute(v.Command!);
        Assert.Empty(_game.Executed);
        Assert.False(_flow.HasOpenDecision);
        var m = Assert.Single(_flow.TakeMessages());
        Assert.StartsWith("That didn't work: ", m.Text);
        Assert.Equal(new[] { m.Text.Substring("That didn't work: ".Length) }, _game.Rejections);
    }

    [Fact]
    public void Stale_ScreenChangedBeforeExecute()
    {
        OpenBuild();
        _game.CurrentScreen = Screen.Wave;
        _flow.Execute(new StartWaveCommand());
        Assert.Empty(_game.Executed);
        Assert.Contains(_log.Warns, w => w.StartsWith("Dropped stale command"));
    }

    [Fact]
    public void GameRejection_GoesToOutbox()
    {
        OpenBuild();
        _game.NextResult = new CommandResult(false, "Too close to the river");
        _flow.Execute(new TypeWordCommand("FIRE"));
        Assert.Equal(new[] { new ContextMessage("That didn't work: Too close to the river", false) }, _flow.TakeMessages());
        Assert.Empty(_flow.TakeMessages());
        Assert.Equal(new[] { "Too close to the river" }, _game.Rejections);
    }

    [Fact]
    public void RejectionGoesToOutboxNotPrefix()
    {
        OpenBuild();
        _game.NextResult = new CommandResult(false, "Can't build there");
        _flow.Execute(new TypeWordCommand("FIRE"));
        _game.NextResult = new CommandResult(true, null);
        _flow.Tick(At(1));
        var next = _flow.Tick(At(2))!;
        Assert.Contains(new ContextMessage("That didn't work: Can't build there", false), _flow.TakeMessages());
        Assert.DoesNotContain("That didn't work", next.Context);
    }


    [Fact]
    public void NoDecisionOpensWhileBusy()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        _game.Busy = true;
        _flow.Tick(At(0));
        Assert.Null(_flow.Tick(At(1)));
        Assert.Null(_flow.Tick(At(2)));
        _game.Busy = false;
        Assert.Null(_flow.Tick(At(2.1)));
        Assert.NotNull(_flow.Tick(At(2.6)));
    }

    [Fact]
    public void BusyClosesOpenDecision()
    {
        OpenBuild();
        _game.Busy = true;
        _flow.Tick(At(1));
        Assert.False(_flow.HasOpenDecision);
        AssertError("That choice is no longer available.", _flow.Validate("start_wave", Of()));
    }

    [Fact]
    public void OutcomeIsSentOnceAfterBusyEnds()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        _game.Outcome = "Placed 'PUG'.";
        _flow.Tick(At(0));
        Assert.Equal(new[] { new ContextMessage("Placed 'PUG'.", false) }, _flow.TakeMessages());
        _flow.Tick(At(0.1));
        Assert.Empty(_flow.TakeMessages());
    }

    [Fact]
    public void ValidationFailureIsShownOnScreen()
    {
        OpenBuild();
        var v = _flow.Validate("x", Of());
        Assert.Equal(new[] { v.Error! }, _game.Rejections);
    }

    [Fact]
    public void NoLongerAvailableIsNotShownOnScreen()
    {
        _flow.Validate("start_wave", Of());
        Assert.Empty(_game.Rejections);
    }

    [Fact]
    public void Execute_RoundTripsEveryCommandKind()
    {
        _game.LevelSelect = new(null, null, []);
        _game.Loadout = new("STONE", null, [new("FIRE", true), new("RAIN", false)], 2);
        _game.Menu = new("M", null, [new("ok", "OK")]);
        _game.BuildPhase = Snap.Build(rack: "CK", typed: "QUI", inventory: ["RAIN"], upgrades: [new("rack", "Rack", "50 wood", true)]);
        var cases = new (Screen, GameCommand)[]
        {
            (Screen.BuildPhase, new TypeWordCommand("QUICK")),
            (Screen.BuildPhase, new SubmitWordCommand("QUI")),
            (Screen.BuildPhase, new ClearWordCommand()),
            (Screen.BuildPhase, new PickUpCommand("RAIN")),
            (Screen.Placing, new PlaceCommand("A1")),
            (Screen.Placing, new KeepHeldCommand()),
            (Screen.Placing, new AttachCommand("b1")),
            (Screen.BuildPhase, new BuyUpgradeCommand("rack")),
            (Screen.BuildPhase, new StartWaveCommand()),
            (Screen.LevelSelect, new ChooseLevelCommand("FIRE")),
            (Screen.Loadout, new LoadoutAddCommand("RAIN")),
            (Screen.Loadout, new LoadoutRemoveCommand("FIRE")),
            (Screen.Loadout, new LoadoutConfirmCommand()),
            (Screen.Popup, new MenuChooseCommand("ok")),
        };
        var t = 0.0;
        foreach (var (screen, command) in cases)
        {
            _game.CurrentScreen = screen;
            if (command is AttachCommand) _game.Placement = Snap.Placing(kind: WordKind.Modifier, attach: ["b1"]);
            _flow.Tick(At(t += 10));
            Assert.NotNull(_flow.Tick(At(t += 2)));
            _flow.Execute(command);
            Assert.Equal(command, _game.Executed.Last());
        }
        Assert.Equal(cases.Length, _game.Executed.Count);
    }

    [Fact]
    public void Abandon_ReopensAfterStability()
    {
        OpenBuild();
        _flow.Abandon();
        Assert.False(_flow.HasOpenDecision);
        Assert.Null(_flow.Tick(At(1)));
        Assert.NotNull(_flow.Tick(At(1.6)));
    }


    [Fact]
    public void ObserveOnly_DoesNotDismissTutorials()
    {
        var flow = new FlowController(_game, _log, autoDismiss: false);
        _game.CurrentScreen = Screen.Tutorial;
        flow.Tick(At(0));
        flow.Tick(At(1));
        flow.Tick(At(5));
        Assert.Empty(_game.Executed);
        Assert.Single(_log.Infos, m => m.StartsWith("[diagnostic] would dismiss"));
    }

    private void OpenPlacing(double at = 0)
    {
        _game.CurrentScreen = Screen.Placing;
        _flow.Tick(At(at));
        Assert.NotNull(_flow.Tick(At(at + 1.5)));
    }

    [Fact]
    public void PlacingWaitsForDwell()
    {
        _game.CurrentScreen = Screen.Placing;
        _flow.Tick(At(0));
        Assert.Null(_flow.Tick(At(1.0)));
        Assert.IsType<PlacementDecision>(_flow.Tick(At(1.5)));
    }

    [Fact]
    public void PlacingDwellIsConfigurable()
    {
        var flow = new FlowController(_game, _log, placingDwell: TimeSpan.FromSeconds(3));
        _game.CurrentScreen = Screen.Placing;
        flow.Tick(At(0));
        Assert.Null(flow.Tick(At(2.9)));
        Assert.IsType<PlacementDecision>(flow.Tick(At(3)));
    }

    [Fact]
    public void PlaceDropsWhenSlotNoLongerValid()
    {
        OpenPlacing();
        var v = _flow.Validate("place", Of(("target", "g1-c4")));
        _game.Blocked.Add(new Cell(12, 10));
        _flow.Execute(v.Command!);
        Assert.Empty(_game.Executed);
        Assert.Equal(new[] { new ContextMessage("That spot is no longer free.", false) }, _flow.TakeMessages());
        Assert.Equal(new[] { "That spot is no longer free." }, _game.Rejections);
        Assert.False(_flow.HasOpenDecision);
    }

    [Fact]
    public void PlaceDropsWhenOptionVanished()
    {
        OpenPlacing();
        var v = _flow.Validate("place", Of(("target", "g1-c4")));
        _game.Placement = Snap.Placing(options: [new("A1", new Cell(2, 30), "Sector A1")]);
        _flow.Execute(v.Command!);
        Assert.Empty(_game.Executed);
        Assert.Equal(new[] { new ContextMessage("That spot is no longer free.", false) }, _flow.TakeMessages());
    }

    [Fact]
    public void PlaceExecutesWhenStillFree()
    {
        OpenPlacing();
        _flow.Execute(_flow.Validate("place", Of(("target", "A1"))).Command!);
        Assert.Equal(new GameCommand[] { new PlaceCommand("A1") }, _game.Executed);
    }

    [Fact]
    public void GuideSentOnceBeforeFirstDecision()
    {
        _game.CurrentScreen = Screen.LevelSelect;
        _flow.Tick(At(0));
        Assert.Empty(_flow.TakeMessages());
        Assert.NotNull(_flow.Tick(At(1)));
        Assert.Equal(new[] { new ContextMessage(Guide.Text, true) }, _flow.TakeMessages());

        _flow.Execute(new ChooseLevelCommand("FIRE"));
        _flow.Tick(At(2));
        Assert.NotNull(_flow.Tick(At(3)));
        Assert.Empty(_flow.TakeMessages());
    }

    [Fact]
    public void TipsFollowGuideOnceWhenEnabled()
    {
        var flow = new FlowController(_game, _log, sendTips: true);
        _game.CurrentScreen = Screen.LevelSelect;
        flow.Tick(At(0));
        Assert.NotNull(flow.Tick(At(1)));
        Assert.Equal(new[] { new ContextMessage(Guide.Text, true), new ContextMessage(Guide.Tips, true) }, flow.TakeMessages());

        flow.Execute(new ChooseLevelCommand("FIRE"));
        flow.Tick(At(2));
        Assert.NotNull(flow.Tick(At(3)));
        Assert.Empty(flow.TakeMessages());
    }

    [Fact]
    public void GuideNotSentForMenus()
    {
        _game.Menu = new("Menu", null, [new("ok", "OK")]);
        _game.CurrentScreen = Screen.MainMenu;
        _flow.Tick(At(0));
        Assert.NotNull(_flow.Tick(At(1)));
        Assert.Empty(_flow.TakeMessages());
    }

    [Fact]
    public void GuideNotResentAfterAbandon()
    {
        OpenBuild();
        _flow.TakeMessages();
        _flow.Abandon();
        _flow.Tick(At(1));
        Assert.NotNull(_flow.Tick(At(2)));
        Assert.Empty(_flow.TakeMessages());
    }

    [Fact]
    public void LevelNoteOncePerSerial()
    {
        _game.CurrentScreen = Screen.BuildPhase;
        _flow.Tick(At(0));
        _flow.Tick(At(0.6));
        var first = _flow.TakeMessages();
        Assert.Equal(new[] { new ContextMessage(Guide.Text, true), new ContextMessage(Guide.LevelNote(_game.BuildPhase), true) }, first);

        _flow.Execute(new StartWaveCommand());
        _flow.Tick(At(1));
        _flow.Tick(At(2));
        Assert.Empty(_flow.TakeMessages());

        _game.BuildPhase = Snap.Build(serial: 2);
        _flow.Execute(new StartWaveCommand());
        _flow.Tick(At(3));
        _flow.Tick(At(4));
        Assert.Equal(new[] { new ContextMessage(Guide.LevelNote(_game.BuildPhase), true) }, _flow.TakeMessages());
    }

    [Fact]
    public void ChooseSuggestedLevel_RevalidatesAndExecutes()
    {
        _game.LevelSelect = new(null, null, [new("FIRE", "easy", false)]);
        _game.CurrentScreen = Screen.LevelSelect;
        _flow.Tick(At(0));
        _flow.Tick(At(1));
        var v = _flow.Validate("choose_suggested_level", Of(("level", "FIRE")));
        _flow.Execute(v.Command!);
        Assert.Equal(new GameCommand[] { new ChooseLevelCommand("FIRE") }, _game.Executed);
    }
}
