using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using MelonLoader;

namespace BeneathOresa.Mod;

// The native health glow owns both the sound and the HP display callback.
// Accelerate its sequence, never replace the callback or its awaited task.
[HarmonyPatch(typeof(AttributeGauge), "PlayGlowEffect")]
internal static class EncounterHealthFeedbackScope
{
    [ThreadStatic] internal static int Depth;
    private static void Prefix(AttributeGauge __instance, out bool __state)
    {
        __state = false;
        try
        {
            if (!OresaMod.Suppress(AnimationCategory.Transitions)) return;
            if (__instance.GetComponentInParent(Il2CppType.Of<HeroHealthPanelUI>(), true) == null) return;
            __state = true;
            Depth++;
        }
        catch (Exception ex) { MelonLogger.Warning($"Health feedback scope: {ex.Message}"); }
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) Depth--;
        return __exception;
    }
}
