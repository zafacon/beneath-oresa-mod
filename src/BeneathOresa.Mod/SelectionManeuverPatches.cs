using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;
using Il2CppBrokenSpear.TimelineTools;
using MelonLoader;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BeneathOresa.Mod;

// SetDelegateAndSkipMarkers and Play execute synchronously in the generic
// action's native MoveNext. Bind that exact action and timeline, not global
// card resolution or an async state machine detour.
internal static class SelectionManeuverScope
{
    internal sealed record Candidate(IntPtr Action, IntPtr Timeline, int Frame, string Card);
    [ThreadStatic] internal static Candidate? Pending;
    [ThreadStatic] internal static Candidate? Active;
}

[HarmonyPatch(typeof(TimelineBaseAction), "SetDelegateAndSkipMarkers")]
internal static class SelectionManeuverIdentifyPatch
{
    private static void Prefix(TimelineBaseAction __instance, SequenceAsset sequence, TimelineAsset timeline, CustomBehaviourParameters parameters)
    {
        SelectionManeuverScope.Pending = null;
        if (!OresaMod.Suppress(AnimationCategory.SelectionManeuvers)) return;
        try
        {
            if (__instance.TryCast<TimelineGenericAction>() == null || sequence == null || timeline == null || parameters == null || !parameters.ContainsKey("Card")) return;
            var card = parameters["Card"]?.TryCast<Card>();
            if (card?.Asset == null || !SelectionManeuverPolicy.Allows(card.Asset.name, sequence.name)) return;
            SelectionManeuverScope.Pending = new(__instance.Pointer, timeline.Pointer, Time.frameCount, card.Asset.name);
        }
        catch (Exception ex) { MelonLogger.Warning($"Selection maneuver identification: {ex.Message}"); }
    }
}

[HarmonyPatch(typeof(TimelineBaseAction), "Play")]
internal static class SelectionManeuverPlayPatch
{
    private static void Prefix(TimelineBaseAction __instance, TimelineAsset timeline, out SelectionManeuverScope.Candidate? __state)
    {
        __state = SelectionManeuverScope.Active;
        var candidate = SelectionManeuverScope.Pending;
        SelectionManeuverScope.Pending = null;
        SelectionManeuverScope.Active = candidate != null && timeline != null && candidate.Action == __instance.Pointer && candidate.Timeline == timeline.Pointer && candidate.Frame == Time.frameCount ? candidate : null;
    }
    private static Exception? Finalizer(Exception? __exception, SelectionManeuverScope.Candidate? __state)
    {
        SelectionManeuverScope.Active = __state;
        return __exception;
    }
}

[HarmonyPatch(typeof(OnDemandPlayableDirector), "Play")]
internal static class SelectionManeuverDirectorPatch
{
    private static void Postfix(OnDemandPlayableDirector __instance, TimelineAsset asset)
    {
        var candidate = SelectionManeuverScope.Active;
        if (candidate == null || asset == null || candidate.Timeline != asset.Pointer) return;
        try
        {
            var director = __instance.Director;
            if (director == null || director.state != PlayState.Playing || director.playableAsset == null || director.playableAsset.Pointer != asset.Pointer || __instance.AltersTimeScale) return;
            var graph = director.playableGraph;
            if (!graph.IsValid() || graph.GetRootPlayableCount() != 1) return;
            var root = graph.GetRootPlayable(0);
            if (!root.IsValid()) return;
            root.GetHandle().SetSpeed(SelectionManeuverPolicy.PlaybackSpeed);
            MelonLogger.Msg($"Pacing: selection maneuver {candidate.Card}/{asset.name} accelerated {SelectionManeuverPolicy.PlaybackSpeed:F1}x; duration={director.duration:F2}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Selection maneuver playback: {ex.Message}"); }
    }
}
