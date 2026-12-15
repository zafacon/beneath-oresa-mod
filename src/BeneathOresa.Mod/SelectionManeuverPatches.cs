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
    internal sealed record Candidate(IntPtr Action, IntPtr Timeline, int Frame, string Card, double Speed, bool Enemy);
    [ThreadStatic] internal static Candidate? Pending;
    [ThreadStatic] internal static Candidate? Active;
}

[HarmonyPatch(typeof(TimelineBaseAction), "SetDelegateAndSkipMarkers")]
internal static class SelectionManeuverIdentifyPatch
{
    private static void Postfix(TimelineBaseAction __instance, SequenceAsset sequence, TimelineAsset timeline, CustomBehaviourParameters parameters, Il2CppSystem.Collections.Generic.List<TaskNode> delegateNodes)
    {
        SelectionManeuverScope.Pending = null;

        try
        {
            if(sequence==null || timeline==null) return;
            if(OresaMod.Suppress(AnimationCategory.EnemyAttacks) && __instance.TryCast<TimelineAttackAction>()!=null)
            {
                // Verify the actual actor at Play, not merely the action subtype.
                SelectionManeuverScope.Pending=new(__instance.Pointer,timeline.Pointer,Time.frameCount,sequence.name,2d,true);
                return;
            }
            if (!OresaMod.Suppress(AnimationCategory.SelectionManeuvers) || __instance.TryCast<TimelineGenericAction>() == null || parameters == null || !parameters.ContainsKey("Card")) return;
            var card = parameters["Card"]?.TryCast<Card>();
            if (card?.Asset == null || !SelectionManeuverPolicy.Allows(card.Asset.name, sequence.name)) return;
            var data = __instance._timelineData;
            if (data == null || data.Mode != TimelineData.MarkerMode.DelegateAndSkip ||
                !SelectionManeuverPolicy.AllowsMarkers(delegateNodes?.Count ?? 0, data.DelegateMakerCount, data.SkipMakerCount))
            {
                MelonLogger.Msg($"Pacing: card maneuver {card.Asset.name}/{sequence.name} left native: unexpected marker structure");
                return;
            }
            SelectionManeuverScope.Pending = new(__instance.Pointer, timeline.Pointer, Time.frameCount, card.Asset.name, SelectionManeuverPolicy.PlaybackSpeed, false);
        }
        catch (Exception ex) { MelonLogger.Warning($"Selection maneuver identification: {ex.Message}"); }
    }
}

[HarmonyPatch(typeof(TimelineBaseAction), "Play")]
internal static class SelectionManeuverPlayPatch
{
    private static void Prefix(TimelineBaseAction __instance, TimelineAsset timeline, Character instigator, out SelectionManeuverScope.Candidate? __state)
    {
        __state = SelectionManeuverScope.Active;
        var candidate = SelectionManeuverScope.Pending;
        SelectionManeuverScope.Pending = null;
        SelectionManeuverScope.Active = candidate != null && timeline != null && candidate.Action == __instance.Pointer && candidate.Timeline == timeline.Pointer && candidate.Frame == Time.frameCount && (instigator != null && (candidate.Enemy ? !instigator.IsHero && instigator.FoeAsset != null : instigator.IsHero)) ? candidate : null;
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
            root.GetHandle().SetSpeed(candidate.Speed);
            MelonLogger.Msg($"Pacing: {(candidate.Enemy?"enemy attack":"card maneuver")} {candidate.Card}/{asset.name} accelerated {candidate.Speed:F1}x; duration={director.duration:F2}s");
        }
        catch (Exception ex) { MelonLogger.Warning($"Selection maneuver playback: {ex.Message}"); }
    }
}
