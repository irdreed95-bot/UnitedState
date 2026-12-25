using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using CorruptStateRP.Auth;
using CorruptStateRP.UI;

namespace CorruptStateRP.Lobby {
    public sealed class CharacterCreatorScreen : MonoBehaviour {
        enum Section { Clothes, Face, Skin, Characters }
        static readonly string[] CharacterIds = { "male_01", "male_02", "male_03", "male_04", "female_01", "female_02", "female_03", "female_04" };
        static readonly string[] PrefabNames = {
            "CorruptState_Male_01_Street", "CorruptState_Male_02_Olive", "CorruptState_Male_03_WhiteTee", "CorruptState_Male_04_Tracksuit",
            "CorruptState_Female_01_Casual", "CorruptState_Female_02_Tracksuit", "CorruptState_Female_03_Denim", "CorruptState_Female_04_Olive"
        };
        static readonly string[] CharacterLabels = { "شاب 01", "شاب 02", "شاب 03", "شاب 04", "بنت 01", "بنت 02", "بنت 03", "بنت 04" };
        static readonly string[] OutfitLabels = { "ستريت وير", "كاجوال زيتوني", "تيشيرت أبيض", "بدلة رياضية", "كاجوال", "ملابس رياضية", "دينم", "زيتوني" };
        static readonly Color Gold = new Color(1f, .72f, .12f, 1f);
        static readonly Color GoldBright = new Color(1f, .84f, .28f, 1f);
        static readonly Color PanelColor = new Color(.025f, .03f, .045f, .98f);
        const int PreviewLayer = 31;

        Font font;
        Transform host;
        GameObject root, avatarRoot, optionsContent;
        Camera previewCamera;
        RenderTexture previewTexture;
        RawImage previewImage;
        InputField firstName, lastName, suffix;
        Text status, sectionTitle, selectedCharacterLabel;
        Button saveButton;
        Button[] tabButtons = new Button[4];
        Section activeSection = Section.Clothes;
        int modelIndex, skinIndex = 1, hairIndex, eyeIndex;
        AuthClient auth;
        bool saving, draggingPreview;
        Vector2 lastPointer;
        float previewDistance = 4.8f;
        static Sprite roundedFrameSprite, circleFrameSprite, shirtIconSprite;

        public void Open(Transform parent) {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            host = parent;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            auth = FindFirstObjectByType<AuthClient>();
            if (auth == null || !auth.HasSession) { Debug.LogWarning("[CharacterCreator] Authenticated session required."); return; }
            skinIndex = Mathf.Clamp(PlayerPrefs.GetInt("CSRP_SKIN_TONE", 1), 0, CharacterAppearance.SkinTones.Length - 1);
            hairIndex = Mathf.Clamp(PlayerPrefs.GetInt("CSRP_HAIR_TONE", 0), 0, CharacterAppearance.HairTones.Length - 1);
            eyeIndex = Mathf.Clamp(PlayerPrefs.GetInt("CSRP_EYE_TONE", 0), 0, CharacterAppearance.EyeTones.Length - 1);
            int saved = Array.IndexOf(CharacterIds, PlayerPrefs.GetString("CSRP_SELECTED_CHARACTER", "male_01"));
            modelIndex = saved < 0 ? 0 : saved;
            Build();
            LoadPreviewAvatar();
            ShowSection(Section.Clothes);
            StartCoroutine(LoadSavedCharacter());
        }

        void Build() {
            if (FindFirstObjectByType<EventSystem>() == null) {
                var events = new GameObject("CharacterCreatorEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            root = new GameObject("CharacterCreatorOverlay", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(host, false);
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(.004f, .005f, .009f, 1f);

            // Header is laid out against the supplied 1536x864 reference artwork.
            GoldFrame(root.transform, .012f, .905f, .34f, .988f, new Color(.008f,.009f,.012f,.98f), 1.2f);
            Label(root.transform, "♛", 52, A(.012f, 8, .07f, 78), B(.012f, 8, .07f, 78), TextAnchor.MiddleCenter, Gold);
            Label(root.transform, "CORRUPT STATE RP", 27, A(78, 15, 440, 55), B(78, 15, 440, 55), TextAnchor.MiddleLeft, Color.white);
            Label(root.transform, "REAL LIFE  •  OPEN WORLD  •  ROLEPLAY", 11, A(80, 55, 445, 82), B(80, 55, 445, 82), TextAnchor.MiddleLeft, new Color(.82f,.82f,.82f));
            GoldFrame(root.transform, .355f, .905f, .655f, .988f, new Color(.012f,.01f,.008f,.98f), 1.1f);
            Label(root.transform, "⚙", 42, A(580, 18, 655, 78), B(580, 18, 655, 78), TextAnchor.MiddleCenter, new Color(.86f,.86f,.86f));
            Label(root.transform, "إنشاء الشخصية", 38, A(655, 14, 1010, 78), B(655, 14, 1010, 78), TextAnchor.MiddleCenter, GoldBright);
            GoldFrame(root.transform, .795f, .918f, .985f, .982f, new Color(.012f,.013f,.016f,.98f), .8f);
            Label(root.transform, "♟  اللاعبون المتصلون", 17, A(1225, 20, 1500, 68), B(1225, 20, 1500, 68), TextAnchor.MiddleCenter, Color.white);
            Ellipse(root.transform, 1480, 28, 1496, 44, new Color(.12f,.9f,.20f,1f));

            Label(root.transform, "قم بتخصيص شخصيتك كما تريد", 21, A(560, 91, 1000, 132), B(560, 91, 1000, 132), TextAnchor.MiddleCenter, Color.white);

            // Large gold outer frame and dark inset.
            GoldFrame(root.transform, .012f, .105f, .988f, .875f, new Color(.008f,.009f,.012f,.99f), 1.5f);

            // Character display, crown watermark and illuminated circular pedestal.
            Label(root.transform, "♛", 170, A(48, 230, 285, 470), B(48, 230, 285, 470), TextAnchor.MiddleCenter, new Color(.20f,.16f,.075f,.30f));
            Ellipse(root.transform, 62, 574, 568, 688, new Color(1f,.67f,.05f,.10f));
            Ellipse(root.transform, 72, 580, 558, 680, new Color(1f,.70f,.08f,.92f));
            Ellipse(root.transform, 88, 587, 542, 673, new Color(.018f,.019f,.022f,1f));
            Ellipse(root.transform, 112, 592, 518, 665, new Color(.035f,.036f,.04f,1f));
            previewImage = MakeRawImage(root.transform, A(64, 100, 575, 655), B(64, 100, 575, 655));
            CreatePreview();
            selectedCharacterLabel = Label(root.transform, "", 15, A(72, 492, 565, 540), B(72, 492, 565, 540), TextAnchor.MiddleCenter, GoldBright);

            // Two independent name fields. They remain visible for every category.
            GoldFrame(root.transform, .382f, .702f, .682f, .824f, new Color(.012f,.013f,.017f,1f), 1.0f);
            GoldFrame(root.transform, .695f, .702f, .972f, .824f, new Color(.012f,.013f,.017f,1f), 1.0f);
            Label(root.transform, "★  اللقب", 25, A(600, 155, 1040, 204), B(600, 155, 1040, 204), TextAnchor.MiddleCenter, GoldBright);
            Label(root.transform, "♟  الاسم", 25, A(1070, 155, 1485, 204), B(1070, 155, 1485, 204), TextAnchor.MiddleCenter, GoldBright);
            lastName = MakeInput(root.transform, "أدخل لقبك هنا...", A(606, 207, 1035, 252), B(606, 207, 1035, 252));
            firstName = MakeInput(root.transform, "أدخل اسم شخصيتك هنا...", A(1072, 207, 1485, 252), B(1072, 207, 1485, 252));
            firstName.text = PlayerPrefs.GetString("CSRP_CHARACTER_FIRST_NAME", "");
            lastName.text = PlayerPrefs.GetString("CSRP_CHARACTER_LAST_NAME", "");

            // Shared category heading with gold rules on both sides.
            GoldRule(root.transform, 600, 300, 842, 302);
            GoldRule(root.transform, 1262, 300, 1490, 302);
            GoldFrame(root.transform, .548f, .615f, .823f, .685f, new Color(.014f,.012f,.008f,1f), 1.2f);
            sectionTitle = Label(root.transform, "♜  اختر ملابس شخصيتك", 28, A(850, 276, 1260, 332), B(850, 276, 1260, 332), TextAnchor.MiddleCenter, GoldBright);

            // This is the one shared viewport. Each tab replaces only its contents.
            var optionsCard = Card(root.transform, A(590, 340, 1495, 625), B(590, 340, 1495, 625), new Color(.006f,.007f,.01f,.20f));
            optionsContent = new GameObject("OptionsContent", typeof(RectTransform));
            optionsContent.transform.SetParent(optionsCard.transform, false);
            var oc = optionsContent.GetComponent<RectTransform>();
            oc.anchorMin = Vector2.zero; oc.anchorMax = Vector2.one;
            oc.offsetMin = new Vector2(8,8); oc.offsetMax = new Vector2(-8,-8);

            // Four fixed category controls across the lower-left edge, matching the reference.
            string[] tabs = { "♧\nالملابس", "♙\nالوجه", "◉\nألوان الشخصية", "♟  الشخصيات" };
            float[,] tabRects = { {55,638,280,730}, {294,638,508,730}, {522,638,740,730}, {752,638,1008,730} };
            for (int i=0;i<4;i++) {
                int index=i;
                tabButtons[i]=MakeButton(root.transform,tabs[i],A(tabRects[i,0],tabRects[i,1],tabRects[i,2],tabRects[i,3]),B(tabRects[i,0],tabRects[i,1],tabRects[i,2],tabRects[i,3]),()=>ShowSection((Section)index),false);
                tabButtons[i].GetComponent<Image>().color=GoldBright;
                var label=tabButtons[i].GetComponentInChildren<Text>();
                if(label!=null) label.fontSize = i==3 ? 24 : 21;
            }

            // Footer controls use the same high-contrast gold treatment.
            var backButton=MakeButton(root.transform, "⟲   رجوع", A(28, 768, 410, 842), B(28, 768, 410, 842), Back, false);
            backButton.GetComponent<Image>().color=GoldBright;
            saveButton = MakeButton(root.transform, "إنشاء الشخصية   ✓", A(1090, 768, 1510, 842), B(1090, 768, 1510, 842), Save, true);
            status = Label(root.transform, "اختر مظهرك واكتب الاسم واللقب", 15, A(470, 780, 1060, 830), B(470, 780, 1060, 830), TextAnchor.MiddleCenter, Color.white);
        }

        void CreatePreview() {
            int size = Mathf.Clamp(AdaptiveGraphicsController.PreviewResolution, 512, 1024);
            previewTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            previewTexture.name = "CharacterCreatorPreview";
            previewTexture.Create();
            previewImage.texture = previewTexture;
            var cameraObject = new GameObject("CharacterPreviewCamera");
            cameraObject.transform.SetParent(root.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.targetTexture = previewTexture;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.018f, .022f, .032f, 0f);
            previewCamera.fieldOfView = 30f;
            previewCamera.nearClipPlane = .05f;
            previewCamera.farClipPlane = 100f;
            previewCamera.cullingMask = 1 << PreviewLayer;
            var lightObject = new GameObject("CharacterPreviewKeyLight");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.position = new Vector3(-2f, 4f, 3f);
            lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.35f; light.cullingMask = 1 << PreviewLayer;
        }

        void LoadPreviewAvatar() {
            if (avatarRoot != null) Destroy(avatarRoot);
            var prefab = Resources.Load<GameObject>("Generated3D/" + PrefabNames[modelIndex]);
            if (prefab == null) { SetStatus("نموذج الشخصية غير موجود: " + CharacterLabels[modelIndex]); return; }
            avatarRoot = Instantiate(prefab);
            avatarRoot.name = "CharacterPreview_" + CharacterIds[modelIndex];
            SetLayerRecursively(avatarRoot.transform, PreviewLayer);
            var renderers = avatarRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { SetStatus("الشخصية لا تحتوي على مجسم مرئي."); Destroy(avatarRoot); avatarRoot = null; return; }
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < .1f) { SetStatus("قياس نموذج الشخصية غير صالح."); Destroy(avatarRoot); avatarRoot = null; return; }
            avatarRoot.transform.localScale *= 1.72f / bounds.size.y;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            avatarRoot.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            ApplyAppearance();
            previewDistance = 4.8f;
            previewCamera.transform.position = new Vector3(0f, 1.2f, previewDistance);
            previewCamera.transform.LookAt(new Vector3(0f, .88f, 0f));
            if (selectedCharacterLabel != null) selectedCharacterLabel.text = ArabicFixer.Fix(CharacterLabels[modelIndex] + " • " + OutfitLabels[modelIndex]);
        }

        void Update() {
            if (root == null || previewCamera == null || previewImage == null) return;
            Vector2 pointer = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(previewImage.rectTransform, pointer)) { draggingPreview = true; lastPointer = pointer; }
            if (Input.GetMouseButtonUp(0)) draggingPreview = false;
            if (draggingPreview && Input.GetMouseButton(0) && avatarRoot != null) {
                float delta = pointer.x - lastPointer.x;
                avatarRoot.transform.Rotate(Vector3.up, -delta * .35f, Space.World);
                lastPointer = pointer;
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(previewImage.rectTransform, pointer)) {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > .01f) SetPreviewDistance(previewDistance - wheel * .35f);
            }
            // Android pinch-to-zoom and one-finger drag.
            if (Input.touchCount == 1) {
                Touch touch = Input.GetTouch(0);
                if (RectTransformUtility.RectangleContainsScreenPoint(previewImage.rectTransform, touch.position)) {
                    if (touch.phase == TouchPhase.Began) { draggingPreview = true; lastPointer = touch.position; }
                    else if (touch.phase == TouchPhase.Moved && draggingPreview && avatarRoot != null) {
                        avatarRoot.transform.Rotate(Vector3.up, -touch.deltaPosition.x * .35f, Space.World);
                        lastPointer = touch.position;
                    } else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) draggingPreview = false;
                }
            } else if (Input.touchCount == 2) {
                draggingPreview = false;
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                float previous = (a.position - a.deltaPosition - (b.position - b.deltaPosition)).magnitude;
                float current = (a.position - b.position).magnitude;
                if (previous > .1f) SetPreviewDistance(previewDistance + (previous - current) * .008f);
            }
        }

        void SetPreviewDistance(float value) {
            previewDistance = Mathf.Clamp(value, 3.4f, 6.8f);
            previewCamera.transform.position = new Vector3(0f, 1.2f, previewDistance);
            previewCamera.transform.LookAt(new Vector3(0f, .88f, 0f));
        }

        void ShowSection(Section section) {
            activeSection = section;
            if (optionsContent == null) return;
            for (int i = optionsContent.transform.childCount - 1; i >= 0; i--) Destroy(optionsContent.transform.GetChild(i).gameObject);
            if (sectionTitle != null) sectionTitle.text = ArabicFixer.Fix(section switch {
                Section.Clothes => "اختر ملابس شخصيتك",
                Section.Face => "خيارات العيون المتوفرة",
                Section.Skin => "اختر لون بشرة الشخصية",
                _ => "اختر الشخصية"
            });
            for (int i = 0; i < tabButtons.Length; i++) {
                if (tabButtons[i] == null) continue;
                var image = tabButtons[i].GetComponent<Image>();
                bool active = i == (int)section;
                image.color = active ? Gold : new Color(.055f, .065f, .085f, 1f);
                var label = tabButtons[i].GetComponentInChildren<Text>();
                if (label != null) label.color = active ? new Color(.04f, .035f, .02f) : Color.white;
            }
            switch (section) {
                case Section.Characters: BuildCharacterChoices(); break;
                case Section.Skin: BuildColorChoices(CharacterAppearance.SkinNames, CharacterAppearance.SkinTones, skinIndex, SelectSkin); break;
                case Section.Face:
                    BuildColorChoices(CharacterAppearance.EyeNames, CharacterAppearance.EyeTones, eyeIndex, SelectEyes);
                    Label(optionsContent.transform, "تغيير شكل العين نفسه يحتاج موديلات تدعم خيارات الوجه؛ المتاح حالياً هو لون العين.", 12, new Vector2(.02f, .01f), new Vector2(.98f, .19f), TextAnchor.MiddleCenter, new Color(.76f, .78f, .82f));
                    break;
                case Section.Clothes: BuildClothesChoices(); break;
            }
        }

        void BuildCharacterChoices() {
            Label(optionsContent.transform, "الشباب", 15, new Vector2(.02f, .82f), new Vector2(.98f, .99f), TextAnchor.MiddleRight, Gold);
            for (int i = 0; i < 4; i++) {
                int index = i;
                float x = .02f + i * .245f;
                MakeOptionCard(optionsContent.transform, CharacterLabels[i], OutfitLabels[i], x, .48f, .225f, .32f, index == modelIndex, () => SelectModel(index));
            }
            Label(optionsContent.transform, "البنات", 15, new Vector2(.02f, .27f), new Vector2(.98f, .44f), TextAnchor.MiddleRight, Gold);
            for (int i = 4; i < 8; i++) {
                int index = i;
                float x = .02f + (i - 4) * .245f;
                MakeOptionCard(optionsContent.transform, CharacterLabels[i], OutfitLabels[i], x, .02f, .225f, .25f, index == modelIndex, () => SelectModel(index));
            }
        }

        void BuildClothesChoices() {
            // Six real, selectable appearance presets. Each card loads an imported,
            // skinned 3D character prefab already included in the Android build.
            string[] titles = { "ستريت وير", "كاجوال زيتوني", "تيشيرت أبيض", "بدلة رياضية", "كاجوال نسائي", "ملابس رياضية" };
            string[] details = { "أسود", "زيتوني", "أبيض", "رياضي", "يومي", "رياضي" };
            int[] models = { 0, 1, 2, 3, 4, 5 };
            for (int i = 0; i < models.Length; i++) {
                int model = models[i];
                int col = i % 3;
                int row = i / 3;
                float x = .015f + col * .326f;
                float y = row == 0 ? .515f : .035f;
                var button = MakeButton(optionsContent.transform,
                    titles[i] + "\n" + details[i],
                    new Vector2(x, y), new Vector2(x + .315f, y + .445f),
                    () => { SelectModel(model); ShowSection(Section.Clothes); },
                    modelIndex == model);
                button.GetComponent<Image>().color = modelIndex == model
                    ? new Color(.25f, .17f, .025f, 1f)
                    : new Color(.018f, .021f, .028f, 1f);
                var border = button.GetComponent<Outline>();
                if (border == null) border = button.gameObject.AddComponent<Outline>();
                border.effectColor = modelIndex == model ? GoldBright : new Color(.34f, .36f, .40f, 1f);
                border.effectDistance = modelIndex == model ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
                var label = button.GetComponentInChildren<Text>();
                if (label != null) {
                    label.text = ArabicFixer.Fix(titles[i] + "\n" + details[i]);
                    label.fontSize = 15;
                    label.color = modelIndex == model ? GoldBright : Color.white;
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = new Vector2(.04f, .04f);
                    labelRect.anchorMax = new Vector2(.96f, .38f);
                    labelRect.offsetMin = new Vector2(3, 2);
                    labelRect.offsetMax = new Vector2(-3, -2);
                }
                var shirtObject = new GameObject("OutfitThumbnail", typeof(RectTransform), typeof(Image));
                shirtObject.transform.SetParent(button.transform, false);
                var shirtRect = shirtObject.GetComponent<RectTransform>();
                shirtRect.anchorMin = new Vector2(.28f, .39f);
                shirtRect.anchorMax = new Vector2(.72f, .94f);
                shirtRect.offsetMin = shirtRect.offsetMax = Vector2.zero;
                var shirt = shirtObject.GetComponent<Image>();
                shirt.sprite = GetShirtIcon();
                shirt.preserveAspect = true;
                shirt.color = new Color[] {
                    new Color(.08f,.09f,.11f), new Color(.34f,.29f,.12f),
                    new Color(.82f,.84f,.86f), new Color(.10f,.24f,.48f),
                    new Color(.28f,.36f,.22f), new Color(.10f,.30f,.52f)
                }[i];
                shirt.raycastTarget = false;
                if (modelIndex == model)
                    Label(button.transform, "✓", 22, new Vector2(.78f,.76f), new Vector2(.98f,.98f), TextAnchor.MiddleCenter, Color.black);
            }
        }

        static Sprite GetShirtIcon() {
            if (shirtIconSprite != null) return shirtIconSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "CSRP_Outfit_Shirt_Icon";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Vector2[] polygon = {
                new Vector2(43,112), new Vector2(58,122), new Vector2(70,122),
                new Vector2(85,112), new Vector2(101,105), new Vector2(124,78),
                new Vector2(105,60), new Vector2(91,73), new Vector2(91,8),
                new Vector2(37,8), new Vector2(37,73), new Vector2(23,60),
                new Vector2(4,78), new Vector2(27,105)
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
                bool inside = false;
                for (int a = 0, b = polygon.Length - 1; a < polygon.Length; b = a++) {
                    Vector2 pa = polygon[a], pb = polygon[b];
                    if (((pa.y > y) != (pb.y > y)) &&
                        (x < (pb.x - pa.x) * (y - pa.y) / (pb.y - pa.y + .0001f) + pa.x))
                        inside = !inside;
                }
                pixels[y * size + x] = inside ? new Color32(255,255,255,255) : new Color32(255,255,255,0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shirtIconSprite = Sprite.Create(texture, new Rect(0,0,size,size), new Vector2(.5f,.5f), 100f);
            return shirtIconSprite;
        }

        void MakeOptionCard(Transform parent, string title, string subtitle, float x, float y, float width, float height, bool active, UnityEngine.Events.UnityAction action) {
            var button = MakeButton(parent, title + "\n" + subtitle, new Vector2(x, y), new Vector2(x + width, y + height), action, active);
            button.GetComponentInChildren<Text>().fontSize = 14;
        }

        void BuildColorChoices(string[] names, Color[] colors, int selectedIndex, Action<int> onSelect) {
            int count = names.Length;
            float cell = .90f / count;
            for (int i = 0; i < count; i++) {
                int index = i;
                float x = .05f + i * cell;
                var button = MakeButton(optionsContent.transform, names[i], new Vector2(x, .28f), new Vector2(x + cell - .018f, .72f), () => onSelect(index), i == selectedIndex);
                var image = button.GetComponent<Image>();
                image.color = colors[i];
                var label = button.GetComponentInChildren<Text>();
                label.color = Color.white;
                label.fontSize = 13;
                var outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = i == selectedIndex ? Gold : new Color(.35f, .35f, .38f, 1f);
                outline.effectDistance = new Vector2(3f, -3f);
            }
        }

        void SelectModel(int index) {
            modelIndex = Mathf.Clamp(index, 0, PrefabNames.Length - 1);
            LoadPreviewAvatar();
            ShowSection(activeSection);
        }
        void SelectSkin(int index) { skinIndex = index; ApplyAppearance(); ShowSection(Section.Skin); SaveAppearancePrefs(); }
        void SelectEyes(int index) { eyeIndex = index; ApplyAppearance(); ShowSection(Section.Face); SaveAppearancePrefs(); }
        void ApplyAppearance() {
            if (avatarRoot != null) CharacterAppearance.Apply(avatarRoot, CharacterAppearance.SkinTones[skinIndex], CharacterAppearance.HairTones[hairIndex], CharacterAppearance.EyeTones[eyeIndex]);
        }
        void SaveAppearancePrefs() {
            PlayerPrefs.SetInt("CSRP_SKIN_TONE", skinIndex); PlayerPrefs.SetInt("CSRP_HAIR_TONE", hairIndex); PlayerPrefs.SetInt("CSRP_EYE_TONE", eyeIndex);
            PlayerPrefs.SetString("CSRP_SKIN_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.SkinTones[skinIndex]));
            PlayerPrefs.SetString("CSRP_HAIR_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.HairTones[hairIndex]));
            PlayerPrefs.SetString("CSRP_EYE_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.EyeTones[eyeIndex]));
            PlayerPrefs.Save();
        }

        IEnumerator LoadSavedCharacter() {
            if (auth == null) yield break;
            yield return auth.GetCharacter((profile, error) => {
                if (!string.IsNullOrEmpty(error)) { SetStatus("تعذر تحميل الشخصية المحفوظة: " + error); return; }
                if (profile == null) return;
                int found = Array.IndexOf(CharacterIds, profile.character_id);
                if (found >= 0 && found != modelIndex) { modelIndex = found; LoadPreviewAvatar(); }
                if (firstName != null) firstName.text = profile.first_name ?? "";
                if (lastName != null) lastName.text = profile.last_name ?? "";
                if (suffix != null) suffix.text = profile.name_suffix ?? "";
                SetStatus("تم تحميل بيانات شخصيتك المحفوظة.");
                ShowSection(activeSection);
            });
        }

        void Save() {
            if (saving) return;
            string first = (firstName.text ?? "").Trim();
            string last = (lastName.text ?? "").Trim();
            string extra = (suffix != null ? suffix.text : "").Trim().ToUpperInvariant();
            if (first.Length < 2 || first.Length > 24 || last.Length < 2 || last.Length > 24) { SetStatus("الاسم واللقب: من حرفين إلى 24 حرفاً."); return; }
            if (extra.Length > 5 || (extra.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(extra, "^[A-Z0-9]{2,5}$"))) { SetStatus("الرمز الإضافي اختياري ومن 2 إلى 5 أحرف أو أرقام إنجليزية."); return; }
            if (auth == null || !auth.HasSession) { SetStatus("انتهت جلسة الدخول. سجّل الدخول مجدداً."); return; }
            saving = true; if (saveButton != null) saveButton.interactable = false;
            SetStatus("جارٍ حفظ الشخصية على الخادم...");
            StartCoroutine(auth.SaveCharacter(CharacterIds[modelIndex], first, last, extra, (profile, error) => {
                saving = false; if (saveButton != null) saveButton.interactable = true;
                if (!string.IsNullOrEmpty(error)) { SetStatus("فشل حفظ الشخصية: " + error); return; }
                PlayerPrefs.SetString("CSRP_SELECTED_CHARACTER", CharacterIds[modelIndex]);
                PlayerPrefs.SetString("CSRP_CHARACTER_FIRST_NAME", first);
                PlayerPrefs.SetString("CSRP_CHARACTER_LAST_NAME", last);
                PlayerPrefs.SetString("CSRP_CHARACTER_NICKNAME", extra);
                SaveAppearancePrefs();
                PlayerPrefs.SetInt("CSRP_POST_LOGIN_SETUP_DONE", 1);
                PlayerPrefs.Save();
                SetStatus("تم حفظ الشخصية بنجاح. جارٍ فتح الردهة...");
                Close();
                SceneManager.LoadScene("LobbyScene");
            }));
        }

        void SetStatus(string message) { if (status != null) status.text = ArabicFixer.Fix(message); else Debug.Log("[CharacterCreator] " + message); }
        RawImage MakeRawImage(Transform parent, Vector2 min, Vector2 max) {
            var go=new GameObject("LiveCharacterPreview",typeof(RectTransform),typeof(RawImage));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<RawImage>();image.raycastTarget=true;return image;
        }
        GameObject Card(Transform parent, Vector2 min, Vector2 max, Color color) {
            var go = new GameObject("GoldFrame", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color; return go;
        }
        Text Label(Transform parent, string value, int size, Vector2 min, Vector2 max, TextAnchor alignment, Color color) {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=new Vector2(5,3);rect.offsetMax=new Vector2(-5,-3);
            var text=go.GetComponent<Text>();text.font=font;text.text=ArabicFixer.Fix(value);text.fontSize=size;text.color=color;text.alignment=alignment;
            text.fontStyle=FontStyle.Bold;text.raycastTarget=false;text.supportRichText=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
            return text;
        }
        InputField MakeInput(Transform parent, string placeholderText, Vector2 min, Vector2 max) {
            var go=new GameObject("InputField",typeof(RectTransform),typeof(Image),typeof(InputField));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.sprite=RoundedSprite();image.type=Image.Type.Sliced;image.color=new Color(.055f,.06f,.07f,1f);
            var field=go.GetComponent<InputField>();field.targetGraphic=image;field.characterLimit=24;field.lineType=InputField.LineType.SingleLine;
            var textObject=new GameObject("Text",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(go.transform,false);
            var tr=textObject.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(12,3);tr.offsetMax=new Vector2(-12,-3);
            var text=textObject.GetComponent<Text>();text.font=font;text.fontSize=19;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;text.supportRichText=false;text.raycastTarget=false;field.textComponent=text;
            var placeholderObject=new GameObject("Placeholder",typeof(RectTransform),typeof(Text));placeholderObject.transform.SetParent(go.transform,false);
            var pr=placeholderObject.GetComponent<RectTransform>();pr.anchorMin=Vector2.zero;pr.anchorMax=Vector2.one;pr.offsetMin=new Vector2(12,3);pr.offsetMax=new Vector2(-12,-3);
            var placeholder=placeholderObject.GetComponent<Text>();placeholder.font=font;placeholder.text=ArabicFixer.Fix(placeholderText);placeholder.fontSize=17;placeholder.color=new Color(.62f,.64f,.68f);placeholder.alignment=TextAnchor.MiddleCenter;placeholder.raycastTarget=false;placeholder.supportRichText=false;field.placeholder=placeholder;
            return field;
        }
        Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, bool selected = false) {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var border=go.GetComponent<Image>();
            border.sprite=RoundedSprite(); border.type=Image.Type.Sliced; border.pixelsPerUnitMultiplier=2.5f;
            border.color=selected?GoldBright:new Color(.52f,.54f,.58f,1f);
            var inner=new GameObject("DarkInset",typeof(RectTransform),typeof(Image));
            inner.transform.SetParent(go.transform,false);
            var ir=inner.GetComponent<RectTransform>(); ir.anchorMin=Vector2.zero;ir.anchorMax=Vector2.one;ir.offsetMin=new Vector2(3,3);ir.offsetMax=new Vector2(-3,-3);
            var ii=inner.GetComponent<Image>();ii.sprite=RoundedSprite();ii.type=Image.Type.Sliced;ii.pixelsPerUnitMultiplier=2.5f;
            ii.color=selected?new Color(.30f,.20f,.025f,1f):new Color(.012f,.014f,.019f,1f);
            ii.raycastTarget=false;
            var button=go.GetComponent<Button>();button.targetGraphic=border;button.onClick.AddListener(action);
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.12f,1.12f,1.12f,1f);colors.pressedColor=new Color(.78f,.78f,.78f,1f);colors.fadeDuration=.08f;button.colors=colors;
            var labelObject=new GameObject("Label",typeof(RectTransform),typeof(Text));labelObject.transform.SetParent(go.transform,false);
            var lr=labelObject.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(8,5);lr.offsetMax=new Vector2(-8,-5);
            var text=labelObject.GetComponent<Text>();text.font=font;text.text=ArabicFixer.Fix(label);text.fontSize=18;
            text.color=selected?GoldBright:Color.white;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;text.supportRichText=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
            return button;
        }
        static void SetLayerRecursively(Transform item, int layer) { item.gameObject.layer = layer; for (int i = 0; i < item.childCount; i++) SetLayerRecursively(item.GetChild(i), layer); }

        static Vector2 A(float left,float top,float right,float bottom) {
            return new Vector2(left/1536f,1f-bottom/864f);
        }
        static Vector2 B(float left,float top,float right,float bottom) {
            return new Vector2(right/1536f,1f-top/864f);
        }
        static Sprite RoundedSprite() {
            if(roundedFrameSprite!=null)return roundedFrameSprite;
            const int s=64,radius=18;
            var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
            tex.filterMode=FilterMode.Bilinear; tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[s*s];
            for(int y=0;y<s;y++) for(int x=0;x<s;x++) {
                float cx=Mathf.Clamp(x+.5f,radius,s-radius), cy=Mathf.Clamp(y+.5f,radius,s-radius);
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(cx,cy));
                pixels[y*s+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01(radius-d+.5f)*255));
            }
            tex.SetPixels32(pixels);tex.Apply();
            roundedFrameSprite=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
            return roundedFrameSprite;
        }
        void GoldFrame(Transform parent,float minX,float minY,float maxX,float maxY,Color fill,float glow) {
            var go=new GameObject("GoldFrame",typeof(RectTransform));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=new Vector2(minX,minY);rect.anchorMax=new Vector2(maxX,maxY);rect.offsetMin=rect.offsetMax=Vector2.zero;
            if(glow>0) {
                AddFrameImage(go.transform,new Vector2(-9,-9),new Vector2(9,9),new Color(1f,.62f,.04f,.10f*glow),false);
                AddFrameImage(go.transform,new Vector2(-4,-4),new Vector2(4,4),new Color(1f,.68f,.06f,.20f*glow),false);
            }
            AddFrameImage(go.transform,Vector2.zero,Vector2.zero,Gold,false);
            AddFrameImage(go.transform,new Vector2(3,3),new Vector2(-3,-3),fill,true);
        }
        void AddFrameImage(Transform parent,Vector2 offsetMin,Vector2 offsetMax,Color color,bool raycast) {
            var g=new GameObject("FrameLayer",typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=offsetMin;r.offsetMax=offsetMax;
            var im=g.GetComponent<Image>();im.sprite=RoundedSprite();im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=2.5f;im.color=color;im.raycastTarget=raycast;
        }
        void GoldRule(Transform parent,float x0,float y0,float x1,float y1) {
            var go=new GameObject("GoldRule",typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=A(x0,y0,x1,y1);r.anchorMax=B(x0,y0,x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;
            go.GetComponent<Image>().color=new Color(1f,.67f,.08f,.65f);
        }
        void Ellipse(Transform parent,float x0,float y0,float x1,float y1,Color color) {
            var go=new GameObject("GoldPedestal",typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=A(x0,y0,x1,y1);r.anchorMax=B(x0,y0,x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;
            var im=go.GetComponent<Image>();im.sprite=CircleSprite();im.color=color;im.raycastTarget=false;
        }
        static Sprite CircleSprite() {
            if(circleFrameSprite!=null)return circleFrameSprite;
            const int s=128;var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[s*s];
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(s*.5f,s*.5f));pixels[y*s+x]=new Color32(255,255,255,(byte)(Mathf.Clamp01(s*.5f-d)*255));}
            tex.SetPixels32(pixels);tex.Apply();circleFrameSprite=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100);return circleFrameSprite;
        }

        void Back() { Close(); SceneManager.LoadScene("LobbyScene"); }
        public void Close() {
            if (root != null) Destroy(root);
            if (avatarRoot != null) Destroy(avatarRoot);
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
            Destroy(gameObject);
        }
        void OnDestroy() {
            if (avatarRoot != null) Destroy(avatarRoot);
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
        }
    }
}