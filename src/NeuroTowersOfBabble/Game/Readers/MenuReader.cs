using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeuroTowersOfBabble.Core.Model;
using SticksAndStones.Game;
using SticksAndStones.Sim;
using TMPro;
using UnityEngine.UI;

namespace NeuroTowersOfBabble.Game.Readers;

/// <summary>Reads popups, drafts and the level-end screen as a list of options, remembering the game call behind each option.
/// Checks run in the same priority order as <see cref="ScreenDetector"/>.</summary>
internal sealed class MenuReader
{
    private const string WordChoicePrefix = "WordChoice_";

    private readonly Instances _i;

    public MenuReader(Instances i) => _i = i;

    /// <summary>The game action for each option id from the last read.</summary>
    public Dictionary<string, Action> Actions { get; } = new();

    public MenuSnapshot Read()
    {
        Actions.Clear();
        var options = new List<MenuOption>();
        void Option(string id, string label, Action act)
        {
            options.Add(new MenuOption(id, label));
            Actions[id] = act;
        }

        var popup = EndLevelPopUpUI.Up ? Refl.GetStatic<EndLevelPopUpUI?>(typeof(EndLevelPopUpUI), "_instance") : null;
        if (popup != null)
        {
            var won = _i.Waves?.Won ?? false;
            if (Usable(popup.retryButton)) Option("retry", "Retry this level", () => popup.retryButton.onClick.Invoke());
            if (Usable(popup.returnToVoidButton)) Option("return", "Return to the tower to pick a new level", () => popup.returnToVoidButton.onClick.Invoke());
            var title = RichText.OneLine(popup.levelClearedHeader?.text);
            var body = string.Join("\n", new[] { popup.levelClearedText?.text, popup.scoreLargeText?.text }
                .Select(RichText.Strip).Where(s => s.Length > 0));
            return new MenuSnapshot(title.Length > 0 ? title : won ? "Level won" : "Level lost", body.Length > 0 ? body : null, options);
        }

        var dialog = ConfirmDialogueUI.Current;
        if (dialog != null)
        {
            var used = new HashSet<string>();
            foreach (var b in dialog.GetComponentsInChildren<Button>().Where(Usable))
            {
                // AddWordChoices names each suggestion button this way; its click runs the dialog's pick callback.
                if (b.name.StartsWith(WordChoicePrefix, StringComparison.Ordinal))
                {
                    var word = b.name.Substring(WordChoicePrefix.Length).ToUpperInvariant();
                    var choice = b;
                    if (used.Add($"play-{word.ToLowerInvariant()}"))
                        Option($"play-{word.ToLowerInvariant()}", $"Play {word}", () => choice.onClick.Invoke());
                    continue;
                }
                var label = RichText.OneLine(b.GetComponentInChildren<TextMeshProUGUI>(true)?.text);
                if (label.Length == 0) label = b.name;
                var id = Slug(label);
                for (var n = 2; !used.Add(id); n++) id = $"{Slug(label)}_{n}";
                var button = b;
                Option(id, label, () => button.onClick.Invoke());
            }
            return new MenuSnapshot(RichText.OneLine(dialog.titleText?.text), Nullable(RichText.Strip(dialog.messageText?.text)), options);
        }

        var gc = _i.Gc;
        if (gc != null && gc.LetterDraftOpen)
        {
            for (var i = 0; i < gc.LetterDraftCount; i++)
            {
                if (!gc.TryGetLetterDraftSlot(i, out var s)) continue;
                var n = i;
                Option($"take_{i + 1}",
                    RichText.OneLine($"Letter {s.Letter} (worth {s.ScrabbleValue}, {s.InRack} in your rack): {s.UpgradeLabel}, {s.StatName} {s.StatValue}"),
                    () => gc.LetterDraftTake(n));
                if (s.CanReroll) Option($"reroll_{i + 1}", $"Reroll card {i + 1}", () => gc.LetterDraftReroll(n));
            }
            return new MenuSnapshot("Letter upgrade: take one card", null, options);
        }

        if (Relics.DraftOpen)
        {
            for (var i = 0; i < Relics.Offer.Length; i++)
            {
                var def = Relics.Offer[i];
                if (def == null) continue;
                var n = i;
                Option($"take_{i + 1}", RichText.OneLine($"{def.name}: {Relics.DescFor(def)}"), () => Relics.Pick(n));
            }
            if (Relics.CanRerollOffer) Option("reroll", "Reroll the relic offer", Relics.RerollOffer);
            return new MenuSnapshot("Relic draft: pick one relic", null, options);
        }

        if (gc != null && gc.QuestChoiceOpen)
        {
            Option("cards", "Take a quest reward card", gc.QuestChoicePickGlobal);
            return new MenuSnapshot("Quest complete: choose your reward", null, options);
        }

        if (gc != null && gc.QuestCardsOpen)
        {
            for (var i = 0; i < 3; i++)
            {
                if (!gc.TryGetQuestCardSlot(i, out var s)) continue;
                var n = i;
                Option($"take_{i + 1}", RichText.OneLine($"{s.StatName} {s.StatValue}"), () => gc.QuestCardTake(n));
                if (s.CanReroll) Option($"reroll_{i + 1}", $"Reroll card {i + 1}", () => gc.QuestCardReroll(n));
            }
            return new MenuSnapshot("Quest reward: take one card", null, options);
        }

        return new MenuSnapshot("Unrecognised popup", null, options);
    }

    private static bool Usable(Button? b) => b != null && b.isActiveAndEnabled && b.interactable;

    private static string? Nullable(string s) => s.Length > 0 ? s : null;

    private static string Slug(string label)
    {
        var s = Regex.Replace(label.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        return s.Length > 0 ? s : "option";
    }
}
