using System;
using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Decisions;

/// <summary>Opens while a typed or picked-up word is on the cursor; only placing or keeping it is offered.</summary>
public sealed class PlacementDecision : IDecision
{
    private readonly PlacementSnapshot _s;

    public PlacementDecision(PlacementSnapshot s)
    {
        _s = s;
        Context = ContextWriter.Placement(s);
        var actions = new List<ActionSpec>();
        if (IsModifier)
        {
            if (s.AttachTargets.Count > 0)
                actions.Add(new("attach", $"Attach {s.Word} to one of your buildings.", [Args.Choice("building", s.AttachTargets)]));
        }
        else if (s.Options.Count > 0 && s.BlockedReason == null)
        {
            actions.Add(new("place", $"Place {s.Word} at a grid slot (like g1-c4), beside a node, or in a sector.", [Args.Text("target")]));
        }
        actions.Add(new("keep_held", $"Put {s.Word} back in your held words for later.", []));
        Actions = actions;
    }

    private bool IsModifier => _s.Kind == WordKind.Modifier;

    public string Context { get; }
    public string ForceQuery => $"You're holding {_s.Word}. Place it, or keep it held for later.";
    public IReadOnlyList<ActionSpec> Actions { get; }

    public Cell? AnchorOf(string optionId) => _s.Options.FirstOrDefault(o => o.Id == optionId)?.Anchor;

    public Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args)
    {
        if (Actions.All(a => a.Name != actionName)) return Args.UnknownAction(actionName);
        switch (actionName)
        {
            case "place":
            {
                var raw = Args.Get(args, "target");
                if (raw == null) return Args.Missing("target");
                var option = _s.Options.FirstOrDefault(o => string.Equals(o.Id, raw, StringComparison.OrdinalIgnoreCase));
                return option != null ? Validation.Ok(new PlaceCommand(option.Id)) : Args.UnknownChoice("target", raw);
            }
            case "attach":
            {
                var raw = Args.Get(args, "building");
                if (raw == null) return Args.Missing("building");
                var id = _s.AttachTargets.FirstOrDefault(t => string.Equals(t, raw, StringComparison.OrdinalIgnoreCase));
                return id != null ? Validation.Ok(new AttachCommand(id)) : Args.UnknownChoice("building", raw);
            }
            default:
                return Validation.Ok(new KeepHeldCommand());
        }
    }
}
