using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace BeneathOresa.Mod;

// One scene-owned widget per native pause button. Reattach only when the anchor changes.
internal static class RunCodeHud
{
    private static PauseButton? anchor;
    private static GameObject? root;
    private static TextMeshProUGUI? label;
    private static UnityAction? click;
    private static string? code;
    private static float nextSearch;

    internal static void Update()
    {
        try
        {
            var config=WorldSeedIntegration.CurrentCode;
            if(config==null || SceneManager.GetActiveScene().name=="Menu")
            {
                Close();
                return;
            }
            string expected=RunCodeCodec.Encode(config.Value);
            if(root!=null && anchor!=null && anchor.isActiveAndEnabled && root.activeInHierarchy)
            {
                if(code!=expected) { code=expected; label!.text=code; }
                return;
            }
            if(Time.realtimeSinceStartup<nextSearch) return;
            nextSearch=Time.realtimeSinceStartup+.5f;
            Close();
            var candidates=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<PauseButton>())
                .Select(x=>x.TryCast<PauseButton>())
                .Where(x=>x!=null && x.isActiveAndEnabled && x.gameObject.scene.IsValid()).ToArray();
            if(candidates.Length!=1) return;
            Open(candidates[0]!,expected);
        }
        catch(Exception ex)
        {
            Close();
            nextSearch=Time.realtimeSinceStartup+5;
            MelonLogger.Warning("Run code HUD unavailable: "+ex.Message);
        }
    }

    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var go=new GameObject(name,Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
        var r=go.transform.Cast<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin=min; r.anchorMax=max;
        r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero;
        return r;
    }

    private static T Add<T>(GameObject go) where T:Component =>
        go.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<T>()).Cast<T>();

    private static void Open(PauseButton button,string expected)
    {
        anchor=button;
        var rect=button.transform.Cast<RectTransform>();
        // Sibling control under the settings icon; no inherited pause click handler.
        var r=Rect("OresaRunCodeHUD",rect.parent,Vector2.zero,Vector2.zero);
        root=r.gameObject;
        var parent=rect.parent.Cast<RectTransform>();
        var corners=new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
        rect.GetWorldCorners(corners);
        var bottomRight=parent.InverseTransformPoint(corners[3]);
        r.anchorMin=r.anchorMax=parent.pivot;
        r.pivot=new Vector2(1,1);
        r.anchoredPosition=new Vector2(bottomRight.x,bottomRight.y-8);
        r.sizeDelta=new Vector2(176,32);
        r.SetAsLastSibling();
        var canvas=rect.GetComponentInParent<Canvas>();
        var nativeText=canvas?.GetComponentsInChildren<TextMeshProUGUI>(true)
            .FirstOrDefault(t=>t!=null && t.font!=null);
        var font=nativeText?.font ?? TMP_Settings.defaultFontAsset;
        if(font==null) throw new InvalidOperationException("HUD font unavailable.");
        var background=Add<Image>(root);
        background.color=new Color(.08f,.10f,.13f,.85f);
        background.raycastTarget=false;
        label=Add<TextMeshProUGUI>(Rect("Code",r,Vector2.zero,new Vector2(.64f,1)).gameObject);
        label.font=font; label.fontSize=20; label.alignment=TextAlignmentOptions.Center;
        label.raycastTarget=false;
        code=expected; label.text=code;
        var copy=Rect("Copy",r,new Vector2(.64f,0),Vector2.one);
        var image=Add<Image>(copy.gameObject);
        image.color=new Color(.27f,.23f,.18f,1);
        var control=Add<Button>(copy.gameObject);
        control.targetGraphic=image;
        var text=Add<TextMeshProUGUI>(Rect("Label",copy,Vector2.zero,Vector2.one).gameObject);
        text.font=font; text.fontSize=16; text.text="Copy";
        text.alignment=TextAlignmentOptions.Center; text.raycastTarget=false;
        click=(UnityAction)(()=>
        {
            if(code!=null && !OresaConsoleOverlay.BlocksGameplayInput)
                GUIUtility.systemCopyBuffer=code;
        });
        control.onClick.AddListener(click);
        MelonLogger.Msg("Run code HUD attached: "+expected);
    }

    internal static void Close()
    {
        if(root!=null) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
        root=null; anchor=null; label=null; click=null; code=null;
    }
}
