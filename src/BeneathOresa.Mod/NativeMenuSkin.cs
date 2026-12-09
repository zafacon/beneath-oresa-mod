using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
namespace BeneathOresa.Mod;

// Shared Options-derived visuals. Only copy sprite resources, never native event handlers.
internal sealed class NativeMenuSkin
{
    private readonly Dictionary<string,Sprite> sprites=new(StringComparer.Ordinal);
    internal NativeMenuSkin(){foreach(var item in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Sprite>())){var sprite=item.TryCast<Sprite>();if(sprite!=null)sprites[sprite.name]=sprite;}}
    internal bool Apply(Image image,string name,Color color,bool sliced=true){if(!sprites.TryGetValue(name,out var sprite))return false;image.sprite=sprite;image.color=color;if(sliced&&sprite.border!=Vector4.zero)image.type=Image.Type.Sliced;return true;}
    private void Decoration(Transform parent,string name,string sprite,Vector2 min,Vector2 max){var go=new GameObject(name,Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());var r=go.transform.Cast<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var image=go.AddComponent(Il2CppInterop.Runtime.Il2CppType.Of<Image>()).Cast<Image>();image.raycastTarget=false;if(!Apply(image,sprite,Color.white))go.SetActive(false);}
    internal void Panel(Image image){image.color=new Color(.09f,.105f,.12f,1);Apply(image,"tooltip_background",new Color(.0706f,.0706f,.0745f,1));var r=image.transform;Decoration(r,"NativeCorners","ornament_frame_corners",Vector2.zero,Vector2.one);Decoration(r,"NativeTop","ornament_line_long_horizontal",new Vector2(.03f,.985f),new Vector2(.97f,1));Decoration(r,"NativeBottom","ornament_line_long_horizontal",new Vector2(.03f,0),new Vector2(.97f,.015f));Decoration(r,"NativeLeft","ornament_line_long_vertical",new Vector2(0,.025f),new Vector2(.009f,.975f));Decoration(r,"NativeRight","ornament_line_long_vertical",new Vector2(.991f,.025f),new Vector2(1,.975f));}
    internal void Button(Button button,Image image){image.color=new Color(.22f,.20f,.18f,1);Apply(image,"button_background",new Color(.32f,.32f,.32f,1));var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.25f,1.25f,1.25f,1);colors.pressedColor=new Color(.7f,.7f,.7f,1);colors.colorMultiplier=1;button.colors=colors;Decoration(image.transform,"NativeButtonFrame","ornament_button_03",Vector2.zero,Vector2.one);}
    internal void Field(Image image,TMP_InputField field){image.color=new Color(.12f,.13f,.15f,1);Apply(image,"border_32",new Color(.68f,.68f,.68f,1));field.textComponent.raycastTarget=true;field.customCaretColor=true;field.caretColor=Color.white;field.caretWidth=2;field.caretBlinkRate=.85f;field.selectionColor=new Color(.65f,.65f,.65f,.35f);field.transition=Selectable.Transition.ColorTint;var colors=field.colors;colors.normalColor=Color.white;colors.highlightedColor=Color.white;colors.selectedColor=Color.white;colors.pressedColor=Color.white;field.colors=colors;}
    // The game font's optical center is above its mathematical center.
    internal static void Align(TextMeshProUGUI label,bool left=false){label.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline;label.margin=new Vector4(left?3:0,label.fontSize*.07f,0,0);}
}
