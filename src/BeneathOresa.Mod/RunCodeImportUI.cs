using BeneathOresa.Modules;
using HarmonyLib;
using Il2Cpp;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BeneathOresa.Mod;

// Scene-owned native uGUI controls. All import requests share the console's handler.
internal static class RunCodeImportUI
{
    private static GameObject? root, panel;
    private static float nextAttempt;
    private static RectTransform? entryRect;
    private static TextMeshProUGUI? nativeLabel, importLabel;
    private static Color nativeColor;
    private static TextMeshProUGUI? continueLabel;
    private static RectTransform? continueRect, newGameRect;
    private static Vector2 continueOriginal, newGameOriginal;
    private static bool rowsShifted;
    private static float rowPitch;
    private static Vector2 idleLabelLow, idleLabelHigh;
    private static float idleLabelFont, idleIconSize, idleIconCenter;
    private static float hoverAmount;
    private static int layoutWidth, layoutHeight;
    private static int referenceWidth, referenceHeight;
    private static Vector2 referenceLow, referenceHigh;
    private static float referenceFont, referenceIconSize, referenceIconCenter;
    private static float referencePitch;
    private static Image? importIcon;
    private static RectTransform? nativeIcon;
    private static bool iconAttempted;
    private static int layoutFrame;
    private static float referenceReadyAt;
    private static TMP_InputField? input;
    private static TextMeshProUGUI? error;
    private static Button? launch;
    private static TMP_FontAsset? font;
    private static NativeMenuSkin? skin;
    private static readonly List<UnityAction> listeners=new();
    private static readonly List<(Selectable control,bool enabled)> blocked=new();

    private static T Add<T>(GameObject go) where T:Component =>
        go.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<T>()).Cast<T>();

    private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
    {
        var go=new GameObject(name,Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
        var r=go.transform.Cast<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin=min; r.anchorMax=max;
        r.offsetMin=offsetMin; r.offsetMax=offsetMax;
        return r;
    }

    private static TextMeshProUGUI Text(string name,Transform parent,string content,float size,Vector2 min,Vector2 max)
    {
        var r=Rect(name,parent,min,max,Vector2.zero,Vector2.zero);
        var t=Add<TextMeshProUGUI>(r.gameObject);
        t.font=font; t.text=content; t.fontSize=size;
        NativeMenuSkin.Align(t);
        t.raycastTarget=false;
        return t;
    }

    private static Button Button(string name,Transform parent,Vector2 min,Vector2 max,Action action,bool styled=false)
    {
        var r=Rect(name,parent,min,max,new Vector2(4,4),new Vector2(-4,-4));
        var image=Add<Image>(r.gameObject);
        image.color=new Color(.27f,.23f,.18f,1);
        var b=Add<Button>(r.gameObject); b.targetGraphic=image;
        if(styled)skin!.Button(b,image);
        Text("Label",r,name,22,Vector2.zero,Vector2.one);
        UnityAction callback=(UnityAction)(()=>action());
        listeners.Add(callback); b.onClick.AddListener(callback);
        return b;
    }

    internal static void Open(HubPhase hub)
    {
        Close();
        try
        {
            var ui=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<ResumeRunUI>())
                .Select(x=>x.TryCast<ResumeRunUI>()).Single(x=>x!=null && x.gameObject.activeInHierarchy)!;
            font=ui._newGameButtonLabel.font;skin=new NativeMenuSkin();
            // Independent screen-space canvas, no inherited opacity or clipping.
            root=new GameObject("OresaImportCanvas",Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
            var r=root.transform.Cast<RectTransform>();
            var canvas=Add<Canvas>(root);
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=32000;
            var scaler=Add<CanvasScaler>(root);
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            Add<GraphicRaycaster>(root);
            var entry=Rect("ImportEntry",r,new Vector2(.5f,.12f),new Vector2(.5f,.12f),
                new Vector2(-95,-24),new Vector2(95,24));
            entryRect=entry;
            nativeLabel=ui._newGameButtonLabel;
            continueLabel=ui._continueButtonLabel;
            continueRect=ui._continueButton.transform.Cast<RectTransform>();
            newGameRect=ui._newGameButton.transform.Cast<RectTransform>();
            layoutFrame=Time.frameCount+3;
            referenceReadyAt=Time.realtimeSinceStartup+.65f;
            launch=Button("Import",entry,Vector2.zero,Vector2.one,Show);
            var graphic=launch.targetGraphic;
            graphic.color=new Color(1,1,1,0);
            importLabel=launch.GetComponentInChildren<TextMeshProUGUI>();
            importLabel.font=nativeLabel.font;
            importLabel.fontSize=30;
            importLabel.enableAutoSizing=false;
            importLabel.enableWordWrapping=false;
            importLabel.overflowMode=TextOverflowModes.Overflow;
            importLabel.fontStyle=nativeLabel.fontStyle;
            importLabel.alignment=nativeLabel.alignment;
            nativeColor=nativeLabel.color;
            nativeIcon=newGameRect.GetComponentsInChildren<Image>(true)
                .Where(x=>x!=null && x.sprite!=null && x.gameObject.activeInHierarchy)
                .Select(x=>x.rectTransform)
                .OrderBy(x=>Mathf.Abs(x.rect.width-x.rect.height))
                .FirstOrDefault();
            var iconRect=Rect("ImportIcon",launch.transform,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
            importIcon=Add<Image>(iconRect.gameObject);
            importIcon.raycastTarget=false;
            importIcon.preserveAspect=true;
            importIcon.gameObject.SetActive(false);
            importLabel.color=nativeColor;
            entry.gameObject.SetActive(false);

            var p=Rect("ImportDialog",r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            panel=p.gameObject;
            var backdrop=Add<Image>(panel); backdrop.color=new Color(0,0,0,.78f);
            var body=Rect("Dialog",p,new Vector2(.5f,.5f),new Vector2(.5f,.5f),
                new Vector2(-340,-220),new Vector2(340,220));
            skin.Panel(Add<Image>(body.gameObject));
            Text("Title",body,"Import run",30,new Vector2(.10f,.79f),new Vector2(.90f,.91f));
            Text("Hint",body,"Enter a six-character run code.",20,new Vector2(.10f,.64f),new Vector2(.90f,.76f));
            var field=Rect("Input",body,new Vector2(.10f,.43f),new Vector2(.65f,.57f),Vector2.zero,Vector2.zero);
            var fieldImage=Add<Image>(field.gameObject); fieldImage.color=new Color(.19f,.21f,.25f,1);
            var viewport=Rect("Viewport",field,Vector2.zero,Vector2.one,new Vector2(8,5),new Vector2(-8,-5));
            Add<RectMask2D>(viewport.gameObject);
            var value=Text("Value",viewport,"",28,Vector2.zero,Vector2.one);
            NativeMenuSkin.Align(value,true);
            var placeholder=Text("Placeholder",viewport,"Run code",24,Vector2.zero,Vector2.one);
            NativeMenuSkin.Align(placeholder,true);placeholder.color=new Color(.65f,.65f,.65f,1);
            input=Add<TMP_InputField>(field.gameObject);
            input.targetGraphic=fieldImage; input.textViewport=viewport;
            input.textComponent=value; input.placeholder=placeholder;
            input.lineType=TMP_InputField.LineType.SingleLine;
            skin.Field(fieldImage,input);
            input.characterLimit=0; // reject malformed input instead of silently truncating it
            Button("Paste",body,new Vector2(.69f,.43f),new Vector2(.90f,.57f),Paste,true);
            error=Text("Error",body,"",18,new Vector2(.10f,.29f),new Vector2(.90f,.40f));
            error.color=new Color(1,.65f,.5f,1); error.enableAutoSizing=true; error.fontSizeMin=12; error.fontSizeMax=18;
            Button("Back",body,new Vector2(.10f,.10f),new Vector2(.44f,.23f),Hide,true);
            Button("Go",body,new Vector2(.56f,.10f),new Vector2(.90f,.23f),Go,true);
            panel.SetActive(false);
            Canvas.ForceUpdateCanvases();
            var position=RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,entry.position);
            MelonLogger.Msg($"Import UI attached: active={root.activeInHierarchy}, canvas={canvas.name}, position={position}, screen={Screen.width}x{Screen.height}, size={entry.rect.size}");
        }
        catch(Exception ex) { Close(); MelonLogger.Warning("Import UI unavailable: "+ex); }
    }

    private static Camera? CanvasCamera(RectTransform rect)
    {
        var canvas=rect.GetComponentInParent<Canvas>();
        return canvas!=null && canvas.renderMode!=RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
    }

    private static (Vector2 low,Vector2 high) Bounds(RectTransform rect)
    {
        var corners=new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
        rect.GetWorldCorners(corners);
        var camera=CanvasCamera(rect);
        return (RectTransformUtility.WorldToScreenPoint(camera,corners[0]),
                RectTransformUtility.WorldToScreenPoint(camera,corners[2]));
    }

    private static Vector2 RowOffset(RectTransform rect,float pitch)
    {
        var parent=rect.parent.Cast<RectTransform>();
        var camera=CanvasCamera(rect);
        var start=RectTransformUtility.WorldToScreenPoint(camera,rect.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,start,camera,out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,start+new Vector2(0,pitch),camera,out var b);
        return b-a;
    }

    private static void PositionEntry()
    {
        if(entryRect==null || nativeLabel==null || root==null || importLabel==null ||
           continueLabel==null || continueRect==null || newGameRect==null || Time.frameCount<layoutFrame) return;
        if(referenceWidth!=Screen.width || referenceHeight!=Screen.height)
            if(Time.realtimeSinceStartup<referenceReadyAt) return;
        var native=nativeLabel.rectTransform;
        var (low,high)=Bounds(native);
        float height=high.y-low.y;
        if(height<=0 || high.x<=low.x) return;
        if(!rowsShifted)
        {
            var (continueLow,continueHigh)=Bounds(continueLabel.rectTransform);
            rowPitch=(continueLow.y+continueHigh.y-low.y-high.y)*.5f;
            if(rowPitch<height*.6f || rowPitch>Screen.height*.2f) rowPitch=Screen.height*.059f;
            continueOriginal=continueRect.anchoredPosition;
            newGameOriginal=newGameRect.anchoredPosition;
            // Move only the first two native rows upward, preserving the footer and other rows.
            continueRect.anchoredPosition=continueOriginal+RowOffset(continueRect,rowPitch);
            newGameRect.anchoredPosition=newGameOriginal+RowOffset(newGameRect,rowPitch);
            rowsShifted=true;
            Canvas.ForceUpdateCanvases();
            MelonLogger.Msg($"Import layout: native rows shifted by {rowPitch:F1} screen pixels.");
            (low,high)=Bounds(native);
            height=high.y-low.y;
        }
        // Freeze the layout reference at rest. Native New Game animates its label on
        // hover; sampling that animated geometry every frame made Import follow it.
        if(layoutWidth!=Screen.width || layoutHeight!=Screen.height)
        {
            idleLabelLow=low;
            idleLabelHigh=high;
            idleLabelFont=nativeLabel.fontSize*(height/native.rect.height);
            idleIconSize=rowPitch*.72f;
            idleIconCenter=high.x+rowPitch*.66f;
            if(nativeIcon!=null)
            {
                var (il,ih)=Bounds(nativeIcon);
                if(ih.x>il.x && ih.y>il.y && ih.x-il.x<rowPitch*1.5f)
                {
                    idleIconCenter=(il.x+ih.x)*.5f;
                    idleIconSize=Mathf.Min(ih.x-il.x,ih.y-il.y);
                }
            }
            // Reuse the initial settled hub reference on subsequent visits at the
            // same resolution. The returning hub can still be sliding horizontally.
            if(referenceWidth==Screen.width && referenceHeight==Screen.height)
            {
                idleLabelLow=referenceLow;
                idleLabelHigh=referenceHigh;
                idleLabelFont=referenceFont;
                idleIconSize=referenceIconSize;
                idleIconCenter=referenceIconCenter;
                rowPitch=referencePitch;
                MelonLogger.Msg("Import layout: reused initial hub reference.");
            }
            else
            {
                referenceWidth=Screen.width; referenceHeight=Screen.height;
                referenceLow=idleLabelLow; referenceHigh=idleLabelHigh;
                referenceFont=idleLabelFont; referenceIconSize=idleIconSize;
                referenceIconCenter=idleIconCenter; referencePitch=rowPitch;
                MelonLogger.Msg($"Import layout reference: label={referenceLow}..{referenceHigh}, iconX={referenceIconCenter:F1}.");
            }
            layoutWidth=Screen.width; layoutHeight=Screen.height;
        }
        low=idleLabelLow; high=idleLabelHigh;
        height=high.y-low.y;
        float center=(low.y+high.y)*.5f-rowPitch;
        float hitHeight=Mathf.Min(height,rowPitch*.80f);
        float bottom=center-hitHeight*.5f, top=center+hitHeight*.5f;
        // Give the overlay generous width while keeping the native right text edge.
        float left=Mathf.Max(0,high.x-Screen.width*.12f);
        var min=new Vector2(left/Screen.width,bottom/Screen.height);
        var max=new Vector2(high.x/Screen.width,top/Screen.height);
        if(min.y<0 || max.x>1 || max.y>1) return;
        entryRect.anchorMin=min; entryRect.anchorMax=max;
        entryRect.offsetMin=Vector2.zero; entryRect.offsetMax=Vector2.zero;
        var buttonRect=launch!.transform.Cast<RectTransform>();
        buttonRect.offsetMin=Vector2.zero; buttonRect.offsetMax=Vector2.zero;
        launch.targetGraphic.raycastPadding=Vector4.zero;
        importLabel.alignment=TextAlignmentOptions.MidlineRight;
        // Translate the native font size from its canvas units to this overlay's units.
        var overlayScale=root.GetComponent<Canvas>().scaleFactor;
        if(overlayScale>0) importLabel.fontSize=idleLabelFont/overlayScale;
        importLabel.margin=Vector4.zero;
        entryRect.gameObject.SetActive(true);
        if(importIcon!=null && !iconAttempted)
        {
            iconAttempted=true;
            var sprite=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Sprite>())
                .Select(x=>x.TryCast<Sprite>()).FirstOrDefault(x=>x!=null && x.name=="mission_item_positive");
            if(sprite!=null)
            {
                importIcon.sprite=sprite;
                importIcon.rectTransform.localScale=new Vector3(1,-1,1);
                importIcon.gameObject.SetActive(true);
                MelonLogger.Msg("Import icon: mission_item_positive (vertical flip).");
            }
            else MelonLogger.Warning("Import icon not loaded; text-only fallback.");
        }
        float iconSize=idleIconSize;
        float iconCenter=idleIconCenter;
        bool hasIcon=importIcon!=null && importIcon.sprite!=null;
        float right=hasIcon ? Mathf.Min(Screen.width,Mathf.Max(high.x,iconCenter+iconSize*.5f+rowPitch*.06f)) : high.x;
        entryRect.anchorMax=new Vector2(right/Screen.width,top/Screen.height);
        // One button spans the visible label and icon; retain the label's native right edge.
        var labelRect=importLabel.rectTransform;
        labelRect.offsetMin=Vector2.zero;
        labelRect.offsetMax=new Vector2((high.x-right)/overlayScale,0);
        var pointer=UnityEngine.Input.mousePosition;
        bool hover=launch.IsHighlighted() && pointer.x>=left && pointer.x<=right &&
            pointer.y>=bottom && pointer.y<=top && (panel==null || !panel.activeSelf);
        hoverAmount=Mathf.MoveTowards(hoverAmount,hover ? 1f : 0f,Time.unscaledDeltaTime*12f);
        importLabel.fontSize=idleLabelFont/overlayScale*Mathf.Lerp(1f,1.12f,hoverAmount);
        if(hasIcon)
        {
            var ir=importIcon!.rectTransform;
            ir.anchorMin=ir.anchorMax=new Vector2(1,.5f);
            ir.pivot=new Vector2(.5f,.5f);
            ir.anchoredPosition=new Vector2((iconCenter-right)/overlayScale,0);
            float size=iconSize*Mathf.Lerp(.86f,1f,hoverAmount)/overlayScale;
            ir.sizeDelta=new Vector2(size,size);
        }
        // Native Selectable pointer state, rather than the oversized label bounds.
        importLabel.color=hover ? Color.white : nativeColor;
    }

    internal static void Update()
    {
        if(root!=null) PositionEntry();
        if(Time.realtimeSinceStartup<nextAttempt) return;
        nextAttempt=Time.realtimeSinceStartup+1f;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Menu")
        {
            if(root!=null) Close();
            return;
        }
        var hub=Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<HubPhase>())
            .Select(x=>x.TryCast<HubPhase>()).FirstOrDefault(x=>x!=null && x.gameObject.activeInHierarchy && x._isOpening && !x._isClosing);
        if(hub==null) { if(root!=null) Close(); return; }
        if(root==null || !root.activeInHierarchy) Open(hub);
    }

    private static void Show()
    {
        if(panel==null || root==null || input==null || launch==null) return;
        try
        {
            blocked.Clear();
            foreach(var s in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Selectable>()).Select(x=>x.TryCast<Selectable>()))
            {
                if(s==null || !s.gameObject.activeInHierarchy || !s.gameObject.scene.IsValid() || s.transform.IsChildOf(root.transform)) continue;
                blocked.Add((s,s.interactable)); s.interactable=false;
            }
            launch.interactable=false;
            panel.SetActive(true);
            error!.text="";
            input.text="";
            input.Select(); input.ActivateInputField();
        }
        catch(Exception ex) { Hide(); MelonLogger.Warning("Import dialog: "+ex.Message); }
    }

    private static void Paste()
    {
        if(input!=null) input.text=GUIUtility.systemCopyBuffer ?? "";
    }

    private static void Go()
    {
        if(input==null || error==null) return;
        string code=input.text;
        if(!RunCodeCodec.TryDecode(code,out _)) { error.text="Invalid six-character run code."; return; }
        var result=OresaMod.ExecuteUiCommand("import run "+code);
        if(!result.Success) { error.text=result.Message; return; }
        Hide();
    }

    private static void Hide()
    {
        if(input!=null) input.DeactivateInputField();
        if(panel!=null) panel.SetActive(false);
        foreach(var (s,enabled) in blocked) if(s!=null) s.interactable=enabled;
        blocked.Clear();
        if(launch!=null) launch.interactable=true;
    }

    internal static void Close()
    {
        Hide();
        if(rowsShifted)
        {
            if(continueRect!=null) continueRect.anchoredPosition=continueOriginal;
            if(newGameRect!=null) newGameRect.anchoredPosition=newGameOriginal;
        }
        rowsShifted=false;
        layoutWidth=0; layoutHeight=0; hoverAmount=0;
        importIcon=null; nativeIcon=null; iconAttempted=false;
        continueRect=null; newGameRect=null; continueLabel=null;
        if(root!=null) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
        root=null; panel=null; input=null; error=null; launch=null; font=null;skin=null;
        listeners.Clear();
        entryRect=null; nativeLabel=null; importLabel=null;
    }
}

[HarmonyPatch(typeof(HubPhase),nameof(HubPhase.OpenPhase))]
internal static class ImportUIOpenPatch
{
    private static void Postfix(HubPhase __instance)=>RunCodeImportUI.Open(__instance);
}

[HarmonyPatch(typeof(HubPhase),nameof(HubPhase.ClosePhase))]
internal static class ImportUIClosePatch
{
    private static void Postfix()=>RunCodeImportUI.Close();
}
