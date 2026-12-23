using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using CorruptStateRP.Auth;
using CorruptStateRP.UI;
using CorruptStateRP.Audio;

namespace CorruptStateRP.Onboarding {
    public sealed class OnboardingScreen : MonoBehaviour {
        public enum Mode { Splash, Login, Lobby }
        [SerializeField] Mode mode;
        const string DefaultApiUrl = "";
        Font font;
        Sprite roundedControlSprite;
        InputField identifierField, passwordField, confirmField, endpointField;
        Text statusText, submitText, endpointHint, toggleText;
        Button submitButton, settingsButton, saveEndpointButton;
        GameObject confirmFieldObject, loginHintObject, endpointFieldObject, saveEndpointObject;
        bool registering, settingsOpen;

        void Awake() {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (FindFirstObjectByType<EventSystem>() == null) {
                var e = new GameObject("EventSystem");
                e.AddComponent<EventSystem>();
                e.AddComponent<StandaloneInputModule>();
            }
        }

        public void Configure(Mode value) { mode = value; }

        void Start() { LoginMusicPlayer.PlayForLogin(); Build(); }

        void Build() {
            // LobbyScene owns its UI through LobbyScreen/PostLoginFlow. Do not create the login-artwork canvas here,
            // because it would render above and hide the post-login flow canvas.
            if (mode == Mode.Lobby) return;
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ResponsiveCanvas));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            // The artwork must cover the physical display, including areas outside Android's safe area.
            // UI controls stay inside SafeArea; the background never gets letterboxed or tinted black.
            var background = MakeImage(canvas.transform, "CityArtwork", Vector2.zero, Vector2.one, Color.white);
            background.raycastTarget = false;
            var artwork = Resources.Load<Sprite>("Art/LoginBackground");
            if (artwork != null) {
                background.sprite = artwork;
                background.color = Color.white;
                background.preserveAspect = false;
                background.type = Image.Type.Simple;
                Debug.Log("Login artwork loaded: Resources/Art/LoginBackground");
            } else {
                background.sprite = BuildProceduralCityArtwork();
                background.color = Color.white;
                background.preserveAspect = false;
                background.type = Image.Type.Simple;
                Debug.LogWarning("Login artwork asset missing; using authored premium fallback artwork.");
            }
            var overlay = MakeImage(canvas.transform, "NightOverlay", Vector2.zero, Vector2.one, new Color(.012f, .018f, .032f, .08f));
            overlay.raycastTarget = false;

            var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaPanel));
            safe.transform.SetParent(canvas.transform, false);
            Stretch(safe.GetComponent<RectTransform>());

            if (mode == Mode.Splash) {
                MakeText(safe.transform, "CORRUPT STATE RP", new Vector2(.12f, .38f), new Vector2(.88f, .66f), 76, new Color(1f, .78f, .28f), TextAnchor.MiddleCenter, true);
                MakeText(safe.transform, "لكل مدينة قصة... ولكل قصة بداية", new Vector2(.12f, .27f), new Vector2(.88f, .39f), 34, Color.white, TextAnchor.MiddleCenter, false);
                return;
            }
            if (mode != Mode.Login) return;

            BuildBrandPanel(safe.transform);
            BuildAuthPanel(safe.transform);
        }

        void BuildBrandPanel(Transform parent) {
            // Brand block: upper-left, matching the supplied reference composition.
            MakeText(parent, "CSRP", new Vector2(.045f, .855f), new Vector2(.105f, .96f), 34, new Color(1f, .72f, .12f), TextAnchor.MiddleCenter, true);
            MakeText(parent, "CORRUPT\nSTATE RP", new Vector2(.045f, .745f), new Vector2(.31f, .89f), 62, new Color(.96f, .97f, 1f), TextAnchor.MiddleCenter, true);
            MakeText(parent, "ROLEPLAY • OPEN WORLD • REAL LIFE", new Vector2(.045f, .715f), new Vector2(.31f, .755f), 16, Color.white, TextAnchor.MiddleCenter, true);

            // Left navigation rail.
            MakeButton(parent, "HOME  |  الرئيسية", new Vector2(.04f, .565f), new Vector2(.225f, .64f), 23, new Color(.55f, .34f, .045f, .98f), new Color(1f, .88f, .55f), () => SetStatus("أنت في الصفحة الرئيسية."), "home");
            MakeButton(parent, "LOGIN  |  تسجيل الدخول", new Vector2(.04f, .49f), new Vector2(.225f, .56f), 21, new Color(.025f, .028f, .04f, .91f), Color.white, () => { registering = false; RefreshAuthMode(); }, "login");
            MakeButton(parent, "JOIN  |  إنشاء حساب", new Vector2(.04f, .415f), new Vector2(.225f, .485f), 21, new Color(.025f, .028f, .04f, .91f), Color.white, () => { registering = true; RefreshAuthMode(); }, "register");
            MakeButton(parent, "RESET  |  استعادة الحساب", new Vector2(.04f, .34f), new Vector2(.225f, .41f), 20, new Color(.025f, .028f, .04f, .91f), Color.white, () => SetStatus("استعادة الحساب ستتوفر بعد ربط خدمة البريد بالخادم."), "reset");
            settingsButton = MakeButton(parent, "SET  |  الإعدادات", new Vector2(.04f, .265f), new Vector2(.225f, .335f), 20, new Color(.025f, .028f, .04f, .91f), Color.white, ToggleEndpointSettings, "settings");
            MakeButton(parent, "HELP  |  الدعم الفني", new Vector2(.04f, .19f), new Vector2(.225f, .26f), 20, new Color(.025f, .028f, .04f, .91f), Color.white, () => SetStatus("قنوات الدعم الفني ستظهر قريباً."), "support");
            MakeButton(parent, "INFO  |  حول اللعبة", new Vector2(.04f, .115f), new Vector2(.225f, .185f), 20, new Color(.025f, .028f, .04f, .91f), Color.white, () => SetStatus("CORRUPT STATE RP • ROLEPLAY • OPEN WORLD • REAL LIFE"), "info");

            string savedEndpoint = PlayerPrefs.GetString("CSRP_API_URL", "");
            // Do not ship a fabricated/temporary tunnel URL as a production API endpoint.
            // A server URL is configured only when the player supplies the real deployed backend.
            if (savedEndpoint.Contains("generated-approx-claimed-washer.trycloudflare.com") ||
                savedEndpoint.Contains("governor-scheduling-abstracts-woods.trycloudflare.com"))
            {
                savedEndpoint = "";
                PlayerPrefs.DeleteKey("CSRP_API_URL");
                PlayerPrefs.Save();
            }
            bool configured = !string.IsNullOrWhiteSpace(savedEndpoint);
            MakeImage(parent, "ConnectionBadge", new Vector2(.045f, .025f), new Vector2(.225f, .105f), new Color(.008f, .012f, .018f, .92f));
            MakeText(parent, configured ? "●  رابط محفوظ (غير مفحوص)" : "●  الخادم غير مضبوط", new Vector2(.052f, .062f), new Vector2(.22f, .102f), 17, configured ? new Color(.28f, 1f, .47f) : new Color(1f, .76f, .28f), TextAnchor.MiddleCenter, true);
            MakeText(parent, "لاعبون متصلون: —", new Vector2(.052f, .025f), new Vector2(.22f, .065f), 15, Color.white, TextAnchor.MiddleCenter, false);

            endpointFieldObject = MakeInput(parent, "رابط API للخادم (https://...)", false, new Vector2(.04f, .12f), new Vector2(.225f, .19f), out endpointField);
            endpointField.text = string.IsNullOrWhiteSpace(savedEndpoint) ? DefaultApiUrl : savedEndpoint;
            endpointFieldObject.SetActive(false);
            saveEndpointObject = MakeButton(parent, "حفظ رابط الخادم", new Vector2(.04f, .075f), new Vector2(.225f, .12f), 17, new Color(.72f, .48f, .08f, 1f), Color.black, SaveEndpoint).gameObject;
            saveEndpointObject.SetActive(false);
            endpointHint = MakeText(parent, "رابط الاتصال خاص بهذا الجهاز", new Vector2(.04f, .025f), new Vector2(.225f, .07f), 14, Color.white, TextAnchor.MiddleCenter, false);
            endpointHint.gameObject.SetActive(false);
            MakeText(parent, "v1.0.0", new Vector2(.012f, .005f), new Vector2(.08f, .035f), 15, Color.white, TextAnchor.MiddleLeft, false);

            // Language selector and Android-safe decorative window controls.
            MakeButton(parent, "AR  |  العربية", new Vector2(.81f, .925f), new Vector2(.94f, .98f), 18, new Color(.025f, .03f, .05f, .9f), Color.white, () => SetStatus("اللغة العربية مفعّلة حالياً."), "language");
            MakeImage(parent, "BottomTicker", new Vector2(.29f, .018f), new Vector2(.99f, .075f), new Color(.008f, .012f, .02f, .86f));
            MakeIcon(parent, "TickerMusicIcon", "music", new Vector2(.30f, .025f), new Vector2(.325f, .07f));
            MakeText(parent, "NOW PLAYING  |  مرحباً بكم في عالمنا ... استمتع بتجربة لعب فريدة ومغامرة لا تنتهي!", new Vector2(.325f, .02f), new Vector2(.80f, .073f), 19, Color.white, TextAnchor.MiddleCenter, true);
            MakeText(parent, "CSRP  |  CORRUPT STATE RP", new Vector2(.82f, .02f), new Vector2(.985f, .073f), 16, new Color(1f, .72f, .2f), TextAnchor.MiddleRight, true);
        }

        void BuildAuthPanel(Transform parent) {
            var card = MakeImage(parent, "AuthenticationCard", new Vector2(.345f, .135f), new Vector2(.655f, .855f), new Color(.012f, .014f, .019f, .91f));
            card.raycastTarget = false;
            MakeImage(card.transform, "GoldTopEdge", new Vector2(.025f, .985f), new Vector2(.975f, .991f), new Color(1f, .72f, .19f, .95f));
            MakeIcon(card.transform, "PlayerIcon", "player", new Vector2(.455f, .905f), new Vector2(.545f, .99f));
            MakeText(card.transform, "PLAYER", new Vector2(.36f, .80f), new Vector2(.64f, .90f), 24, new Color(1f, .68f, .08f), TextAnchor.MiddleCenter, true);
            MakeText(card.transform, "تسجيل الدخول", new Vector2(.07f, .735f), new Vector2(.93f, .85f), 35, new Color(1f, .82f, .37f), TextAnchor.MiddleCenter, true);
            MakeText(card.transform, "أدخل بيانات حسابك للمتابعة", new Vector2(.07f, .68f), new Vector2(.93f, .745f), 20, Color.white, TextAnchor.MiddleCenter, false);

            MakeInput(card.transform, "البريد الإلكتروني", false, new Vector2(.09f, .55f), new Vector2(.91f, .67f), out identifierField, "email");
            MakeInput(card.transform, "كلمة المرور", true, new Vector2(.09f, .39f), new Vector2(.91f, .51f), out passwordField, "password");
            confirmFieldObject = MakeInput(card.transform, "تأكيد كلمة المرور", true, new Vector2(.09f, .25f), new Vector2(.91f, .36f), out confirmField, "password");
            confirmFieldObject.SetActive(false);
            loginHintObject = MakeText(card.transform, "بياناتك محمية ويتم التحقق منها عبر خادم اللعبة", new Vector2(.08f, .25f), new Vector2(.92f, .36f), 16, new Color(.72f, .75f, .8f), TextAnchor.MiddleCenter, false).gameObject;

            submitButton = MakeButton(card.transform, "دخول", new Vector2(.09f, .175f), new Vector2(.91f, .24f), 27, new Color(.86f, .59f, .09f, 1f), new Color(.045f, .035f, .02f), Submit);
            submitText = submitButton.GetComponentInChildren<Text>();
            MakeText(card.transform, "أو تسجيل الدخول بواسطة", new Vector2(.08f, .095f), new Vector2(.92f, .145f), 15, new Color(.82f, .83f, .86f), TextAnchor.MiddleCenter, false);
            MakeButton(card.transform, "دخول كضيف", new Vector2(.09f, .105f), new Vector2(.91f, .17f), 21, new Color(.055f, .19f, .16f, 1f), new Color(.55f, 1f, .78f), Guest, "player");
            MakeText(card.transform, "أو تابع باستخدام", new Vector2(.08f, .075f), new Vector2(.92f, .105f), 14, new Color(.82f, .83f, .86f), TextAnchor.MiddleCenter, false);
            MakeButton(card.transform, "G  |  Google", new Vector2(.08f, .025f), new Vector2(.34f, .075f), 15, new Color(.06f, .065f, .08f, 1f), Color.white, () => OAuthNotice("Google"), "google");
            MakeButton(card.transform, "D  |  Discord", new Vector2(.37f, .025f), new Vector2(.63f, .075f), 15, new Color(.06f, .065f, .08f, 1f), Color.white, () => OAuthNotice("Discord"), "discord");
            MakeButton(card.transform, "S  |  Steam", new Vector2(.66f, .025f), new Vector2(.92f, .075f), 15, new Color(.06f, .065f, .08f, 1f), Color.white, () => OAuthNotice("Steam"), "steam");

            var toggleButton = MakeButton(card.transform, "ليس لديك حساب؟ إنشاء حساب جديد", new Vector2(.08f, .0f), new Vector2(.92f, .025f), 15, new Color(0f, 0f, 0f, 0f), new Color(1f, .78f, .28f), ToggleRegister);
            toggleText = toggleButton.GetComponentInChildren<Text>();
            statusText = MakeText(parent, "مرحباً بك في CORRUPT STATE RP", new Vector2(.345f, .085f), new Vector2(.655f, .13f), 16, Color.white, TextAnchor.MiddleCenter, false);
        }

        void RefreshAuthMode() {
            if (confirmFieldObject == null) return;
            confirmFieldObject.SetActive(registering);
            loginHintObject.SetActive(!registering);
            submitText.text = ArabicFixer.Fix(registering ? "إنشاء الحساب" : "دخول");
            toggleText.text = ArabicFixer.Fix(registering ? "لديك حساب؟ تسجيل الدخول" : "ليس لديك حساب؟ إنشاء حساب جديد");
            SetStatus(registering ? "أنشئ حسابك الجديد." : "أدخل بيانات حسابك للمتابعة.");
        }

        void OAuthNotice(string provider) {
            SetStatus("تسجيل الدخول بواسطة " + provider + " يحتاج ربط OAuth بالخادم أولاً.");
        }

        Sprite GetRoundedControlSprite() {
            if (roundedControlSprite != null) return roundedControlSprite;
            const int size = 64; const float radius = 12f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "CSRP_RoundedControl_9Slice";
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
                float dx = Mathf.Max(radius - x, 0, x - (size - 1 - radius));
                float dy = Mathf.Max(radius - y, 0, y - (size - 1 - radius));
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius + .5f - distance);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels); tex.Apply(false, true);
            roundedControlSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
            return roundedControlSprite;
        }

        Sprite BuildProceduralCityArtwork() {
            const int w = 512, h = 288;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "CSRP_Auth_Cinematic_Backdrop";
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++) {
                float t = y / (float)(h - 1);
                Color sky = Color.Lerp(new Color(.012f, .022f, .045f), new Color(.24f, .105f, .075f), Mathf.Pow(t, 1.65f));
                for (int x = 0; x < w; x++) {
                    float glow = Mathf.Clamp01(1f - Mathf.Abs(x - w * .68f) / (w * .42f)) * Mathf.Clamp01(1f - Mathf.Abs(y - h * .31f) / (h * .34f));
                    pixels[y * w + x] = Color.Lerp(sky, new Color(.72f, .34f, .12f), glow * .42f);
                }
            }
            // Hand-authored skyline silhouettes and lit windows; deterministic on every device.
            int[] widths = { 34, 25, 48, 30, 42, 27, 54, 33, 39, 28, 45, 31, 50 };
            int[] heights = { 88, 124, 102, 150, 112, 176, 128, 96, 160, 118, 142, 108, 184 };
            int x0 = 0;
            for (int b = 0; b < widths.Length && x0 < w; b++) {
                int bw = Mathf.Min(widths[b], w - x0), bh = heights[b];
                for (int x = x0; x < x0 + bw; x++) {
                    for (int y = 0; y < bh; y++) {
                        float edge = (x == x0 || x == x0 + bw - 1) ? .018f : .028f;
                        pixels[y * w + x] = new Color(edge, edge * 1.25f, edge * 1.8f, 1f);
                    }
                }
                for (int wx = x0 + 5; wx < x0 + bw - 3; wx += 9)
                    for (int wy = 12; wy < bh - 8; wy += 15)
                        if (((wx * 7 + wy * 3 + b) % 5) < 2)
                            pixels[wy * w + wx] = new Color(.92f, .58f, .24f, 1f);
                x0 += bw + 5;
            }
            // Dark foreground boulevard.
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = new Color(.008f, .012f, .019f, 1f);
            tex.SetPixels(pixels); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        }

        Image MakeImage(Transform parent, string name, Vector2 min, Vector2 max, Color color) {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.color = color;
            return image;
        }

        Text MakeText(Transform parent, string value, Vector2 min, Vector2 max, int size, Color color, TextAnchor anchor, bool bold) {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = new Vector2(8, 4); rect.offsetMax = new Vector2(-8, -4);
            var text = go.GetComponent<Text>();
            text.font = font; text.text = ArabicFixer.Fix(value); text.fontSize = size; text.color = color;
            text.alignment = anchor; text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false; text.raycastTarget = false;
            return text;
        }

        Image MakeIcon(Transform parent, string objectName, string iconKey, Vector2 min, Vector2 max) {
            var image = MakeImage(parent, objectName, min, max, Color.white);
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.sprite = Resources.Load<Sprite>("Art/UI/Icons/" + iconKey);
            if (image.sprite == null) {
                image.enabled = false;
                Debug.LogWarning("UI icon sprite missing: Resources/Art/UI/Icons/" + iconKey);
            }
            return image;
        }

        GameObject MakeInput(Transform parent, string hint, bool password, Vector2 min, Vector2 max, out InputField field, string iconKey = null) {
            var go = new GameObject(password ? "PasswordField" : "TextField", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.sprite = GetRoundedControlSprite(); image.type = Image.Type.Sliced; image.color = new Color(.055f, .07f, .09f, .98f);
            field = go.GetComponent<InputField>(); field.targetGraphic = image; field.lineType = InputField.LineType.SingleLine;
            field.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.characterLimit = password ? 128 : 254;
            var textObject = new GameObject("InputText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(go.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = new Vector2(iconKey == null ? 18 : 54, 8); textRect.offsetMax = new Vector2(-18, -8);
            var text = textObject.GetComponent<Text>(); text.font = font; text.fontSize = 22; text.color = Color.white;
            text.alignment = TextAnchor.MiddleRight; text.supportRichText = false; text.raycastTarget = false;
            field.textComponent = text;
            var placeholderObject = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            placeholderObject.transform.SetParent(go.transform, false);
            var placeholderRect = placeholderObject.GetComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero; placeholderRect.anchorMax = Vector2.one; placeholderRect.offsetMin = new Vector2(iconKey == null ? 18 : 54, 8); placeholderRect.offsetMax = new Vector2(-18, -8);
            var placeholder = placeholderObject.GetComponent<Text>(); placeholder.font = font; placeholder.text = ArabicFixer.Fix(hint);
            placeholder.fontSize = 19; placeholder.color = new Color(.64f, .68f, .73f, 1f); placeholder.alignment = TextAnchor.MiddleRight;
            placeholder.raycastTarget = false; placeholder.supportRichText = false; field.placeholder = placeholder;
            if (iconKey != null) MakeIcon(go.transform, "FieldIcon", iconKey, new Vector2(.035f, .2f), new Vector2(.18f, .8f));
            return go;
        }

        Button MakeButton(Transform parent, string label, Vector2 min, Vector2 max, int size, Color background, Color foreground, UnityEngine.Events.UnityAction action, string iconKey = null) {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>(); image.sprite = GetRoundedControlSprite(); image.type = Image.Type.Sliced; image.color = background;
            var outline = go.AddComponent<Outline>(); outline.effectColor = new Color(1f, .72f, .22f, .22f); outline.effectDistance = new Vector2(1.2f, -1.2f);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var colors = button.colors; colors.normalColor = background; colors.highlightedColor = Color.Lerp(background, Color.white, .14f);
            colors.pressedColor = Color.Lerp(background, Color.black, .2f); colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = .12f; button.colors = colors;
            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(go.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = new Vector2(iconKey == null ? 8 : 42, 3); labelRect.offsetMax = new Vector2(-8, -3);
            var text = labelObject.GetComponent<Text>(); text.font = font; text.text = ArabicFixer.Fix(label); text.fontSize = size;
            text.color = foreground; text.alignment = TextAnchor.MiddleCenter; text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false; text.supportRichText = false;
            if (iconKey != null) MakeIcon(go.transform, "ButtonIcon", iconKey, new Vector2(.035f, .18f), new Vector2(.205f, .82f));
            return button;
        }

        void ToggleRegister() {
            registering = !registering;
            RefreshAuthMode();
        }

        void ToggleEndpointSettings() {
            settingsOpen = !settingsOpen;
            endpointFieldObject.SetActive(settingsOpen);
            saveEndpointObject.SetActive(settingsOpen);
            endpointHint.gameObject.SetActive(settingsOpen);
            settingsButton.gameObject.SetActive(!settingsOpen);
        }

        void SaveEndpoint() {
            string value = NormalizeApiBaseUrl(endpointField.text);
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)) {
                SetStatus("رابط الخادم غير صحيح. استخدم https:// أو http://");
                return;
            }
            PlayerPrefs.SetString("CSRP_API_URL", value);
            PlayerPrefs.Save();
            var auth = GetAuth(); auth.Configure(value);
            settingsOpen = false;
            endpointFieldObject.SetActive(false); saveEndpointObject.SetActive(false);
            endpointHint.gameObject.SetActive(false); settingsButton.gameObject.SetActive(true);
            SetStatus("تم حفظ رابط الخادم على هذا الجهاز.");
        }

        void Submit() {
            string id = (identifierField.text ?? "").Trim();
            string password = passwordField.text ?? "";
            if (string.IsNullOrWhiteSpace(id)) { SetStatus("أدخل البريد الإلكتروني أو رقم الهاتف."); return; }
            if (password.Length < 8) { SetStatus("كلمة المرور يجب أن تكون 8 أحرف على الأقل."); return; }
            if (registering && password != (confirmField.text ?? "")) { SetStatus("تأكيد كلمة المرور غير مطابق."); return; }
            if (!HasEndpoint()) { SetStatus("افتح إعدادات الاتصال وأدخل رابط خادم اللعبة أولاً."); return; }
            SetStatus(registering ? "جارٍ إنشاء حسابك..." : "جارٍ تسجيل الدخول...");
            var auth = GetAuth();
            if (registering) StartCoroutine(auth.Register(id, password, AfterAuth));
            else StartCoroutine(auth.Login(id, password, AfterAuth));
        }

        void Guest() {
            if (!HasEndpoint()) { SetStatus("افتح إعدادات الاتصال وأدخل رابط خادم اللعبة أولاً."); return; }
            SetStatus("جارٍ إنشاء جلسة ضيف...");
            StartCoroutine(GetAuth().Guest(AfterAuth));
        }

        bool HasEndpoint() => !string.IsNullOrWhiteSpace(endpointField != null ? NormalizeApiBaseUrl(endpointField.text) : PlayerPrefs.GetString("CSRP_API_URL", ""));

        static string NormalizeApiBaseUrl(string value) {
            value = (value ?? "").Trim().TrimEnd('/');
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri)) {
                var path = uri.AbsolutePath.TrimEnd('/');
                if (path.Equals("/auth/login", StringComparison.OrdinalIgnoreCase))
                    return uri.GetLeftPart(UriPartial.Authority);
                if (path.Equals("/auth", StringComparison.OrdinalIgnoreCase))
                    return uri.GetLeftPart(UriPartial.Authority);
            }
            return value;
        }

        AuthClient GetAuth() {
            var auth = FindFirstObjectByType<AuthClient>();
            if (auth == null) auth = new GameObject("AuthClient").AddComponent<AuthClient>();
            string url = endpointField != null ? NormalizeApiBaseUrl(endpointField.text) : PlayerPrefs.GetString("CSRP_API_URL", DefaultApiUrl);
            if (!string.IsNullOrWhiteSpace(url)) auth.Configure(url);
            return auth;
        }

        void AfterAuth(bool ok, string error) {
            if (!ok) { SetStatus("تعذر إكمال العملية: " + error); Debug.LogWarning("Authentication failed: " + error); return; }
            SetStatus("تم التحقق من الحساب. جارٍ تحميل بيانات اللاعب...");
            var auth = GetAuth();
            StartCoroutine(auth.GetMe((json, requestError) => {
                if (requestError != null) { SetStatus("تم الدخول لكن تعذر تحميل بيانات اللاعب: " + requestError); Debug.LogWarning("Server /me failed: " + requestError); return; }
                Debug.Log("Authenticated player state received from /me.");
                SetStatus("نجح الدخول. جارٍ فتح الردهة...");
                LoginMusicPlayer.StopForGameplay();
                SceneManager.LoadScene("LobbyScene");
            }));
        }

        void SetStatus(string message) {
            if (statusText != null) statusText.text = ArabicFixer.Fix(message);
            Debug.Log("[Login UI] " + message);
        }

        static void Stretch(RectTransform rect) {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }
    }
}