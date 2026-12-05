using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using UnityEngine.Playables;
using BeneathOresa.Model;

namespace BeneathOresa.Mod;

// Native Activate initializes the timeline context and invokes the activation
// callback before this postfix. Evaluate only the dedicated roaming director.
// Stop then emits the native completion event; never invoke it manually.
[HarmonyPatch(typeof(RoamingPhase), "Activate")]
internal static class RoamingAnimationPatch
{
    private static void Postfix(RoamingPhase __instance)
    {
        if (!OresaMod.Suppress(AnimationCategory.Transitions)) return;
        try
        {
            var director = __instance._director;
            var timeline = __instance._timeline;
            if (director == null || timeline == null ||
                director.state != PlayState.Playing ||
                director.playableAsset == null ||
                director.playableAsset.Pointer != timeline.Pointer) return;
            double duration = director.duration;
            if (!double.IsFinite(duration) || duration <= 0) return;
            // Evaluate in order so position references and clip lifecycle
            // callbacks initialize before later clips. No rendered frames.
            const double step = 1.0 / 30.0;
            double start = Math.Clamp(director.time, 0, duration);
            // Guard against unexpectedly large or non-roaming assets.
            if (duration > 60) return;
            for (double t = start; t < duration; t += step)
            {
                if (director == null || director.state != PlayState.Playing) return;
                director.time = t;
                director.Evaluate();
            }
            if (director == null || director.state != PlayState.Playing) return;
            director.time = duration;
            director.Evaluate();
            if (director != null && director.state == PlayState.Playing)
                director.Stop();
            MelonLogger.Msg($"Pacing: roaming timeline {timeline.name} ({duration:F2}s) completed without rendered playback");
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Roaming completion failed; native director retained: {ex.Message}");
        }
    }
}
