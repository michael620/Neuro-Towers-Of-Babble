namespace NeuroTowersOfBabble.Core.Model;

public abstract record GameCommand;
public record TypeWordCommand(string Word) : GameCommand;
public record SubmitWordCommand(string Word) : GameCommand;
public record ClearWordCommand : GameCommand;
public record PlaceCommand(string OptionId) : GameCommand;
public record AttachCommand(string BuildingId) : GameCommand;
public record KeepHeldCommand : GameCommand;
public record PickUpCommand(string Word) : GameCommand;
public record BuyUpgradeCommand(string UpgradeId) : GameCommand;
public record StartWaveCommand : GameCommand;
public record ChooseLevelCommand(string Word) : GameCommand;
public record LoadoutAddCommand(string Word) : GameCommand;
public record LoadoutRemoveCommand(string Word) : GameCommand;
public record LoadoutConfirmCommand : GameCommand;
public record MenuChooseCommand(string OptionId) : GameCommand;
public record DismissCommand : GameCommand;
