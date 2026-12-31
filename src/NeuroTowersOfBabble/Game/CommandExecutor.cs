using System;
using System.Linq;
using NeuroTowersOfBabble.Core.Model;
using NeuroTowersOfBabble.Game.Readers;
using SticksAndStones.Data;
using SticksAndStones.Game;
using SticksAndStones.Meta;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game;

/// <summary>
/// Runs each command through the same GameController/MetaController calls the UI makes.
/// Typing plays out letter by letter on screen, so the game itself judges every word and shows its own messages.
/// </summary>
internal sealed class CommandExecutor
{
    private const string HeldNote = " The word is back in your held words.";

    private readonly Instances _i;
    private readonly BuildPhaseReader _build;
    private readonly PlacementReader _placement;
    private readonly MenuReader _menu;
    private readonly Tutorials _tutorials;
    private readonly TypingRunner _runner;

    private readonly Action<GameController, Vector2Int> _tryPlaceStructure =
        Refl.Delegate<Action<GameController, Vector2Int>>(typeof(GameController), "TryPlaceStructure");
    private readonly Action<GameController, Vector3> _tryDropModifier =
        Refl.Delegate<Action<GameController, Vector3>>(typeof(GameController), "TryDropModifier");

    public CommandExecutor(Instances i, BuildPhaseReader build, PlacementReader placement, MenuReader menu, Tutorials tutorials, TypingRunner runner)
    {
        _i = i;
        _build = build;
        _placement = placement;
        _menu = menu;
        _tutorials = tutorials;
        _runner = runner;
    }

    public CommandResult Execute(GameCommand command) => command switch
    {
        TypeWordCommand c => TypeWord(c.Word),
        SubmitWordCommand c => SubmitWord(c.Word),
        ClearWordCommand => ClearWord(),
        PlaceCommand c => Place(c.OptionId),
        AttachCommand c => Attach(c.BuildingId),
        KeepHeldCommand => KeepHeld(),
        PickUpCommand c => PickUp(c.Word),
        BuyUpgradeCommand c => BuyUpgrade(c.UpgradeId),
        StartWaveCommand => StartWave(),
        ChooseLevelCommand c => ChooseLevel(c.Word),
        LoadoutAddCommand c => ToggleLoadout(c.Word, wantIn: true),
        LoadoutRemoveCommand c => ToggleLoadout(c.Word, wantIn: false),
        LoadoutConfirmCommand => Confirm(),
        MenuChooseCommand c => ChooseOption(c.OptionId),
        DismissCommand => Dismiss(),
        _ => Fail($"Unsupported command {command}"),
    };

    private static CommandResult Ok() => new(true, null);
    private static CommandResult Fail(string reason) => new(false, reason);

    private CommandResult TypeWord(string word)
    {
        var gc = _i.RequireGc();
        if (gc.PlacingOrMoving) return Fail("Something is already on your cursor.");
        Refl.Set(gc, "_message", "");
        Refl.Call(gc, "ReturnStaging");

        var steps = word.Select(c => (Func<bool>)(() =>
        {
            var g = _i.Gc;
            if (g == null) return false;
            var before = g.StagedLetters.Count;
            g.UIStageLetter(c);
            return g.StagedLetters.Count > before;
        })).ToList();

        _runner.Start(steps, () =>
        {
            var g = _i.Gc;
            if (g == null) return "The level ended before the word was typed.";
            if (Same(Typed(g), word)) return $"Typed '{word}'. It isn't submitted yet.";
            var msg = Message(g);
            if (g.StagedLetters.Count > 0) Refl.Call(g, "ReturnStaging");
            return "That didn't work: " + msg;
        });
        return Ok();
    }

    private CommandResult SubmitWord(string word)
    {
        var gc = _i.RequireGc();
        if (!Same(Typed(gc), word)) return Fail($"'{word}' is no longer typed.");
        Refl.Set(gc, "_message", "");
        gc.UISubmitWord();
        var pending = Pending(gc);
        if (pending != null && Same(pending.word, word))
        {
            _runner.Report($"Submitted '{word}'. It's on your cursor.");
            return Ok();
        }
        // On a refusal the game has already returned the letters to the rack.
        return Fail(Message(gc));
    }

    private CommandResult ClearWord()
    {
        var gc = _i.RequireGc();
        Refl.Call(gc, "ReturnStaging");
        return gc.StagedLetters.Count == 0 ? Ok() : Fail("The game didn't clear the typed letters.");
    }

    private static string Typed(GameController gc) => new(gc.StagedLetters.ToArray());

    private CommandResult Place(string optionId)
    {
        var gc = _i.RequireGc();
        if (!_placement.Anchors.TryGetValue(optionId, out var anchor)) return Fail("That spot is no longer free.");
        var pending = Pending(gc);
        if (pending == null) return Fail("Nothing is on your cursor.");
        var word = pending.word;
        return Run(() =>
        {
            var g = _i.RequireGc();
            Refl.Set(g, "_message", "");
            _tryPlaceStructure(g, anchor);
            var placed = Building.All.FirstOrDefault(b => b != null && b.Base != null && b.Anchor == anchor && Same(b.Base.word, word));
            if (placed == null) return ReturnHeld(g);
            CameraPan.ShowPoint(g, placed.transform.position);
            return new CommandResult(true, Message(g));
        });
    }

    private CommandResult Attach(string buildingId)
    {
        var gc = _i.RequireGc();
        if (!_build.Buildings.TryGetValue(buildingId, out var building) || building == null)
            return Fail($"Building '{buildingId}' is gone.");
        if (Pending(gc) == null) return Fail("Nothing is on your cursor.");

        return Run(() =>
        {
            var g = _i.RequireGc();
            if (building == null) return ReturnHeld(g);
            var before = building.AttachedModCount;
            Refl.Set(g, "_message", "");
            _tryDropModifier(g, building.transform.position);
            return building.AttachedModCount > before ? new CommandResult(true, Message(g)) : ReturnHeld(g);
        });
    }

    /// <summary>Drops the held word. A successful drop reports the game's message.</summary>
    private CommandResult Run(Func<CommandResult> drop)
    {
        var r = drop();
        if (r.Ok) _runner.Report(r.Reason ?? "Done.");
        return r.Ok ? Ok() : r;
    }

    private CommandResult ReturnHeld(GameController gc)
    {
        var msg = Message(gc);
        if (Pending(gc) != null) Refl.Call(gc, "ReturnPending");
        return Fail(msg + HeldNote);
    }

    private CommandResult KeepHeld()
    {
        var gc = _i.RequireGc();
        if (Pending(gc) == null) return Ok();
        Refl.Call(gc, "ReturnPending");
        _runner.Report(Message(gc));
        return Ok();
    }

    private CommandResult PickUp(string word)
    {
        var gc = _i.RequireGc();
        if (gc.PlacingOrMoving) return Fail("Something is already on your cursor.");
        var index = BuildPhaseReader.Inventory(gc).FindIndex(d => Same(d.word, word));
        if (index < 0) return Fail($"'{word}' isn't held.");
        gc.UIPickUp(index);
        var pending = Pending(gc);
        return pending != null && Same(pending.word, word) ? Ok() : Fail(Message(gc));
    }

    private CommandResult BuyUpgrade(string id)
    {
        var gc = _i.RequireGc();
        switch (id)
        {
            case "rack" when gc.CanBuyRackUpgrade: gc.UIBuyRackUpgrade(); return Ok();
            case "harvest" when gc.CanBuyHarvestUpgrade: gc.UIBuyHarvestUpgrade(); return Ok();
            case "relic" when gc.CanBuyRelic: gc.UIBuyRelic(); return Ok();
            case "letters" when gc.CanBuyCrystalUpgrade: gc.UIBuyCrystalUpgrade(); return Ok();
            case "reroll" when gc.CanRerollRack: gc.UIRerollRack(); return Ok();
            default: return Fail($"You can't buy '{id}' right now.");
        }
    }

    private CommandResult StartWave()
    {
        var waves = _i.RequireWaves();
        if (!waves.CanStartWave)
            return Fail(Building.All.Count == 0 ? "Place a building before starting the wave." : "The game won't start the wave right now.");
        waves.UIStartWave();
        return WaveState.Current == WaveState.Phase.Combat ? Ok() : Fail("The wave didn't start.");
    }

    private CommandResult ChooseLevel(string word)
    {
        if (FirstTimeExperienceUI.Active)
        {
            var fte = Fte();
            if (fte == null) return Fail("The first-level screen isn't ready.");
            Refl.Set(fte, "_typed", "");
            Refl.Call(fte, "RenderTyped");
            var steps = word.Select(c => (Func<bool>)(() =>
            {
                var f = Fte();
                if (f == null || !FirstTimeExperienceUI.Active) return false;
                var before = Refl.Get<string>(f, "_typed").Length;
                Refl.Call(f, "OnText", c);
                return Refl.Get<string>(f, "_typed").Length > before;
            })).ToList();
            steps.Add(() =>
            {
                var f = Fte();
                if (f == null || !FirstTimeExperienceUI.Active) return false;
                Refl.Call(f, "SubmitWord");
                return true;
            });
            _runner.Start(steps, () =>
            {
                var f = Fte();
                if (f == null || !FirstTimeExperienceUI.Active || Refl.Get<bool>(f, "_launching")) return $"Opened level {word}.";
                var err = f.errorText != null ? RichText.OneLine(f.errorText.text) : "";
                // A word that isn't VeryEasy shows a tooltip instead of the error line.
                if (err.Length == 0 && f.tooHardTooltip != null && f.tooHardTooltip.activeInHierarchy)
                {
                    var tip = string.Join(" ", f.tooHardTooltip.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
                        .Select(t => RichText.OneLine(t.text)).Where(t => t.Length > 0));
                    err = tip.Length > 0 ? tip : $"'{word}' is too hard for a first level; it needs an easy level.";
                }
                return "That didn't work: " + (err.Length > 0 ? err : "the game didn't open that level.");
            });
            return Ok();
        }

        var meta = _i.RequireMeta();
        Refl.Set(meta, "_typed", "");
        Refl.Set(meta, "_msg", "");
        var metaSteps = word.Select(c => (Func<bool>)(() =>
        {
            var m = _i.Meta;
            if (m == null) return false;
            var before = m.TypedWord.Length;
            Refl.Call(m, "OnText", c);
            return m.TypedWord.Length > before;
        })).ToList();
        metaSteps.Add(() =>
        {
            var m = _i.Meta;
            if (m == null) return false;
            Refl.Call(m, "Submit");
            return true;
        });
        _runner.Start(metaSteps, () =>
        {
            var m = _i.Meta;
            if (m == null) return "The screen changed before the level opened.";
            if (m.OnPreviewScreen) return $"Opened level {word}.";
            if (ConfirmDialogueUI.IsOpen) return "The game showed a dialog: " + DialogText();
            var msg = RichText.OneLine(Refl.Get<string?>(m, "_msg"));
            return "That didn't work: " + (msg.Length > 0 ? msg : "the game didn't open that level.");
        });
        return Ok();
    }

    private static FirstTimeExperienceUI? Fte() => Refl.GetStatic<FirstTimeExperienceUI?>(typeof(FirstTimeExperienceUI), "_inst");

    private static string DialogText()
    {
        var d = ConfirmDialogueUI.Current;
        if (d == null) return "";
        var title = d.titleText != null ? RichText.OneLine(d.titleText.text) : "";
        var body = d.messageText != null ? RichText.OneLine(d.messageText.text) : "";
        return title.Length > 0 ? $"{title}: {body}" : body;
    }

    /// <summary>Puts the reason in the game's own message line, where viewers see it.</summary>
    public void ShowRejection(string reason)
    {
        if (LevelContext.InLevel)
        {
            var gc = _i.Gc;
            if (gc != null) Refl.Call(gc, "Fail", reason);
        }
        else if (FirstTimeExperienceUI.Active)
        {
            var fte = Fte();
            if (fte != null && fte.errorText != null) fte.errorText.text = reason;
        }
        else if (_i.Meta != null)
        {
            Refl.Set(_i.Meta, "_msg", reason);
        }
    }

    private CommandResult ToggleLoadout(string word, bool wantIn)
    {
        var meta = _i.RequireMeta();
        meta.ToggleLoadout(word);
        var isIn = Enumerable.Range(0, meta.SlotCap).Any(i => meta.LoadoutAt(i) == word);
        return isIn == wantIn ? Ok() : Fail(wantIn ? "The game didn't add it; the loadout may be full." : "The game didn't remove it.");
    }

    private CommandResult Confirm()
    {
        _i.RequireMeta().RequestStartLevel();
        return Ok();
    }

    private CommandResult ChooseOption(string id)
    {
        if (!_menu.Actions.TryGetValue(id, out var act)) return Fail($"Option '{id}' is no longer available.");
        act();
        return Ok();
    }

    private CommandResult Dismiss()
    {
        var what = _tutorials.DismissOne();
        return what != null ? new CommandResult(true, what) : Fail("Nothing to dismiss.");
    }

    private static UnitDef? Pending(GameController gc) => Refl.Get<UnitDef?>(gc, "_pending");

    private static string Message(GameController gc)
    {
        var msg = RichText.OneLine(Refl.Get<string?>(gc, "_message"));
        return msg.Length > 0 ? msg : "The game didn't accept that.";
    }

    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
