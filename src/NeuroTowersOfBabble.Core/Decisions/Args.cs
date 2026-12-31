using System.Collections.Generic;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Decisions;

internal static class Args
{
    /// <summary>The trimmed value, or null when absent or blank.</summary>
    public static string? Get(IReadOnlyDictionary<string, string?> args, string name) =>
        args.TryGetValue(name, out var v) && !string.IsNullOrWhiteSpace(v) ? v!.Trim() : null;

    public static Validation Missing(string name) => Validation.Fail($"Missing required parameter '{name}'.");

    public static Validation UnknownChoice(string param, string value) =>
        Validation.Fail($"Unknown {param} '{value}'. Pick one of the options listed.");

    public static Validation UnknownAction(string name) => Validation.Fail($"Unknown action '{name}'.");

    public static ParamSpec Text(string name) => new(name, ParamKind.FreeText, []);

    public static ParamSpec Choice(string name, IReadOnlyList<string> choices) => new(name, ParamKind.Choice, choices);
}
