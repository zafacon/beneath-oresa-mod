using System;
using HarmonyLib;
using MelonLoader;
using Il2Cpp;

[assembly: MelonInfo(typeof(BeneathOresa.Mod.OresaMod), "Beneath Oresa Mod", BeneathOresa.Mod.OresaMod.Version, "Game Familiar")]
[assembly: MelonGame("Broken Spear Inc", "beneath-oresa")]

namespace BeneathOresa.Mod;

public sealed class OresaMod : MelonMod
{
    public const string Version = "0.1.0";

    public override void OnInitializeMelon()
    {
        LoggerInstance.Msg($"Beneath Oresa Mod v{Version} initialized.");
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
