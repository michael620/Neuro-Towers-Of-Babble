using System.Collections.Generic;
using NeuroTowersOfBabble.Core.Model;

namespace NeuroTowersOfBabble.Core.Decisions;

public interface IDecision
{
    string Context { get; }
    string ForceQuery { get; }
    IReadOnlyList<ActionSpec> Actions { get; }
    Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args);
}
