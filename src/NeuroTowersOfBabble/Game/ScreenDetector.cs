using NeuroTowersOfBabble.Core.Model;
using SticksAndStones.Map;
using SticksAndStones.Meta;
using SticksAndStones.Sim;

namespace NeuroTowersOfBabble.Game;

/// <summary>Mirrors the priority order of the game's own context detector (DeckController.Context).</summary>
internal sealed class ScreenDetector
{
    private readonly Instances _i;
    private readonly Tutorials _tutorials;

    public ScreenDetector(Instances i, Tutorials tutorials)
    {
        _i = i;
        _tutorials = tutorials;
    }

    public Screen Detect()
    {
        if (LevelBuildIn.Blocking || WaveBannerUI.Blocking) return Screen.Loading;
        if (IntroCinematic.Active) return Screen.Tutorial;
        if (EscapeMenu.Open) return Screen.Paused;

        if (LevelContext.InLevel) return DetectInLevel();

        var fte = Refl.GetStatic<FirstTimeExperienceUI?>(typeof(FirstTimeExperienceUI), "_inst");
        if (FirstTimeExperienceUI.Active && fte != null && Refl.Get<bool>(fte, "_launching")) return Screen.Loading;
        if (ConfirmDialogueUI.IsOpen) return Screen.Popup;
        if (FirstTimeExperienceUI.Active) return Screen.LevelSelect;
        if (_tutorials.AnyMetaTipOpen) return Screen.Tutorial;

        var meta = _i.Meta;
        if (meta == null) return Screen.Loading;
        // The level-start fade still shows the old screen; a human's input is ignored there.
        if (Refl.Get<bool>(meta, "_launching")) return Screen.Loading;
        if (meta.StartConfirmOpen || meta.LockedPopupOpen) return Screen.Popup;
        if (MasteryNoticeUI.Open || RankUpUI.Open || PantheonUI.Open || ProfileUI.Open || LeaderboardUI.ModalOpen)
            return Screen.Tutorial;
        if (meta.OnVoidScreen) return Screen.LevelSelect;
        if (meta.OnPreviewScreen) return Screen.Loadout;
        if (meta.TalentsOpen || _tutorials.OnRankBoard(meta)) return Screen.Tutorial;
        return Screen.Unknown;
    }

    private Screen DetectInLevel()
    {
        var gc = _i.Gc;
        var waves = _i.Waves;
        if (gc == null || waves == null) return Screen.Loading;

        if (EndLevelPopUpUI.Up) return waves.Won ? Screen.LevelWon : Screen.LevelLost;
        if (waves.GameOver) return Screen.Loading;
        if (ConfirmDialogueUI.IsOpen) return Screen.Popup;
        if (_tutorials.AnyLevelTipOpen) return Screen.Tutorial;
        if (gc.LetterDraftOpen || Relics.DraftOpen || gc.QuestChoiceOpen || gc.QuestCardsOpen) return Screen.Popup;
        // Only a human can open these; leave them to the human.
        if (WaveManager.DangerConfirmOpen || gc.HintOpen) return Screen.Paused;
        if (WaveState.Current == WaveState.Phase.Combat) return Screen.Wave;
        return Refl.Get<SticksAndStones.Data.UnitDef?>(gc, "_pending") != null ? Screen.Placing : Screen.BuildPhase;
    }
}
