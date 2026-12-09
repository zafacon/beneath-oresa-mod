using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using Il2CppInterop.Runtime;
using BeneathOresa.Model;

namespace BeneathOresa.Mod;

// Track original serialized durations without replacing native callbacks.
internal sealed class UiDuration
{
    private readonly Dictionary<int, (IntPtr Pointer, float Original, float Applied)> originals = new();

    internal float Apply(Component component, float current, bool removeWait = false, AnimationCategory category = AnimationCategory.CardSelection)
    {
        int id = component.GetInstanceID();
        float original = originals.TryGetValue(id, out var prior)
            && prior.Pointer == component.Pointer && current == prior.Applied ? prior.Original : current;
        float target = OresaMod.Suppress(category) && original > 0 ? (removeWait ? 0f : Math.Min(original, 0.0001f)) : original;
        if (target != original) originals[id] = (component.Pointer, original, target);
        else originals.Remove(id);
        return target;
    }
}

internal static class CardPopupScope
{
    // Resolve the nearest actual popup, not a broad ancestor or a name fragment.
    // Unity generic GetComponentInParent is not safe in this IL2CPP build.
    internal static AnimationCategory? Category(Component component)
    {
        try
        {
            var popup = component.GetComponentInParent(Il2CppType.Of<StaticPopup>(), true);
            if (popup == null) return null;
            string name = popup.gameObject.name;
            if (name.EndsWith("(Clone)", StringComparison.Ordinal))
                name = name[..^7].TrimEnd();
            return name switch
            {
                "HandPopup" or "DrawPilePopup" or "DiscardPilePopup" or "DeckPopup" or "CardUpgradePopup" => AnimationCategory.CardSelection,
                "FightCardRewardPopup" or "EncounterCardRewardPopup" or "FightEquipmentRewardPopup" or "EncounterEquipmentRewardPopup" or "FightBossRewardPopup" => AnimationCategory.Rewards,
                "PauseMenu" => AnimationCategory.Menus,
                _ => null
            };
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Card popup scope check failed: {ex.Message}");
            return null;
        }
    }
}

// Retain native interpolation setup and final states; eliminate cosmetic waits.
// One duration tracker owns each field, including the formerly separate black
// background dissolve patch.
// Patch event dispatch only; keep native virtual Play implementations intact.
[HarmonyPatch(typeof(DOTweenComponent), "OnEventRaised")]
internal static class UiTweenPatch
{
    private static readonly UiDuration animation = new();
    private static readonly UiDuration wait = new();

    private static void Prefix(DOTweenComponent __instance)
    {
        try
        {
            var category = CardPopupScope.Category(__instance);
            // These exact encounter presentation events drive the shared rest,
            // bonus and fight-choice UI. Do not shorten consequence execution.
            if (category == null && __instance.gameEvent != null &&
                __instance.gameEvent.name is "EncounterChoiceOpen" or "EncounterChoiceClose" &&
                (__instance.TryCast<DOAnchorPosXComponent>() != null ||
                 __instance.TryCast<DOAnchorPosYComponent>() != null ||
                 __instance.TryCast<DOFadeComponent>() != null))
                category = AnimationCategory.Transitions;
            if (category == null) return;
            // Eye events also use the native event dispatch path. Shorten their
            // positive durations without detouring the blur/dissolve Play methods.
            float before = __instance.animationDuration;
            float oldWait = __instance.waitDuration;
            __instance.animationDuration = animation.Apply(__instance, before, category: category.Value);
            __instance.waitDuration = wait.Apply(__instance, oldWait, true, category.Value);
            if (__instance._waitForSeconds != null && oldWait != __instance.waitDuration)
            {
                __instance._waitForSeconds.waitTime = __instance.waitDuration;
                __instance._waitForSeconds.Reset();
            }
            if (before != __instance.animationDuration || oldWait != __instance.waitDuration)
                MelonLogger.Msg($"Pacing: {category} {__instance.name}/{__instance.gameEvent?.name} animation {before:F3}s -> {__instance.animationDuration:F4}s, wait {oldWait:F3}s -> {__instance.waitDuration:F3}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Card UI patch: {ex.Message}"); }
    }
}

// Dismiss's wrapper is inlined by PopupCenter.CloseNext. WillDismiss is
// called virtually before the native state machine reads closeDelay.
[HarmonyPatch]
internal static class CardPopupCloseDelayPatch
{
    private static readonly UiDuration duration = new();
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(StaticPopup), "WillDismiss");
        var derived = AccessTools.DeclaredMethod(typeof(DynamicPopup), "WillDismiss");
        if (derived != null) yield return derived;
    }
    private static void Prefix(StaticPopup __instance)
    {
        try
        {
            var category = CardPopupScope.Category(__instance);
            if (category == null) return;
            float before = __instance.closeDelay;
            // Keep a frame boundary for close events and material completion.
            __instance.closeDelay = duration.Apply(__instance, before, false, category.Value);
            if (before != __instance.closeDelay)
                MelonLogger.Msg($"Pacing: selection close {__instance.name} {before:F3}s -> {__instance.closeDelay:F4}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Selection close delay: {ex.Message}"); }
    }
}

[HarmonyPatch(typeof(SelectionScope), "Activate")]
internal static class CardPopupInitialSelectionPatch
{
    private static readonly UiDuration duration = new();
    private static void Prefix(SelectionScope __instance)
    {
        try
        {
            var category = CardPopupScope.Category(__instance);
            if (category == null) return;
            float before = __instance._firstselectionDelay;
            __instance._firstselectionDelay = duration.Apply(__instance, before, true, category.Value);
            if (before != __instance._firstselectionDelay)
                MelonLogger.Msg($"Pacing: initial selection {__instance.name} {before:F3}s -> {__instance._firstselectionDelay:F3}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Initial selection delay: {ex.Message}"); }
    }
}
