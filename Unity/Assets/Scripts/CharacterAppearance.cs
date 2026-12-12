using UnityEngine;
namespace CorruptStateRP {
public static class CharacterAppearance {
 public static readonly string[] SkinNames={"فاتح","قمحي","حنطي","أسمر","داكن"};
 public static readonly Color[] SkinTones={new Color(1f,.90f,.82f),new Color(.98f,.82f,.68f),new Color(.91f,.72f,.57f),new Color(.78f,.57f,.41f),new Color(.64f,.43f,.30f)};
 public static readonly string[] HairNames={"أسود","بني غامق","بني","أشقر","أحمر"};
 public static readonly Color[] HairTones={new Color(.16f,.13f,.12f),new Color(.30f,.20f,.14f),new Color(.52f,.34f,.22f),new Color(.86f,.70f,.43f),new Color(.55f,.19f,.13f)};
 public static readonly string[] EyeNames={"بني","أسود","أزرق","أخضر","عسلي"};
 public static readonly Color[] EyeTones={new Color(.34f,.19f,.10f),new Color(.12f,.09f,.07f),new Color(.22f,.48f,.82f),new Color(.22f,.52f,.30f),new Color(.58f,.40f,.18f)};
 static readonly int BaseColor=Shader.PropertyToID("_BaseColor");
 static readonly int ColorId=Shader.PropertyToID("_Color");
 public static void ApplySaved(GameObject root){
  Apply(root,Read("CSRP_SKIN_COLOR",SkinTones[1]),Read("CSRP_HAIR_COLOR",HairTones[0]),Read("CSRP_EYE_COLOR",EyeTones[0]));
 }
 static Color Read(string key,Color fallback){
  var value=PlayerPrefs.GetString(key,"");if(string.IsNullOrEmpty(value))return fallback;
  if(!value.StartsWith("#"))value="#"+value;
  return ColorUtility.TryParseHtmlString(value,out var parsed)?parsed:fallback;
 }
 public static void Apply(GameObject root,Color skin,Color hair,Color eyes){
  if(root==null)return;int skinCount=0,hairCount=0,eyeCount=0;
  foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
   var materials=renderer.sharedMaterials;
   for(int i=0;i<materials.Length;i++){
    var material=materials[i];if(material==null)continue;var name=material.name.ToLowerInvariant();Color tint;
    if(name.Contains("skin")){tint=skin;skinCount++;}
    else if(name.Contains("hair")||name.Contains("eyebrow")){tint=hair;hairCount++;}
    else if(name.Contains("eyes")){tint=eyes;eyeCount++;}
    else continue;
    var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);block.SetColor(BaseColor,tint);block.SetColor(ColorId,tint);renderer.SetPropertyBlock(block,i);
   }
  }
  if(skinCount==0||hairCount==0||eyeCount==0)Debug.LogWarning("[CharacterAppearance] Material match counts — skin:"+skinCount+" hair:"+hairCount+" eyes:"+eyeCount+" on "+root.name);
 }
}
}