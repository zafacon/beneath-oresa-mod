using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using BeneathOresa.Model;

namespace BeneathOresa.Mod;

// Map-only durations; retain node selection, path activation and native UI state.
[HarmonyPatch]
internal static class MinimapActivationPatch
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(MinimapPath), "Activate");
        yield return AccessTools.DeclaredMethod(typeof(MinimapStep), "Activate");
        yield return AccessTools.DeclaredMethod(typeof(MinimapPath), "AnimateActivePath");
    }
    private static void Prefix(ref float duration)
    {
        if (OresaMod.Suppress(AnimationCategory.Transitions) && duration > 0)
            duration = Math.Min(duration, 0.0001f);
    }
}

[HarmonyPatch(typeof(MinimapPath), "AnimateFill")]
internal static class MinimapFillPatch
{
    private static void Prefix(ref float delay, ref float duration)
    {
        if (!OresaMod.Suppress(AnimationCategory.Transitions)) return;
        delay = 0;
        if (duration > 0) duration = Math.Min(duration, 0.0001f);
    }
}

// Advance coroutine has only two intentional presentation waits (4 s and
// 0.25 s). Replace yielded WaitForSeconds with a single frame, while keeping
// the native state machine, step activation and subsequent path activation.
[HarmonyPatch(typeof(Minimap._AnimateAdvance_d__30), "MoveNext")]
internal static class MinimapAdvanceWaitPatch
{
    private static void Postfix(Minimap._AnimateAdvance_d__30 __instance, bool __result)
    {
        if (!__result || !OresaMod.Suppress(AnimationCategory.Transitions)) return;
        try
        {
            var current = __instance.__2__current;
            if (current == null || current.TryCast<UnityEngine.WaitForSeconds>() == null) return;
            __instance.__2__current = null;
            MelonLogger.Msg("Pacing: minimap advance wait removed");
        }
        catch (Exception ex) { MelonLogger.Warning($"Minimap advance: {ex.Message}"); }
    }
}
