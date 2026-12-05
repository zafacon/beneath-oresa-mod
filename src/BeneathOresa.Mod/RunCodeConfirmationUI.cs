using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Il2CppTMPro;
using UnityEngine.Events;

namespace BeneathOresa.Mod;

// Native canvas controls, attached to the existing confirmation button's layout.
internal static class RunCodeConfirmationUI
{
    private static CompanionPhase? phase;
    private static GameObject? root;
    private static TextMeshProUGUI? label;
    private static Button? copy;
    private static UnityAction? copyAction;
    private static string? displayedCode;

    internal static void Open(CompanionPhase value)
    {
        Close();
        if(value.runParams?.runTemplateAsset?.name!="Regular") return;
        try
        {
            phase=value;
            var ui=value._companionPhaseUI;
            var anchor=ui._okButton.transform.Cast<RectTransform>();
            root=new GameObject("OresaRunCode",Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var rect=root.transform.Cast<RectTransform>();
            rect.SetParent(anchor,false);
            rect.anchorMin=new Vector2(0,1);
            rect.anchorMax=new Vector2(1,1);
            rect.pivot=new Vector2(.5f,0);
            rect.anchoredPosition=new Vector2(0,8);
            rect.sizeDelta=new Vector2(0,36);
            var labelObject=new GameObject("Code",Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var lr=labelObject.transform.Cast<RectTransform>();
            lr.SetParent(rect,false);
            lr.anchorMin=Vector2.zero; lr.anchorMax=new Vector2(.72f,1);
            lr.offsetMin=Vector2.zero; lr.offsetMax=Vector2.zero;
            label=labelObject.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<TextMeshProUGUI>()).Cast<TextMeshProUGUI>();
            label.font=ui._nameField.font;
            label.fontSize=22;
            label.enableAutoSizing=true;
            label.fontSizeMin=12; label.fontSizeMax=22;
            label.alignment=TextAlignmentOptions.Center;
            label.raycastTarget=false;
            var copyObject=new GameObject("Copy",Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var cr=copyObject.transform.Cast<RectTransform>();
            cr.SetParent(rect,false);
            cr.anchorMin=new Vector2(.72f,0); cr.anchorMax=Vector2.one;
            cr.offsetMin=new Vector2(4,0); cr.offsetMax=Vector2.zero;
            var image=copyObject.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<Image>()).Cast<Image>();
            image.color=new Color(.28f,.24f,.18f,.95f);
            copy=copyObject.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<Button>()).Cast<Button>();
            copy.targetGraphic=image;
            var textObject=new GameObject("CopyLabel",Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var tr=textObject.transform.Cast<RectTransform>();
            tr.SetParent(cr,false);
            tr.anchorMin=Vector2.zero; tr.anchorMax=Vector2.one;
            tr.offsetMin=Vector2.zero; tr.offsetMax=Vector2.zero;
            var text=textObject.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<TextMeshProUGUI>()).Cast<TextMeshProUGUI>();
            text.font=label.font; text.fontSize=16; text.alignment=TextAlignmentOptions.Center;
            text.text="Copy"; text.raycastTarget=false;
            copyAction=(UnityAction)Copy;
            copy.onClick.AddListener(copyAction);
            Update();
        }
        catch(Exception ex) { Close(); MelonLogger.Warning("Run code UI unavailable: "+ex.Message); }
    }

    private static void Copy()
    {
        if(displayedCode!=null) GUIUtility.systemCopyBuffer=displayedCode;
    }

    internal static void Update()
    {
        if(root==null || phase==null || label==null || copy==null) return;
        try
        {
            WorldSeedIntegration.BeginDraft(phase.runParams);
            var config=WorldSeedIntegration.Preview(phase.runParams);
            displayedCode=config.HasValue ? RunCodeCodec.Encode(config.Value) : null;
            label.text=displayedCode ?? "Non-shareable";
            copy.interactable=displayedCode!=null;
        }
        catch(Exception ex) { Close(); MelonLogger.Warning("Run code UI update failed: "+ex.Message); }
    }

    internal static void Close()
    {
        if(root!=null) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
        phase=null; root=null; label=null; copy=null; copyAction=null; displayedCode=null;
    }
}

[HarmonyPatch(typeof(CompanionPhase),nameof(CompanionPhase.OpenPhase))]
internal static class RunCodeConfirmationOpenPatch
{
    private static void Postfix(CompanionPhase __instance) => RunCodeConfirmationUI.Open(__instance);
}

[HarmonyPatch(typeof(CompanionPhase),nameof(CompanionPhase.ClosePhase))]
internal static class RunCodeConfirmationClosePatch
{
    private static void Postfix() => RunCodeConfirmationUI.Close();
}

[HarmonyPatch(typeof(CompanionPhase),nameof(CompanionPhase.ReturnToPreviousPhase))]
internal static class ImportedBackPatch
{
    private static bool Prefix(CompanionPhase __instance) => !RunCodeMenuFlow.ReturnToHub(__instance);
}
