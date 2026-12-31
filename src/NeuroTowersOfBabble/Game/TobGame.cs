using NeuroTowersOfBabble.Core;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Game.Readers;

namespace NeuroTowersOfBabble.Game;

/// <summary>The only <see cref="IGame"/> implementation; everything it touches is a Towers of Babble class.</summary>
public sealed class TobGame : IGame
{
    private readonly Instances _i = new();
    private readonly ScreenDetector _screens;
    private readonly Tutorials _tutorials;
    private readonly BuildPhaseReader _build;
    private readonly MetaReaders _meta;
    private readonly MenuReader _menu;
    private readonly PlacementReader _placement;
    private readonly WaveStatusReader _waveStatus;
    private readonly CommandExecutor _executor;
    private readonly TypingRunner _runner;
    private readonly ILog _log;

    public TobGame(ILog log, float lettersPerSecond = TypingRunner.DefaultLettersPerSecond)
    {
        _log = log;
        _tutorials = new Tutorials(_i);
        _screens = new ScreenDetector(_i, _tutorials);
        _build = new BuildPhaseReader(_i);
        _meta = new MetaReaders(_i);
        _menu = new MenuReader(_i);
        _placement = new PlacementReader(_i, _build);
        _waveStatus = new WaveStatusReader(_i, _build);
        _runner = new TypingRunner(log, lettersPerSecond);
        _executor = new CommandExecutor(_i, _build, _placement, _menu, _tutorials, _runner);
    }

    public Screen CurrentScreen => _screens.Detect();

    public BuildPhaseSnapshot ReadBuildPhase() => _build.Read();
    public LevelSelectSnapshot ReadLevelSelect() => _meta.ReadLevelSelect();
    public LoadoutSnapshot ReadLoadout() => _meta.ReadLoadout();
    public MenuSnapshot ReadMenu() => _menu.Read();
    public PlacementSnapshot ReadPlacement() => _placement.Read();
    public bool CanPlaceHeldAt(Cell anchor) => _placement.CanPlaceHeldAt(anchor);

    /// <summary>Null outside combat.</summary>
    /// <remarks>WaveState stays Combat after a lost level while the level tears down, so the screen decides.</remarks>
    public WaveStatus? ReadWaveStatus() => CurrentScreen == Screen.Wave ? _waveStatus.Read() : null;

    public bool Busy => _runner.Busy;
    public string? TakeOutcome() => _runner.TakeOutcome();

    /// <summary>Advances a typing job; call every frame.</summary>
    public void Tick(float now) => _runner.Tick(now);

    public void ShowRejection(string reason)
    {
        try
        {
            _executor.ShowRejection(reason);
        }
        catch (System.Exception e)
        {
            _log.Warn($"[reject] couldn't show '{reason}': {e.Message}");
        }
    }

    public CommandResult Execute(GameCommand command)
    {
        try
        {
            return _executor.Execute(command);
        }
        catch (System.Exception e)
        {
            _log.Warn($"[execute] {command} threw: {e}");
            return new CommandResult(false, "The mod hit an error doing that. Try something else.");
        }
    }
}
