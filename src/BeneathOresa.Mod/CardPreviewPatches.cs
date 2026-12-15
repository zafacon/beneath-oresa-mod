using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using MelonLoader;

namespace BeneathOresa.Mod;

// The base dispatch calls the native derived transition after state changes.
// Keep native state, selected/disabled feedback, and audio; only shorten the
// visual interpolation on verified card/upgrade prefab hierarchies.
[HarmonyPatch(typeof(SelectableFeedback), "OnStateUpdate")]
internal static class CardPreviewFeedbackPatch
{
    private static readonly UiDuration duration = new();
    private static void Prefix(SelectableFeedback __instance)
    {
        try
        {
            if (__instance == null || __instance.currentState == __instance.SelectableState) return;
            if (__instance.TryCast<CanvasGroupFeedback>() == null &&
                __instance.TryCast<ScaleFeedback>() == null &&
                __instance.TryCast<ScaleRectFeedback>() == null &&
                __instance.TryCast<ColorFeedback>() == null &&
                __instance.TryCast<BrightenFeedback>() == null) return;
            AnimationCategory category;
            if (__instance.GetComponentInParent(Il2CppType.Of<CardInPopupController>(), true) != null ||
                __instance.GetComponentInParent(Il2CppType.Of<CardUpgradeController>(), true) != null)
                category=AnimationCategory.CardHover;
            else if ((__instance.TryCast<CanvasGroupFeedback>() != null || __instance.TryCast<ScaleFeedback>() != null ||
                      __instance.TryCast<ScaleRectFeedback>() != null) &&
                     __instance.GetComponentInParent(Il2CppType.Of<MinimapNode>(), true) != null)
                category=AnimationCategory.Tooltips;
            else return;
            float before = __instance._fadeDuration;
            __instance._fadeDuration = duration.Apply(__instance, before, category: category);
            if (before != __instance._fadeDuration)
                MelonLogger.Msg($"Pacing: {category} selectable feedback {__instance.name} {before:F3}s -> {__instance._fadeDuration:F4}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Card preview feedback: {ex.Message}"); }
    }
}
