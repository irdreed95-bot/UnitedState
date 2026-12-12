using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.UI;
using CorruptStateRP.UI;

namespace CorruptStateRP.Character
{
    public sealed class CharacterCreatorScreen : MonoBehaviour
    {
        [Serializable] public sealed class Profile
        {
            public string displayName="New Citizen";
            public int skin, hair, eyes, outfit, gender;
            public float rotation;
        }

        static CharacterCreatorScreen active;
        static readonly Color[] Skin = { new Color(.96f,.76f,.62f),new Color(.78f,.53f,.38f),new Color(.53f,.34f,.24f),new Color(.29f,.19f,.15f),new Color(.99f,.85f,.72f),new Color(.66f,.43f,.30f) };
        static readonly Color[] Hair = { new Color(.08f,.055f,.04f),new Color(.25f,.12f,.06f),new Color(.48f,.27f,.12f),new Color(.78f,.62f,.32f),new Color(.35f,.35f,.38f),new Color(.12f,.12f,.16f) };
        static readonly Color[] Eyes = { new Color(.18f,.10f,.055f),new Color(.12f,.34f,.20f),new Color(.22f,.48f,.68f),new Color(.40f,.25f,.13f),new Color(.22f,.22f,.24f) };
        static readonly Color[][] Outfits = {
            new[]{new Color(.10f,.13f,.18f),new Color(.08f,.10f,.14f),new Color(.12f,.12f,.13f)},
            new[]{new Color(.48f,.08f,.07f),new Color(.10f,.13f,.20f),new Color(.08f,.08f,.09f)},
            new[]{new Color(.12f,.25f,.19f),new Color(.22f,.24f,.27f),new Color(.10f,.10f,.11f)},
            new[]{new Color(.72f,.69f,.60f),new Color(.18f,.20f,.23f),new Color(.16f,.15f,.14f)},
            new[]{new Color(.08f,.12f,.28f),new Color(.07f,.08f,.12f),new Color(.12f,.12f,.13f)}
        };

        Profile profile=new Profile();
        readonly List<Renderer> renderers=new List<Renderer>();
        Transform modelRoot;
        Camera previewCamera;
        RenderTexture previewTexture;
        RectTransform panel;
        Text status, sectionTitle;
        InputField nameInput;
        int section;
        bool modelLoaded, dragging;
        float lastX;

        public static void Open()
        {
            if(active!=null){active.gameObject.SetActive(true);return;}
            new GameObject("CharacterCreatorScreen").AddComponent<CharacterCreatorScreen>();
        }

        async void Start()
        {
            active=this;
            DontDestroyOnLoad(gameObject);
            LoadProfile();
            BuildUI();
            await LoadAvatar();
            ApplyAppearance();
        }

        void OnDestroy()
        {
            if(active==this)active=null;
            if(previewTexture!=null){previewTexture.Release();Destroy(previewTexture);}
        }

        void LoadProfile()
        {
            try{
                var p=Path.Combine(Application.persistentDataPath,"character-profile.json");
                if(File.Exists(p))profile=JsonUtility.FromJson<Profile>(File.ReadAllText(p))??new Profile();
            }catch(Exception e){Debug.LogWarning("Character profile: "+e.Message);}
        }

        void SaveProfile()
        {
            profile.displayName=nameInput!=null?nameInput.text.Trim():profile.displayName;
            if(string.IsNullOrWhiteSpace(profile.displayName)){SetStatus("اكتب اسم الشخصية أولاً.");return;}
            try{
                File.WriteAllText(Path.Combine(Application.persistentDataPath,"character-profile.json"),JsonUtility.ToJson(profile,true));
                PlayerPrefs.SetString("CSRP_CHARACTER_NAME",profile.displayName);
                PlayerPrefs.Save();
                SetStatus("تم حفظ الشخصية محلياً على هذا الجهاز.");
            }catch(Exception e){SetStatus("تعذر الحفظ: "+e.Message);}
        }

        async Task LoadAvatar()
        {
            string path=Path.Combine(Application.streamingAssetsPath,"External/character/citizen.glb");
            try{
                var importer=new GltfImport();
                string modelUri=path.Contains("://")?path:new Uri(path).AbsoluteUri;
                if(!await importer.Load(modelUri)){SetStatus("فشل تحميل موديل المواطن.");return;}
                var root=new GameObject("CitizenPreviewModel");
                root.transform.SetParent(modelRoot,false);
                if(!await importer.InstantiateMainSceneAsync(root.transform)){SetStatus("تعذر إنشاء معاينة الموديل.");return;}
                SetLayerRecursively(root,31);
                renderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
                FitModel(root);
                modelLoaded=true;
                SetStatus("تم تحميل الشخصية ثلاثية الأبعاد.");
            }catch(Exception e){Debug.LogException(e);SetStatus("خطأ تحميل الشخصية: "+e.Message);}
        }

        void FitModel(GameObject root)
        {
            Bounds b=new Bounds(root.transform.position,Vector3.zero);
            bool has=false;
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
                if(!has){b=r.bounds;has=true;}else b.Encapsulate(r.bounds);
            }
            if(!has)return;
            float scale=1.75f/Mathf.Max(.01f,b.size.y);
            root.transform.localScale=Vector3.one*scale;
            root.transform.localPosition=new Vector3(-b.center.x*scale,-b.center.y*scale,3.2f);
        }

        void BuildUI()
        {
            var cg=new GameObject("CharacterCreatorCanvas");
            cg.transform.SetParent(transform,false);
            var canvas=cg.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=cg.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            cg.AddComponent<GraphicRaycaster>();cg.AddComponent<ResponsiveCanvas>();
            var bg=Panel(canvas.transform,new Color(.018f,.023f,.032f,1));Anchor(bg,.02f,.03f,.98f,.97f);
            Label(bg,"إنشاء الشخصية",30,TextAnchor.UpperRight,new Vector2(-25,-18),new Vector2(500,60),new Color(1,.75f,.35f));
            var preview=Panel(bg,new Color(.055f,.065f,.082f,1));Anchor(preview,.025f,.09f,.565f,.88f);
            previewCamera=new GameObject("CharacterPreviewCamera").AddComponent<Camera>();
            previewCamera.transform.SetParent(transform,false);previewCamera.transform.position=new Vector3(0,1,0);previewCamera.transform.rotation=Quaternion.identity;previewCamera.cullingMask=1<<31;
            previewCamera.fieldOfView=32;previewCamera.clearFlags=CameraClearFlags.SolidColor;
            previewCamera.backgroundColor=new Color(.045f,.055f,.072f,1);
            previewTexture=new RenderTexture(1024,1024,24,RenderTextureFormat.ARGB32);
            previewCamera.targetTexture=previewTexture;
            var light=new GameObject("CharacterPreviewLight").AddComponent<Light>();
            light.type=LightType.Directional;light.intensity=1.25f;light.cullingMask=1<<31;light.transform.SetParent(transform,false);light.transform.rotation=Quaternion.Euler(35,-25,0);
            modelRoot=new GameObject("PreviewModelRoot").transform;modelRoot.SetParent(previewCamera.transform,false);
            var raw=new GameObject("CharacterPreview").AddComponent<RawImage>();raw.transform.SetParent(preview,false);raw.texture=previewTexture;
            var rr=raw.rectTransform;rr.anchorMin=Vector2.zero;rr.anchorMax=Vector2.one;rr.offsetMin=rr.offsetMax=Vector2.zero;
            Label(preview,"اسحب على الشخصية لتدويرها",17,TextAnchor.LowerCenter,new Vector2(0,22),new Vector2(600,40),new Color(.8f,.82f,.86f));
            status=Label(bg,"جارٍ تحميل الشخصية ثلاثية الأبعاد...",17,TextAnchor.MiddleCenter,new Vector2(0,24),new Vector2(900,42),new Color(.9f,.78f,.48f));
            panel=Panel(bg,new Color(.035f,.043f,.055f,1));Anchor(panel,.59f,.09f,.975f,.88f);
            sectionTitle=Label(panel,"لون البشرة والشعر والعيون",26,TextAnchor.UpperRight,new Vector2(-20,-18),new Vector2(600,54));
            string[] tabs={"المظهر","الملابس","الهوية"};
            for(int i=0;i<3;i++){int n=i;Button(panel,tabs[i],()=>ShowSection(n),new Vector2(.035f+i*.32f,.84f),new Vector2(.31f+i*.32f,.94f));}
            nameInput=Field(panel,profile.displayName,new Vector2(.06f,.73f),new Vector2(.94f,.81f));nameInput.gameObject.SetActive(false);
            Button(bg,"حفظ الشخصية",SaveProfile,new Vector2(.61f,.025f),new Vector2(.80f,.085f));
            Button(bg,"رجوع",()=>Destroy(gameObject),new Vector2(.82f,.025f),new Vector2(.97f,.085f));
            ShowSection(0);
        }

        void ShowSection(int value)
        {
            section=value;
            foreach(Transform c in panel)if(c.name.StartsWith("Option_"))Destroy(c.gameObject);
            sectionTitle.text=section==0?"لون البشرة والشعر والعيون":section==1?"اختيار ستايل الملابس":"بيانات الشخصية";
            nameInput.gameObject.SetActive(section==2);
            if(section==0){
                Palette("لون البشرة",Skin,profile.skin,.65f,i=>{profile.skin=i;ApplyAppearance();});
                Palette("لون الشعر",Hair,profile.hair,.40f,i=>{profile.hair=i;ApplyAppearance();});
                Palette("لون العيون",Eyes,profile.eyes,.15f,i=>{profile.eyes=i;ApplyAppearance();});
            }else if(section==1){
                string[] labels={"كاجوال داكن","أحمر حضري","أخضر يومي","ألوان فاتحة","أزرق كلاسيكي"};
                for(int i=0;i<labels.Length;i++){int n=i;Button(panel,labels[i],()=>{profile.outfit=n;ApplyAppearance();SetStatus("تم تطبيق ألوان الزي على أجزاء الملابس التي يعرّفها الموديل.");},new Vector2(.08f,.68f-i*.12f),new Vector2(.92f,.77f-i*.12f),"Option_Outfit_"+i);}
                Label(panel,"تبديل قطع وقصّات الملابس يحتاج موديلات ملابس منفصلة ومتوافقة مع هيكل الشخصية.",15,TextAnchor.MiddleCenter,new Vector2(0,-365),new Vector2(600,90),new Color(.82f,.78f,.70f));
            }else{
                Label(panel,"اسم الشخصية الظاهر داخل اللعبة",18,TextAnchor.MiddleRight,new Vector2(-20,-150),new Vector2(520,46));
                Button(panel,"ذكر",()=>{profile.gender=0;SetStatus("تم حفظ اختيار ذكر. اختلاف المجسم يحتاج موديل ذكر/أنثى منفصل.");},new Vector2(.08f,.42f),new Vector2(.46f,.54f),"Option_Male");
                Button(panel,"أنثى",()=>{profile.gender=1;SetStatus("تم حفظ اختيار أنثى. اختلاف المجسم يحتاج موديل أنثوي منفصل.");},new Vector2(.54f,.42f),new Vector2(.92f,.54f),"Option_Female");
            }
        }

        void Palette(string title,Color[] colors,int selected,float y,Action<int> choose)
        {
            Label(panel,title,18,TextAnchor.MiddleRight,new Vector2(-20,(y-.07f)*900),new Vector2(500,42),Color.white,"Option_Label_"+title);
            for(int i=0;i<colors.Length;i++){
                int n=i;
                var b=Button(panel,(i==selected?"✓ ":"")+(i+1),()=>choose(n),
                    new Vector2(.06f+i*(.88f/colors.Length),y-.19f),
                    new Vector2(.06f+(i+1)*(.88f/colors.Length)-.012f,y-.095f),"Option_Color_"+title+"_"+i);
                b.GetComponent<Image>().color=colors[i];
            }
        }

        void ApplyAppearance()
        {
            if(!modelLoaded)return;
            Color skin=Skin[Mathf.Clamp(profile.skin,0,Skin.Length-1)];
            Color hair=Hair[Mathf.Clamp(profile.hair,0,Hair.Length-1)];
            Color eyes=Eyes[Mathf.Clamp(profile.eyes,0,Eyes.Length-1)];
            Color[] outfit=Outfits[Mathf.Clamp(profile.outfit,0,Outfits.Length-1)];
            foreach(var r in renderers){
                if(r==null)continue;
                string n=r.name.ToLowerInvariant();Color? tint=null;
                if(Has(n,"skin","body","face","head","hand","arm"))tint=skin;
                else if(Has(n,"hair","beard"))tint=hair;
                else if(Has(n,"eye"))tint=eyes;
                else if(Has(n,"shirt","top","jacket","coat","hood","pant","trouser","jean","shoe","boot","cloth","outfit")){
                    int slot=Has(n,"pant","trouser","jean")?1:Has(n,"shoe","boot")?2:0;tint=outfit[slot];
                }
                if(tint.HasValue)foreach(var m in r.materials)if(m!=null){if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",tint.Value);if(m.HasProperty("_Color"))m.SetColor("_Color",tint.Value);}
            }
            modelRoot.localRotation=Quaternion.Euler(0,profile.rotation,0);
        }

        static void SetLayerRecursively(GameObject go,int layer){go.layer=layer;foreach(Transform child in go.transform)SetLayerRecursively(child.gameObject,layer);}
        static bool Has(string s,params string[] parts){foreach(var p in parts)if(s.Contains(p))return true;return false;}
        void Update()
        {
            if(modelRoot==null)return;
            if(Input.GetMouseButtonDown(0)){dragging=true;lastX=Input.mousePosition.x;}
            if(Input.GetMouseButtonUp(0))dragging=false;
            if(dragging&&Input.GetMouseButton(0)){float x=Input.mousePosition.x;profile.rotation+=(x-lastX)*.25f;lastX=x;modelRoot.localRotation=Quaternion.Euler(0,profile.rotation,0);}
            if(Input.touchCount>0){var t=Input.GetTouch(0);if(t.phase==TouchPhase.Began){dragging=true;lastX=t.position.x;}else if(t.phase==TouchPhase.Moved&&dragging){profile.rotation+=t.deltaPosition.x*.25f;modelRoot.localRotation=Quaternion.Euler(0,profile.rotation,0);}else if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)dragging=false;}
        }

        void SetStatus(string s){if(status!=null)status.text=ArabicFixer.Fix(s);}
        RectTransform Panel(Transform p,Color c){var g=new GameObject("Panel");g.transform.SetParent(p,false);var r=g.AddComponent<RectTransform>();g.AddComponent<Image>().color=c;return r;}
        void Anchor(RectTransform r,float a,float b,float c,float d){r.anchorMin=new Vector2(a,b);r.anchorMax=new Vector2(c,d);r.offsetMin=r.offsetMax=Vector2.zero;}
        Text Label(Transform p,string value,int size,TextAnchor align,Vector2 pos,Vector2 dims,Color? color=null,string objectName="Label"){
            var g=new GameObject(objectName);g.transform.SetParent(p,false);var t=g.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=ArabicFixer.Fix(value);t.fontSize=size;t.alignment=align;t.color=color??Color.white;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;var r=t.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=dims;return t;
        }
        Button Button(Transform p,string value,UnityEngine.Events.UnityAction action,Vector2 min,Vector2 max,string objectName="Button"){
            var g=new GameObject(objectName);g.transform.SetParent(p,false);var r=g.AddComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var im=g.AddComponent<Image>();im.color=new Color(.16f,.19f,.24f,1);var b=g.AddComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);Label(g.transform,value,17,TextAnchor.MiddleCenter,Vector2.zero,new Vector2(-12,-8));return b;
        }
        InputField Field(Transform p,string value,Vector2 min,Vector2 max){
            var g=new GameObject("CharacterName");g.transform.SetParent(p,false);var r=g.AddComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;g.AddComponent<Image>().color=new Color(.10f,.12f,.15f,1);var f=g.AddComponent<InputField>();f.textComponent=Label(g.transform,value,20,TextAnchor.MiddleRight,new Vector2(-8,0),new Vector2(-20,-8));return f;
        }
    }
}