using BeneathOresa.Interfaces.Console;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeneathOresa.Mod;

// Scene-owned frontend. The controller retains command history and transcript.
// No execution, parser, engine, or persistence semantics in this view.
internal sealed class FullscreenConsoleView : IDisposable
{
    private static FullscreenConsoleView? current;
    private static TMP_FontAsset? cachedFont;
    private static Font? sourceFont;
    private static string fontName = "Game font";
    private readonly GameObject root;
    private readonly EventSystem events;
    private readonly int scene;
    private readonly List<UnityAction> listeners = new();
    private UnityAction<float>? opacityListener;
    private TextMeshProUGUI? opacityLabel;
    private float saveAt = -1;
    private readonly List<(Image Image, string Role)> surfaces = new();
    private readonly List<TextMeshProUGUI> labels = new();
    private readonly TMP_InputField composer, transcript;
    private readonly Scrollbar scrollbar;
    private readonly TextMeshProUGUI status;
    private readonly string preferencesPath;
    private readonly Action submit, complete, clear, close;
    private readonly Action<int> history;
    private ConsolePreferences preferences;
    private bool disposed;
    private int focusFrame, focusDeadline;
    private bool scrollEnd;
    private int lastSubmitFrame=-1;

    internal string Input { get => composer.text; set => composer.SetTextWithoutNotify(value); }
    internal int Cursor { get => composer.stringPosition; set { composer.stringPosition = Math.Clamp(value, 0, Input.Length); composer.ForceLabelUpdate(); } }
    internal bool IsValid => !disposed && root != null && events != null && SceneManager.GetActiveScene().handle == scene && EventSystem.current == events;

    private static T Add<T>(GameObject go) where T : Component => go.AddComponent(Il2CppType.Of<T>()).Cast<T>();
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        var go = new GameObject(name, Il2CppType.Of<RectTransform>());
        var r = go.transform.Cast<RectTransform>();
        r.SetParent(parent, false); r.anchorMin = min; r.anchorMax = max; r.offsetMin = lo; r.offsetMax = hi;
        return r;
    }
    private static RectTransform Fill(string name, Transform parent, float left=0, float bottom=0, float right=0, float top=0)
        => Rect(name,parent,Vector2.zero,Vector2.one,new(left,bottom),new(-right,-top));
    private Image Surface(RectTransform r, string role, bool raycast=true)
    {
        var image = Add<Image>(r.gameObject); image.raycastTarget=raycast; surfaces.Add((image,role)); return image;
    }
    private TextMeshProUGUI Label(RectTransform r, string text, float size, TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
    {
        var label=Add<TextMeshProUGUI>(r.gameObject);
        label.font=cachedFont; label.fontSize=size; label.text=text; label.alignment=align;
        label.richText=false; label.enableWordWrapping=false; label.raycastTarget=false; labels.Add(label);
        return label;
    }
    private void Button(Transform parent, string name, float left, float width, Action action)
    {
        var r=Rect(name,parent,new(0,0),new(0,1),new(left,5),new(left+width,-5));
        var image=Surface(r,"button"); var b=Add<Button>(r.gameObject); b.targetGraphic=image;
        var navigation=b.navigation; navigation.mode=Navigation.Mode.None; b.navigation=navigation;
        Label(Fill("Text",r),name,17,TextAlignmentOptions.Center);
        UnityAction callback=(UnityAction)(()=>action()); listeners.Add(callback); b.onClick.AddListener(callback);
    }
    private TMP_InputField Field(RectTransform r,bool readOnly)
    {
        var image=Surface(r,"panel");
        var viewport=Fill("Viewport",r,13,8,readOnly?29:13,8); Add<RectMask2D>(viewport.gameObject);
        var label=Label(Fill("Text",viewport),"",preferences.FontSize,TextAlignmentOptions.TopLeft);
        label.enableWordWrapping=preferences.Wrap; label.overflowMode=TextOverflowModes.Overflow;
        var field=Add<TMP_InputField>(r.gameObject);
        field.targetGraphic=image; field.textViewport=viewport; field.textComponent=label;
        field.lineType=TMP_InputField.LineType.MultiLineNewline;
        field.readOnly=readOnly; field.richText=false; field.characterLimit=0; field.onFocusSelectAll=false;
        field.customCaretColor=true; field.caretWidth=2; field.caretBlinkRate=.75f;
        field.selectionColor=new Color(.25f,.5f,.76f,.5f); field.scrollSensitivity=1;
        var navigation=field.navigation; navigation.mode=Navigation.Mode.None; field.navigation=navigation;
        return field;
    }
    private Scrollbar CreateScrollbar(RectTransform panel)
    {
        var r=Rect("Scrollbar",panel,new(1,0),Vector2.one,new(-18,8),new(-5,-8));
        Surface(r,"track");
        var area=Fill("Sliding Area",r,2,2,2,2);
        var handle=Fill("Handle",area); var graphic=Surface(handle,"thumb");
        var bar=Add<Scrollbar>(r.gameObject); bar.targetGraphic=graphic; bar.handleRect=handle; bar.direction=Scrollbar.Direction.TopToBottom;
        var navigation=bar.navigation; navigation.mode=Navigation.Mode.None; bar.navigation=navigation;
        return bar;
    }
    private void CreateOpacityControl(RectTransform parent)
    {
        var region=Rect("Opacity control",parent,new(1,0),Vector2.one,new(-540,0),new(-12,0));
        opacityLabel=Label(Rect("Opacity label",region,Vector2.zero,new(0,1),Vector2.zero,new(235,0)),"",17);
        var track=Rect("Opacity slider",region,new(0,.5f),new(1,.5f),new(245,-16),new(0,16));
        var background=Rect("Track",track,new(0,.5f),new(1,.5f),new(10,-4),new(-10,4));
        Surface(background,"track");
        var area=Fill("Handle area",track,10,0,10,0);
        var handle=Rect("Handle",area,new(0,.5f),new(0,.5f),new(-9,-13),new(9,13));
        var graphic=Surface(handle,"thumb");
        var slider=Add<Slider>(track.gameObject);
        slider.handleRect=handle; slider.targetGraphic=graphic;
        slider.direction=Slider.Direction.LeftToRight; slider.minValue=20; slider.maxValue=100;
        slider.wholeNumbers=true; slider.SetValueWithoutNotify(preferences.BackgroundOpacity);
        var navigation=slider.navigation; navigation.mode=Navigation.Mode.None; slider.navigation=navigation;
        opacityListener=(UnityAction<float>)(Action<float>)(value=>
        {
            preferences=preferences with { BackgroundOpacity=(int)value };
            ApplySurfaces(); // Keep text, caret and controls at full opacity.
            saveAt=Time.realtimeSinceStartup+.35f;
        });
        slider.onValueChanged.AddListener(opacityListener);
    }
    private static void EnsureFont()
    {
        if(cachedFont!=null) return;
        foreach(var family in new[]{"JetBrains Mono","DejaVu Sans Mono","Courier New"})
        {
            Font? font=null; TMP_FontAsset? asset=null;
            try
            {
                // The convenience wrapper references a stripped constructor. Create
                // the managed IL2CPP object and invoke Unity's native font initializer.
                font=new Font(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<Font>.NativeClassPtr));
                Font.Internal_CreateDynamicFont(font,new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray(new[]{family}),24);
                if(font==null || !font.HasCharacter('A') || !font.HasCharacter('i')) { MelonLogger.Warning($"[Developer console] No glyphs from {family}"); continue; }
                asset=TMP_FontAsset.CreateFontAsset(font);
                if(asset==null || !asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;+-*/=<>[]{}()_\\|")) continue;
                // Inspect measured glyph advances; an OS fallback may be proportional.
                var a=asset.characterLookupTable[(uint)'W'].glyph.metrics.horizontalAdvance;
                var b=asset.characterLookupTable[(uint)'i'].glyph.metrics.horizontalAdvance;
                if(Math.Abs(a-b)>.1f || a<=0) { MelonLogger.Warning($"[Developer console] {family} glyph advances {a:F2}/{b:F2} not monospace"); continue; }
                cachedFont=asset; sourceFont=font; fontName=asset.faceInfo.familyName;
                MelonLogger.Msg($"[Developer console] Monospace font {family}, advances={a:F2}/{b:F2}"); return;
            }
            catch(Exception ex) { MelonLogger.Warning($"[Developer console] Font {family}: {ex.Message}"); }
            finally
            {
                if(asset!=null && asset!=cachedFont) UnityEngine.Object.Destroy(asset);
                if(font!=null && font!=sourceFont) UnityEngine.Object.Destroy(font);
            }
        }
        cachedFont=TMP_Settings.defaultFontAsset;
        if(cachedFont==null)
            cachedFont=Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()).Select(x=>x.TryCast<TMP_FontAsset>()).FirstOrDefault(x=>x!=null);
        if(cachedFont==null) throw new InvalidOperationException("No TMP font available");
        fontName=cachedFont.name+" (fallback)";
        MelonLogger.Warning("[Developer console] Monospace font unavailable; using "+fontName);
    }

    internal FullscreenConsoleView(string preferencesPath,Action submit,Action complete,Action<int> history,Action clear,Action close)
    {
        this.preferencesPath=preferencesPath; this.submit=submit; this.complete=complete; this.history=history; this.clear=clear; this.close=close;
        preferences=ConsolePreferences.Load(preferencesPath); scene=SceneManager.GetActiveScene().handle;
        EnsureFont();
        root=new GameObject("OresaDeveloperConsole",Il2CppType.Of<RectTransform>());
        root.SetActive(false);
        try
        {
            var r=root.transform.Cast<RectTransform>();
            var canvas=Add<Canvas>(root); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=32760;
            var scaler=Add<CanvasScaler>(root); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new(1920,1080); scaler.matchWidthOrHeight=.5f;
            Add<GraphicRaycaster>(root); Surface(r,"root");
            // Native EventSystem is suspended by the controller. Only this canvas
            // receives pointer events; do not replace native game input bindings.
            var eventRoot=new GameObject("ConsoleEventSystem"); eventRoot.transform.SetParent(r,false);
            events=Add<EventSystem>(eventRoot); events.sendNavigationEvents=false;
            Add<StandaloneInputModule>(eventRoot).forceModuleActive=true;
            var header=Rect("Header",r,new(0,1),Vector2.one,new(0,-64),Vector2.zero); Surface(header,"header");
            Label(Rect("Title",header,new(0,0),new(0,1),new(24,0),new(670,0)),"ORESA  /  DEVELOPER CONSOLE",25);
            var toolbar=Rect("Toolbar",header,new(1,0),Vector2.one,new(-660,0),new(-18,0));
            Button(toolbar,"A-",0,62,()=>Change(preferences with{FontSize=preferences.FontSize-2}));
            Button(toolbar,"A+",67,62,()=>Change(preferences with{FontSize=preferences.FontSize+2}));
            Button(toolbar,"Theme",134,110,()=>Change(preferences with{Theme=preferences.Theme switch{"graphite"=>"midnight","midnight"=>"light",_=>"graphite"}}));
            Button(toolbar,"Copy",249,95,()=>GUIUtility.systemCopyBuffer=transcript!.text);
            Button(toolbar,"Clear",349,95,clear);
            Button(toolbar,"Close",449,155,close);
            var tab=Rect("Session",r,new(0,1),Vector2.one,new(20,-110),new(-20,-70)); Surface(tab,"header");
            Label(Fill("Session label",tab,14,0,550,0),"01  COMMANDS   /   Native game",19);
            CreateOpacityControl(tab);
            var outRect=Rect("Transcript",r,Vector2.zero,Vector2.one,new(20,196),new(-20,-118));
            transcript=Field(outRect,true); scrollbar=CreateScrollbar(outRect); transcript.verticalScrollbar=scrollbar;
            var prompt=Rect("Prompt",r,Vector2.zero,new(1,0),new(20,150),new(-20,190)); Surface(prompt,"header");
            Label(Fill("Prompt label",prompt,12,0,6,0),"COMMAND INPUT",17);
            var inputRect=Rect("Composer",r,Vector2.zero,new(1,0),new(20,46),new(-188,148)); composer=Field(inputRect,false);
            var run=Rect("Execute area",r,new(1,0),new(1,0),new(-175,46),new(-20,148));
            Button(run,"Execute",0,155,()=>{submit();Focus();});
            status=Label(Rect("Status",r,Vector2.zero,new(1,0),new(22,0),new(-22,40)),"",17);
            ApplyTheme();
            events.firstSelectedGameObject=composer.gameObject;
            root.SetActive(true); EventSystem.current=events; events.UpdateModules();
            current=this; Focus();
            MelonLogger.Msg("[Developer console] Fullscreen view attached");
        }
        catch { root.SetActive(false); UnityEngine.Object.Destroy(root); throw; }
    }

    internal void SetTranscript(string value)
    {
        if(transcript.text==value) return;
        transcript.SetTextWithoutNotify(value); transcript.ForceLabelUpdate(); scrollEnd=true;
    }
    internal void Focus() { focusFrame=Time.frameCount+1; focusDeadline=Time.frameCount+12; }
    internal void Update()
    {
        if(saveAt>=0 && Time.realtimeSinceStartup>=saveAt && !UnityEngine.Input.GetMouseButton(0)) { SavePreferences(); Focus(); }
        if(focusFrame!=0 && Time.frameCount>=focusFrame)
        {
            if(composer.isFocused || Time.frameCount>focusDeadline) focusFrame=0;
            else
            {
                events.SetSelectedGameObject(composer.gameObject); composer.ActivateInputField();
                focusFrame=Time.frameCount+1;
            }
        }
        if(scrollEnd)
        {
            scrollEnd=false; scrollbar.value=1;
            // TMP handles scrollbar change; force layout once after a transcript update.
            transcript.ForceLabelUpdate();
        }
    }
    private void Change(ConsolePreferences value)
    {
        preferences=value.Normalize();
        ApplyTheme();
        SavePreferences();
        Focus();
    }
    private void SavePreferences()
    {
        saveAt=-1;
        try { preferences.Save(preferencesPath); }
        catch(Exception ex) { MelonLogger.Warning("[Developer console] Preferences: "+ex.Message); }
    }
    private (Color Bg,Color Panel,Color Bar,Color Text,Color Button) Palette() => preferences.Theme switch
    {
        "light"=>(new Color(.88f,.90f,.93f),new Color(.97f,.98f,1),new Color(.80f,.84f,.89f),new Color(.12f,.15f,.20f),new Color(.72f,.79f,.87f)),
        "midnight"=>(new Color(.025f,.045f,.08f),new Color(.04f,.07f,.12f),new Color(.08f,.13f,.21f),new Color(.82f,.90f,1),new Color(.15f,.25f,.38f)),
        _=>(new Color(.075f,.085f,.105f),new Color(.035f,.045f,.06f),new Color(.115f,.14f,.18f),new Color(.88f,.91f,.95f),new Color(.18f,.23f,.30f))
    };
    private void ApplySurfaces()
    {
        var (bg,panel,bar,_,button)=Palette();
        float opacity=preferences.BackgroundOpacity/100f;
        // Root and panel are overlapping surfaces. Their combined alpha is
        // the requested opacity, not two independent opaque layers.
        bg.a=opacity*opacity;
        panel.a=opacity>=1f?1f:opacity/(1f+opacity);
        foreach(var (image,role) in surfaces) image.color=role switch
        {
            "panel"=>panel,"header"=>bar,"button"=>button,"track"=>bar,"thumb"=>button,_=>bg
        };
        if(opacityLabel!=null) opacityLabel.text=$"Background {preferences.BackgroundOpacity}%";
    }
    private void ApplyTheme()
    {
        var (_,_,_,text,_)=Palette();
        ApplySurfaces();
        foreach(var label in labels) label.color=text;
        foreach(var field in new[]{composer,transcript}) { field.pointSize=preferences.FontSize; field.textComponent.enableWordWrapping=preferences.Wrap; field.caretColor=text; field.ForceLabelUpdate(); }
        status.text=$"Enter execute  |  Shift+Enter newline  |  Ctrl+Enter submit  |  Tab complete  |  Up/Down history  |  Esc close     /     {fontName}  {preferences.FontSize}px";
    }
    internal static bool HandleKey(TMP_InputField field,Event evt)
    {
        var v=current;
        if(v==null || v.disposed || field!=v.composer) return false;
        if(evt.keyCode==KeyCode.BackQuote || evt.character=='`') return true;
        bool ctrl=evt.control||evt.command;
        bool enter=evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter || evt.character is '\n' or '\r';
        if(enter && (ctrl || (!evt.shift && !v.Input.Contains('\n'))))
        {
            if(v.lastSubmitFrame!=Time.frameCount){v.lastSubmitFrame=Time.frameCount;v.submit();}
            return true;
        }
        if(evt.keyCode==KeyCode.Tab && !ctrl) { v.complete(); return true; }
        if(!ctrl&&!evt.shift&&!v.Input.Contains('\n') && evt.keyCode is KeyCode.UpArrow or KeyCode.DownArrow) { v.history(evt.keyCode==KeyCode.UpArrow?-1:1); return true; }
        if(ctrl && evt.keyCode==KeyCode.L) { v.clear(); return true; }
        return false;
    }
    public void Dispose()
    {
        if(disposed)return; disposed=true;
        if(saveAt>=0) SavePreferences();
        if(current==this) current=null;
        if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
        listeners.Clear(); opacityListener=null;
    }
}

[HarmonyPatch(typeof(TMP_InputField),"KeyPressed")]
internal static class FullscreenConsoleKeyPatch
{
    private static bool Prefix(TMP_InputField __instance,Event evt,ref TMP_InputField.EditState __result)
    {
        if(!FullscreenConsoleView.HandleKey(__instance,evt))return true;
        __result=TMP_InputField.EditState.Continue;return false;
    }
}
