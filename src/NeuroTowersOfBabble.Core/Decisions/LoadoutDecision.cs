using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;
using NeuroTowersOfBabble.Core.Words;

namespace NeuroTowersOfBabble.Core.Decisions;

public sealed class LoadoutDecision : IDecision
{
    private readonly LoadoutSnapshot _s;
    private readonly IReadOnlyList<string> _inLoadout;

    public LoadoutDecision(LoadoutSnapshot s)
    {
        _s = s;
        _inLoadout = s.Collection.Where(c => c.InLoadout).Select(c => c.Word).ToList();
        Context = ContextWriter.Loadout(s);

        var actions = new List<ActionSpec>();
        if (!IsFull && s.Collection.Any(c => !c.InLoadout))
            actions.Add(new("add_to_loadout", "Add a building from your collection to your starting loadout.",
                [Args.Choice("word", s.Collection.Where(c => !c.InLoadout).Select(c => c.Word).ToList())]));
        if (_inLoadout.Count > 0)
            actions.Add(new("remove_from_loadout", "Remove a building from your starting loadout.", [Args.Choice("word", _inLoadout)]));
        actions.Add(new("confirm_loadout", "Confirm your loadout and start the level.", []));
        Actions = actions;
    }

    private bool IsFull => _inLoadout.Count >= _s.Slots;

    public string Context { get; }
    public string ForceQuery => "Choose your starting buildings, then confirm.";
    public IReadOnlyList<ActionSpec> Actions { get; }

    public Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args)
    {
        switch (actionName)
        {
            case "add_to_loadout":
            {
                var raw = Args.Get(args, "word");
                if (raw == null) return Args.Missing("word");
                var w = WordCheck.Normalize(raw);
                var item = _s.Collection.FirstOrDefault(c => c.Word == w);
                if (item == null) return Validation.Fail($"'{w}' isn't in your collection.");
                if (item.InLoadout) return Validation.Fail($"'{w}' is already in your loadout.");
                if (IsFull) return Validation.Fail("Your loadout is full. Remove a building first.");
                return Validation.Ok(new LoadoutAddCommand(w));
            }
            case "remove_from_loadout":
            {
                var raw = Args.Get(args, "word");
                if (raw == null) return Args.Missing("word");
                var w = WordCheck.Normalize(raw);
                return _inLoadout.Contains(w) ? Validation.Ok(new LoadoutRemoveCommand(w)) : Args.UnknownChoice("word", w);
            }
            case "confirm_loadout":
                return Validation.Ok(new LoadoutConfirmCommand());
            default:
                return Args.UnknownAction(actionName);
        }
    }
}
