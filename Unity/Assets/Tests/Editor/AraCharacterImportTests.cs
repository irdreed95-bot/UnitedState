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
   Assert.IsTrue(materials.Any(x=>x.Contains("skin")),"Skin material missing: "+name);
   Assert.IsTrue(materials.Any(x=>x.Contains("hair")),"Hair material missing: "+name);
   Assert.IsTrue(materials.Any(x=>x.Contains("eyes")),"Eye material missing: "+name);
  }
 }}
