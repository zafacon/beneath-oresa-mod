using System;
using HarmonyLib;
using MelonLoader;
using Il2Cpp;
using UnityEngine;
using BeneathOresa.Model;
using BeneathOresa.Modules;

[assembly: MelonInfo(typeof(BeneathOresa.Mod.OresaMod), "Beneath Oresa Mod", BeneathOresa.Mod.OresaMod.Version, "Game Familiar")]
[assembly: MelonGame("Broken Spear Inc", "beneath-oresa")]

namespace BeneathOresa.Mod;

public sealed class OresaMod : MelonMod
{
    public const string Version = "0.3.0-alpha.2";

    private static AnimationSettings? animations;
    internal static IAnimationState? AnimationState => animations;
    private static CanonicalCommandExecutor? commands;
    internal static CommandOutcome ExecuteUiCommand(string text) => commands?.ExecuteDetailed(text) ?? CommandOutcome.Failure("Command service unavailable.");
    private OresaConsoleOverlay? console;
    private CommandInbox? inbox;
    internal static bool Suppress(AnimationCategory category) => animations != null && !animations.IsEnabled(category);

    public override void OnInitializeMelon()
    {
        var category = MelonPreferences.CreateCategory("BeneathOresaMod");
        var legacy = category.CreateEntry("FastPacing", true, description: "Legacy migration value; animation settings now in BeneathOresa/animations.json.");
        string directory = Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "BeneathOresa");
        try
        {
            animations = new AnimationSettings(Path.Combine(directory, "animations.json"), legacy.Value);
            var grammar = AnimationCommands.Create(animations);
            UnityRngDiagnostics.Register(grammar);
            RunCodeSaveIntegration.Initialize(directory);
            try { WorldSeedIntegration.Register(grammar, new SeedSettings(Path.Combine(directory, "seed.json"))); }
            // Deck diagnostic registered separately from world seed configuration.
            catch (Exception ex) { LoggerInstance.Warning("Seed configuration unavailable: " + ex.Message); }
            DeckSeedIntegration.Register(grammar, HarmonyInstance);
            commands = new CanonicalCommandExecutor(grammar);
            console = new OresaConsoleOverlay(commands, grammar);
            inbox = new CommandInbox(directory, commands);
            LoggerInstance.Msg($"Beneath Oresa Mod v{Version} initialized. Backtick opens console.");
        }
        catch (Exception ex) { LoggerInstance.Error($"Animation configuration unavailable; native playback retained: {ex}"); animations = null; }
    }

    public override void OnLateUpdate() => CombatCardSequences.Flush();
    public override void OnGUI()
    {
        try { console?.Draw(); }
        catch (Exception ex) { console?.Dispose(); LoggerInstance.Warning($"Console rendering failed: {ex.Message}"); }
    }
    public override void OnDeinitializeMelon()
    {
        RunCodeHud.Close();
        RunCodeImportUI.Close();
        RunCodeConfirmationUI.Close();
        WorldSeedIntegration.ClearActive("mod shutdown");
        console?.Dispose();
    }

    public override void OnUpdate()
    {
        WorldSeedIntegration.ObserveRun();
        inbox?.Poll();
        RunCodeMenuFlow.Update();
        RunCodeImportUI.Update();
        AnimationOptionsUI.Update();
        RunCodeConfirmationUI.Update();
        RunCodeHud.Update();
        try { console?.Update(); }
        catch (Exception ex) { console?.Dispose(); LoggerInstance.Warning($"Console input failed: {ex.Message}"); }

    }
}

[HarmonyPatch(typeof(VersionNumber), "Start")]
internal static class VersionNumberPatch
{
    private static void Postfix(VersionNumber __instance)
    {
        try
        {
            var label = __instance._versionField;
            if (label == null)
            {
                MelonLogger.Warning("Version label unavailable.");
                return;
            }
            string suffix = $" | Oresa Mod v{OresaMod.Version}";
            string original = label.text ?? string.Empty;
            if (!original.EndsWith(suffix, StringComparison.Ordinal))
                label.text = original + suffix;
            MelonLogger.Msg($"Version label verified: {label.text}");
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"Version label patch failed: {ex}");
        }
    }
}
