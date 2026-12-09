using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using BeneathOresa.Model;

namespace BeneathOresa.Mod;

// VictoryLabel's only serialized event is TextAnimatorController.DisplayText.
// Skip its visual coroutine, not any combat or reward state transition.
[HarmonyPatch(typeof(VictoryLabel), "Start")]
internal static class VictoryLabelPatch
{
    private static bool Prefix(VictoryLabel __instance, ref Il2CppSystem.Collections.IEnumerator __result)
    {
        if (!OresaMod.Suppress(AnimationCategory.CombatUi)) return true;
        try
        {
            // The object is a dedicated victory-label subtree in the three fight reward prefabs.
            if (__instance.gameObject.name != "FightLabel_Victory" ||
                CardPopupScope.Category(__instance) != AnimationCategory.Rewards) return true;
            __instance.gameObject.SetActive(false);
            __result = null!;
            MelonLogger.Msg("Pacing: victory label suppressed");
            return false;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Victory label: {ex.Message}");
            return true;
        }
    }
}

// Reward animations are awaited through ToUniTask. Let DOTween finish them on
// its normal update, with a local speed multiplier rather than forced Complete.
// Keep both boss button sequences native: show/hide share visibility and
// activation callbacks, and aggressive pacing has produced inactive buttons.
// Both entry wrappers and generated MoveNext methods are scoped because the
// native compiler can inline wrappers or start state machines directly.
[HarmonyPatch]
internal static class RewardSequenceScope
{
    [ThreadStatic] internal static int Depth;
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        foreach (var name in new[] { "PlayRevealAnimation", "PlayDiscardAnimation" })
            yield return AccessTools.DeclaredMethod(typeof(EquipmentDisplay), name);
        foreach (var type in new[] {
            typeof(EquipmentDisplay._PlayRevealAnimation_d__19),
            typeof(EquipmentDisplay._PlayDiscardAnimation_d__20) })
            yield return AccessTools.DeclaredMethod(type, "MoveNext");
    }
    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(AnimationCategory.Rewards);
        if (__state) Depth++;
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) Depth--;
        return __exception;
    }
}

// InitializationComplete awaits a dedicated serialized delay before revealing
// the first rewards. Keep a short player-loop boundary, without changing any
// reward indices, button animation, or completion callback.
[HarmonyPatch(typeof(BossRewardPopupInteractor), "InitializationComplete")]
internal static class BossRewardInitialDelayPatch
{
    private static void Prefix(BossRewardPopupInteractor __instance,
        out (BossRewardPopupInteractor? Owner, float Original) __state)
    {
        __state = default;
        if (!OresaMod.Suppress(AnimationCategory.Rewards)) return;
        try
        {
            var owner = __instance;
            if (owner == null || owner._startRevealDelay <= 0.05f) return;
            float original = owner._startRevealDelay;
            __state = (owner, original);
            owner._startRevealDelay = 0.05f;
            MelonLogger.Msg($"Pacing: initial boss reward reveal delay {original:F3}s -> 0.050s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Boss reward initial delay: {ex.Message}"); }
    }
    private static Exception? Finalizer(Exception? __exception,
        (BossRewardPopupInteractor? Owner, float Original) __state)
    {
        try
        {
            if (__state.Owner != null) __state.Owner._startRevealDelay = __state.Original;
        }
        catch (Exception ex) { MelonLogger.Warning($"Boss reward delay restore: {ex.Message}"); }
        return __exception;
    }
}
