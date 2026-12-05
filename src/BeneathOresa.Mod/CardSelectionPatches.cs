using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace BeneathOresa.Mod;

// Track original serialized durations without replacing native callbacks.
internal sealed class UiDuration
{
    private readonly Dictionary<int, (IntPtr Pointer, float Original, float Applied)> originals = new();

    internal float Apply(Component component, float current, bool removeWait = false)
    {
        int id = component.GetInstanceID();
        float original = originals.TryGetValue(id, out var prior)
            && prior.Pointer == component.Pointer && current == prior.Applied ? prior.Original : current;
        float target = removeWait && OresaMod.FastPacing && original > 0 ? 0f : Pacing.Shorten(original);
        if (target != original) originals[id] = (component.Pointer, original, target);
        else originals.Remove(id);
        return target;
    }
}

[HarmonyPatch(typeof(StaticPopup), "Dismiss")]
internal static class PopupDismissPatch
{
    private static readonly UiDuration duration = new();
    private static void Prefix(StaticPopup __instance)
    {
        float before = __instance.closeDelay;
        __instance.closeDelay = duration.Apply(__instance, before, true);
        if (before != __instance.closeDelay)
            MelonLogger.Msg($"Pacing: popup {__instance.name} close wait {before:F3}s -> {__instance.closeDelay:F3}s");
    }
}

[HarmonyPatch(typeof(PopupCenter), "SetBlurAndTimeScale")]
internal static class PopupFadePatch
{
    private static readonly UiDuration duration = new();
    private static void Prefix(PopupCenter __instance)
    {
        __instance._fadeDuration = duration.Apply(__instance, __instance._fadeDuration);
    }
}

[HarmonyPatch(typeof(SelectionScope), "DelaySelection")]
internal static class SelectionDelayPatch
{
    private static readonly UiDuration duration = new();
    private static void Prefix(SelectionScope __instance)
    {
        float before = __instance._firstselectionDelay;
        __instance._firstselectionDelay = duration.Apply(__instance, before, true);
        if (before != __instance._firstselectionDelay)
            MelonLogger.Msg($"Pacing: selection {__instance.name} wait {before:F3}s -> {__instance._firstselectionDelay:F3}s");
    }
}

// Only these native components target UI rects, images or canvas groups.
// The positive epsilon avoids division-by-zero in custom interpolation loops.
// No global DOTween clock changes; preserve native start/end values and events.
[HarmonyPatch]
internal static class UiTweenPatch
{
    private static readonly UiDuration animation = new();
    private static readonly UiDuration wait = new();

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(DOTweenComponent), "OnEventRaised");
        foreach (Type type in new[] { typeof(DOAnchorPosComponent), typeof(DOAnchorPosXComponent),
            typeof(DOAnchorPosYComponent), typeof(DODissolveImageComponent), typeof(DOFadeComponent), typeof(DOScaleComponent) })
            yield return AccessTools.DeclaredMethod(type, "Play");
    }

    private static void Prefix(DOTweenComponent __instance)
    {
        // Even an explicit UI component must be under a Canvas.
        if (__instance.GetComponentInParent<Canvas>(true) == null) return;
        float before = __instance.animationDuration;
        float oldWait = __instance.waitDuration;
        __instance.animationDuration = animation.Apply(__instance, before);
        __instance.waitDuration = wait.Apply(__instance, oldWait, true);
        if (oldWait != __instance.waitDuration && __instance._waitForSeconds != null)
            __instance._waitForSeconds.waitTime = __instance.waitDuration;
        if (before != __instance.animationDuration || oldWait != __instance.waitDuration)
            MelonLogger.Msg($"Pacing: UI tween {__instance.name} animation {before:F3}s -> {__instance.animationDuration:F4}s, wait {oldWait:F3}s -> {__instance.waitDuration:F3}s");
    }
}

// Delayed UI event callbacks within popups remain native; only remove their
// configured cosmetic wait. Other GameEventListeners (including combat) are untouched.
[HarmonyPatch(typeof(GameEventListener), "OnEventRaised")]
internal static class PopupEventWaitPatch
{
    private static readonly UiDuration wait = new();
    private static void Prefix(GameEventListener __instance)
    {
        if (__instance.GetComponentInParent<DynamicPopup>(true) == null) return;
        float before = __instance.waitDuration;
        __instance.waitDuration = wait.Apply(__instance, before, true);
        if (before != __instance.waitDuration)
        {
            if (__instance._waitForSeconds != null)
                __instance._waitForSeconds.waitTime = __instance.waitDuration;
            MelonLogger.Msg($"Pacing: popup event {__instance.name} wait {before:F3}s -> {__instance.waitDuration:F3}s");
        }
    }
}

[HarmonyPatch(typeof(DynamicPopup), "Initialize")]
internal static class CardPopupProbe
{
    private static void Postfix(DynamicPopup __instance)
    {
        MelonLogger.Msg($"Pacing: popup initialized {__instance.name}; UI tweens={__instance.GetComponentsInChildren<DOTweenComponent>(true).Length}");
    }
}
