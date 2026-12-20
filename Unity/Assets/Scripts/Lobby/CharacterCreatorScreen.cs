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
            var rr = root.GetComponent<RectTransform>();
            rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(.008f, .01f, .016f, .99f);

            // Top brand/header bar.
            var header = Card(root.transform, new Vector2(.012f, .895f), new Vector2(.988f, .985f), new Color(.018f, .02f, .03f, 1f));
            Label(header.transform, "CORRUPT STATE RP", 22, new Vector2(.02f, .12f), new Vector2(.40f, .88f), TextAnchor.MiddleLeft, Color.white);
            Label(header.transform, "REAL LIFE  •  OPEN WORLD  •  ROLEPLAY", 10, new Vector2(.02f, .02f), new Vector2(.42f, .28f), TextAnchor.MiddleLeft, new Color(.72f, .72f, .72f));
            Label(header.transform, "⚙  إنشاء الشخصية", 27, new Vector2(.40f, .08f), new Vector2(.70f, .92f), TextAnchor.MiddleCenter, Gold);
            Label(header.transform, "تخصيص شخصيتك كما تريد", 14, new Vector2(.73f, .08f), new Vector2(.98f, .92f), TextAnchor.MiddleRight, Color.white);

            // Gold-framed main content.
            var frame = Card(root.transform, new Vector2(.012f, .125f), new Vector2(.988f, .885f), Gold);
            var inner = Card(frame.transform, new Vector2(.004f, .008f), new Vector2(.996f, .992f), PanelColor);

            var previewCard = Card(inner.transform, new Vector2(.018f, .105f), new Vector2(.385f, .965f), new Color(.012f, .016f, .024f, 1f));
            Label(previewCard.transform, "معاينة الشخصية", 16, new Vector2(.05f, .91f), new Vector2(.95f, .99f), TextAnchor.MiddleCenter, Gold);
            previewImage = MakeRawImage(previewCard.transform, new Vector2(.035f, .07f), new Vector2(.965f, .91f));
            CreatePreview();
            selectedCharacterLabel = Label(previewCard.transform, "", 13, new Vector2(.05f, .015f), new Vector2(.95f, .075f), TextAnchor.MiddleCenter, Color.white);

            // Name and surname stay visible while the right-hand content panel changes.
            var nameCard = Card(inner.transform, new Vector2(.405f, .735f), new Vector2(.982f, .965f), new Color(.035f, .035f, .045f, 1f));
            Label(nameCard.transform, "الاسم", 16, new Vector2(.53f, .58f), new Vector2(.97f, .98f), TextAnchor.MiddleCenter, Gold);
            Label(nameCard.transform, "اللقب", 16, new Vector2(.03f, .58f), new Vector2(.47f, .98f), TextAnchor.MiddleCenter, Gold);
            firstName = MakeInput(nameCard.transform, "أدخل اسم شخصيتك هنا...", new Vector2(.52f, .08f), new Vector2(.98f, .58f));
            lastName = MakeInput(nameCard.transform, "أدخل لقبك هنا...", new Vector2(.02f, .08f), new Vector2(.48f, .58f));
            firstName.text = PlayerPrefs.GetString("CSRP_CHARACTER_FIRST_NAME", "");
            lastName.text = PlayerPrefs.GetString("CSRP_CHARACTER_LAST_NAME", "");

            var optionsCard = Card(inner.transform, new Vector2(.405f, .205f), new Vector2(.982f, .715f), new Color(.018f, .022f, .03f, 1f));
            sectionTitle = Label(optionsCard.transform, "اختر ملابس شخصيتك", 20, new Vector2(.03f, .88f), new Vector2(.97f, .99f), TextAnchor.MiddleCenter, Gold);
            optionsContent = new GameObject("OptionsContent", typeof(RectTransform));
            optionsContent.transform.SetParent(optionsCard.transform, false);
            var oc = optionsContent.GetComponent<RectTransform>();
            oc.anchorMin = new Vector2(.025f, .04f); oc.anchorMax = new Vector2(.975f, .87f); oc.offsetMin = oc.offsetMax = Vector2.zero;

            // Four fixed tabs. All tabs reuse the exact same optionsContent panel.
            string[] tabs = { "الملابس", "الوجه", "ألوان الشخصية", "الشخصيات" };
            float[] starts = { .405f, .55f, .695f, .84f };
            for (int i = 0; i < 4; i++) {
                int index = i;
                tabButtons[i] = MakeButton(inner.transform, tabs[i], new Vector2(starts[i], .075f), new Vector2(starts[i] + .135f, .185f), () => ShowSection((Section)index), false);
            }

            status = Label(root.transform, "اختر مظهرك ثم اكتب الاسم واللقب", 14, new Vector2(.30f, .012f), new Vector2(.70f, .065f), TextAnchor.MiddleCenter, Color.white);
            MakeButton(root.transform, "رجوع", new Vector2(.018f, .012f), new Vector2(.25f, .075f), Back, false);
            saveButton = MakeButton(root.transform, "✓  إنشاء الشخصية", new Vector2(.75f, .012f), new Vector2(.982f, .075f), Save, true);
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
            previewCamera.backgroundColor = new Color(.018f, .022f, .032f, 1f);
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
            Label(optionsContent.transform, "الأزياء الموجودة حالياً ضمن نماذج الشخصيات", 13, new Vector2(.02f, .82f), new Vector2(.98f, .99f), TextAnchor.MiddleCenter, new Color(.82f, .84f, .88f));
            for (int i = 0; i < 8; i++) {
                int index = i;
                int col = i % 4, row = i / 4;
                float x = .02f + col * .245f;
                float y = row == 0 ? .46f : .04f;
                MakeOptionCard(optionsContent.transform, OutfitLabels[i], CharacterLabels[i], x, y, .225f, .34f, index == modelIndex, () => SelectModel(index));
            }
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
                SetStatus("تم حفظ الشخصية بنجاح.");
            }));
        }

        void SetStatus(string message) { if (status != null) status.text = ArabicFixer.Fix(message); else Debug.Log("[CharacterCreator] " + message); }
        RawImage MakeRawImage(Transform parent, Vector2 min, Vector2 max) {
            var go = new GameObject("LiveCharacterPreview", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.GetComponent<RawImage>();
        }
        GameObject Card(Transform parent, Vector2 min, Vector2 max, Color color) {
            var go = new GameObject("GoldFrame", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color; return go;
        }
        Text Label(Transform parent, string value, int size, Vector2 min, Vector2 max, TextAnchor alignment, Color color) {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = new Vector2(6, 3); rect.offsetMax = new Vector2(-6, -3);
            var text = go.GetComponent<Text>(); text.font = font; text.text = ArabicFixer.Fix(value); text.fontSize = size; text.color = color;
            text.alignment = alignment; text.raycastTarget = false; text.supportRichText = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
        InputField MakeInput(Transform parent, string placeholderText, Vector2 min, Vector2 max) {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.color = new Color(.055f, .065f, .08f, 1f);
            var field = go.GetComponent<InputField>(); field.targetGraphic = image; field.characterLimit = 24; field.lineType = InputField.LineType.SingleLine;
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text)); textObject.transform.SetParent(go.transform, false);
            var tr = textObject.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(10, 3); tr.offsetMax = new Vector2(-10, -3);
            var text = textObject.GetComponent<Text>(); text.font = font; text.fontSize = 17; text.color = Color.white; text.alignment = TextAnchor.MiddleRight; text.supportRichText = false; text.raycastTarget = false; field.textComponent = text;
            var placeholderObject = new GameObject("Placeholder", typeof(RectTransform), typeof(Text)); placeholderObject.transform.SetParent(go.transform, false);
            var pr = placeholderObject.GetComponent<RectTransform>(); pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(10, 3); pr.offsetMax = new Vector2(-10, -3);
            var placeholder = placeholderObject.GetComponent<Text>(); placeholder.font = font; placeholder.text = ArabicFixer.Fix(placeholderText); placeholder.fontSize = 15; placeholder.color = new Color(.62f, .66f, .72f); placeholder.alignment = TextAnchor.MiddleRight; placeholder.raycastTarget = false; placeholder.supportRichText = false; field.placeholder = placeholder;
            return field;
        }
        Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, bool selected) {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.color = selected ? Gold : new Color(.055f, .065f, .085f, 1f);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var colors = button.colors; colors.normalColor = image.color; colors.highlightedColor = Color.Lerp(image.color, Color.white, .14f); colors.pressedColor = Color.Lerp(image.color, Color.black, .15f); button.colors = colors;
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text)); labelObject.transform.SetParent(go.transform, false);
            var lr = labelObject.GetComponent<RectTransform>(); lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(4, 2); lr.offsetMax = new Vector2(-4, -2);
            var text = labelObject.GetComponent<Text>(); text.font = font; text.text = ArabicFixer.Fix(label); text.fontSize = 16; text.color = selected ? new Color(.04f, .035f, .02f) : Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.supportRichText = false;
            return button;
        }
        Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, bool selected = false) {
            return MakeButton(parent, label, min, max, action, selected);
        }
        static void SetLayerRecursively(Transform item, int layer) { item.gameObject.layer = layer; for (int i = 0; i < item.childCount; i++) SetLayerRecursively(item.GetChild(i), layer); }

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