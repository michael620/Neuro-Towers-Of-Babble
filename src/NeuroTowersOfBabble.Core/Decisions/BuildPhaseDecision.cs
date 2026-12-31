using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;
using NeuroTowersOfBabble.Core.Words;

namespace NeuroTowersOfBabble.Core.Decisions;

public sealed class BuildPhaseDecision : IDecision
{
    private readonly BuildPhaseSnapshot _s;

    public BuildPhaseDecision(BuildPhaseSnapshot s)
    {
        _s = s;
        Context = ContextWriter.BuildPhase(s);
        Actions = BuildActions();
    }

    public BuildPhaseSnapshot Snapshot => _s;

    public string Context { get; }

    public string ForceQuery => _s.Typed.Length is > 0 and < 3
        ? $"It's the build phase and you've typed {_s.Typed}, too short to submit. Type a longer word, clear it, pick up a held word, buy an upgrade, or start the next wave."
        : _s.Typed.Length > 0
        ? $"It's the build phase and you've typed {_s.Typed}. Submit it, clear it, type a different word, pick up a held word, buy an upgrade, or start the next wave."
        : "It's the build phase. Type a word, pick up a held word, buy an upgrade, or start the next wave when you're ready.";

    /// <summary>The game refuses shorter words and returns the typed letters, so a partial word is only held.</summary>
    private bool CanSubmit => _s.Typed.Length >= 3;

    /// <summary>Typing a new word first returns the typed letters to the rack, so both count.</summary>
    private IReadOnlyList<char> AllLetters => _s.Rack.Concat(_s.Typed).ToList();

    public IReadOnlyList<ActionSpec> Actions { get; }

    private IReadOnlyList<string> AffordableUpgradeIds =>
        _s.Upgrades.Where(u => u.Affordable).Select(u => u.Id).ToList();

    private IReadOnlyList<ActionSpec> BuildActions()
    {
        var actions = new List<ActionSpec>();
        if (AllLetters.Count > 0)
            actions.Add(new("type_word", "Type a word from your rack without submitting it. The game previews what it will make. Replaces any word you've already typed.", [Args.Text("word")]));
        if (_s.Typed.Length > 0)
        {
            if (CanSubmit) actions.Add(new("submit_word", $"Submit {_s.Typed} to the game. If it's accepted, it goes on your cursor to place.", []));
            actions.Add(new("clear_word", $"Clear {_s.Typed} and return its letters to your rack.", []));
        }
        if (_s.Inventory.Count > 0)
            actions.Add(new("pick_up", "Pick up one of your held words to place it.", [Args.Choice("word", _s.Inventory)]));
        var affordable = AffordableUpgradeIds;
        if (affordable.Count > 0)
            actions.Add(new("buy_upgrade", "Buy one of the available upgrades.", [Args.Choice("upgrade", affordable)]));
        if (_s.CanStartWave)
            actions.Add(new("start_wave", "Finish building and start the next wave.", []));
        return actions;
    }

    public Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args)
    {
        if (actionName is "type_word" or "start_wave" or "submit_word" or "clear_word" && Actions.All(a => a.Name != actionName))
            return Args.UnknownAction(actionName);
        switch (actionName)
        {
            case "type_word":
            {
                var raw = Args.Get(args, "word");
                if (raw == null) return Args.Missing("word");
                var w = WordCheck.Normalize(raw);
                var untypeable = WordCheck.UntypeableError(w);
                if (untypeable != null) return Validation.Fail(untypeable);
                var missing = WordCheck.Missing(w, AllLetters);
                return missing.Count > 0
                    ? Validation.Fail($"You don't have the letters for '{w}': missing {string.Join(", ", missing)}.")
                    : Validation.Ok(new TypeWordCommand(w));
            }
            case "submit_word":
                return Validation.Ok(new SubmitWordCommand(_s.Typed));
            case "clear_word":
                return Validation.Ok(new ClearWordCommand());
            case "pick_up":
            {
                var raw = Args.Get(args, "word");
                if (raw == null) return Args.Missing("word");
                var w = WordCheck.Normalize(raw);
                return _s.Inventory.Contains(w) ? Validation.Ok(new PickUpCommand(w)) : Args.UnknownChoice("word", w);
            }
            case "buy_upgrade":
            {
                var id = Args.Get(args, "upgrade");
                if (id == null) return Args.Missing("upgrade");
                return AffordableUpgradeIds.Contains(id)
                    ? Validation.Ok(new BuyUpgradeCommand(id))
                    : Validation.Fail($"Unknown or unaffordable upgrade '{id}'.");
            }
            case "start_wave":
                return Validation.Ok(new StartWaveCommand());
            default:
                return Args.UnknownAction(actionName);
        }
    }
}
