using System;
using HarmonyLib;
using MelonLoader;
using Il2Cpp;
using UnityEngine;

[assembly: MelonInfo(typeof(BeneathOresa.Mod.OresaMod), "Beneath Oresa Mod", BeneathOresa.Mod.OresaMod.Version, "Game Familiar")]
[assembly: MelonGame("Broken Spear Inc", "beneath-oresa")]

namespace BeneathOresa.Mod;

public sealed class OresaMod : MelonMod
{
    public const string Version = "0.3.0";

    private static MelonPreferences_Entry<bool>? fastPacing;
    internal static bool FastPacing => fastPacing?.Value ?? false;

    public override void OnInitializeMelon()
    {
        var category = MelonPreferences.CreateCategory("BeneathOresaMod");
        fastPacing = category.CreateEntry("FastPacing", true, description: "Reduce non-battle animations; F8 toggles.");
        LoggerInstance.Msg($"Beneath Oresa Mod v{Version} initialized. Fast pacing: {FastPacing}; F8 toggles.");
    }

    public override void OnLateUpdate() => CombatCardSequences.Flush();

    public override void OnUpdate()
    {
        if (fastPacing == null || !Input.GetKeyDown(KeyCode.F8)) return;
        fastPacing.Value = !fastPacing.Value;
        MelonPreferences.Save();
        LoggerInstance.Msg($"Fast pacing: {FastPacing} (saved).");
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
