using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using CorruptStateRP.Auth;
using CorruptStateRP.UI;

namespace CorruptStateRP.Lobby {
    public sealed class PostLoginFlow : MonoBehaviour {
        Font font;
        Canvas canvas;
        RectTransform safe;
        GameObject panel;
        GameObject characterPreview;
        Camera previewCamera;
        RenderTexture previewTexture;
        GameObject previewLight;
        string apiUrl;
        bool characterReady;
        Text serverStatsText;
        string selectedServerId = "valor";

        public void Begin() {
            AdaptiveGraphicsController.Ensure();
            var auth = FindFirstObjectByType<AuthClient>();
            apiUrl = auth != null ? auth.ApiBaseUrl : PlayerPrefs.GetString("CSRP_API_URL", "");
            BuildCanvas();
            ShowServerSelection();
        }

        void BuildCanvas() {
            if (FindFirstObjectByType<EventSystem>() == null) {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("PostLoginFlowCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var bg = Image(go.transform, "CityBackground", Vector2.zero, Vector2.one, Color.white);
            bg.sprite = Resources.Load<Sprite>("Art/LoginBackground");
            bg.preserveAspect = false;
            bg.raycastTarget = false;
            Image(go.transform, "DarkCinematicOverlay", Vector2.zero, Vector2.one, new Color(.012f,.018f,.03f,.76f)).raycastTarget = false;
            var safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaPanel));
            safeGo.transform.SetParent(go.transform, false);
            safe = safeGo.GetComponent<RectTransform>();
            Stretch(safe);
            Text(safe, "CORRUPT STATE RP", new Vector2(.04f,.89f), new Vector2(.48f,.98f), 32, Gold, TextAnchor.MiddleLeft, true);
            Text(safe, "ROLEPLAY  •  OPEN WORLD  •  REAL LIFE", new Vector2(.04f,.855f), new Vector2(.55f,.90f), 15, new Color(.78f,.81f,.86f), TextAnchor.MiddleLeft, true);
        }

        void ShowServerSelection() {
            ClearPanel();
            panel = Card(safe, new Vector2(.055f,.105f), new Vector2(.945f,.865f));
            Text(panel.transform, "تحديد الخادم", new Vector2(.04f,.87f), new Vector2(.96f,.98f), 36, Gold, TextAnchor.MiddleCenter, true);
            Text(panel.transform, "اختر العالم الذي تريد اللعب فيه", new Vector2(.04f,.80f), new Vector2(.96f,.89f), 19, Color.white, TextAnchor.MiddleCenter, false);

            // Server directory: only real, configured worlds are displayed. VALOR is the first live world.
            var grid = new GameObject("ServerGrid", typeof(RectTransform));
            grid.transform.SetParent(panel.transform, false);
            var gridRect = grid.GetComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(.055f,.27f);
            gridRect.anchorMax = new Vector2(.945f,.76f);
            gridRect.offsetMin = gridRect.offsetMax = Vector2.zero;

            var serverCard = Card(grid.transform, new Vector2(.005f,.08f), new Vector2(.245f,.94f));
            var art = Image(serverCard.transform, "ServerArtwork", Vector2.zero, Vector2.one, Color.white);
            art.sprite = Resources.Load<Sprite>("Art/LoginBackground");
            art.preserveAspect = false;
            art.color = new Color(.55f,.62f,.72f,.42f);
            var shade = Image(serverCard.transform, "ServerArtworkShade", Vector2.zero, Vector2.one, new Color(.015f,.02f,.03f,.60f));
            shade.raycastTarget = false;
            Image(serverCard.transform, "SelectedAccent", new Vector2(0,.02f), new Vector2(.025f,.98f), Gold).raycastTarget = false;
            Text(serverCard.transform, "VALOR", new Vector2(.10f,.57f), new Vector2(.94f,.90f), 29, Color.white, TextAnchor.MiddleRight, true);
            Text(serverCard.transform, "العالم الرسمي", new Vector2(.10f,.40f), new Vector2(.94f,.60f), 17, Gold, TextAnchor.MiddleRight, true);
            serverStatsText = Text(serverCard.transform, "جارٍ فحص حالة الخادم...", new Vector2(.08f,.10f), new Vector2(.94f,.40f), 15, Color.white, TextAnchor.MiddleRight, false);
            Button(serverCard.transform, "اختيار الخادم", new Vector2(.12f,.015f), new Vector2(.88f,.17f), 15, true, () => {
                selectedServerId = "valor";
                PlayerPrefs.SetString("CSRP_SELECTED_SERVER_ID", selectedServerId);
                PlayerPrefs.Save();
            });

            Text(panel.transform, "VALOR  •  خادم رسمي", new Vector2(.28f,.48f), new Vector2(.94f,.66f), 27, Color.white, TextAnchor.MiddleRight, true);
            Text(panel.transform, "اختر بطاقة العالم ثم اضغط لعب للمتابعة إلى اختيار الشخصية.", new Vector2(.28f,.35f), new Vector2(.94f,.50f), 18, new Color(.78f,.81f,.86f), TextAnchor.MiddleRight, false);
            Button(panel.transform, "لعب", new Vector2(.36f,.105f), new Vector2(.64f,.235f), 24, !string.IsNullOrWhiteSpace(apiUrl), () => {
                PlayerPrefs.SetString("CSRP_SELECTED_SERVER_ID", selectedServerId);
                PlayerPrefs.SetString("CSRP_SELECTED_SERVER_URL", apiUrl);
                PlayerPrefs.Save();
                ShowCharacterSelection();
            });
            Text(panel.transform, "الاتصال بالخادم يتم تلقائياً من داخل اللعبة", new Vector2(.25f,.035f), new Vector2(.75f,.105f), 14, new Color(.67f,.70f,.76f), TextAnchor.MiddleCenter, false);
            if (!string.IsNullOrWhiteSpace(apiUrl)) StartCoroutine(RefreshServerDirectory());
        }

        IEnumerator RefreshServerDirectory() {
            using (var request = UnityWebRequest.Get(apiUrl.TrimEnd('/') + "/servers")) {
                request.timeout = 12;
                yield return request.SendWebRequest();
                if (serverStatsText == null) yield break;
                if (request.result != UnityWebRequest.Result.Success) {
                    serverStatsText.text = ArabicFixer.Fix("حالة الخادم غير متاحة حالياً");
                    yield break;
                }
                var directory = JsonUtility.FromJson<ServerDirectoryResponse>(request.downloadHandler.text);
                if (directory == null || directory.servers == null || directory.servers.Length == 0) {
                    serverStatsText.text = ArabicFixer.Fix("الخادم غير متاح");
                    yield break;
                }
                var valor = Array.Find(directory.servers, x => x != null && x.id == "valor");
                if (valor == null) {
                    serverStatsText.text = ArabicFixer.Fix("الخادم غير متاح");
                    yield break;
                }
                serverStatsText.text = ArabicFixer.Fix((valor.status == "online" ? "● متصل" : "● متوقف") + "\\n" + valor.players + " لاعب متصل");
                serverStatsText.color = valor.status == "online" ? new Color(.32f,1f,.55f) : new Color(1f,.38f,.32f);
            }
        }

        [Serializable] sealed class ServerDirectoryResponse { public ServerDirectoryEntry[] servers; }
        [Serializable] sealed class ServerDirectoryEntry { public string id; public string name; public string status; public int players; public int capacity; }
        void ShowCharacterSelection() {
            ClearPanel();
            var creator = gameObject.AddComponent<CharacterCreationScreen>();
            creator.Begin(safe);
        }

        IEnumerator PlayCinematicTransition() {
            ClearPanel();
            var cinematic = Card(safe, new Vector2(.18f,.22f), new Vector2(.82f,.78f));
            Text(cinematic.transform, "CORRUPT STATE RP", new Vector2(.08f,.55f), new Vector2(.92f,.78f), 46, Gold, TextAnchor.MiddleCenter, true);
            Text(cinematic.transform, "مدينتك تنتظرك...", new Vector2(.08f,.34f), new Vector2(.92f,.56f), 30, Color.white, TextAnchor.MiddleCenter, true);
            Text(cinematic.transform, "جارٍ تجهيز عالمك وحفظ اختياراتك", new Vector2(.08f,.20f), new Vector2(.92f,.36f), 18, new Color(.78f,.81f,.86f), TextAnchor.MiddleCenter, false);
            yield return new WaitForSeconds(3.2f);
            PlayerPrefs.SetInt("CSRP_POST_LOGIN_SETUP_DONE", 1);
            PlayerPrefs.Save();
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (previewLight != null) Destroy(previewLight);
            if (characterPreview != null) Destroy(characterPreview);
            if (previewTexture != null) { previewTexture.Release(); Destroy(previewTexture); }
            SceneManager.LoadScene("LobbyScene");
        }

        void ClearPanel() {
            if (panel != null) Destroy(panel);
            panel = null;
        }

        GameObject Card(Transform parent, Vector2 min, Vector2 max) {
            var go = new GameObject("PremiumCard", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            go.GetComponent<Image>().color = new Color(.025f,.035f,.052f,.96f);
            return go;
        }

        Image Image(Transform parent, string name, Vector2 min, Vector2 max, Color color) {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>(); image.color=color; return image;
        }

        Text Text(Transform parent,string value,Vector2 min,Vector2 max,int size,Color color,TextAnchor alignment,bool bold) {
            var go=new GameObject("Text",typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=new Vector2(10,5); rect.offsetMax=new Vector2(-10,-5);
            var t=go.GetComponent<Text>(); t.font=font; t.text=ArabicFixer.Fix(value); t.fontSize=size; t.color=color; t.alignment=alignment; t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; t.supportRichText=false; t.raycastTarget=false;
            return t;
        }

        void Button(Transform parent,string label,Vector2 min,Vector2 max,int size,bool enabled,UnityEngine.Events.UnityAction action) {
            var go=new GameObject("Button_"+label,typeof(RectTransform),typeof(Image),typeof(Button)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>(); image.color=enabled?Gold:new Color(.18f,.19f,.21f,1f);
            var button=go.GetComponent<Button>(); button.targetGraphic=image; button.interactable=enabled; button.onClick.AddListener(action);
            var colors=button.colors; colors.normalColor=image.color; colors.highlightedColor=Color.Lerp(image.color,Color.white,.12f); colors.pressedColor=Color.Lerp(image.color,Color.black,.18f); button.colors=colors;
            Text(go.transform,label,new Vector2(.02f,.04f),new Vector2(.98f,.96f),size,enabled?new Color(.035f,.04f,.05f):new Color(.58f,.60f,.63f),TextAnchor.MiddleCenter,true);
        }

        static void Stretch(RectTransform r) { r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; }
        static Color Gold => new Color(1f,.72f,.20f,1f);
    }
}