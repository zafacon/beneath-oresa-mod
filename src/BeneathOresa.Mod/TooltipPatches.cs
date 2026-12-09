using System.Reflection;
using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;

namespace BeneathOresa.Mod;

// Native Update owns localization, positioning and visibility. Advance only
// the wait counter when the hover starts; leave hover exit and targeting native.
[HarmonyPatch(typeof(FoeNameUIPanel), "OnCharacterHoverStarted")]
internal static class FoeNameDelayPatch
{
    private static void Postfix(FoeNameUIPanel __instance)
    {
        if (OresaMod.Suppress(AnimationCategory.Tooltips) && __instance._showDelay > 0f)
            __instance._hoverDelay = __instance._showDelay;
    }
}

// A negative preference means disabled, not a delay. Preserve that sentinel
// and every native eligibility, pointer, and hover-end check.
[HarmonyPatch(typeof(TooltipInputLayer), "get_Delay")]
internal static class KeywordTooltipDelayPatch
{
    private static void Postfix(ref float __result)
    {
        if (OresaMod.Suppress(AnimationCategory.Tooltips) && __result > 0f)
            __result = 0f;
    }
}

// SimpleTooltip uses a linked sequence with a native hide completion callback.
// Accelerate on normal DOTween updates rather than forcing completion.
[HarmonyPatch]
internal static class SimpleTooltipPacing
{
    [ThreadStatic] internal static int Depth;
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(SimpleTooltip), "ShowTooltip");
        yield return AccessTools.DeclaredMethod(typeof(SimpleTooltip), "HideTooltip");
    }
    private static void Prefix(out bool __state)
    {
        __state = OresaMod.Suppress(AnimationCategory.Tooltips);
        if (__state) Depth++;
    }
    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        if (__state) Depth--;
        return __exception;
    }
}
