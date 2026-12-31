using System;
using HarmonyLib;
using SticksAndStones.Sim;
using UnityEngine;

namespace NeuroTowersOfBabble.Game.Patches;

[HarmonyPatch(typeof(WaveManager), "StartWave")]
internal static class StartWavePatch
{
    private static void Postfix(WaveManager __instance)
    {
        if (WaveState.Current == WaveState.Phase.Combat)
            GameEvents.Reporter?.WaveStarted(__instance.DisplayWave, DateTime.UtcNow);
    }
}

[HarmonyPatch(typeof(WaveBannerUI), nameof(WaveBannerUI.ShowWaveCleared))]
internal static class WaveClearedPatch
{
    private static void Postfix(int wave)
    {
        var waves = UnityEngine.Object.FindFirstObjectByType<WaveManager>();
        if (waves != null && waves.Won) GameEvents.Reporter?.LevelEnded(true, DateTime.UtcNow);
        else GameEvents.Reporter?.WaveEnded(wave, DateTime.UtcNow);
    }
}

[HarmonyPatch(typeof(WaveBannerUI), nameof(WaveBannerUI.ShowDefeated))]
internal static class DefeatedPatch
{
    private static void Postfix() => GameEvents.Reporter?.LevelEnded(false, DateTime.UtcNow);
}

[HarmonyPatch(typeof(WaveManager), "Announce")]
internal static class AnnouncePatch
{
    private static void Postfix(string text) => GameEvents.Reporter?.Announcement(RichText.OneLine(text), DateTime.UtcNow);
}

[HarmonyPatch(typeof(Quests), nameof(Quests.OnBuildingDestroyed))]
internal static class BuildingDestroyedPatch
{
    private static void Postfix(Building b)
    {
        if (b != null && b.Base != null)
            GameEvents.Reporter?.BuildingDestroyed(b.Base.word.ToUpperInvariant(), DateTime.UtcNow);
    }
}
