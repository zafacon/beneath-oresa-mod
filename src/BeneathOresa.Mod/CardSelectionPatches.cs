using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using Il2CppInterop.Runtime;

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
        float target = OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.CardSelection) && original > 0 ? (removeWait ? 0f : Math.Min(original, 0.0001f)) : original;
        if (target != original) originals[id] = (component.Pointer, original, target);
        else originals.Remove(id);
        return target;
    }
}

internal static class CardPopupScope
{
    internal static bool Contains(Component component)
    {
        try
        {
            return component.GetComponentInParent(Il2CppType.Of<CardPopup>(), true) != null
                || component.GetComponentInParent(Il2CppType.Of<CardUpgradePopup>(), true) != null;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Card popup scope check failed; leaving native behavior: {ex.Message}");
            return false;
        }
    }
}

// Only these native components target UI rects, images or canvas groups.
// The positive epsilon avoids division-by-zero in custom interpolation loops.
// No global DOTween clock changes; preserve native start/end values and events.
// Deferred for card-only testing: [HarmonyPatch]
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
        try
        {
        // Even an explicit UI component must be under a Canvas.
        if (!CardPopupScope.Contains(__instance)) return;
        float before = __instance.animationDuration;
        float oldWait = __instance.waitDuration;
        __instance.animationDuration = animation.Apply(__instance, before);
        __instance.waitDuration = wait.Apply(__instance, oldWait, true);
        if (oldWait != __instance.waitDuration && __instance._waitForSeconds != null)
            __instance._waitForSeconds.waitTime = __instance.waitDuration;
        if (before != __instance.animationDuration || oldWait != __instance.waitDuration)
            MelonLogger.Msg($"Pacing: UI tween {__instance.name} animation {before:F3}s -> {__instance.animationDuration:F4}s, wait {oldWait:F3}s -> {__instance.waitDuration:F3}s");

        }
        catch (Exception ex) { MelonLogger.Warning($"Card UI patch failed; native routine retained: {ex.Message}"); }
    }
}

// Delayed UI event callbacks within popups remain native; only remove their
// configured cosmetic wait. Other GameEventListeners (including combat) are untouched.
// Deferred for card-only testing: [HarmonyPatch(typeof(GameEventListener), "OnEventRaised")]
internal static class PopupEventWaitPatch
{
    private static readonly UiDuration wait = new();
    private static void Prefix(GameEventListener __instance)
    {
        try
        {
        if (!CardPopupScope.Contains(__instance)) return;
        float before = __instance.waitDuration;
        __instance.waitDuration = wait.Apply(__instance, before, true);
        if (before != __instance.waitDuration)
        {
            if (__instance._waitForSeconds != null)
                __instance._waitForSeconds.waitTime = __instance.waitDuration;
            MelonLogger.Msg($"Pacing: popup event {__instance.name} wait {before:F3}s -> {__instance.waitDuration:F3}s");
        }

        }
        catch (Exception ex) { MelonLogger.Warning($"Card UI patch failed; native routine retained: {ex.Message}"); }
    }
}

// Deferred for card-only testing: [HarmonyPatch(typeof(DynamicPopup), "Initialize")]
internal static class CardPopupProbe
{
    private static void Postfix(DynamicPopup __instance)
    {
        try { MelonLogger.Msg($"Pacing: popup initialized {__instance.name}"); }
        catch (Exception ex) { MelonLogger.Warning($"Popup probe: {ex.Message}"); }
    }
}
