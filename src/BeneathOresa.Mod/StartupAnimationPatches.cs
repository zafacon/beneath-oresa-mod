using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppCysharp.Threading.Tasks;
using MelonLoader;
using UnityEngine;
using UnityEngine.Video;
using BeneathOresa.Model;

namespace BeneathOresa.Mod;

// Start's native async state machine inlines PlayVideo's wrapper. Scope
// suppression to the actual video state machine, not the startup initializer.
[HarmonyPatch(typeof(GameStartup._PlayVideo_d__6), "MoveNext")]
internal static class StartupVideoScope
{
    [ThreadStatic] internal static int Depth;

    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(AnimationCategory.Startup);
        if (__state) Depth++;
    }

    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) Depth--;
        return __exception;
    }
}

[HarmonyPatch(typeof(VideoPlayer), nameof(VideoPlayer.Play), new Type[0])]
internal static class StartupVideoPlaybackPatch
{
    private static bool Prefix()
    {
        if (StartupVideoScope.Depth == 0) return true;
        MelonLogger.Msg("Pacing: startup logo playback skipped");
        return false;
    }
}

[HarmonyPatch(typeof(UniTask), nameof(UniTask.Delay),
    new[] { typeof(int), typeof(bool), typeof(PlayerLoopTiming), typeof(Il2CppSystem.Threading.CancellationToken) })]
internal static class StartupVideoDelayPatch
{
    private static void Prefix(ref int __0)
    {
        if (StartupVideoScope.Depth == 0) return;
        MelonLogger.Msg($"Pacing: startup logo wait {__0}ms -> 0ms");
        __0 = 0;
    }
}

// Use the game's existing no-cinematic branch. Preserve the original
// preference so enabling animations later does not consume the intro flag.
[HarmonyPatch]
internal static class OpeningCutscenePatch
{
    private const string Key = "Show Intro Cutscene";

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(OpeningPhase), "OpenPhase");
        yield return AccessTools.DeclaredMethod(typeof(OpeningPhase), "HandleCutscene");
    }

    private static void Prefix(out bool __state)
    {
        __state = false;
        if (!OresaMod.Suppress(AnimationCategory.Startup) || PlayerPrefs.GetInt(Key, 0) != 1) return;
        PlayerPrefs.SetInt(Key, 0);
        __state = true;
        MelonLogger.Msg("Pacing: opening cinematic skipped via native branch");
    }

    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) PlayerPrefs.SetInt(Key, 1);
        return __exception;
    }
}

// StartFadeIn only animates the swipe image; OpenPhase retains its
// sound event, Close call and next-phase event.
[HarmonyPatch(typeof(OpeningPhase), "StartFadeIn")]
internal static class OpeningSwipePatch
{
    private static bool Prefix(OpeningPhase __instance)
    {
        if (!OresaMod.Suppress(AnimationCategory.Startup)) return true;
        try
        {
            if (__instance._swipeFade == null) return true;
            __instance._swipeFade.gameObject.SetActive(false);
            MelonLogger.Msg("Pacing: opening menu swipe skipped");
            return false;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Opening swipe: {ex.Message}");
            return true;
        }
    }
}
