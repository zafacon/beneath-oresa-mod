using BeneathOresa.Model;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BeneathOresa.Mod;

// Scene-owned controls embedded in the native General tab. Copy only visual
// assets from the game's VSync row and dropdown; never clone preference handlers.
internal sealed class AnimationOptionsUI
{
    private sealed record Entry(string Label, AnimationCategory Category);
    private sealed record Group(string Label, Entry[] Entries);
    private static readonly Group[] Groups = {
        new("Cards", new Entry[] { new("Card movement", AnimationCategory.Cards), new("Card selection", AnimationCategory.CardSelection), new("Card hover", AnimationCategory.CardHover), new("Card maneuvers", AnimationCategory.SelectionManeuvers) }),
        new("Combat", new Entry[] { new("Ammo", AnimationCategory.Ammo), new("Combat UI", AnimationCategory.CombatUi), new("Tooltips", AnimationCategory.Tooltips), new("Enemy attacks (experimental)", AnimationCategory.EnemyAttacks) }),
        new("Presentation", new Entry[] { new("Rewards", AnimationCategory.Rewards), new("Transitions", AnimationCategory.Transitions), new("Menus", AnimationCategory.Menus), new("Startup", AnimationCategory.Startup) })
    };
    private static AnimationOptionsUI? current;
    private readonly GameObject root;
    private readonly RectTransform rect;
    private readonly LayoutElement layout;
    private readonly TextMeshProUGUI template, title, hint;
    private readonly Image background, boxImage, checkImage, arrowImage;
    private readonly List<GameObject> nativeRows = new();
    private readonly List<GameObject> categoryRows = new();
    private readonly List<(Toggle Toggle, TextMeshProUGUI? Status, AnimationCategory[] Categories)> toggles = new();
    private readonly List<(RectTransform Row, Image Arrow, List<GameObject> Children)> sections = new();
    // Keep managed delegates alive for the lifetime of this popup.
    private readonly List<UnityAction> clicks = new();
    private readonly List<UnityAction<bool>> changes = new();
    private bool expanded;
    private int openGroup = -1;

    private static T Add<T>(GameObject go) where T:Component => go.AddComponent(Il2CppType.Of<T>()).Cast<T>();
    private static T Get<T>(Transform t) where T:Component => t.GetComponent(Il2CppType.Of<T>()).Cast<T>();
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 lo, Vector2 hi)
    {
        var go = new GameObject(name, Il2CppType.Of<RectTransform>());
        var r = go.transform.Cast<RectTransform>(); r.SetParent(parent, false);
        r.anchorMin=min; r.anchorMax=max; r.offsetMin=lo; r.offsetMax=hi;
        return r;
    }
    private static Image CopyImage(RectTransform target, Image source, bool raycast=false)
    {
        var image=Add<Image>(target.gameObject);
        image.sprite=source.sprite; image.type=source.type; image.color=source.color;
        image.preserveAspect=source.preserveAspect; image.raycastTarget=raycast;
        return image;
    }
    private TextMeshProUGUI Label(Transform parent,string text,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi,float size=1f)
    {
        var r=Rect("Label",parent,min,max,lo,hi); var label=Add<TextMeshProUGUI>(r.gameObject);
        label.font=template.font; label.fontSharedMaterial=template.fontSharedMaterial;
        label.fontStyle=template.fontStyle; label.fontSize=template.fontSize*size; label.color=template.color;
        label.alignment=TextAlignmentOptions.MidlineLeft; label.enableWordWrapping=false; label.raycastTarget=false; label.text=text;
        return label;
    }
    private Button Button(RectTransform r,Action action)
    {
        var image=CopyImage(r,background,true); image.color=new Color(.18f,.18f,.18f,1);
        var b=Add<Button>(r.gameObject); b.targetGraphic=image;
        var colors=b.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1.35f,1.35f,1.35f,1); colors.pressedColor=new Color(.7f,.7f,.7f,1); b.colors=colors;
        UnityAction click=(UnityAction)(()=>action()); clicks.Add(click); b.onClick.AddListener(click); return b;
    }
    private RectTransform Row(string name,Transform parent,float height)
    {
        var r=Rect(name,parent,new Vector2(0,1),Vector2.one,new Vector2(0,-height),Vector2.zero);
        return r;
    }
    private void MakeToggle(RectTransform row,AnimationCategory[] categories,TextMeshProUGUI? status=null)
    {
        var hit=Rect("Toggle",row,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-100,-28),new Vector2(-8,28));
        var bg=CopyImage(hit,background,true); bg.color=new Color(1,1,1,0);
        var frame=Rect("Checkbox",hit,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-21,-21),new Vector2(21,21));
        var border=CopyImage(frame,boxImage); border.color=Color.white;
        var check=CopyImage(Rect("Checkmark",frame,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-14,-14),new Vector2(14,14)),checkImage); check.color=Color.white;
        var toggle=Add<Toggle>(hit.gameObject); toggle.targetGraphic=border; toggle.graphic=check; toggle.toggleTransition=Toggle.ToggleTransition.None;
        UnityAction<bool> change=(UnityAction<bool>)(Action<bool>)(enabled=>{ try { OresaMod.AnimationState?.SetEnabled(categories,enabled); } catch(Exception ex){MelonLogger.Warning("Animation setting save failed: "+ex.Message);} Refresh(); });
        changes.Add(change); toggle.onValueChanged.AddListener(change); toggles.Add((toggle,status,categories));
    }
    private AnimationOptionsUI(OptionsUI ui)
    {
        var general=ui._generalTabContent.transform;
        for(int i=0;i<general.childCount;i++) nativeRows.Add(general.GetChild(i).gameObject);
        var source=ui._videoTabContent.transform.Find("CheckBox (VSync)");
        template=Get<TextMeshProUGUI>(source.Find("Label")); background=Get<Image>(source.Find("Background"));
        boxImage=Get<Image>(source.Find("Toggle/Background")); checkImage=Get<Image>(source.Find("Toggle/Background/Checkmark"));
        arrowImage=Get<Image>(general.GetChild(0).Find("Dropdown/Background/Arrow"));
        rect=Rect("OresaAnimationOptions",general,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero); root=rect.gameObject;
        layout=Add<LayoutElement>(root); layout.preferredHeight=70; layout.flexibleHeight=0;
        var header=Row("Header",rect,70); Button(header,()=>SetExpanded(!expanded));
        title=Label(header,"MOD ANIMATIONS",Vector2.zero,Vector2.one,new Vector2(26,0),new Vector2(-100,0));
        var arrow=CopyImage(Rect("Arrow",header,new Vector2(1,.5f),new Vector2(1,.5f),new Vector2(-58,-10),new Vector2(-38,10)),arrowImage);
        hint=Label(rect,"Checked: normal playback   |   Unchecked: faster playback",new Vector2(0,1),Vector2.one,new Vector2(18,-114),new Vector2(-12,-70),.85f);
        for(int i=0;i<Groups.Length;i++)
        {
            int index=i; var group=Groups[i]; var row=Row(group.Label,rect,58); categoryRows.Add(row.gameObject);
            var fold=Rect("Expand",row,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-108,0)); Button(fold,()=>{openGroup=openGroup==index?-1:index; Relayout();});
            var marker=CopyImage(Rect("Arrow",fold,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(18,-10),new Vector2(38,10)),arrowImage);
            Label(fold,group.Label,Vector2.zero,Vector2.one,new Vector2(54,0),new Vector2(-260,0));
            var status=Label(fold,"",new Vector2(.62f,0),Vector2.one,Vector2.zero,new Vector2(-16,0),.8f); status.alignment=TextAlignmentOptions.MidlineRight;
            MakeToggle(row,group.Entries.Select(e=>e.Category).ToArray(),status);
            var children=new List<GameObject>();
            foreach(var entry in group.Entries)
            {
                var child=Row(entry.Label,rect,54); children.Add(child.gameObject); categoryRows.Add(child.gameObject);
                var shade=CopyImage(child,background); shade.color=new Color(.13f,.13f,.13f,1);
                Label(child,entry.Label,Vector2.zero,Vector2.one,new Vector2(80,0),new Vector2(-100,0),.93f);
                MakeToggle(child,new[]{entry.Category});
            }
            sections.Add((row,marker,children));
        }
        SetExpanded(false); Refresh();
    }
    private void SetExpanded(bool value)
    {
        expanded=value; if(!value) openGroup=-1;
        foreach(var row in nativeRows) if(row!=null) row.SetActive(!value);
        title.text=value?"GENERAL SETTINGS  /  MOD ANIMATIONS":"MOD ANIMATIONS";
        layout.preferredHeight=value?560:70;
        hint.gameObject.SetActive(value); Relayout();
    }
    private void Relayout()
    {
        float y=120;
        for(int i=0;i<sections.Count;i++)
        {
            var (r,arrow,children)=sections[i]; r.gameObject.SetActive(expanded);
            r.offsetMin=new Vector2(0,-y-58); r.offsetMax=new Vector2(0,-y); y+=72;
            arrow.rectTransform.localEulerAngles=new Vector3(0,0,openGroup==i?0:90);
            foreach(var child in children)
            {
                bool visible=expanded&&openGroup==i; child.SetActive(visible); if(!visible) continue;
                var cr=child.transform.Cast<RectTransform>(); cr.offsetMin=new Vector2(22,-y-54); cr.offsetMax=new Vector2(0,-y); y+=64;
            }
        }
        LayoutRebuilder.MarkLayoutForRebuild(rect.parent.Cast<RectTransform>());
    }
    private void Refresh()
    {
        var state=OresaMod.AnimationState;
        foreach(var item in toggles)
        {
            if(item.Toggle==null) continue;
            int enabled=state==null?0:item.Categories.Count(state.IsEnabled);
            item.Toggle.interactable=state!=null; item.Toggle.SetIsOnWithoutNotify(enabled==item.Categories.Length);
            if(item.Status!=null) item.Status.text=$"{enabled}/{item.Categories.Length} normal";
        }
    }
    internal static void Attach(OptionsUI ui)
    {
        if(ui._generalTabContent==null || ui._generalTabContent.transform.Find("OresaAnimationOptions")!=null) return;
        try { current=new AnimationOptionsUI(ui); MelonLogger.Msg("Native animation options attached"); }
        catch(Exception ex) { MelonLogger.Warning("Animation options unavailable: "+ex); }
    }
    internal static void Update()
    {
        if(current==null) return;
        if(current.root==null) {current=null;return;}
        if(current.root.activeInHierarchy&&current.expanded) current.Refresh();
    }
}

[HarmonyPatch(typeof(OptionsUI),"Start")]
internal static class AnimationOptionsAttachPatch
{
    private static void Postfix(OptionsUI __instance)=>AnimationOptionsUI.Attach(__instance);
}
