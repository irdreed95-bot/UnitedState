#if UNITY_EDITOR
using UnityEditor;using UnityEditor.SceneManagement;using UnityEditor.Animations;using UnityEngine;using UnityEditor.Build.Reporting;using System.Linq;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;
namespace CorruptStateRP.Editor {
public static class BuildProject {
 [MenuItem("Corrupt State RP/Generate Onboarding Scenes")]
 public static void GenerateOnboardingScenes(){
  PrepareAraCharacterAssets();ConfigureProjectSettings();EnsureURP();SyncDataResources();Generate3DPrefabs();ValidateLoginAssets();
  Make("SplashScene",CorruptStateRP.Onboarding.OnboardingScreen.Mode.Splash);
  Make("LoginScene",CorruptStateRP.Onboarding.OnboardingScreen.Mode.Login);
  Make("LobbyScene",CorruptStateRP.Onboarding.OnboardingScreen.Mode.Lobby);
  var gameplayScene=ResolveGameplayScene();
  EditorBuildSettings.scenes=new[]{
   new EditorBuildSettingsScene("Assets/Scenes/SplashScene.unity",true),
   new EditorBuildSettingsScene("Assets/Scenes/LoginScene.unity",true),
   new EditorBuildSettingsScene("Assets/Scenes/LobbyScene.unity",true),
   new EditorBuildSettingsScene(gameplayScene,true)
  };
  AssetDatabase.SaveAssets();
 }
 static void PrepareAraCharacterAssets(){
  const string staged="DownloadedAssets/character/ara";
  const string target="Assets/Resources/External/character/ara";
  var names=new[]{"CorruptState_Male_01_Street","CorruptState_Male_02_Olive","CorruptState_Male_03_WhiteTee","CorruptState_Male_04_Tracksuit","CorruptState_Male_05_Denim","CorruptState_Male_06_Beige","CorruptState_Female_01_Casual","CorruptState_Female_02_Tracksuit","CorruptState_Female_03_Denim","CorruptState_Female_04_Olive","CorruptState_Female_05_Burgundy","CorruptState_Female_06_BlackSport"};
  System.IO.Directory.CreateDirectory(target);
  foreach(var name in names){
   var source=System.IO.Directory.GetFiles(staged,"*.fbx",System.IO.SearchOption.TopDirectoryOnly)
    .FirstOrDefault(x=>System.IO.Path.GetFileNameWithoutExtension(x).Equals(name,System.StringComparison.OrdinalIgnoreCase));
   var destination=target+"/"+name+".fbx";
   if(source==null||new System.IO.FileInfo(source).Length<100000)
    throw new System.Exception("Ara 3D realistic human FBX is missing or incomplete: "+staged+"/"+name+".fbx");
   System.IO.File.Copy(source,destination,true);
   AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
   var importer=AssetImporter.GetAtPath(destination) as ModelImporter;
   if(importer==null)throw new System.Exception("Unity ModelImporter unavailable for Ara character: "+name);
   importer.animationType=ModelImporterAnimationType.Human;
   importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
   importer.importAnimation=false;
   importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
   importer.importCameras=false;importer.importLights=false;
   importer.SaveAndReimport();
   var imported=AssetDatabase.LoadAssetAtPath<GameObject>(destination);
   if(imported==null)throw new System.Exception("Unity FBX import failed for Ara character: "+name);
   if(imported.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0)
    throw new System.Exception("Ara character has no skinned human mesh: "+name);
   var avatar=AssetDatabase.LoadAllAssetsAtPath(destination).OfType<Avatar>().FirstOrDefault(x=>x!=null&&x.isValid&&x.isHuman);
   if(avatar==null)throw new System.Exception("Ara character did not produce a valid Unity Humanoid Avatar: "+name);
   var clipNames=new[]{"Idle","Walk","Run"};
   foreach(var clipName in clipNames){
    var clipSource=System.IO.Directory.GetFiles(staged,"*.fbx",System.IO.SearchOption.TopDirectoryOnly)
     .FirstOrDefault(x=>System.IO.Path.GetFileNameWithoutExtension(x).Equals(name+"@"+clipName,System.StringComparison.OrdinalIgnoreCase));
    var clipDestination=target+"/"+name+"@"+clipName+".fbx";
    if(clipSource==null||new System.IO.FileInfo(clipSource).Length<1000)
     throw new System.Exception("Ara separate animation FBX missing (case-insensitive lookup): "+staged+"/"+name+"@"+clipName+".fbx");
    System.IO.File.Copy(clipSource,clipDestination,true);
    AssetDatabase.ImportAsset(clipDestination,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
    var clipImporter=AssetImporter.GetAtPath(clipDestination) as ModelImporter;
    if(clipImporter==null)throw new System.Exception("Unity animation ModelImporter unavailable: "+clipDestination);
    clipImporter.animationType=ModelImporterAnimationType.Human;
    // Ara exports animation-only FBXs with the same skeleton but no mesh.
    // Preserve the complete hierarchy (including the otherwise-stripped empty root),
    // then reuse the base character Avatar so the clip targets the actual character rig.
    clipImporter.preserveHierarchy=true;
    clipImporter.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;
    clipImporter.sourceAvatar=avatar;
    clipImporter.importAnimation=true;
    clipImporter.importCameras=false;clipImporter.importLights=false;
    clipImporter.SaveAndReimport();
    // Unity's documented model@clip.fbx workflow attaches animation-only clips
    // to the base model asset, not to the animation FBX sub-asset path.
    Debug.Log("Imported Ara animation-only FBX source: "+clipDestination);
   }
   // Reimport the base model after all three @clip files exist so Unity collects
   // their clips onto the model asset using its native model@clip convention.
   AssetDatabase.ImportAsset(destination,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
   var collectedClips=AssetDatabase.LoadAllAssetsAtPath(destination).OfType<AnimationClip>()
    .Where(x=>x!=null&&!x.name.StartsWith("__")).ToArray();
   foreach(var clipName in clipNames){
    var collected=collectedClips.FirstOrDefault(x=>string.Equals(x.name,clipName,System.StringComparison.OrdinalIgnoreCase));
    if(collected==null)throw new System.Exception("Unity did not collect Ara "+clipName+" animation onto base model "+destination+". Imported clips: "+string.Join(", ",collectedClips.Select(x=>x.name))+". Check model@clip FBX naming and animation import settings.");
    Debug.Log("Unity collected Ara "+clipName+" clip for "+name+": "+collected.name);
   }
   Debug.Log("Imported Ara realistic Humanoid character and separate Idle/Walk/Run clips: "+name);
  }
 }
 static string ResolveGameplayScene(){
  const string importedCity="Assets/Scenes/demo_city_night.unity";
  const string generatedCity="Assets/Scenes/CityRPScene.unity";
  if(System.IO.File.Exists(importedCity)){Debug.Log("Using imported city scene: "+importedCity);return importedCity;}
  if(System.IO.File.Exists(generatedCity)){Debug.Log("Using existing generated gameplay scene: "+generatedCity);return generatedCity;}
  System.IO.Directory.CreateDirectory("Assets/Scenes");Make("CityRPScene",null);return generatedCity;
 }
 static void ValidateLoginAssets(){
  const string background="Assets/Resources/Art/LoginBackground.png";
  const string music="Assets/Resources/Audio/CEO-LoginTheme.mp3";
  if(!System.IO.File.Exists(background)||new System.IO.FileInfo(background).Length<100000)
   throw new System.Exception("Real login background is required at "+background+"; procedural placeholder artwork is disabled.");
  if(!System.IO.File.Exists(music)||new System.IO.FileInfo(music).Length<100000)
   throw new System.Exception("Login theme music is required at "+music+"; add the supplied audio file before building.");
  Debug.Log("Verified real login background and supplied login music assets.");
 }
 static void ConfigureProjectSettings(){
 PlayerSettings.companyName="Corrupt State Studio";PlayerSettings.productName="Corrupt State RP";PlayerSettings.bundleVersion="0.1.0";
 PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;PlayerSettings.allowedAutorotateToLandscapeRight=false;PlayerSettings.allowedAutorotateToLandscapeLeft=true;
 PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.corruptstate.rp");PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android,ApiCompatibilityLevel.NET_Standard);
 PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64|AndroidArchitecture.ARMv7;PlayerSettings.Android.androidIsGame=true;EditorUserBuildSettings.buildAppBundle=false;
 } static void EnsureURP(){const string path="Assets/Settings/CorruptStateURP.asset";System.IO.Directory.CreateDirectory("Assets/Settings");var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);if(pipeline==null){var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,"Assets/Settings/CorruptStateRenderer.asset");pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,path);}GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
  var lit=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Universal Render Pipeline/Simple Lit")??Shader.Find("Universal Render Pipeline/Unlit");
  if(lit==null)throw new System.Exception("URP shader not found; refusing to build a magenta world.");
  const string materialPath="Assets/Settings/RuntimeLit.mat";
  var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
  if(material==null){material=new Material(lit);AssetDatabase.CreateAsset(material,materialPath);}else material.shader=lit;
  AssetDatabase.SaveAssets();}
 static void SyncDataResources(){System.IO.Directory.CreateDirectory("Assets/Resources/Data");foreach(var name in new[]{"factions.json","jobs.json","streets.json"}){var source="Assets/Data/"+name;var target="Assets/Resources/Data/"+name;if(!System.IO.File.Exists(source))throw new System.Exception("Required data file missing: "+source);System.IO.File.Copy(source,target,true);}AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);}
 static void Generate3DPrefabs(){AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);var dir="Assets/Resources/Generated3D";System.IO.Directory.CreateDirectory(dir);string[] models={"Assets/Resources/External/city/commercial_a.glb","Assets/Resources/External/city/commercial_b.glb","Assets/Resources/External/city/commercial_c.glb","Assets/Resources/External/city/commercial_d.glb","Assets/Resources/External/city/commercial_e.glb","Assets/Resources/External/city/commercial_f.glb","Assets/Resources/External/city/skyscraper_a.glb","Assets/Resources/External/city/skyscraper_b.glb","Assets/Resources/External/city/skyscraper_c.glb","Assets/Resources/External/city/suburban_a.glb","Assets/Resources/External/city/suburban_b.glb","Assets/Resources/External/city/suburban_c.glb","Assets/Resources/External/city/suburban_d.glb","Assets/Resources/External/city/suburban_e.glb","Assets/Resources/External/city/suburban_f.glb","Assets/Resources/External/vehicles/sedan.glb","Assets/Resources/External/vehicles/suv.glb","Assets/Resources/External/vehicles/taxi.glb","Assets/Resources/External/vehicles/police.glb","Assets/Resources/External/vehicles/ambulance.glb","Assets/Resources/External/vehicles/firetruck.glb","Assets/Resources/External/vehicles/van.glb","Assets/Resources/External/character/citizen.glb","Assets/Resources/External/character/female/Superhero_Female_FullBody.gltf","Assets/Resources/External/character/ara/CorruptState_Male_01_Street.fbx","Assets/Resources/External/character/ara/CorruptState_Male_02_Olive.fbx","Assets/Resources/External/character/ara/CorruptState_Male_03_WhiteTee.fbx","Assets/Resources/External/character/ara/CorruptState_Male_04_Tracksuit.fbx","Assets/Resources/External/character/ara/CorruptState_Male_05_Denim.fbx","Assets/Resources/External/character/ara/CorruptState_Male_06_Beige.fbx","Assets/Resources/External/character/ara/CorruptState_Female_01_Casual.fbx","Assets/Resources/External/character/ara/CorruptState_Female_02_Tracksuit.fbx","Assets/Resources/External/character/ara/CorruptState_Female_03_Denim.fbx","Assets/Resources/External/character/ara/CorruptState_Female_04_Olive.fbx","Assets/Resources/External/character/ara/CorruptState_Female_05_Burgundy.fbx","Assets/Resources/External/character/ara/CorruptState_Female_06_BlackSport.fbx"};foreach(var model in models){if(!System.IO.File.Exists(model))throw new System.Exception("Required 3D model file is missing: "+model);AssetDatabase.ImportAsset(model,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);var source=AssetDatabase.LoadAssetAtPath<GameObject>(model);if(source==null)throw new System.Exception("Required 3D model failed to import after URP setup: "+model);if(source.GetComponentsInChildren<Renderer>(true).Length==0)throw new System.Exception("Imported 3D model contains no renderable mesh: "+model);var name=System.IO.Path.GetFileNameWithoutExtension(model);if(model.EndsWith("/Superhero_Female_FullBody.gltf",System.StringComparison.OrdinalIgnoreCase))name="female";var instance=Object.Instantiate(source);instance.name=name;NormalizeMaterials(instance);if(model.Contains("/character/ara/"))ConfigureCasualAnimator(instance,model,name);bool saved;PrefabUtility.SaveAsPrefabAsset(instance,dir+"/"+name+".prefab",out saved);Object.DestroyImmediate(instance);if(!saved)throw new System.Exception("Failed to save generated prefab: "+name);Debug.Log("Imported and validated URP-ready 3D prefab: "+name);}AssetDatabase.SaveAssets();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);}
 static void ConfigureCasualAnimator(GameObject root,string modelPath,string characterName){
  var clipDirectory=System.IO.Path.GetDirectoryName(modelPath).Replace("\\","/");
  AnimationClip LoadSeparateClip(string token){
   // Unity collects model@clip.fbx animations on the base model asset.
   var found=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
    .FirstOrDefault(x=>x!=null&&!x.name.StartsWith("__")&&string.Equals(x.name,token,System.StringComparison.OrdinalIgnoreCase));
   if(found==null){
    var available=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Where(x=>x!=null).Select(x=>x.name);
    throw new System.Exception("Collected "+token+" animation clip is missing from base model "+modelPath+". Available clips: "+string.Join(", ",available));
   }
   return found;
  }
  var idle=LoadSeparateClip("Idle");var walk=LoadSeparateClip("Walk");var run=LoadSeparateClip("Run");
  if(idle==null||walk==null||run==null)throw new System.Exception("Character animation clips Idle/Walk/Run are required in "+modelPath);
  var controllerDir="Assets/Resources/Generated3D/Controllers";
  System.IO.Directory.CreateDirectory(controllerDir);
  var controllerPath=controllerDir+"/"+characterName+".controller";
  if(AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)!=null)AssetDatabase.DeleteAsset(controllerPath);
  var controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
  controller.AddParameter("MoveSpeed",AnimatorControllerParameterType.Float);
  var sm=controller.layers[0].stateMachine;
  var idleState=sm.AddState("Idle");idleState.motion=idle;sm.defaultState=idleState;
  var walkState=sm.AddState("Walk");walkState.motion=walk;
  var runState=sm.AddState("Run");runState.motion=run;
  var idleToWalk=idleState.AddTransition(walkState);idleToWalk.hasExitTime=false;idleToWalk.duration=.12f;idleToWalk.AddCondition(AnimatorConditionMode.Greater,.1f,"MoveSpeed");
  var walkToIdle=walkState.AddTransition(idleState);walkToIdle.hasExitTime=false;walkToIdle.duration=.12f;walkToIdle.AddCondition(AnimatorConditionMode.Less,.1f,"MoveSpeed");
  var walkToRun=walkState.AddTransition(runState);walkToRun.hasExitTime=false;walkToRun.duration=.12f;walkToRun.AddCondition(AnimatorConditionMode.Greater,5.8f,"MoveSpeed");
  var runToWalk=runState.AddTransition(walkState);runToWalk.hasExitTime=false;runToWalk.duration=.12f;runToWalk.AddCondition(AnimatorConditionMode.Less,5.8f,"MoveSpeed");
  var humanoid=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault(x=>x!=null&&x.isValid&&x.isHuman);if(humanoid==null)throw new System.Exception("Valid Unity Humanoid Avatar is required for "+characterName);var animator=root.GetComponent<Animator>();if(animator==null)animator=root.AddComponent<Animator>();animator.avatar=humanoid;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
  Debug.Log("Configured real Idle/Walk/Run animation controller for "+characterName);
 }
 static void NormalizeMaterials(GameObject root){
  var lit=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Universal Render Pipeline/Simple Lit");
  if(lit==null)throw new System.Exception("Cannot convert model materials: no URP shader available.");
  const string materialDir="Assets/Resources/Generated3D/Materials";
  System.IO.Directory.CreateDirectory(materialDir);
  int materialIndex=0;
  foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
   var mats=renderer.sharedMaterials;
   for(int i=0;i<mats.Length;i++){
    var old=mats[i];if(old==null)throw new System.Exception("Null material in imported model: "+root.name);
    Color sourceColor=old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):(old.HasProperty("_Color")?old.color:Color.white);
    if(sourceColor.r>.75f&&sourceColor.b>.75f&&sourceColor.g<.3f)sourceColor=Color.gray;
    var replacement=new Material(lit){name=root.name+"_"+old.name+"_"+materialIndex,color=sourceColor};
    if(replacement.HasProperty("_BaseColor"))replacement.SetColor("_BaseColor",sourceColor);
    CopyTexture(old,replacement,"_BaseMap","_BaseMap","_MainTex","_BaseColorTexture");
    CopyTexture(old,replacement,"_BumpMap","_BumpMap","_NormalMap","_NormalTexture");
    CopyTexture(old,replacement,"_MetallicGlossMap","_MetallicGlossMap","_MetallicRoughnessMap","_MetallicRoughnessTexture");
    CopyTexture(old,replacement,"_OcclusionMap","_OcclusionMap","_OcclusionTexture");
    CopyTexture(old,replacement,"_EmissionMap","_EmissionMap","_EmissiveTexture");
    if(replacement.HasProperty("_Smoothness"))replacement.SetFloat("_Smoothness",old.HasProperty("_Smoothness")?old.GetFloat("_Smoothness"):.22f);
    if(replacement.HasProperty("_BumpMap")&&replacement.GetTexture("_BumpMap")!=null)replacement.EnableKeyword("_NORMALMAP");
    if(replacement.HasProperty("_EmissionColor")&&old.HasProperty("_EmissiveFactor"))replacement.SetColor("_EmissionColor",old.GetColor("_EmissiveFactor"));
    var safeName=(root.name+"_"+old.name+"_"+materialIndex).Replace("/","_").Replace("\\","_");
    var assetPath=AssetDatabase.GenerateUniqueAssetPath(materialDir+"/"+safeName+".mat");
    AssetDatabase.CreateAsset(replacement,assetPath);
    mats[i]=AssetDatabase.LoadAssetAtPath<Material>(assetPath);
    materialIndex++;
   }
   renderer.sharedMaterials=mats;
  }
 }
 static void CopyTexture(Material source,Material target,string targetProperty,params string[] sourceProperties){
  if(!target.HasProperty(targetProperty))return;
  foreach(var property in sourceProperties){if(source.HasProperty(property)){var texture=source.GetTexture(property);if(texture!=null){target.SetTexture(targetProperty,texture);return;}}}
 }
 static void Make(string name,CorruptStateRP.Onboarding.OnboardingScreen.Mode? mode){var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);if(mode.HasValue){var go=new GameObject("OnboardingScreen");var c=go.AddComponent<CorruptStateRP.Onboarding.OnboardingScreen>();c.Configure(mode.Value);if(mode.Value==CorruptStateRP.Onboarding.OnboardingScreen.Mode.Lobby){go.AddComponent<CorruptStateRP.Lobby.LobbyScreen>();}if(mode.Value==CorruptStateRP.Onboarding.OnboardingScreen.Mode.Splash){new GameObject("AuthClient").AddComponent<CorruptStateRP.Auth.AuthClient>();go.AddComponent<CorruptStateRP.Onboarding.OnboardingFlowController>();}}else{var gm=new GameObject("GameManager");gm.AddComponent<CorruptStateRP.GameManager>();gm.AddComponent<CorruptStateRP.CityInteractionSystem>();var mobile=new GameObject("MobileHUD");mobile.AddComponent<CorruptStateRP.Mobile.MobileHUD>();}EditorSceneManager.SaveScene(s,"Assets/Scenes/"+name+".unity");}
 [MenuItem("Corrupt State RP/Build Android")]
 public static void BuildAndroid(){GenerateOnboardingScenes();var format=(System.Environment.GetEnvironmentVariable("CORRUPTSTATE_BUILD_FORMAT")??"apk").Trim().ToLowerInvariant();var buildAab=format=="aab";if(!buildAab&&format!="apk")throw new System.Exception("CORRUPTSTATE_BUILD_FORMAT must be apk or aab; got: "+format);EditorUserBuildSettings.buildAppBundle=buildAab;var extension=buildAab?".aab":".apk";var output="Builds/Android/CorruptStateRP"+extension;System.IO.Directory.CreateDirectory("Builds/Android");var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();if(scenes.Length!=4)throw new System.Exception("Expected Splash, Login, Lobby and Gameplay scenes; found "+scenes.Length);var o=new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None};Debug.Log("CORRUPTSTATE_BUILD_FORMAT="+format+"; locationPathName="+o.locationPathName+"; buildAppBundle="+EditorUserBuildSettings.buildAppBundle);var r=BuildPipeline.BuildPlayer(o);if(r.summary.result!=BuildResult.Succeeded)throw new System.Exception("Android "+format.ToUpperInvariant()+" build failed: "+r.summary.result);if(!System.IO.File.Exists(output))throw new System.Exception("Build reported success but output file is missing: "+output);Debug.Log("Android build output verified: "+output+" ("+new System.IO.FileInfo(output).Length+" bytes)");}
}}
#endif