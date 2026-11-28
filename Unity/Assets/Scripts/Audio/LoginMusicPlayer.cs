using UnityEngine;

namespace CorruptStateRP.Audio {
    public sealed class LoginMusicPlayer : MonoBehaviour {
        static LoginMusicPlayer instance;
        AudioSource source;

        public static void PlayForLogin() {
            if (instance == null) {
                var existing = FindFirstObjectByType<LoginMusicPlayer>();
                if (existing != null) instance = existing;
                else {
                    var host = new GameObject("CorruptState_LoginMusic");
                    instance = host.AddComponent<LoginMusicPlayer>();
                    DontDestroyOnLoad(host);
                }
            }
            instance.Play();
        }

        void Awake() {
            if (instance != null && instance != this) {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = PlayerPrefs.GetFloat("CSRP_LOGIN_MUSIC_VOLUME", 0.75f);
            source.spatialBlend = 0f;
        }

        void Play() {
            if (source == null) Awake();
            if (source == null || source.isPlaying) return;
            var clip = Resources.Load<AudioClip>("Audio/CEO-LoginTheme");
            if (clip == null) {
                Debug.LogError("Login music missing: place CEO-LoginTheme.mp3 at Assets/Resources/Audio/CEO-LoginTheme.mp3");
                return;
            }
            source.clip = clip;
            source.loop = true;
            source.Play();
            Debug.Log("CORRUPT STATE RP login music started (loop enabled).");
        }

        public static void StopForGameplay() {
            if (instance == null) return;
            if (instance.source != null) instance.source.Stop();
            Destroy(instance.gameObject);
            instance = null;
        }

        public static void SetMuted(bool muted) {
            if (instance == null || instance.source == null) return;
            instance.source.mute = muted;
        }

        public static void SetVolume(float volume) {
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("CSRP_LOGIN_MUSIC_VOLUME", volume);
            PlayerPrefs.Save();
            if (instance != null && instance.source != null) instance.source.volume = volume;
        }
    }
}