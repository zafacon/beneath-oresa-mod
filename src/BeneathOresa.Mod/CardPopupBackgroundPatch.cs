using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace BeneathOresa.Mod;

// Preserve the native material initialization and final dissolve state.
// Restrict the patch to verified card popup background images.
[HarmonyPatch(typeof(DODissolveImageComponent), "Play")]
internal static class CardPopupBackgroundPatch
{
    private static readonly UiDuration duration = new();

    private static void Prefix(DODissolveImageComponent __instance)
    {
        try
        {
            if (__instance.name != "Background" ||
                __instance.shaderPropertyName != "_DissolveTangentProgress" ||
                !CardPopupScope.Contains(__instance)) return;
            float before = __instance.animationDuration;
            __instance.animationDuration = duration.Apply(__instance, before);
            if (before != __instance.animationDuration)
                MelonLogger.Msg($"Pacing: card popup black background dissolve {before:F3}s -> {__instance.animationDuration:F4}s");
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Card popup background: {ex.Message}");
        }
    }
}
