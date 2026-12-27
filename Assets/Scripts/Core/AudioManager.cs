using System;
using UnityEngine;

namespace GameJam.Core
{
    /// <summary>
    /// WebGL-friendly audio manager with BGM/SFX channels and safe PlayerPrefs storage.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "GameJam_Muted";
        private const string BgmVolPrefKey = "GameJam_BgmVolume";
        private const string SfxVolPrefKey = "GameJam_SfxVolume";

        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources (auto-created if left empty)")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Default Volumes")]
        [Range(0f, 1f)] [SerializeField] private float defaultBgmVolume = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float defaultSfxVolume = 0.85f;

        public bool IsMuted { get; private set; }
        public float BgmVolume { get; private set; }
        public float SfxVolume { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
            LoadPreferences();
            ApplyVolumes();
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }
        }

        public void PlayBgm(AudioClip clip, bool restartIfSame = false)
        {
            if (clip == null) return;
            if (!restartIfSame && bgmSource.clip == clip && bgmSource.isPlaying) return;

            bgmSource.clip = clip;
            bgmSource.Play();
        }

        public void StopBgm()
        {
            bgmSource.Stop();
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || IsMuted) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            ApplyVolumes();
            SavePreferences();
        }

        public void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        public void SetBgmVolume(float volume)
        {
            BgmVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
            SavePreferences();
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
            SavePreferences();
        }

        private void ApplyVolumes()
        {
            bgmSource.mute = IsMuted;
            sfxSource.mute = IsMuted;
            bgmSource.volume = BgmVolume;
            sfxSource.volume = SfxVolume;
        }

        private void LoadPreferences()
        {
            try
            {
                IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
                BgmVolume = PlayerPrefs.GetFloat(BgmVolPrefKey, defaultBgmVolume);
                SfxVolume = PlayerPrefs.GetFloat(SfxVolPrefKey, defaultSfxVolume);
            }
            catch (Exception)
            {
                // Some restricted browser iframes block localStorage access.
                IsMuted = false;
                BgmVolume = defaultBgmVolume;
                SfxVolume = defaultSfxVolume;
            }
        }

        private void SavePreferences()
        {
            try
            {
                PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
                PlayerPrefs.SetFloat(BgmVolPrefKey, BgmVolume);
                PlayerPrefs.SetFloat(SfxVolPrefKey, SfxVolume);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Ignore storage errors in restricted WebGL iframes.
            }
        }
    }
}
