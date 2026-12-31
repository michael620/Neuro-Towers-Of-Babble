using System.Collections.Generic;
using SticksAndStones.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace NeuroTowersOfBabble.Game;

/// <summary>First-time tips, the intro, and notice panels: detected and dismissed with the game's own buttons and methods.</summary>
internal sealed class Tutorials
{
    private readonly Instances _i;

    public Tutorials(Instances i) => _i = i;

    private static FirstTimeExperienceUI? Fte => Refl.GetStatic<FirstTimeExperienceUI?>(typeof(FirstTimeExperienceUI), "_inst");

    /// <summary>Tip panel, and the button that closes it. Order matters: the first open one is dismissed first.</summary>
    private static IEnumerable<(GameObject? Tip, Button? Button)> LevelTips(FirstTimeExperienceUI f)
    {
        yield return (f.tutorialOptionsTooltip, f.noTutorialsButton);
        yield return (f.basicsPg1, f.basicsPg1NextButton);
        yield return (f.basicsPg2, f.basicsPg2NextButton);
        yield return (f.basicsPgEnemies, f.basicsPgEnemiesNextButton);
        yield return (f.basicsPgSpawns, f.basicsPgSpawnsNextButton);
        yield return (f.basicsPg3, f.basicsPg3NextButton);
        yield return (f.startWaveTooltip, f.startWaveDismissButton);
        yield return (f.earnEnoughResources, f.earnEnoughResourcesDismissButton);
        yield return (f.afterFirstWave, f.afterFirstWaveDismissButton);
    }

    private static IEnumerable<(GameObject? Tip, Button? Button)> MetaTips(FirstTimeExperienceUI f)
    {
        yield return (f.librarianCardTip, f.librarianCardTipDismissButton);
        yield return (f.librarianCardTip2, f.librarianCardTip2DismissButton);
        yield return (f.lexiconTip, f.lexiconTipDismissButton);
        yield return (f.lexiconTip2, f.lexiconTip2DismissButton);
    }

    public bool AnyLevelTipOpen => FirstOpen(true) != null;
    public bool AnyMetaTipOpen => FirstOpen(false) != null;

    public bool OnRankBoard(MetaController meta) => Refl.Get<object>(meta, "_screen").ToString() == "RankBoard";

    private static Button? FirstOpen(bool inLevel)
    {
        var f = Fte;
        if (f == null) return null;
        foreach (var (tip, button) in inLevel ? LevelTips(f) : MetaTips(f))
            if (tip != null && tip.activeInHierarchy && button != null && button.isActiveAndEnabled)
                return button;
        return null;
    }

    /// <summary>Dismisses the topmost tutorial or notice. Returns what was dismissed, or null when nothing was.</summary>
    public string? DismissOne()
    {
        if (IntroCinematic.Active)
        {
            var intro = Object.FindFirstObjectByType<IntroCinematic>();
            if (intro == null) return null;
            Refl.Call(intro, "Finish");
            return "intro cinematic";
        }

        var tip = FirstOpen(SticksAndStones.Meta.LevelContext.InLevel) ?? FirstOpen(false);
        if (tip != null)
        {
            tip.onClick.Invoke();
            return $"tip ({tip.name})";
        }

        if (MasteryNoticeUI.Open)
        {
            var notice = Object.FindFirstObjectByType<MasteryNoticeUI>();
            if (notice != null) Refl.Call(notice, "Dismiss");
            else WordMastery.PopNotice();
            return "mastery notice";
        }
        if (RankUpUI.Open)
        {
            var rank = Object.FindFirstObjectByType<RankUpUI>();
            if (rank == null) return null;
            Refl.Call(rank, "Dismiss");
            return "rank-up notice";
        }
        if (PantheonUI.Open) { PantheonUI.Close(); return "pantheon"; }
        if (ProfileUI.Open) { ProfileUI.Close(); return "profile"; }
        if (LeaderboardUI.ModalOpen) { LeaderboardUI.HandleEscape(); return "leaderboard"; }

        var meta = _i.Meta;
        if (meta != null && meta.TalentsOpen) { meta.CloseTalents(); return "talents"; }
        if (meta != null && OnRankBoard(meta)) { Refl.Call(meta, "BackToVoid"); return "rank board"; }
        return null;
    }
}
