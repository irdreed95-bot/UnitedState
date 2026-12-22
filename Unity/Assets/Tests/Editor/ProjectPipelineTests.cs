using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public sealed class ProjectPipelineTests {
 static readonly string[] RequiredPrefabs={
  "commercial_a","commercial_b","commercial_c","commercial_d","commercial_e","commercial_f",
  "skyscraper_a","skyscraper_b","skyscraper_c",
  "suburban_a","suburban_b","suburban_c","suburban_d","suburban_e","suburban_f",
  "sedan","suv","taxi","police","ambulance","firetruck","van","citizen","female",
  "CorruptState_Male_01_Street","CorruptState_Male_02_Olive","CorruptState_Male_03_WhiteTee","CorruptState_Male_04_Tracksuit",
  "CorruptState_Female_01_Casual","CorruptState_Female_02_Tracksuit","CorruptState_Female_03_Denim","CorruptState_Female_04_Olive"
 };
 static bool IsAraRiggedCharacter(string name)=>name.StartsWith("CorruptState_Male_",StringComparison.Ordinal)||name.StartsWith("CorruptState_Female_",StringComparison.Ordinal);
 [Test]
 public void GenerateAndValidateWorldAssetsWithoutBuildingAnApk(){
  var builder=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.Editor.BuildProject",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(builder,"BuildProject editor class did not compile.");
  var generate=builder.GetMethod("GenerateOnboardingScenes",BindingFlags.Public|BindingFlags.Static);
  Assert.NotNull(generate,"GenerateOnboardingScenes method is missing.");
  try{generate.Invoke(null,null);}catch(TargetInvocationException e){throw e.InnerException??e;}
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  foreach(var name in RequiredPrefabs){
   var path="Assets/Resources/Generated3D/"+name+".prefab";
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
   Assert.NotNull(prefab,"Required 3D prefab was not generated: "+path);
   if(IsAraRiggedCharacter(name)){
    var animator=prefab.GetComponentInChildren<Animator>();
    Assert.NotNull(animator,"Rigged character has no Animator: "+name);
    Assert.NotNull(animator.runtimeAnimatorController,"Character has no Idle/Walk/Run controller: "+name);
   }
   var renderers=prefab.GetComponentsInChildren<Renderer>(true);
   Assert.Greater(renderers.Length,0,"3D prefab has no visible renderer: "+name);
   foreach(var renderer in renderers)foreach(var material in renderer.sharedMaterials){
    Assert.NotNull(material,"Null material in "+name);
    Assert.NotNull(material.shader,"Missing shader in "+name+"/"+material.name);
    Assert.IsFalse(material.shader.name.Contains("InternalError"),"Unity error shader found in "+name+"/"+material.name);
   }
  }
  var catalog=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.GameDataCatalog",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(catalog,"GameDataCatalog did not compile.");
  var load=catalog.GetMethod("LoadAll",BindingFlags.Public|BindingFlags.Static);
  Assert.NotNull(load);
  try{load.Invoke(null,null);}catch(TargetInvocationException e){throw e.InnerException??e;}
  Assert.AreEqual(4,EditorBuildSettings.scenes.Length,"Expected Splash, Login, Lobby and Gameplay scenes.");
  string[] expectedScenes={"Assets/Scenes/SplashScene.unity","Assets/Scenes/LoginScene.unity","Assets/Scenes/LobbyScene.unity","Assets/Scenes/CityRPScene.unity"};
  for(int i=0;i<expectedScenes.Length;i++){Assert.IsTrue(EditorBuildSettings.scenes[i].enabled,"Scene is not enabled: "+expectedScenes[i]);Assert.AreEqual(expectedScenes[i],EditorBuildSettings.scenes[i].path,"Scene order mismatch at index "+i);Assert.IsTrue(AssetDatabase.LoadAssetAtPath<SceneAsset>(expectedScenes[i])!=null,"Scene asset is missing: "+expectedScenes[i]);}
  var creatorType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.Lobby.CharacterCreationScreen",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(creatorType,"CharacterCreationScreen did not compile.");
  Assert.NotNull(creatorType.GetMethod("Begin",BindingFlags.Public|BindingFlags.Instance),"Character creation screen has no public Begin entry point.");
  Assert.NotNull(creatorType.GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance),"Character creation screen has no live preview interaction loop.");
  var postLoginSource=System.IO.File.ReadAllText(Application.dataPath+"/Scripts/Lobby/PostLoginFlow.cs");
  StringAssert.Contains("AddComponent<CharacterCreationScreen>()",postLoginSource,"Post-login flow must open the designed CharacterCreationScreen.");
  StringAssert.DoesNotContain("AddComponent<CharacterCreatorScreen>()",postLoginSource,"Post-login flow must not open the old CharacterCreatorScreen.");
  var lobbySource=System.IO.File.ReadAllText(Application.dataPath+"/Scripts/Lobby/LobbyScreen.cs");
  StringAssert.Contains("AddComponent<CharacterCreationScreen>()",lobbySource,"Lobby create-character button must open CharacterCreationScreen.");
  StringAssert.DoesNotContain("AddComponent<CharacterCreatorScreen>()",lobbySource,"Lobby must not open the old CharacterCreatorScreen.");
  var creatorSource=System.IO.File.ReadAllText(Application.dataPath+"/Scripts/Lobby/CharacterCreationScreen.cs");
  StringAssert.Contains("نظام الملابس القابلة للتركيب",creatorSource,"Clothes tab must explain that modular clothing is not available yet.");
  StringAssert.DoesNotContain("MakeChoiceCard(optionsPanel,Choices[i].outfit",creatorSource,"Do not show current full-body models as interchangeable clothes.");
  var appearanceType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.CharacterAppearance",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(appearanceType,"CharacterAppearance did not compile.");
  foreach(var fieldName in new[]{"SkinTones","HairTones","EyeTones"}){
   var field=appearanceType.GetField(fieldName,BindingFlags.Public|BindingFlags.Static);
   Assert.NotNull(field,"Missing appearance palette: "+fieldName);
   Assert.Greater(((Color[])field.GetValue(null)).Length,1,"Appearance palette is empty: "+fieldName);
  }
  var authType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.Auth.AuthClient",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(authType,"AuthClient did not compile.");
  Assert.NotNull(authType.GetMethod("GetCharacter"),"AuthClient is missing character profile loading.");
  Assert.NotNull(authType.GetMethod("SaveCharacter"),"AuthClient is missing server-side character saving.");
  var screenType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CorruptStateRP.Onboarding.OnboardingScreen",false)).FirstOrDefault(t=>t!=null);
  Assert.NotNull(screenType,"OnboardingScreen did not compile.");
  for(int i=0;i<3;i++){
   var scene=EditorSceneManager.OpenScene(expectedScenes[i],OpenSceneMode.Single);
   var screenObject=GameObject.Find("OnboardingScreen");Assert.NotNull(screenObject,"Missing onboarding root in "+expectedScenes[i]);
   var screen=screenObject.GetComponent(screenType);Assert.NotNull(screen);
   var serialized=new SerializedObject(screen);Assert.AreEqual(i,serialized.FindProperty("mode").enumValueIndex,"Incorrect onboarding mode in "+expectedScenes[i]);
  }
  EditorSceneManager.OpenScene(expectedScenes[3],OpenSceneMode.Single);
  Assert.NotNull(GameObject.Find("GameManager"),"Gameplay scene has no GameManager.");
  Assert.NotNull(GameObject.Find("MobileHUD"),"Gameplay scene has no mobile HUD.");

 }
}
