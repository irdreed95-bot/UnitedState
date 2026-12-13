using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CorruptStateRP
{
    public sealed class AdaptiveGraphicsController : MonoBehaviour
    {
        public enum Preset { Auto, Low, Medium, High, Ultra }
        static AdaptiveGraphicsController instance;
        public static Preset CurrentPreset { get; private set; } = Preset.Auto;
        public static int PreviewResolution { get; private set; } = 512;
        public static string CurrentLabel => CurrentPreset == Preset.Auto ? "تلقائي" : CurrentPreset.ToString();

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ApplySavedOrAutomatic();
        }

        public static AdaptiveGraphicsController Ensure()
        {
            if (instance != null) return instance;
            instance = FindFirstObjectByType<AdaptiveGraphicsController>();
            if (instance != null) return instance;
            return new GameObject("AdaptiveGraphicsController").AddComponent<AdaptiveGraphicsController>();
        }

        public void CyclePreset()
        {
            var next = CurrentPreset == Preset.Auto ? Preset.Low :
                CurrentPreset == Preset.Low ? Preset.Medium :
                CurrentPreset == Preset.Medium ? Preset.High :
                CurrentPreset == Preset.High ? Preset.Ultra : Preset.Auto;
            CurrentPreset = next;
            PlayerPrefs.SetString("CSRP_GRAPHICS_PRESET", next.ToString().ToLowerInvariant());
            PlayerPrefs.Save();
            Apply(next == Preset.Auto ? DetectDevicePreset() : next);
        }

        void ApplySavedOrAutomatic()
        {
            var saved = PlayerPrefs.GetString("CSRP_GRAPHICS_PRESET", "auto").ToLowerInvariant();
            if (!System.Enum.TryParse(saved, true, out Preset requested)) requested = Preset.Auto;
            CurrentPreset = requested;
            Apply(requested == Preset.Auto ? DetectDevicePreset() : requested);
        }

        static Preset DetectDevicePreset()
        {
            int ram = SystemInfo.systemMemorySize;
            int gpu = SystemInfo.graphicsMemorySize;
            int cores = SystemInfo.processorCount;
            if (ram < 4500 || cores <= 4 || (gpu > 0 && gpu < 1200)) return Preset.Low;
            if (ram >= 12000 && cores >= 8 && gpu >= 5000) return Preset.Ultra;
            if (ram >= 7500 && cores >= 6 && (gpu == 0 || gpu >= 2500)) return Preset.High;
            return Preset.Medium;
        }

        static void Apply(Preset quality)
        {
            int targetFps;
            float scale, shadowDistance, lodBias;
            int textureLimit, msaa, preview;
            UnityEngine.ShadowResolution shadowResolution;
            switch (quality)
            {
                case Preset.Low:
                    targetFps = 30; scale = .70f; shadowDistance = 28f; lodBias = .75f;
                    textureLimit = 2; msaa = 0; preview = 384; shadowResolution = UnityEngine.ShadowResolution.Low; break;
                case Preset.Medium:
                    targetFps = 45; scale = .82f; shadowDistance = 55f; lodBias = 1f;
                    textureLimit = 1; msaa = 2; preview = 512; shadowResolution = UnityEngine.ShadowResolution.Medium; break;
                case Preset.High:
                    targetFps = 60; scale = 1f; shadowDistance = 90f; lodBias = 1.5f;
                    textureLimit = 0; msaa = 4; preview = 768; shadowResolution = UnityEngine.ShadowResolution.High; break;
                case Preset.Ultra:
                    targetFps = 60; scale = 1f; shadowDistance = 140f; lodBias = 2f;
                    textureLimit = 0; msaa = 4; preview = 1024; shadowResolution = UnityEngine.ShadowResolution.VeryHigh; break;
                default:
                    targetFps = 45; scale = .82f; shadowDistance = 55f; lodBias = 1f;
                    textureLimit = 1; msaa = 2; preview = 512; shadowResolution = UnityEngine.ShadowResolution.Medium; break;
            }

            Application.targetFrameRate = targetFps;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = quality == Preset.Low ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All;
            QualitySettings.shadowResolution = shadowResolution;
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.lodBias = lodBias;
            QualitySettings.maximumLODLevel = quality == Preset.Low ? 1 : 0;
            QualitySettings.antiAliasing = msaa;
            QualitySettings.masterTextureLimit = textureLimit;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = quality == Preset.Low ? 192 : quality == Preset.Medium ? 384 : 768;

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                pipeline.renderScale = scale;
                pipeline.shadowDistance = shadowDistance;
            }
            PreviewResolution = preview;
            Debug.Log("[AdaptiveGraphics] " + quality + " | RAM " + SystemInfo.systemMemorySize +
                "MB | GPU " + SystemInfo.graphicsMemorySize + "MB | cores " + SystemInfo.processorCount +
                " | render scale " + scale + " | target FPS " + targetFps);
        }
    }
}