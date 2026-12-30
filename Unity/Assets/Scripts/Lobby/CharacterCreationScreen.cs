using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CorruptStateRP.Auth;
using CorruptStateRP.UI;

namespace CorruptStateRP.Lobby {
 public sealed class CharacterCreationScreen : MonoBehaviour {
  enum Section { Clothes, Face, Skin, Characters }
  sealed class Choice { public string id,label,asset,outfit; public bool female; }
  static readonly Choice[] Choices={
   new Choice{id="male_01",label="شاب 01",outfit="ستريت وير",asset="CorruptState_Male_01_Street"},
   new Choice{id="male_02",label="شاب 02",outfit="كاجوال زيتوني",asset="CorruptState_Male_02_Olive"},
   new Choice{id="male_03",label="شاب 03",outfit="تيشيرت أبيض",asset="CorruptState_Male_03_WhiteTee"},
   new Choice{id="male_04",label="شاب 04",outfit="بدلة رياضية",asset="CorruptState_Male_04_Tracksuit"},
   new Choice{id="female_01",label="بنت 01",outfit="كاجوال",asset="CorruptState_Female_01_Casual",female=true},
   new Choice{id="female_02",label="بنت 02",outfit="ملابس رياضية",asset="CorruptState_Female_02_Tracksuit",female=true},
   new Choice{id="female_03",label="بنت 03",outfit="دينم",asset="CorruptState_Female_03_Denim",female=true},
   new Choice{id="female_04",label="بنت 04",outfit="زيتوني",asset="CorruptState_Female_04_Olive",female=true}
  };
  static readonly Color Gold=new Color(1f,.70f,.08f,1f);
  static readonly Color GoldBright=new Color(1f,.82f,.22f,1f);
  static readonly Color Dark=new Color(.012f,.014f,.019f,.98f);
  Font font; Transform parent; GameObject panel,preview,previewPlatform,previewPlatformTop; Camera previewCamera; RenderTexture previewTexture; Light previewLight; RawImage previewSurface;
  InputField firstName,lastName; Text status,sectionTitle,selectedLabel; Button[] tabs=new Button[4]; Button saveButton;
  RectTransform optionsPanel; AuthClient auth; Section active=Section.Clothes;
  int selected,skinIndex=1,hairIndex,eyeIndex,outfitIndex; bool saving,dragging; float zoom=3.2f; Vector2 lastTouch;
  static Sprite shirtIconSprite;
  static readonly Color[] OutfitColors={new Color(.08f,.09f,.11f),new Color(.34f,.29f,.12f),new Color(.82f,.84f,.86f),new Color(.10f,.24f,.48f),new Color(.28f,.36f,.22f),new Color(.10f,.30f,.52f)};
  static readonly string[] OutfitNames={"ستريت وير","كاجوال زيتوني","تيشيرت أبيض","بدلة رياضية","ستايل داكن","ستايل أزرق"};

  public void Begin(Transform root) {
   AdaptiveGraphicsController.Ensure(); parent=root; auth=FindFirstObjectByType<AuthClient>(); font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   skinIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_SKIN_TONE",1),0,CharacterAppearance.SkinTones.Length-1);
   hairIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_HAIR_TONE",0),0,CharacterAppearance.HairTones.Length-1);
   eyeIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_EYE_TONE",0),0,CharacterAppearance.EyeTones.Length-1);
   int saved=Array.FindIndex(Choices,x=>x.id==PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER","male_01")); selected=saved<0?0:saved;
   Build(); Select(selected); ShowSection(Section.Clothes);
  }

  void Build() {
   panel=Card(parent,new Vector2(.012f,.025f),new Vector2(.988f,.975f),new Color(.008f,.009f,.013f,.985f));
   // Header: game identity, title and online status.
   Label(panel.transform,"♛  CORRUPT STATE RP",new Vector2(.018f,.91f),new Vector2(.34f,.99f),25,Color.white,TextAnchor.MiddleLeft,true);
   Label(panel.transform,"REAL LIFE  •  OPEN WORLD  •  ROLEPLAY",new Vector2(.02f,.875f),new Vector2(.35f,.925f),11,new Color(.78f,.78f,.78f),TextAnchor.MiddleLeft,false);
   var title=Card(panel.transform,new Vector2(.365f,.905f),new Vector2(.655f,.985f),new Color(.025f,.022f,.012f,1));
   Label(title.transform,"⚙  إنشاء الشخصية",new Vector2(.02f,.02f),new Vector2(.98f,.98f),30,GoldBright,TextAnchor.MiddleCenter,true);
   var online=Card(panel.transform,new Vector2(.79f,.915f),new Vector2(.975f,.985f),new Color(.015f,.018f,.022f,1));
   Label(online.transform,"●  اللاعبون المتصلون",new Vector2(.04f,.05f),new Vector2(.96f,.95f),15,Color.white,TextAnchor.MiddleCenter,true);
   Label(panel.transform,"قم بتخصيص شخصيتك كما تريد",new Vector2(.35f,.845f),new Vector2(.67f,.90f),20,Color.white,TextAnchor.MiddleCenter,true);

   // Main gold outer frame.
   var frame=Card(panel.transform,new Vector2(.012f,.125f),new Vector2(.988f,.835f),Gold);
   var inside=Card(frame.transform,new Vector2(.004f,.008f),new Vector2(.996f,.992f),Dark);
   var previewCard=Card(inside.transform,new Vector2(.018f,.145f),new Vector2(.385f,.965f),new Color(.008f,.012f,.019f,1));
   Label(previewCard.transform,"♛",new Vector2(.03f,.60f),new Vector2(.35f,.95f),90,new Color(.20f,.16f,.07f,.45f),TextAnchor.MiddleCenter,true);
   var raw=new GameObject("CharacterLivePreview",typeof(RectTransform),typeof(RawImage)); raw.transform.SetParent(previewCard.transform,false); previewSurface=raw.GetComponent<RawImage>();
   var rawRect=raw.GetComponent<RectTransform>();rawRect.anchorMin=new Vector2(.04f,.08f);rawRect.anchorMax=new Vector2(.96f,.96f);rawRect.offsetMin=rawRect.offsetMax=Vector2.zero;
   CreatePreview();
   selectedLabel=Label(previewCard.transform,"",new Vector2(.05f,.015f),new Vector2(.95f,.085f),14,GoldBright,TextAnchor.MiddleCenter,true);

   // Two persistent name fields at the top right, exactly above the options panel.
   var nameBox=Card(inside.transform,new Vector2(.405f,.735f),new Vector2(.982f,.965f),new Color(.025f,.025f,.03f,1));
   Label(nameBox.transform,"★  اللقب",new Vector2(.02f,.55f),new Vector2(.48f,.98f),19,GoldBright,TextAnchor.MiddleCenter,true);
   Label(nameBox.transform,"♟  الاسم",new Vector2(.52f,.55f),new Vector2(.98f,.98f),19,GoldBright,TextAnchor.MiddleCenter,true);
   lastName=MakeInput(nameBox.transform,"أدخل لقبك هنا...",new Vector2(.025f,.08f),new Vector2(.48f,.54f));
   firstName=MakeInput(nameBox.transform,"أدخل اسم شخصيتك هنا...",new Vector2(.52f,.08f),new Vector2(.975f,.54f));
   firstName.text=PlayerPrefs.GetString("CSRP_CHARACTER_FIRST_NAME","");lastName.text=PlayerPrefs.GetString("CSRP_CHARACTER_LAST_NAME","");

   // One single shared panel. Only its contents are replaced when a category tab is tapped.
   var options=Card(inside.transform,new Vector2(.405f,.205f),new Vector2(.982f,.715f),new Color(.012f,.014f,.019f,1));
   sectionTitle=Label(options.transform,"اختر ملابس شخصيتك",new Vector2(.04f,.86f),new Vector2(.96f,.99f),22,GoldBright,TextAnchor.MiddleCenter,true);
   var body=new GameObject("SharedOptionsContent",typeof(RectTransform));body.transform.SetParent(options.transform,false);optionsPanel=body.GetComponent<RectTransform>();
   optionsPanel.anchorMin=new Vector2(.025f,.035f);optionsPanel.anchorMax=new Vector2(.975f,.85f);optionsPanel.offsetMin=optionsPanel.offsetMax=Vector2.zero;

   string[] names={"الملابس","الوجه","ألوان الشخصية","الشخصيات"};
   string[] icons={"♧","◉","◉","♟"};
   float[] left={.405f,.55f,.695f,.84f};
   for(int i=0;i<4;i++){int k=i;tabs[i]=MakeButton(inside.transform,icons[i]+"  "+names[i],new Vector2(left[i],.055f),new Vector2(left[i]+.135f,.17f),16,()=>ShowSection((Section)k),false);}

   status=Label(panel.transform,"اختر مظهرك واكتب الاسم واللقب",new Vector2(.30f,.015f),new Vector2(.70f,.075f),14,Color.white,TextAnchor.MiddleCenter,false);
   MakeButton(panel.transform,"⟲  رجوع",new Vector2(.018f,.015f),new Vector2(.255f,.085f),20,Back,false);
   saveButton=MakeButton(panel.transform,"✓  إنشاء الشخصية",new Vector2(.745f,.015f),new Vector2(.982f,.085f),21,Save,true);
  }

  void CreatePreview(){
   int size=Mathf.Clamp(AdaptiveGraphicsController.PreviewResolution,512,1024);
   previewTexture=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32);previewTexture.name="CSRPCharacterPreview";previewTexture.Create();previewSurface.texture=previewTexture;
   var cameraGo=new GameObject("CSRPCharacterPreviewCamera");previewCamera=cameraGo.AddComponent<Camera>();previewCamera.targetTexture=previewTexture;
   previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=new Color(.008f,.012f,.019f,1);previewCamera.fieldOfView=42;previewCamera.nearClipPlane=.05f;previewCamera.farClipPlane=100;previewCamera.cullingMask=1<<31;
   previewPlatform=CreatePlatform("CSRP_GoldPreviewPlatform",new Vector3(0,-.045f,0),new Vector3(.82f,.035f,.82f),Gold,31);
   previewPlatformTop=CreatePlatform("CSRP_DarkPreviewPlatformTop",new Vector3(0,-.022f,0),new Vector3(.77f,.018f,.77f),new Color(.018f,.02f,.026f,1),31);
   var lightGo=new GameObject("CSRPCharacterPreviewLight");previewLight=lightGo.AddComponent<Light>();previewLight.type=LightType.Directional;previewLight.intensity=1.45f;lightGo.transform.rotation=Quaternion.Euler(35,-25,0);
  }

  void Select(int index){
   selected=Mathf.Clamp(index,0,Choices.Length-1);if(preview!=null)Destroy(preview);
   var choice=Choices[selected];var prefab=Resources.Load<GameObject>("Generated3D/"+choice.asset);
   if(prefab==null){SetStatus("نموذج الشخصية غير موجود: "+choice.label);return;}
   preview=Instantiate(prefab);preview.name="CSRP_Selected_"+choice.id;SetLayerRecursively(preview,31);
   var renderers=preview.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0){SetStatus("نموذج الشخصية لا يحتوي على مجسم.");Destroy(preview);preview=null;return;}
   Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
   if(b.size.y<.1f){SetStatus("قياس نموذج الشخصية غير صالح.");return;}
   preview.transform.localScale*=1.72f/b.size.y;
   renderers=preview.GetComponentsInChildren<Renderer>(true);b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
   preview.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
   // Face and color options are placeholders until separate renderers/materials exist.
   zoom=3.2f;previewCamera.transform.position=new Vector3(0,1.12f,zoom);previewCamera.transform.LookAt(new Vector3(0,.88f,0));
   if(selectedLabel!=null)selectedLabel.text=ArabicFixer.Fix(choice.label+"  •  "+choice.outfit);
   RefreshTabHighlight();
  }

  void Update(){
   if(preview==null||previewCamera==null||previewSurface==null)return;
   if(Input.touchCount==1){var t=Input.GetTouch(0);if(t.phase==TouchPhase.Began&&RectTransformUtility.RectangleContainsScreenPoint(previewSurface.rectTransform,t.position)){dragging=true;lastTouch=t.position;}
    else if(t.phase==TouchPhase.Moved&&dragging){preview.transform.Rotate(Vector3.up,-t.deltaPosition.x*.35f,Space.World);lastTouch=t.position;}
    else if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)dragging=false;
   }else if(Input.touchCount==2){dragging=false;var a=Input.GetTouch(0);var b=Input.GetTouch(1);float before=(a.position-a.deltaPosition-(b.position-b.deltaPosition)).magnitude;float now=(a.position-b.position).magnitude;if(before>.1f){zoom=Mathf.Clamp(zoom+(before-now)*.008f,2.8f,6.2f);previewCamera.transform.position=new Vector3(0,1.12f,zoom);}}
   else {Vector2 p=Input.mousePosition;if(Input.GetMouseButtonDown(0)&&RectTransformUtility.RectangleContainsScreenPoint(previewSurface.rectTransform,p)){dragging=true;lastTouch=p;}
    if(Input.GetMouseButton(0)&&dragging){preview.transform.Rotate(Vector3.up,-(p.x-lastTouch.x)*.35f,Space.World);lastTouch=p;}if(Input.GetMouseButtonUp(0))dragging=false;
    if(Input.mouseScrollDelta.y!=0&&RectTransformUtility.RectangleContainsScreenPoint(previewSurface.rectTransform,p)){zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.25f,2.8f,6.2f);previewCamera.transform.position=new Vector3(0,1.12f,zoom);}
   }
   previewCamera.transform.LookAt(new Vector3(0,.88f,0));
  }

  void ShowSection(Section section){
   active=section;if(optionsPanel==null)return;
   for(int i=optionsPanel.childCount-1;i>=0;i--)Destroy(optionsPanel.GetChild(i).gameObject);
   sectionTitle.text=ArabicFixer.Fix(section==Section.Clothes?"اختر ملابس شخصيتك":section==Section.Face?"الوجه":section==Section.Skin?"ألوان الشخصية":"اختر الشخصية");
   RefreshTabHighlight();
   if(section==Section.Characters)BuildCharacters();
   else if(section==Section.Clothes)BuildClothes();
   else BuildDeferredSection(section);
  }

  void BuildCharacters(){
   Label(optionsPanel,"الشباب",new Vector2(.02f,.79f),new Vector2(.98f,.99f),16,GoldBright,TextAnchor.MiddleRight,true);
   for(int i=0;i<4;i++){int k=i;float x=.02f+i*.245f;MakeChoiceCard(optionsPanel,Choices[i].label,Choices[i].outfit,new Vector2(x,.47f),new Vector2(x+.225f,.76f),k==selected,()=>{Select(k);ShowSection(Section.Characters);});}
   Label(optionsPanel,"البنات",new Vector2(.02f,.30f),new Vector2(.98f,.45f),16,GoldBright,TextAnchor.MiddleRight,true);
   for(int i=4;i<8;i++){int k=i;float x=.02f+(i-4)*.245f;MakeChoiceCard(optionsPanel,Choices[i].label,Choices[i].outfit,new Vector2(x,.02f),new Vector2(x+.225f,.28f),k==selected,()=>{Select(k);ShowSection(Section.Characters);});}
  }

  void BuildClothes(){
   Label(optionsPanel,"نظام الملابس القابلة للتركيب سيضاف لاحقاً — اختر القسم الآن",new Vector2(.02f,.86f),new Vector2(.98f,.99f),16,GoldBright,TextAnchor.MiddleCenter,true);
   // Six visual outfit slots match the supplied reference. They are UI placeholders only:
   // selecting a slot never swaps the character model or pretends clothing meshes exist.
   string[] labels={"ملابس يومية","بدلة رسمية","ملابس رياضية","ملابس ميدانية","زي رسمي","ملابس عمل"};
   for(int i=0;i<6;i++){
    int slot=i,col=i%3,row=i/3;
    float x=.025f+col*.325f,bottom=row==0?.39f:.015f,top=row==0?.73f:.355f;
    bool chosen=outfitIndex==slot;
    var button=MakeButton(optionsPanel,"",new Vector2(x,bottom),new Vector2(x+.30f,top),14,
      ()=>{outfitIndex=slot;ShowSection(Section.Clothes);SetStatus("تم تحديد خانة الملابس. سيتم إضافة القطع الفعلية لاحقاً.");},chosen);
    var image=button.GetComponent<Image>();image.color=chosen?new Color(.24f,.17f,.035f,1f):new Color(.025f,.029f,.038f,1f);
    var border=button.gameObject.AddComponent<Outline>();border.effectColor=chosen?GoldBright:new Color(.34f,.37f,.42f,1f);
    border.effectDistance=chosen?new Vector2(3,-3):new Vector2(1.5f,-1.5f);
    var iconObject=new GameObject("OutfitPlaceholder",typeof(RectTransform),typeof(Image));iconObject.transform.SetParent(button.transform,false);
    var ir=iconObject.GetComponent<RectTransform>();ir.anchorMin=new Vector2(.28f,.22f);ir.anchorMax=new Vector2(.72f,.91f);ir.offsetMin=ir.offsetMax=Vector2.zero;
    var shirt=iconObject.GetComponent<Image>();shirt.sprite=GetShirtIcon();shirt.preserveAspect=true;shirt.color=OutfitColors[slot];shirt.raycastTarget=false;
    Label(button.transform,labels[slot],new Vector2(.02f,.02f),new Vector2(.98f,.25f),13,chosen?GoldBright:Color.white,TextAnchor.MiddleCenter,true);
    if(chosen)Label(button.transform,"✓",new Vector2(.78f,.72f),new Vector2(.98f,.98f),21,GoldBright,TextAnchor.MiddleCenter,true);
   }
  }

  void BuildDeferredSection(Section section){
   string heading=section==Section.Face?"خيارات الوجه":"ألوان الشخصية";
   string description=section==Section.Face
    ?"سيتم تفعيل تخصيص الوجه بعد تجهيز أجزاء الوجه المنفصلة للشخصية."
    :"سيتم تفعيل ألوان البشرة والشعر والعينين بعد تجهيز الخامات المنفصلة.";
   Label(optionsPanel,heading,new Vector2(.04f,.67f),new Vector2(.96f,.91f),23,GoldBright,TextAnchor.MiddleCenter,true);
   Label(optionsPanel,description,new Vector2(.08f,.39f),new Vector2(.92f,.67f),17,Color.white,TextAnchor.MiddleCenter,false);
   var placeholder=Card(optionsPanel,new Vector2(.25f,.12f),new Vector2(.75f,.36f),new Color(.035f,.04f,.05f,1f));
   var edge=placeholder.AddComponent<Outline>();edge.effectColor=new Color(1f,.70f,.08f,.75f);edge.effectDistance=new Vector2(2,-2);
   Label(placeholder.transform,"قريباً",new Vector2(.04f,.05f),new Vector2(.96f,.95f),21,GoldBright,TextAnchor.MiddleCenter,true);
  }

  static Sprite GetShirtIcon(){
   if(shirtIconSprite!=null)return shirtIconSprite;
   const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
   texture.name="CSRP_Outfit_Shirt_Icon";texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
   Vector2[] polygon={new Vector2(43,112),new Vector2(58,122),new Vector2(70,122),new Vector2(85,112),new Vector2(101,105),new Vector2(124,78),new Vector2(105,60),new Vector2(91,73),new Vector2(91,8),new Vector2(37,8),new Vector2(37,73),new Vector2(23,60),new Vector2(4,78),new Vector2(27,105)};
   var pixels=new Color32[size*size];
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){bool inside=false;
    for(int a=0,b=polygon.Length-1;a<polygon.Length;b=a++){Vector2 pa=polygon[a],pb=polygon[b];
     if(((pa.y>y)!=(pb.y>y))&&(x<(pb.x-pa.x)*(y-pa.y)/(pb.y-pa.y+.0001f)+pa.x))inside=!inside;
    }
    pixels[y*size+x]=inside?new Color32(255,255,255,255):new Color32(255,255,255,0);
   }
   texture.SetPixels32(pixels);texture.Apply(false,true);
   shirtIconSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);return shirtIconSprite;
  }

  void ApplyOutfitTint(GameObject target,Color tint){
   if(target==null)return;
   foreach(var renderer in target.GetComponentsInChildren<Renderer>(true)){
    var materials=renderer.sharedMaterials;
    for(int i=0;i<materials.Length;i++){
     var material=materials[i];if(material==null)continue;
     var name=material.name.ToLowerInvariant();
     if(name.Contains("skin")||name.Contains("hair")||name.Contains("eye")||name.Contains("brow"))continue;
     if(!(name.Contains("cloth")||name.Contains("shirt")||name.Contains("pant")||name.Contains("jacket")||name.Contains("top")||name.Contains("bottom")||name.Contains("outfit")||name.Contains("dress")||name.Contains("shoe")||name.Contains("material")))continue;
     var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);
     block.SetColor("_BaseColor",tint);block.SetColor("_Color",tint);renderer.SetPropertyBlock(block,i);
    }
   }
  }

  void MakeChoiceCard(Transform p,string title,string subtitle,Vector2 min,Vector2 max,bool chosen,UnityEngine.Events.UnityAction action){
   var b=MakeButton(p,title+"\n"+subtitle,min,max,15,action,chosen);var outline=b.gameObject.AddComponent<Outline>();outline.effectColor=chosen?GoldBright:new Color(.32f,.34f,.38f,1);outline.effectDistance=new Vector2(2,-2);
  }

  void BuildPalette(string[] names,Color[] colors,int current,Action<int> pick){
   float cell=.91f/names.Length;
   for(int i=0;i<names.Length;i++){int k=i;float x=.045f+i*cell;
    var b=MakeButton(optionsPanel,names[i],new Vector2(x,.25f),new Vector2(x+cell-.015f,.75f),14,()=>pick(k),i==current);
    b.GetComponent<Image>().color=colors[i];var label=b.GetComponentInChildren<Text>();label.color=Color.white;label.fontStyle=FontStyle.Bold;
    var o=b.gameObject.AddComponent<Outline>();o.effectColor=i==current?GoldBright:Color.gray;o.effectDistance=new Vector2(3,-3);
   }
  }

  void SelectSkin(int i){skinIndex=i;ApplyAppearance();SaveAppearance();ShowSection(Section.Skin);}
  void SelectEyes(int i){eyeIndex=i;ApplyAppearance();SaveAppearance();ShowSection(Section.Face);}
  void ApplyAppearance(){if(preview!=null)CharacterAppearance.Apply(preview,CharacterAppearance.SkinTones[skinIndex],CharacterAppearance.HairTones[hairIndex],CharacterAppearance.EyeTones[eyeIndex]);}
  void SaveAppearance(){PlayerPrefs.SetInt("CSRP_SKIN_TONE",skinIndex);PlayerPrefs.SetInt("CSRP_HAIR_TONE",hairIndex);PlayerPrefs.SetInt("CSRP_EYE_TONE",eyeIndex);PlayerPrefs.SetString("CSRP_SKIN_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.SkinTones[skinIndex]));PlayerPrefs.SetString("CSRP_HAIR_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.HairTones[hairIndex]));PlayerPrefs.SetString("CSRP_EYE_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.EyeTones[eyeIndex]));PlayerPrefs.Save();}
  void RefreshTabHighlight(){for(int i=0;i<tabs.Length;i++){if(tabs[i]==null)continue;bool on=i==(int)active;tabs[i].GetComponent<Image>().color=on?Gold:new Color(.025f,.03f,.045f,1);var t=tabs[i].GetComponentInChildren<Text>();if(t!=null)t.color=on?new Color(.035f,.03f,.01f):Color.white;}}

  void Save(){
   if(saving)return;string first=(firstName.text??"").Trim(),last=(lastName.text??"").Trim();const string nameSuffix="";
   if(first.Length<2||last.Length<2){SetStatus("اكتب الاسم الأول واسم العائلة (حرفان على الأقل).");return;}
   if(auth==null||!auth.HasSession){SetStatus("انتهت جلسة الحساب. سجّل الدخول مجدداً.");return;}
   saving=true;if(saveButton!=null)saveButton.interactable=false;SetStatus("جارٍ حفظ الشخصية...");
   StartCoroutine(auth.SaveCharacter(Choices[selected].id,first,last,nameSuffix,(character,error)=>{
    saving=false;if(saveButton!=null)saveButton.interactable=true;if(error!=null){SetStatus("تعذر حفظ الشخصية: "+error);return;}
    PlayerPrefs.SetString("CSRP_SELECTED_CHARACTER",Choices[selected].id);PlayerPrefs.SetString("CSRP_CHARACTER_FIRST_NAME",first);PlayerPrefs.SetString("CSRP_CHARACTER_LAST_NAME",last);PlayerPrefs.SetString("CSRP_CHARACTER_NICKNAME",nameSuffix);PlayerPrefs.SetString("CSRP_CHARACTER_NAME",first+" "+last);PlayerPrefs.SetInt("CSRP_POST_LOGIN_SETUP_DONE",1);PlayerPrefs.Save();
    SetStatus("تم حفظ الشخصية. جارٍ فتح الردهة...");DestroyPreview();SceneManager.LoadScene("LobbyScene");
   }));
  }

  void Back(){DestroyPreview();SceneManager.LoadScene("LobbyScene");}
  void SetStatus(string s){if(status!=null)status.text=ArabicFixer.Fix(s);Debug.Log("[CharacterCreation] "+s);}
  GameObject CreatePlatform(string objectName,Vector3 position,Vector3 scale,Color color,int layer){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=objectName;go.layer=layer;go.transform.position=position;go.transform.localScale=scale;
   var collider=go.GetComponent<Collider>();if(collider!=null)Destroy(collider);
   var renderer=go.GetComponent<Renderer>();var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
   if(shader!=null){var material=new Material(shader);material.color=color;renderer.sharedMaterial=material;}
   return go;
  }
  static void SetLayerRecursively(GameObject root,int layer){
   if(root==null)return;root.layer=layer;foreach(Transform child in root.transform)SetLayerRecursively(child.gameObject,layer);
  }
  void DestroyPreview(){if(previewCamera!=null)Destroy(previewCamera.gameObject);if(previewLight!=null)Destroy(previewLight.gameObject);if(previewPlatform!=null)Destroy(previewPlatform);if(previewPlatformTop!=null)Destroy(previewPlatformTop);if(preview!=null)Destroy(preview);if(previewTexture!=null){previewTexture.Release();Destroy(previewTexture);}if(previewSurface!=null)previewSurface.texture=null;}
  GameObject Card(Transform p,Vector2 min,Vector2 max,Color c){var g=new GameObject("GoldPanel",typeof(RectTransform),typeof(Image));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;g.GetComponent<Image>().color=c;var edge=g.AddComponent<Outline>();edge.effectColor=new Color(1f,.70f,.12f,.62f);edge.effectDistance=new Vector2(1.6f,-1.6f);return g;}
  Text Label(Transform p,string value,Vector2 min,Vector2 max,int size,Color color,TextAnchor align,bool bold){var g=new GameObject("Label",typeof(RectTransform),typeof(Text));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=new Vector2(5,3);r.offsetMax=new Vector2(-5,-3);var t=g.GetComponent<Text>();t.font=font;t.text=ArabicFixer.Fix(value);t.fontSize=size;t.color=color;t.alignment=align;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=false;t.raycastTarget=false;return t;}
  Button MakeButton(Transform p,string value,Vector2 min,Vector2 max,int size,UnityEngine.Events.UnityAction action,bool selected){
   var g=new GameObject("Button_"+value,typeof(RectTransform),typeof(Image),typeof(Button));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
   var im=g.GetComponent<Image>();im.color=selected?Gold:new Color(.035f,.042f,.055f,1);var b=g.GetComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);
   var cs=b.colors;cs.normalColor=im.color;cs.highlightedColor=Color.Lerp(im.color,Color.white,.13f);cs.pressedColor=Color.Lerp(im.color,Color.black,.18f);b.colors=cs;
   Label(g.transform,value,new Vector2(.02f,.02f),new Vector2(.98f,.98f),size,selected?new Color(.035f,.03f,.01f):Color.white,TextAnchor.MiddleCenter,true);return b;
  }
  InputField MakeInput(Transform p,string hint,Vector2 min,Vector2 max){
   var g=new GameObject("Input_"+hint,typeof(RectTransform),typeof(Image),typeof(InputField));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var im=g.GetComponent<Image>();im.color=new Color(.055f,.065f,.08f,1);
   var input=g.GetComponent<InputField>();input.targetGraphic=im;input.characterLimit=32;input.lineType=InputField.LineType.SingleLine;
   var txt=Label(g.transform,"",new Vector2(.03f,.03f),new Vector2(.97f,.97f),17,Color.white,TextAnchor.MiddleRight,false);input.textComponent=txt;
   var ph=Label(g.transform,hint,new Vector2(.03f,.03f),new Vector2(.97f,.97f),15,new Color(.65f,.68f,.73f),TextAnchor.MiddleRight,false);input.placeholder=ph;return input;
  }
 }
}