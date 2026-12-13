using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
public sealed class AraCharacterImportTests {
 static readonly string[] Names={
  "CorruptState_Male_01_Street","CorruptState_Male_02_Olive","CorruptState_Male_03_WhiteTee","CorruptState_Male_04_Tracksuit",
  "CorruptState_Female_01_Casual","CorruptState_Female_02_Tracksuit","CorruptState_Female_03_Denim","CorruptState_Female_04_Olive"
 };
 [Test]
 public void ValidateEightAraGlbCharactersAndMecanimClips(){
  var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.Editor.BuildProject",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(type,"BuildProject editor class did not compile.");
  var method=type.GetMethod("ValidateAraGlbCharacterAssets",BindingFlags.Public|BindingFlags.Static);
  Assert.NotNull(method,"ValidateAraGlbCharacterAssets method is missing.");
  try{method.Invoke(null,null);}catch(TargetInvocationException e){throw e.InnerException??e;}
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  foreach(var name in Names){
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Generated3D/"+name+".prefab");
   Assert.NotNull(prefab,"Generated GLB character prefab missing: "+name);
   var animator=prefab.GetComponentInChildren<Animator>(true);
   Assert.NotNull(animator,"Generic Animator missing: "+name);
   Assert.NotNull(animator.avatar,"Generic Avatar missing: "+name);
   Assert.IsTrue(animator.avatar.isValid,"Generic Avatar invalid: "+name);
   Assert.NotNull(animator.runtimeAnimatorController,"Animator Controller missing: "+name);
   var controller=animator.runtimeAnimatorController as AnimatorController;
   Assert.NotNull(controller,"Animator Controller type invalid: "+name);
   var states=controller.layers.SelectMany(x=>x.stateMachine.states).Select(x=>x.state.name).ToArray();
   CollectionAssert.AreEquivalent(new[]{"Idle","Walk","Run"},states,"Locomotion states differ: "+name);
   var materials=prefab.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).Select(x=>x.name.ToLowerInvariant()).ToArray();
   var importedMaterials=prefab.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).ToArray();
   var texturedMaterials=importedMaterials.Where(x=>x.HasProperty("_BaseMap")&&x.GetTexture("_BaseMap")!=null).ToArray();
   Assert.Greater(texturedMaterials.Length,0,"PBR base-colour textures were lost during URP material conversion: "+name);
   Assert.IsTrue(importedMaterials.Any(x=>x.HasProperty("_BaseColor")&&x.GetColor("_BaseColor").maxColorComponent<.99f),"Character materials are all flat white after conversion: "+name);
   Assert.IsTrue(materials.Any(x=>x.Contains("skin")),"Skin material missing: "+name);
   Assert.IsTrue(materials.Any(x=>x.Contains("hair")),"Hair material missing: "+name);
   Assert.IsTrue(materials.Any(x=>x.Contains("eyes")),"Eye material missing: "+name);
   var sample=UnityEngine.Object.Instantiate(prefab);
   Color skinColor=new Color(.23f,.34f,.45f);
   Color hairColor=new Color(.56f,.67f,.78f);
   Color eyeColor=new Color(.89f,.76f,.63f);
   var appearanceType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.CharacterAppearance",false)).FirstOrDefault(t=>t!=null);
   Assert.NotNull(appearanceType,"CharacterAppearance runtime class did not compile.");
   var apply=appearanceType.GetMethod("Apply",BindingFlags.Public|BindingFlags.Static);
   Assert.NotNull(apply,"CharacterAppearance.Apply method is missing.");
   apply.Invoke(null,new object[]{sample,skinColor,hairColor,eyeColor});
   int skinMatches=0,hairMatches=0,eyeMatches=0;
   foreach(var renderer in sample.GetComponentsInChildren<Renderer>(true)){
    var slots=renderer.sharedMaterials;
    for(int i=0;i<slots.Length;i++){
     if(slots[i]==null)continue;var materialName=slots[i].name.ToLowerInvariant();Color expected;
     if(materialName.Contains("skin")){expected=skinColor;skinMatches++;}
     else if(materialName.Contains("hair")||materialName.Contains("eyebrow")){expected=hairColor;hairMatches++;}
     else if(materialName.Contains("eyes")){expected=eyeColor;eyeMatches++;}
     else continue;
     var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);
     Assert.AreEqual(expected,block.GetColor("_BaseColor"),"Selected color was not applied to "+materialName+" on "+name);
    }
   }
   Assert.Greater(skinMatches,0,"No skin materials were recolored: "+name);
   Assert.Greater(hairMatches,0,"No hair materials were recolored: "+name);
   Assert.Greater(eyeMatches,0,"No eye materials were recolored: "+name);
   UnityEngine.Object.DestroyImmediate(sample);
  }
 }}
