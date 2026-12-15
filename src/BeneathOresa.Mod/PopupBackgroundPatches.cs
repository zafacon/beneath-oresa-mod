using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;
using Il2CppBrokenSpear.GraphicsLibrary;
using MelonLoader;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

// Blur duration and time-scale duration share a serialized field. Scope only
// the visual BlurController call; never rewrite the time-scale event.
[HarmonyPatch(typeof(PopupCenter), "SetBlurAndTimeScale")]
internal static class PopupBackgroundScope
{
    internal sealed record Context(IntPtr Center, int Scene, AnimationCategory? Category);
    [ThreadStatic] internal static Context? Active;
    internal static Context? Last;

    private static void Prefix(PopupCenter __instance, StaticPopup popup, out Context? __state)
    {
        __state=Active;
        Active=new(__instance.Pointer,SceneManager.GetActiveScene().handle,
            popup==null?null:CardPopupScope.Category(popup));
    }
    private static Exception? Finalizer(Exception? __exception, Context? __state)
    {
        Active=__state;
        return __exception;
    }
}

[HarmonyPatch(typeof(BlurController), "Trigger")]
internal static class PopupBackgroundFadePatch
{
    private static void Prefix(ref float duration, BlurProfile profile, bool deactivateOnComplete)
    {
        try
        {
            var active=PopupBackgroundScope.Active;
            PopupBackgroundScope.Context? context=null;
            if(active!=null && !deactivateOnComplete)
            {
                context=active;
                PopupBackgroundScope.Last=active;
            }
            else if(deactivateOnComplete)
            {
                var last=PopupBackgroundScope.Last;
                PopupBackgroundScope.Last=null;
                var service=ServiceLocator.Instance;
                var center=service==null?null:service._popupCenter;
                // Closing the final popup takes a separate native async path.
                if(last!=null && center!=null && center.Pointer==last.Center
                    && last.Scene==SceneManager.GetActiveScene().handle && center._popups.Count==0
                    && profile!=null && BlurProfile.defaultProfile!=null
                    && profile.Pointer==BlurProfile.defaultProfile.Pointer)
                    context=last;
            }
            else if(profile==null || profile.name!="BlurProfileSeeThrough")
            {
                // An unrelated blur request invalidates the previous association.
                PopupBackgroundScope.Last=null;
            }
            if(profile!=null && profile.name=="BlurProfileSeeThrough")return;
            if(context?.Category is not AnimationCategory category || !OresaMod.Suppress(category) || duration<=.001f)return;
            float before=duration;
            duration=.001f;
            MelonLogger.Msg($"Pacing: {category} popup background {(deactivateOnComplete?"close":"open")} {before:F3}s -> {duration:F3}s");
        }
        catch(Exception ex){MelonLogger.Warning($"Popup background pacing: {ex.Message}");}
    }
}
