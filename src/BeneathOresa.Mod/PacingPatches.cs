using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace BeneathOresa.Mod;

// Keep the native routines and their completion callbacks. Only clamp positive
// presentation durations. Never change global time, gameplay waits or battle timelines.
internal static class Pacing
{
    internal const float MinimumTransition = 0.05f;
    internal static float Shorten(float duration) =>
        OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Transitions) && duration > MinimumTransition ? MinimumTransition : duration;
}

[HarmonyPatch(typeof(SceneLoader), "FadeIn")]
internal static class SceneFadePatch
{
    private static void Prefix(ref float duration)
    {
        float original = duration;
        duration = Pacing.Shorten(duration);
        if (duration != original)
            MelonLogger.Msg($"Pacing: scene fade {original:F3}s -> {duration:F3}s");
    }
}

// Async state machines may read the duration after the entry point returns.
// Keep the shortened field until the next fade, remembering the vanilla value
// per component via its instance ID. Restore before invoking a vanilla fade.
[HarmonyPatch]
internal static class BlackFadePatch
{
    private static readonly System.Collections.Generic.Dictionary<int, (float Original, float Applied)> values = new();

    private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        foreach (string name in new[] { "FadeIn", "FadeOut", "FadeInAsync", "FadeOutAsync" })
            yield return AccessTools.Method(typeof(BlackFadeUI), name);
    }

    private static void Prefix(BlackFadeUI __instance)
    {
        int id = __instance.GetInstanceID();
        float current = __instance._duration;
        float original = values.TryGetValue(id, out var previous) && current == previous.Applied
            ? previous.Original : current;
        float desired = Pacing.Shorten(original);
        __instance._duration = desired;
        if (desired != original) values[id] = (original, desired);
        else values.Remove(id);
        if (desired != current)
            MelonLogger.Msg($"Pacing: black fade {current:F3}s -> {desired:F3}s");
    }
}

[HarmonyPatch(typeof(MenuSceneGenericPhase), "Close")]
internal static class MenuDelayPatch
{
    private static readonly System.Collections.Generic.Dictionary<int, (float Original, float Applied)> values = new();

    private static void Prefix(MenuSceneGenericPhase __instance)
    {
        int id = __instance.GetInstanceID();
        float current = __instance.deactivationDelay;
        float original = values.TryGetValue(id, out var previous) && current == previous.Applied
            ? previous.Original : current;
        float desired = OresaMod.Suppress(BeneathOresa.Model.AnimationCategory.Menus) && original > Pacing.MinimumTransition ? Pacing.MinimumTransition : original;
        __instance.deactivationDelay = desired;
        if (desired != original) values[id] = (original, desired);
        else values.Remove(id);
        if (desired != current)
            MelonLogger.Msg($"Pacing: menu deactivation {current:F3}s -> {desired:F3}s");
    }
}
