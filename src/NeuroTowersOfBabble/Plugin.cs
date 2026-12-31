using System;
using BepInEx;
using HarmonyLib;
using NeuroTowersOfBabble.Core.Flow;
using NeuroTowersOfBabble.Game;
using NeuroTowersOfBabble.Neuro;
using NeuroSdk;
using UnityEngine;

namespace NeuroTowersOfBabble;

[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Guid = "neuro.towersofbabble";
    public const string Name = "Neuro Towers of Babble";
    public const string Version = "0.1.0";
    public const string GameName = "Towers of Babble";

    private void Awake()
    {
        var log = new NeuroLog(Logger);
        log.Info($"{Name} {Version} starting; game version {Application.version}");
        NeuroSdkSetup.Initialize(GameName);
        new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);

        var mode = Config.Bind("General", "Mode", RunMode.Play,
            "Play: Neuro gets actions on every screen. Diagnostic: only log what would be offered (no actions registered).").Value;
        var lettersPerSecond = Config.Bind("General", "LettersPerSecond", TypingRunner.DefaultLettersPerSecond,
            "How many letters Neuro types per second.").Value;
        var placingDelay = Config.Bind("General", "PlacingDelaySeconds", (float)FlowController.DefaultPlacingDwell.TotalSeconds,
            "Seconds after a word is submitted before Neuro chooses where it goes, so viewers can read its stats.").Value;
        var tips = Config.Bind("General", "StrategyTips", true,
            "Send Neuro a short list of strategy tips after the game guide. Off: she gets only the game's rules and what's on screen.").Value;
        var host = new GameObject("NeuroTowersOfBabble") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(host);
        var waves = new WaveReporter(TimeSpan.FromSeconds(10));
        GameEvents.Reporter = waves;
        var game = new TobGame(log, lettersPerSecond);
        host.AddComponent<FlowRunner>().Init(game, game.Tick, game.ReadWaveStatus, waves, log, mode, TimeSpan.FromSeconds(Math.Max(0f, placingDelay)), tips);
    }
}
