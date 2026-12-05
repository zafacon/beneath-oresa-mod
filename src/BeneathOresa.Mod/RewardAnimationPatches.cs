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

// Awaited UI sequences are completed after the native caller has attached
// its UniTask continuation. Never skip reward generation or item selection.
[HarmonyPatch]
internal static class RewardSequenceScope
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        foreach (var type in new[] {
            typeof(EquipmentDisplay._PlayRevealAnimation_d__19),
            typeof(EquipmentDisplay._PlayDiscardAnimation_d__20),
            typeof(BossRewardPopupInteractor._PlayShowButtonAnimation_d__19),
            typeof(BossRewardPopupInteractor._PlayHideButtonAnimation_d__20) })
            yield return AccessTools.DeclaredMethod(type, "MoveNext");
    }
    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(AnimationCategory.Rewards);
        if (__state) CombatCardSequences.Depth++;
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) CombatCardSequences.Depth--;
        return __exception;
    }
}
