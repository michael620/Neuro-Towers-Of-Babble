using System.Collections.Generic;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Core.Text;
using NeuroTowersOfBabble.Core.Words;

namespace NeuroTowersOfBabble.Core.Decisions;

public sealed class LevelSelectDecision : IDecision
{
    private readonly IReadOnlyList<string> _suggested;

    public LevelSelectDecision(LevelSelectSnapshot s)
    {
        _suggested = s.Suggestions.Select(o => o.Word).ToList();
        Context = ContextWriter.LevelSelect(s);
        var actions = new List<ActionSpec>
        {
            new("choose_level", "Type a building noun to play it as a level.", [Args.Text("word")]),
        };
        if (_suggested.Count > 0)
            actions.Add(new("choose_suggested_level", "Play one of the levels suggested on screen.", [Args.Choice("level", _suggested)]));
        Actions = actions;
    }

    public string Context { get; }
    public string ForceQuery => "Pick the next level to play.";

    public IReadOnlyList<ActionSpec> Actions { get; }

    public Validation Validate(string actionName, IReadOnlyDictionary<string, string?> args)
    {
        string w;
        switch (actionName)
        {
            case "choose_level":
            {
                var raw = Args.Get(args, "word");
                if (raw == null) return Args.Missing("word");
                w = WordCheck.Normalize(raw);
                break;
            }
            case "choose_suggested_level":
            {
                var raw = Args.Get(args, "level");
                if (raw == null) return Args.Missing("level");
                w = WordCheck.Normalize(raw);
                if (!_suggested.Contains(w)) return Args.UnknownChoice("level", w);
                break;
            }
            default:
                return Args.UnknownAction(actionName);
        }
        var untypeable = WordCheck.UntypeableError(w);
        return untypeable != null ? Validation.Fail(untypeable) : Validation.Ok(new ChooseLevelCommand(w));
    }
}
