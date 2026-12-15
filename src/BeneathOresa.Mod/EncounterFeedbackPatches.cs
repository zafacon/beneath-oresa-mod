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

// In 1.1.5 Resolve.MoveNext is the only native caller of ShouldAnimate.
// On either true branch it immediately constructs the highlight sequence.
// Bind the next sequence in that frame, not the async consequence execution.
[HarmonyPatch(typeof(ConsequenceUI), "get_ShouldAnimate")]
internal static class EncounterConsequenceHighlight
{
    internal const float Speed = 10f;
    [ThreadStatic] private static int? pendingFrame;

    private static void Postfix(ConsequenceUI __instance, bool __result)
    {
        pendingFrame = null;
        if (!__result || !OresaMod.Suppress(AnimationCategory.Transitions)) return;
        try
        {
            if (__instance.GetComponentInParent(Il2CppType.Of<EncounterOptionUI>(), true) != null)
                pendingFrame = UnityEngine.Time.frameCount;
        }
        catch (Exception ex) { MelonLogger.Warning($"Consequence highlight scope: {ex.Message}"); }
    }

    internal static bool Consume()
    {
        int? frame = pendingFrame;
        pendingFrame = null;
        return frame == UnityEngine.Time.frameCount;
    }
}

// The highlight sequence's native callbacks also start a separate brightness
// coroutine. Match its actual consequence component, not all material fades.
[HarmonyPatch(typeof(HueSaturationBrightnessAsUV2), "FadeBrightnessTo")]
internal static class EncounterConsequenceBrightnessPatch
{
    private static void Prefix(HueSaturationBrightnessAsUV2 __instance, ref float duration)
    {
        if (!OresaMod.Suppress(AnimationCategory.Transitions) || duration <= 0f) return;
        try
        {
            var consequence = __instance.GetComponentInParent(Il2CppType.Of<ConsequenceUI>(), true)?.TryCast<ConsequenceUI>();
            if (consequence == null || consequence._backgroundHSB == null ||
                consequence._backgroundHSB.Pointer != __instance.Pointer ||
                consequence.GetComponentInParent(Il2CppType.Of<EncounterOptionUI>(), true) == null) return;
            float before = duration;
            duration /= EncounterConsequenceHighlight.Speed;
            MelonLogger.Msg($"Pacing: encounter consequence brightness {before:F3}s -> {duration:F3}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Consequence brightness pacing: {ex.Message}"); }
    }
}
