using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using CorruptStateRP.Auth;
using CorruptStateRP.UI;

namespace CorruptStateRP.Lobby {
    public sealed class CharacterCreatorScreen : MonoBehaviour {
        static readonly string[] CharacterIds = { "male_01", "male_02", "male_03", "male_04", "female_01", "female_02", "female_03", "female_04" };
        static readonly string[] PrefabNames = {
            "CorruptState_Male_01_Street", "CorruptState_Male_02_Olive", "CorruptState_Male_03_WhiteTee", "CorruptState_Male_04_Tracksuit",
            "CorruptState_Female_01_Casual", "CorruptState_Female_02_Tracksuit", "CorruptState_Female_03_Denim", "CorruptState_Female_04_Olive"
        };
        Font font;
        Transform host;
        GameObject root, avatarRoot;
        Camera previewCamera;
        RenderTexture previewTexture;
        RawImage previewImage;
        InputField firstName, lastName, suffix;
        Text modelLabel, skinLabel, hairLabel, eyeLabel, status;
        Button saveButton;
        int modelIndex, skinIndex = 1, hairIndex, eyeIndex;
        AuthClient auth;
        bool saving, draggingPreview;
        Vector2 lastPointer;
        float previewDistance = 5.1f;
        const int PreviewLayer = 31;

        public void Open(Transform parent) {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            host = parent;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            auth = FindFirstObjectByType<AuthClient>();
            if (auth == null || !auth.HasSession) { Debug.LogWarning("[CharacterCreator] Authenticated session required."); return; }
            Build();
            StartCoroutine(LoadSavedCharacter());
        }

        void Build() {
            root = new GameObject("CharacterCreatorOverlay", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(host, false);
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one; rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(.012f, .016f, .024f, .985f);

            Label(root.transform, "إنشاء الشخصية", 30, new Vector2(.04f, .90f), new Vector2(.96f, .99f), TextAnchor.MiddleCenter, new Color(1f, .78f, .28f));
            previewImage = MakeRawImage(root.transform, new Vector2(.045f, .16f), new Vector2(.49f, .88f));
            CreatePreview();
            Label(root.transform, "الاسم الأول", 18, new Vector2(.54f, .78f), new Vector2(.95f, .86f), TextAnchor.MiddleRight, Color.white);
            firstName = MakeInput(root.transform, "الاسم الأول", new Vector2(.54f, .72f), new Vector2(.95f, .78f));
            Label(root.transform, "اسم العائلة", 18, new Vector2(.54f, .64f), new Vector2(.95f, .71f), TextAnchor.MiddleRight, Color.white);
            lastName = MakeInput(root.transform, "اسم العائلة", new Vector2(.54f, .58f), new Vector2(.95f, .64f));
            Label(root.transform, "رمز إضافي (اختياري)", 16, new Vector2(.54f, .50f), new Vector2(.95f, .57f), TextAnchor.MiddleRight, Color.white);
            suffix = MakeInput(root.transform, "مثال: 95", new Vector2(.54f, .44f), new Vector2(.95f, .50f));

            modelLabel = Label(root.transform, "", 18, new Vector2(.54f, .35f), new Vector2(.95f, .42f), TextAnchor.MiddleCenter, Color.white);
            MakeButton(root.transform, "السابق", new Vector2(.54f, .29f), new Vector2(.72f, .35f), () => ChangeModel(-1));
            MakeButton(root.transform, "التالي", new Vector2(.77f, .29f), new Vector2(.95f, .35f), () => ChangeModel(1));
            skinLabel = Label(root.transform, "", 15, new Vector2(.54f, .22f), new Vector2(.66f, .28f), TextAnchor.MiddleCenter, Color.white);
            hairLabel = Label(root.transform, "", 15, new Vector2(.68f, .22f), new Vector2(.80f, .28f), TextAnchor.MiddleCenter, Color.white);
            eyeLabel = Label(root.transform, "", 15, new Vector2(.82f, .22f), new Vector2(.95f, .28f), TextAnchor.MiddleCenter, Color.white);
            MakeButton(root.transform, "لون البشرة", new Vector2(.54f, .16f), new Vector2(.66f, .22f), () => CycleAppearance(0));
            MakeButton(root.transform, "لون الشعر", new Vector2(.68f, .16f), new Vector2(.80f, .22f), () => CycleAppearance(1));
            MakeButton(root.transform, "لون العين", new Vector2(.82f, .16f), new Vector2(.95f, .22f), () => CycleAppearance(2));
            status = Label(root.transform, "اختر مظهرك ثم احفظ الشخصية", 16, new Vector2(.04f, .075f), new Vector2(.65f, .14f), TextAnchor.MiddleCenter, new Color(.82f, .86f, .92f));
            saveButton = MakeButton(root.transform, "حفظ الشخصية", new Vector2(.68f, .075f), new Vector2(.86f, .14f), Save);
            MakeButton(root.transform, "إغلاق", new Vector2(.88f, .075f), new Vector2(.96f, .14f), Close);
            RefreshLabels();
        }

        void CreatePreview() {
            previewTexture = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
            previewTexture.name = "CharacterPreview_RT";
            previewTexture.Create();
            previewImage.texture = previewTexture;
            var cameraObject = new GameObject("CharacterPreviewCamera");
            cameraObject.transform.SetParent(root.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.targetTexture = previewTexture;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.035f, .045f, .06f, 1f);
            previewCamera.fieldOfView = 28f;
            previewCamera.nearClipPlane = .05f;
            previewCamera.farClipPlane = 100f;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.enabled = true;
            var lightObject = new GameObject("CharacterPreviewKeyLight");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.position = new Vector3(-2f, 4f, 3f);
            lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.cullingMask = 1 << PreviewLayer;
            LoadPreviewAvatar();
        }

        void LoadPreviewAvatar() {
            if (avatarRoot != null) Destroy(avatarRoot);
            var prefab = Resources.Load<GameObject>("Generated3D/" + PrefabNames[modelIndex]);
            if (prefab == null) {
                SetStatus("نموذج الشخصية غير موجود: " + PrefabNames[modelIndex]);
                Debug.LogError("[CharacterCreator] Missing avatar prefab: " + PrefabNames[modelIndex]);
                return;
            }
            avatarRoot = Instantiate(prefab);
            avatarRoot.name = "CharacterPreview_" + CharacterIds[modelIndex];
            SetLayerRecursively(avatarRoot.transform, PreviewLayer);
            var renderers = avatarRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { SetStatus("الشخصية لا تحتوي على مجسم مرئي."); Destroy(avatarRoot); avatarRoot = null; return; }
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < .1f) { SetStatus("قياس نموذج الشخصية غير صالح."); Destroy(avatarRoot); avatarRoot = null; return; }
            avatarRoot.transform.localScale *= 1.72f / bounds.size.y;
            bounds = new Bounds(renderers[0].bounds.center, renderers[0].bounds.size);
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            avatarRoot.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            CharacterAppearance.Apply(avatarRoot, CharacterAppearance.SkinTones[skinIndex], CharacterAppearance.HairTones[hairIndex], CharacterAppearance.EyeTones[eyeIndex]);
            previewDistance = 5.1f;\n            previewCamera.transform.position = new Vector3(0f, 1.25f, previewDistance);
            previewCamera.transform.LookAt(new Vector3(0f, .88f, 0f));
        }

        void Update() {
            if (root == null || previewCamera == null || previewImage == null) return;
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(previewImage.rectTransform, Input.mousePosition)) {
                draggingPreview = true;
                lastPointer = Input.mousePosition;
            }
            if (Input.GetMouseButtonUp(0)) draggingPreview = false;
            if (draggingPreview && Input.GetMouseButton(0) && avatarRoot != null) {
                Vector2 current = Input.mousePosition;
                float delta = current.x - lastPointer.x;
                avatarRoot.transform.Rotate(Vector3.up, -delta * .35f, Space.World);
                lastPointer = current;
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(previewImage.rectTransform, Input.mousePosition)) {
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > .01f) {
                    previewDistance = Mathf.Clamp(previewDistance - wheel * .35f, 3.8f, 7f);
                    previewCamera.transform.position = new Vector3(0f, 1.25f, previewDistance);
                    previewCamera.transform.LookAt(new Vector3(0f, .88f, 0f));
                }
            }
        }

        void ChangeModel(int delta) {
            modelIndex = (modelIndex + delta + PrefabNames.Length) % PrefabNames.Length;
            LoadPreviewAvatar(); RefreshLabels();
        }

        void CycleAppearance(int type) {
            if (type == 0) skinIndex = (skinIndex + 1) % CharacterAppearance.SkinTones.Length;
            else if (type == 1) hairIndex = (hairIndex + 1) % CharacterAppearance.HairTones.Length;
            else eyeIndex = (eyeIndex + 1) % CharacterAppearance.EyeTones.Length;
            if (avatarRoot != null) CharacterAppearance.Apply(avatarRoot, CharacterAppearance.SkinTones[skinIndex], CharacterAppearance.HairTones[hairIndex], CharacterAppearance.EyeTones[eyeIndex]);
            RefreshLabels();
        }

        IEnumerator LoadSavedCharacter() {
            if (auth == null) yield break;
            yield return auth.GetCharacter((profile, error) => {
                if (!string.IsNullOrEmpty(error)) { SetStatus("تعذر تحميل الشخصية المحفوظة: " + error); return; }
                if (profile == null) return;
                int found = Array.IndexOf(CharacterIds, profile.character_id);
                if (found >= 0 && found != modelIndex) { modelIndex = found; LoadPreviewAvatar(); RefreshLabels(); }
                if (firstName != null) firstName.text = profile.first_name ?? "";
                if (lastName != null) lastName.text = profile.last_name ?? "";
                if (suffix != null) suffix.text = profile.name_suffix ?? "";
                SetStatus("تم تحميل بيانات شخصيتك المحفوظة.");
            });
        }

        void Save() {
            if (saving) return;
            string first = (firstName.text ?? "").Trim();
            string last = (lastName.text ?? "").Trim();
            string extra = (suffix.text ?? "").Trim().ToUpperInvariant();
            if (first.Length < 2 || first.Length > 24 || last.Length < 2 || last.Length > 24) { SetStatus("الاسم الأول واسم العائلة: من حرفين إلى 24 حرفاً."); return; }
            if (extra.Length > 5) { SetStatus("الرمز الإضافي يجب ألا يتجاوز 5 أحرف."); return; }
            if (auth == null || !auth.HasSession) { SetStatus("انتهت جلسة الدخول. سجّل الدخول مجدداً."); return; }
            saving = true; if (saveButton != null) saveButton.interactable = false;
            SetStatus("جارٍ حفظ الشخصية على الخادم...");
            StartCoroutine(auth.SaveCharacter(CharacterIds[modelIndex], first, last, extra, (profile, error) => {
                saving = false; if (saveButton != null) saveButton.interactable = true;
                if (!string.IsNullOrEmpty(error)) { SetStatus("فشل حفظ الشخصية: " + error); return; }
                PlayerPrefs.SetString("CSRP_SELECTED_CHARACTER", CharacterIds[modelIndex]);
                PlayerPrefs.SetString("CSRP_SKIN_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.SkinTones[skinIndex]));
                PlayerPrefs.SetString("CSRP_HAIR_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.HairTones[hairIndex]));
                PlayerPrefs.SetString("CSRP_EYE_COLOR", ColorUtility.ToHtmlStringRGB(CharacterAppearance.EyeTones[eyeIndex]));
                PlayerPrefs.Save();
                SetStatus("تم حفظ الشخصية بنجاح.");
            }));
        }

        void RefreshLabels() {
            if (modelLabel != null) modelLabel.text = ArabicFixer.Fix("الشخصية " + (modelIndex + 1) + " / 8  •  " + CharacterIds[modelIndex]);
            if (skinLabel != null) skinLabel.text = ArabicFixer.Fix("البشرة: " + CharacterAppearance.SkinNames[skinIndex]);
            if (hairLabel != null) hairLabel.text = ArabicFixer.Fix("الشعر: " + CharacterAppearance.HairNames[hairIndex]);
            if (eyeLabel != null) eyeLabel.text = ArabicFixer.Fix("العين: " + CharacterAppearance.EyeNames[eyeIndex]);
        }

        void SetStatus(string message) { if (status != null) status.text = ArabicFixer.Fix(message); else Debug.Log("[CharacterCreator] " + message); }

        RawImage MakeRawImage(Transform parent, Vector2 min, Vector2 max) {
            var go = new GameObject("LiveCharacterPreview", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<RawImage>().color = Color.white;
            return go.GetComponent<RawImage>();
        }

        Text Label(Transform parent, string value, int size, Vector2 min, Vector2 max, TextAnchor alignment, Color color) {
            var go = new GameObject("Label_" + value, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = new Vector2(6, 3); rect.offsetMax = new Vector2(-6, -3);
            var text = go.GetComponent<Text>(); text.font = font; text.text = ArabicFixer.Fix(value); text.fontSize = size; text.color = color;
            text.alignment = alignment; text.raycastTarget = false; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        InputField MakeInput(Transform parent, string placeholderText, Vector2 min, Vector2 max) {
            var go = new GameObject("Input_" + placeholderText, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.color = new Color(.055f, .07f, .09f, 1f);
            var field = go.GetComponent<InputField>(); field.targetGraphic = image; field.characterLimit = 24; field.lineType = InputField.LineType.SingleLine;
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text)); textObject.transform.SetParent(go.transform, false);
            var textRect = textObject.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = new Vector2(12, 4); textRect.offsetMax = new Vector2(-12, -4);
            var text = textObject.GetComponent<Text>(); text.font = font; text.fontSize = 19; text.color = Color.white; text.alignment = TextAnchor.MiddleRight; text.supportRichText = false; text.raycastTarget = false; field.textComponent = text;
            var placeholderObject = new GameObject("Placeholder", typeof(RectTransform), typeof(Text)); placeholderObject.transform.SetParent(go.transform, false);
            var placeholderRect = placeholderObject.GetComponent<RectTransform>(); placeholderRect.anchorMin = Vector2.zero; placeholderRect.anchorMax = Vector2.one; placeholderRect.offsetMin = new Vector2(12, 4); placeholderRect.offsetMax = new Vector2(-12, -4);
            var placeholder = placeholderObject.GetComponent<Text>(); placeholder.font = font; placeholder.text = ArabicFixer.Fix(placeholderText); placeholder.fontSize = 17; placeholder.color = new Color(.62f, .66f, .72f); placeholder.alignment = TextAnchor.MiddleRight; placeholder.raycastTarget = false; placeholder.supportRichText = false; field.placeholder = placeholder;
            return field;
        }

        Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action) {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.color = new Color(.48f, .32f, .075f, 1f);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text)); labelObject.transform.SetParent(go.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>(); labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = new Vector2(4, 2); labelRect.offsetMax = new Vector2(-4, -2);
            var text = labelObject.GetComponent<Text>(); text.font = font; text.text = ArabicFixer.Fix(label); text.fontSize = 16; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.supportRichText = false;
            return button;
        }

        static void SetLayerRecursively(Transform item, int layer) { item.gameObject.layer = layer; for (int i = 0; i < item.childCount; i++) SetLayerRecursively(item.GetChild(i), layer); }

        public void Close() {
            if (root != null) Destroy(root);
            if (avatarRoot != null) Destroy(avatarRoot);
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            var light = root != null ? root.transform.Find("CharacterPreviewKeyLight") : null;
            if (light != null) Destroy(light.gameObject);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
            Destroy(this);
        }

        void OnDestroy() {
            if (avatarRoot != null) Destroy(avatarRoot);
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
        }
    }
}