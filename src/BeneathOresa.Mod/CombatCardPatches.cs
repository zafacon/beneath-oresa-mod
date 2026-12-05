using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using Il2CppDG.Tweening;
using MelonLoader;
using UnityEngine;

namespace BeneathOresa.Mod;

// Capture only sequences created synchronously inside the native card animation
// Play implementations. Complete on the next frame, after native bookkeeping,
// rather than re-entering card logic from inside Play.
internal static class CombatCardSequences
{
    [ThreadStatic] internal static int Depth;
    internal static readonly List<(Sequence Tween, int Frame)> Pending = new();

    internal static void Flush()
    {
        if (Pending.Count == 0) return;
        var batch = Pending.ToArray();
        Pending.Clear();
        foreach (var entry in batch)
        {
            if (Time.frameCount <= entry.Frame) { Pending.Add(entry); continue; }
            try
            {
                if (entry.Tween.active && !entry.Tween.isSequenced)
                    TweenExtensions.Complete(entry.Tween, true);
            }
            catch (Exception ex) { MelonLogger.Warning($"Card sequence completion: {ex.Message}"); }
        }
    }
}

[HarmonyPatch]
internal static class CardActionPlaybackPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var type in new[] { typeof(DrawCardAnimation), typeof(DiscardCardFromHandAnimation),
            typeof(DiscardCardFromDrawPileAnimation), typeof(InsertCardToHandAnimation),
            typeof(InsertCardToDrawPileAnimation), typeof(InsertCardToDiscardPileAnimation),
            typeof(RemoveCardFromHandAnimation), typeof(RemoveCardFromDrawPileAnimation),
            typeof(RemoveCardFromDiscardPileAnimation), typeof(ReturnCardAnimation),
            typeof(ShuffleCardFromHandAnimation), typeof(ShuffleCardFromDiscardPileAnimation) })
            yield return AccessTools.DeclaredMethod(type, "Play");
    }

    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Cards);
        if (__state) CombatCardSequences.Depth++;
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) CombatCardSequences.Depth--;
        return __exception;
    }
}

// Ammo display sequences are presentation-only. Keep completion callbacks,
// including destruction of spent ammo indicators.
[HarmonyPatch]
internal static class AmmoDisplayPlaybackPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var name in new[] { "Load", "Unload", "Fire" })
            yield return AccessTools.DeclaredMethod(typeof(AmmoDisplay), name);
    }
    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Ammo);
        if (__state) CombatCardSequences.Depth++;
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) CombatCardSequences.Depth--;
        return __exception;
    }
}

[HarmonyPatch(typeof(DOTween), nameof(DOTween.Sequence), new Type[0])]
internal static class CardSequenceCapturePatch
{
    private static void Postfix(Sequence __result)
    {
        if (CombatCardSequences.Depth <= 0 || __result == null) return;
        try
        {
            // Prevent visible interpolation before the deferred completion.
            // Native callbacks remain in the sequence and run in sequence order.
            __result.timeScale = 0;
            CombatCardSequences.Pending.Add((__result, Time.frameCount));
        }
        catch (Exception ex) { MelonLogger.Warning($"Card sequence capture: {ex.Message}"); }
    }
}

[HarmonyPatch(typeof(CardAnimation), "UpdateCardTransform")]
internal static class CardHandSnapPatch
{
    private static void Postfix(CardAnimation __instance)
    {
        if (!OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Cards)) return;
        try
        {
            if (!__instance._autoLayoutEnabled || __instance.rectTransform == null) return;
            var rect = __instance.rectTransform;
            rect.localPosition = __instance.TargetPosition;
            rect.localEulerAngles = __instance.TargetRotation;
            rect.localScale = __instance.TargetScale;
        }
        catch (Exception ex) { MelonLogger.Warning($"Card hand snap: {ex.Message}"); }
    }
}
