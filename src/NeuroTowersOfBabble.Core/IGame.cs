using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core;

public enum WordKind { NotAWord, Building, Modifier }

public interface ILog
{
    void Info(string m);
    void Warn(string m);
}

public interface IGame
{
    Screen CurrentScreen { get; }
    BuildPhaseSnapshot ReadBuildPhase();
    LevelSelectSnapshot ReadLevelSelect();
    LoadoutSnapshot ReadLoadout();

    /// <summary>Valid for Popup, LevelWon and LevelLost.</summary>
    MenuSnapshot ReadMenu();

    /// <summary>Valid for Placing.</summary>
    PlacementSnapshot ReadPlacement();

    /// <summary>Whether the held word could be placed with its footprint anchored here right now.</summary>
    bool CanPlaceHeldAt(Cell anchor);

    CommandResult Execute(GameCommand command);

    /// <summary>True while a command is still playing out on screen.</summary>
    bool Busy { get; }

    /// <summary>The finished command's result text, returned once and then null.</summary>
    string? TakeOutcome();

    /// <summary>Writes the reason into the game's on-screen message line.</summary>
    void ShowRejection(string reason);
}
