using System.Reflection;
using HarmonyLib;
using Il2Cpp;

namespace BeneathOresa.Mod;

// Block user action entry points, not gameplay resolution or device lifecycle.
// Peek/upgrade release callbacks remain native to avoid stuck held actions.
[HarmonyPatch]
internal static class ConsoleInputCapturePatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var name in new[] { "EndTurn", "TargetNext", "TargetPrevious", "ToggleDrawPile",
            "ToggleDiscardPile", "TogglePause", "ToggleDeck", "Escape", "Cancel", "ScrollDown", "ScrollUp", "Navigate" })
            yield return AccessTools.DeclaredMethod(typeof(InputController), name);
    }
    private static bool Prefix() => !OresaConsoleOverlay.BlocksGameplayInput;
}
