using System.Collections.Generic;

namespace NeuroTowersOfBabble.Core.Model;

public enum ParamKind { FreeText, Choice }

/// <summary><paramref name="Choices"/> is empty for FreeText params.</summary>
public record ParamSpec(string Name, ParamKind Kind, IReadOnlyList<string> Choices);

public record ActionSpec(string Name, string Description, IReadOnlyList<ParamSpec> Params);

/// <summary>Exactly one of <see cref="Command"/> and <see cref="Error"/> is non-null.</summary>
public record Validation(GameCommand? Command, string? Error)
{
    public static Validation Ok(GameCommand c) => new(c, null);
    public static Validation Fail(string e) => new(null, e);
}

public record CommandResult(bool Ok, string? Reason);
