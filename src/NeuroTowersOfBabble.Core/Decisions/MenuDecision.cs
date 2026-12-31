using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;

namespace NeuroTowersOfBabble.Core.Decisions;

/// <summary>Popups, drafts, and the level won/lost screens.</summary>
public sealed class MenuDecision : IDecision
{
    private readonly IReadOnlyList<string> _ids;

    public MenuDecision(MenuSnapshot s)
    {
        _ids = s.Options.Select(o => o.Id).ToList();
        Context = ContextWriter.Menu(s);
        Actions = _ids.Count == 0
            ? []
            : [new ActionSpec("choose_option", "Choose one of the options on screen.", [Args.Choice("option", _ids)])];
    }

    public string Context { get; }
    public string ForceQuery => "Choose an option.";
    public IReadOnlyList<ActionSpec> Actions { get; }

    public Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args)
    {
        if (actionName != "choose_option") return Args.UnknownAction(actionName);
        var id = Args.Get(args, "option");
        if (id == null) return Args.Missing("option");
        return _ids.Contains(id) ? Validation.Ok(new MenuChooseCommand(id)) : Args.UnknownChoice("option", id);
    }
}
