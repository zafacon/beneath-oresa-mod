using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using Il2CppDG.Tweening;
using MelonLoader;
using UnityEngine;

namespace BeneathOresa.Mod;

// Keep ammo completion separate from native accelerated card movement.
// Never force-complete card movement: its feedback and callbacks must play.
internal static class CombatCardSequences
{
    [ThreadStatic] internal static int Depth;
    [ThreadStatic] internal static int MovementDepth;
    internal const float MovementSpeed = 3f;
    internal const float ReturnSpeed = 5f;
    [ThreadStatic] internal static int ReturnDepth;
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
            typeof(ShuffleCardFromHandAnimation), typeof(ShuffleCardFromDiscardPileAnimation),
            typeof(IncreaseCounterattackLoadAnimation) })
            yield return AccessTools.DeclaredMethod(type, "Play");
    }

    private static void Prefix(MethodBase __originalMethod, out (bool Movement, bool Return) __state)
    {
        bool enabled = OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Cards);
        __state = (enabled, enabled && __originalMethod.DeclaringType == typeof(ReturnCardAnimation));
        if (__state.Movement) CombatCardSequences.MovementDepth++;
        if (__state.Return) CombatCardSequences.ReturnDepth++;
    }
    private static Exception? Finalizer(Exception? __exception, (bool Movement, bool Return) __state)
    {
        if (__state.Return) CombatCardSequences.ReturnDepth--;
        if (__state.Movement) CombatCardSequences.MovementDepth--;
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
        bool consequenceHighlight = EncounterConsequenceHighlight.Consume();
        if (__result == null) return;
        if (consequenceHighlight)
        {
            try
            {
                __result.timeScale = EncounterConsequenceHighlight.Speed;
                MelonLogger.Msg("Pacing: encounter consequence highlight accelerated 10x (native update)");
            }
            catch (Exception ex) { MelonLogger.Warning($"Consequence highlight pacing: {ex.Message}"); }
            return;
        }
        if (RewardSequenceScope.Depth > 0)
        {
            try
            {
                __result.timeScale = 1000f;
                MelonLogger.Msg("Pacing: reward sequence accelerated (native update)");
            }
            catch (Exception ex) { MelonLogger.Warning($"Reward sequence pacing: {ex.Message}"); }
            return;
        }
        if (EncounterHealthFeedbackScope.Depth > 0)
        {
            try
            {
                __result.timeScale = 3f;
                MelonLogger.Msg("Pacing: encounter health feedback accelerated 3x (native update)");
            }
            catch (Exception ex) { MelonLogger.Warning($"Health feedback pacing: {ex.Message}"); }
            return;
        }
        if (SimpleTooltipPacing.Depth > 0)
        {
            try { __result.timeScale = 100f; }
            catch (Exception ex) { MelonLogger.Warning($"Tooltip sequence pacing: {ex.Message}"); }
            return;
        }
        if (CombatCardSequences.MovementDepth > 0)
        {
            try
            {
                float speed = CombatCardSequences.ReturnDepth > 0 ? CombatCardSequences.ReturnSpeed : CombatCardSequences.MovementSpeed;
                __result.timeScale = speed;
                MelonLogger.Msg($"Pacing: {(CombatCardSequences.ReturnDepth > 0 ? "discard-to-hand return" : "card movement")} sequence accelerated {speed:F0}x (native update)");
            }
            catch (Exception ex) { MelonLogger.Warning($"Card movement pacing: {ex.Message}"); }
            return;
        }
        if (CombatCardSequences.Depth <= 0) return;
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

// Native focus updates recalculate hand targets and preserve selection/audio.
// Snap only on a genuine hover change, not ordinary draw/discard relayout.
[HarmonyPatch(typeof(CardHandLayout), "OnUpdateCardFocus")]
internal static class CardHoverSnapPatch
{
    private static readonly Dictionary<int, (IntPtr Layout, IntPtr Hover)> last = new();

    private static void Postfix(CardHandLayout __instance)
    {
        try
        {
            var cards = __instance._cardAnimations;
            if (cards == null) return;
            IntPtr hovered = IntPtr.Zero;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card != null && card.Hovered && card._autoLayoutEnabled)
                    hovered = card.Pointer;
            }
            int id = __instance.GetInstanceID();
            IntPtr previous = last.TryGetValue(id, out var state) && state.Layout == __instance.Pointer
                ? state.Hover : IntPtr.Zero;
            last[id] = (__instance.Pointer, hovered);
            if (previous == hovered || !OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.CardHover)) return;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || !card._autoLayoutEnabled || card.rectTransform == null) continue;
                var rect = card.rectTransform;
                rect.localPosition = card.TargetPosition;
                rect.localEulerAngles = card.TargetRotation;
                rect.localScale = card.TargetScale;
            }
            MelonLogger.Msg("Pacing: card hover layout snapped");
        }
        catch (Exception ex) { MelonLogger.Warning($"Card hover snap: {ex.Message}"); }
    }
}
