using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CorruptStateRP.UI;

namespace CorruptStateRP.Lobby
{
    public sealed class CharacterCreationScreen : MonoBehaviour
    {
        static CharacterCreationScreen active;
        bool rotating; float lastPointerX;
        [Serializable] sealed class Choice { public string id; public string label; public bool female; public string asset; }
        static readonly Choice[] Choices = {
            new Choice{id="male_01",label="شاب 01 • هودي",asset="CorruptState_Male_01_Street"},
            new Choice{id="male_02",label="شاب 02 • زيتوني",asset="CorruptState_Male_02_Olive"},
            new Choice{id="male_03",label="شاب 03 • تيشيرت",asset="CorruptState_Male_03_WhiteTee"},
            new Choice{id="male_04",label="شاب 04 • رياضي",asset="CorruptState_Male_04_Tracksuit"},
                        new Choice{id="female_01",label="بنت 01 • كاجوال",female=true,asset="CorruptState_Female_01_Casual"},
            new Choice{id="female_02",label="بنت 02 • رياضي",female=true,asset="CorruptState_Female_02_Tracksuit"},
            new Choice{id="female_03",label="بنت 03 • جينز",female=true,asset="CorruptState_Female_03_Denim"},
            new Choice{id="female_04",label="بنت 04 • زيتوني",female=true,asset="CorruptState_Female_04_Olive"},
            
        };
        Font font; Transform parent; GameObject panel, preview; Camera previewCamera; RenderTexture previewTexture;
        InputField firstName,lastName,nickname; Text status,skinChoiceText,hairChoiceText,eyeChoiceText; int selected,skinIndex,hairIndex,eyeIndex;
        public static void Open()
        {
            if(active!=null){active.gameObject.SetActive(true);return;}
            var root = new GameObject("CharacterCreationCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<ResponsiveCanvas>();
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            var screen = root.AddComponent<CharacterCreationScreen>();
            screen.Begin(root.transform);
        }
        public void Begin(Transform root)
        {
            active=this; parent=root; font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            skinIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_SKIN_TONE",1),0,CharacterAppearance.SkinTones.Length-1); hairIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_HAIR_TONE",0),0,CharacterAppearance.HairTones.Length-1); eyeIndex=Mathf.Clamp(PlayerPrefs.GetInt("CSRP_EYE_TONE",0),0,CharacterAppearance.EyeTones.Length-1); Build(); var saved=PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER","male_01"); var savedIndex=Array.FindIndex(Choices,x=>x.id==saved); Select(savedIndex<0?0:savedIndex);
        }
        void Build()
        {
            panel=Card(parent,new Vector2(.055f,.07f),new Vector2(.945f,.86f));
            Label(panel.transform,"إنشاء الشخصية",new Vector2(.04f,.89f),new Vector2(.96f,.99f),34,Gold,TextAnchor.MiddleCenter);
            Label(panel.transform,"اختر مظهرك ثم اكتب اسم الشخصية ولقبها",new Vector2(.04f,.83f),new Vector2(.96f,.90f),17,Color.white,TextAnchor.MiddleCenter);
            var view=Card(panel.transform,new Vector2(.04f,.18f),new Vector2(.35f,.81f));
            var rawGo=new GameObject("AvatarPreview",typeof(RectTransform),typeof(RawImage)); rawGo.transform.SetParent(view.transform,false);
            var rr=rawGo.GetComponent<RectTransform>(); rr.anchorMin=new Vector2(.04f,.04f);rr.anchorMax=new Vector2(.96f,.96f);rr.offsetMin=rr.offsetMax=Vector2.zero;
            previewTexture=new RenderTexture(420,560,16,RenderTextureFormat.ARGB32);previewTexture.Create();rawGo.GetComponent<RawImage>().texture=previewTexture;
            var cameraGo=new GameObject("AvatarPreviewCamera");previewCamera=cameraGo.AddComponent<Camera>();previewCamera.targetTexture=previewTexture;previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=new Color(.025f,.035f,.05f);previewCamera.fieldOfView=34;previewCamera.nearClipPlane=.05f;previewCamera.farClipPlane=100;previewCamera.cullingMask=1<<30;
            previewCamera.transform.position=new Vector3(0,1.05f,3.2f);previewCamera.transform.LookAt(new Vector3(0,1.05f,0));
            skinChoiceText=MakeAppearanceButton(view.transform,"",new Vector2(.02f,.035f),new Vector2(.34f,.24f),()=>CycleSkin());
            hairChoiceText=MakeAppearanceButton(view.transform,"",new Vector2(.35f,.035f),new Vector2(.67f,.24f),()=>CycleHair());
            eyeChoiceText=MakeAppearanceButton(view.transform,"",new Vector2(.68f,.035f),new Vector2(.98f,.24f),()=>CycleEyes());
            UpdateAppearance();
            var lightGo=new GameObject("AvatarPreviewLight");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.35f;light.cullingMask=1<<30;lightGo.transform.rotation=Quaternion.Euler(35,-25,0);
            var roster=Card(panel.transform,new Vector2(.38f,.43f),new Vector2(.96f,.81f));
            Label(roster.transform,"اختر من 4 شباب و4 بنات — اضغط على الاسم لمعاينة الشخصية الحقيقية",new Vector2(.03f,.84f),new Vector2(.97f,.98f),18,Gold,TextAnchor.MiddleCenter);
            for(int i=0;i<Choices.Length;i++){int index=i;int col=i%4,row=i/4;float x=.025f+col*.245f;float y=row==0?.49f:.08f;
                MakeButton(roster.transform,Choices[i].label,new Vector2(x,y),new Vector2(x+.22f,y+.34f),15,()=>Select(index));}
            var form=Card(panel.transform,new Vector2(.38f,.18f),new Vector2(.96f,.39f));
            firstName=MakeInput(form.transform,"الاسم الأول",new Vector2(.68f,.52f),new Vector2(.96f,.94f));
            lastName=MakeInput(form.transform,"اسم العائلة",new Vector2(.35f,.52f),new Vector2(.65f,.94f));
            nickname=MakeInput(form.transform,"اللقب (اختياري: 2-5 أحرف/أرقام إنجليزية)",new Vector2(.04f,.52f),new Vector2(.32f,.94f));
            firstName.text=PlayerPrefs.GetString("CSRP_CHARACTER_FIRST_NAME","");lastName.text=PlayerPrefs.GetString("CSRP_CHARACTER_LAST_NAME","");nickname.text=PlayerPrefs.GetString("CSRP_CHARACTER_NICKNAME","");
            status=Label(form.transform,"",new Vector2(.04f,.04f),new Vector2(.96f,.48f),15,new Color(.82f,.84f,.88f),TextAnchor.MiddleCenter);
            MakeButton(panel.transform,"رجوع",new Vector2(.04f,.055f),new Vector2(.23f,.145f),18,()=>{DestroyPreview();SceneManager.LoadScene("LobbyScene");});
            MakeButton(panel.transform,"إنشاء الشخصية والمتابعة",new Vector2(.69f,.055f),new Vector2(.96f,.145f),19,Save);
            Label(panel.transform,"Realistic rigged humans: Ara 3D Gen • MakeHuman CC0",new Vector2(.25f,.005f),new Vector2(.75f,.04f),10,new Color(.62f,.66f,.72f),TextAnchor.MiddleCenter);
        }
        void Select(int index)
        {
            selected=Mathf.Clamp(index,0,Choices.Length-1);if(preview!=null)Destroy(preview);
            var choice=Choices[selected];var prefab=Resources.Load<GameObject>("Generated3D/"+choice.asset);
            if(prefab==null){SetStatus(choice.female?"نموذج الشخصية النسائية لم يُستورد بعد.":"نموذج الشخصية الرجالية غير متوفر.");return;}
            preview=Instantiate(prefab);preview.name="Selected_"+choice.id;preview.transform.position=Vector3.zero;preview.transform.rotation=Quaternion.identity;SetLayerRecursively(preview,30);CharacterAppearance.Apply(preview,CharacterAppearance.SkinTones[skinIndex],CharacterAppearance.HairTones[hairIndex],CharacterAppearance.EyeTones[eyeIndex]);
            var renderers=preview.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0){SetStatus("النموذج لا يحتوي على مجسم قابل للعرض.");return;}
            Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
            preview.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            float d=Mathf.Max(2.8f,b.size.y*2.35f);previewCamera.transform.position=new Vector3(0,b.size.y*.55f,d);previewCamera.transform.LookAt(new Vector3(0,b.size.y*.52f,0));
            SetStatus("تم اختيار "+choice.label);
        }
        void Save()
        {
            string first=(firstName.text??"").Trim(),last=(lastName.text??"").Trim(),nick=(nickname.text??"").Trim();
            if(first.Length<2||last.Length<2){SetStatus("اكتب الاسم الأول واسم العائلة (حرفان على الأقل).");return;}
            if(nick.Length>0&&(nick.Length<2||nick.Length>5||!System.Text.RegularExpressions.Regex.IsMatch(nick,"^[A-Za-z0-9]{2,5}$"))){SetStatus("اللقب الاختياري يجب أن يكون من 2 إلى 5 أحرف أو أرقام إنجليزية.");return;}
            nick=nick.ToUpperInvariant();
            SaveAppearance();
            PlayerPrefs.SetString("CSRP_CHARACTER_FIRST_NAME",first);
            PlayerPrefs.SetString("CSRP_CHARACTER_LAST_NAME",last);
            PlayerPrefs.SetString("CSRP_CHARACTER_NICKNAME",nick);
            PlayerPrefs.SetString("CSRP_CHARACTER_NAME",first+" "+last);
            PlayerPrefs.SetString("CSRP_SELECTED_CHARACTER",Choices[selected].id);
            PlayerPrefs.SetInt("CSRP_POST_LOGIN_SETUP_DONE",1);
            PlayerPrefs.Save();
            SetStatus("تم حفظ الشخصية على الجهاز. جارٍ فتح الردهة...");
            DestroyPreview();SceneManager.LoadScene("LobbyScene");
        }
        void CycleSkin(){skinIndex=(skinIndex+1)%CharacterAppearance.SkinTones.Length;UpdateAppearance();}
        void CycleHair(){hairIndex=(hairIndex+1)%CharacterAppearance.HairTones.Length;UpdateAppearance();}
        void CycleEyes(){eyeIndex=(eyeIndex+1)%CharacterAppearance.EyeTones.Length;UpdateAppearance();}
        void UpdateAppearance(){
            if(skinChoiceText!=null)skinChoiceText.text=ArabicFixer.Fix("البشرة: "+CharacterAppearance.SkinNames[skinIndex]);
            if(hairChoiceText!=null)hairChoiceText.text=ArabicFixer.Fix("الشعر: "+CharacterAppearance.HairNames[hairIndex]);
            if(eyeChoiceText!=null)eyeChoiceText.text=ArabicFixer.Fix("العيون: "+CharacterAppearance.EyeNames[eyeIndex]);
            SaveAppearance();
            if(preview!=null)CharacterAppearance.Apply(preview,CharacterAppearance.SkinTones[skinIndex],CharacterAppearance.HairTones[hairIndex],CharacterAppearance.EyeTones[eyeIndex]);
        }
        void SaveAppearance(){
            PlayerPrefs.SetInt("CSRP_SKIN_TONE",skinIndex);PlayerPrefs.SetInt("CSRP_HAIR_TONE",hairIndex);PlayerPrefs.SetInt("CSRP_EYE_TONE",eyeIndex);
            PlayerPrefs.SetString("CSRP_SKIN_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.SkinTones[skinIndex]));
            PlayerPrefs.SetString("CSRP_HAIR_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.HairTones[hairIndex]));
            PlayerPrefs.SetString("CSRP_EYE_COLOR",ColorUtility.ToHtmlStringRGB(CharacterAppearance.EyeTones[eyeIndex]));
            PlayerPrefs.Save();
        }
        Text MakeAppearanceButton(Transform p,string v,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action){
            var g=new GameObject("AppearanceChoice",typeof(RectTransform),typeof(Image),typeof(Button));g.transform.SetParent(p,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;
            var im=g.GetComponent<Image>();im.color=new Color(.13f,.16f,.21f,1);var b=g.GetComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);
            return Label(g.transform,v,new Vector2(.01f,.01f),new Vector2(.99f,.99f),10,Gold,TextAnchor.MiddleCenter);
        }
        void Update()
        {
            if(preview==null)return;
            if(Input.GetMouseButtonDown(0)){rotating=true;lastPointerX=Input.mousePosition.x;}
            if(Input.GetMouseButtonUp(0))rotating=false;
            if(rotating&&Input.GetMouseButton(0)){float x=Input.mousePosition.x;preview.transform.Rotate(0,(x-lastPointerX)*.35f,0,Space.World);lastPointerX=x;}
            if(Input.touchCount>0){var t=Input.GetTouch(0);if(t.phase==TouchPhase.Moved)preview.transform.Rotate(0,t.deltaPosition.x*.35f,0,Space.World);}
        }
        static void SetLayerRecursively(GameObject go,int layer){go.layer=layer;foreach(Transform child in go.transform)SetLayerRecursively(child.gameObject,layer);}
        void OnDestroy(){if(active==this)active=null;}
        void SetStatus(string value){if(status!=null)status.text=ArabicFixer.Fix(value);Debug.Log("[CharacterCreation] "+value);}
        void DestroyPreview(){if(previewCamera!=null)Destroy(previewCamera.gameObject);if(preview!=null)Destroy(preview);if(previewTexture!=null){previewTexture.Release();Destroy(previewTexture);}}
        GameObject Card(Transform p,Vector2 min,Vector2 max){var g=new GameObject("CharacterCard",typeof(RectTransform),typeof(Image));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;g.GetComponent<Image>().color=new Color(.025f,.035f,.052f,.97f);return g;}
        Text Label(Transform p,string v,Vector2 min,Vector2 max,int size,Color color,TextAnchor a){var g=new GameObject("Label",typeof(RectTransform),typeof(Text));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=new Vector2(5,3);r.offsetMax=new Vector2(-5,-3);var t=g.GetComponent<Text>();t.font=font;t.text=ArabicFixer.Fix(v);t.fontSize=size;t.color=color;t.alignment=a;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=false;t.raycastTarget=false;return t;}
        void MakeButton(Transform p,string v,Vector2 min,Vector2 max,int size,UnityEngine.Events.UnityAction action){var g=new GameObject("Choice_"+v,typeof(RectTransform),typeof(Image),typeof(Button));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var im=g.GetComponent<Image>();im.color=new Color(.13f,.16f,.21f,1);var b=g.GetComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);Label(g.transform,v,new Vector2(.02f,.02f),new Vector2(.98f,.98f),size,Color.white,TextAnchor.MiddleCenter);}
        InputField MakeInput(Transform p,string hint,Vector2 min,Vector2 max){var g=new GameObject("Input_"+hint,typeof(RectTransform),typeof(Image),typeof(InputField));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var im=g.GetComponent<Image>();im.color=new Color(.07f,.085f,.11f,1);var input=g.GetComponent<InputField>();input.targetGraphic=im;input.characterLimit=32;input.lineType=InputField.LineType.SingleLine;var text=Label(g.transform,"",new Vector2(.04f,.04f),new Vector2(.96f,.96f),17,Color.white,TextAnchor.MiddleRight);input.textComponent=text;var placeholder=Label(g.transform,hint,new Vector2(.04f,.04f),new Vector2(.96f,.96f),15,new Color(.65f,.68f,.73f),TextAnchor.MiddleRight);input.placeholder=placeholder;return input;}
        static Color Gold=>new Color(1f,.72f,.20f,1f);
    }
}