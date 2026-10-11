using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.UI;
using UnityEngine;

namespace ProjectRocket.Presentation.Audio
{
    /// <summary>
    /// Memutar musik latar dan efek suara (SFX) berdasarkan sinyal event permainan dan preferensi pengaturan.
    /// Mendukung pembukaan audio browser WebGL pada interaksi pertama (PRD 9.2 & 10.3).
    /// </summary>
    public class AudioPlayer : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk mendengarkan masukan kontrol roket (suara mesin thruster).</summary>
        [SerializeField] private RocketControlInputEventChannel onControlInputChangedChannel;

        /// <summary>Event channel saat roket hancur (SFX crash / ledakan).</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        /// <summary>Event channel saat level selesai (SFX win).</summary>
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        /// <summary>Event channel saat pengaturan audio diubah pemain.</summary>
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

        [Header("Audio Sources")]

        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource thrusterSource;

        [Header("Audio Clips")]

        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip crashClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip thrusterLoopClip;

        private bool isAudioUnlocked;

        private void Awake()
        {
            ApplySettings();
        }

        private void Start()
        {
            if (bgmSource != null && bgmClip != null)
            {
                bgmSource.clip = bgmClip;
                bgmSource.loop = true;
                if (SettingsScreen.IsMusicEnabled)
                {
                    bgmSource.Play();
                }
            }

            if (thrusterSource != null && thrusterLoopClip != null)
            {
                thrusterSource.clip = thrusterLoopClip;
                thrusterSource.loop = true;
            }
        }

        private void OnEnable()
        {
            if (onControlInputChangedChannel != null)
            {
                onControlInputChangedChannel.OnEventRaised += HandleControlInputChanged;
            }

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised += HandleLevelCompleted;
            }

            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised += HandleSettingsChanged;
            }
        }

        private void OnDisable()
        {
            if (onControlInputChangedChannel != null)
            {
                onControlInputChangedChannel.OnEventRaised -= HandleControlInputChanged;
            }

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised -= HandleLevelCompleted;
            }

            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised -= HandleSettingsChanged;
            }
        }

        /// <summary>
        /// Membuka audio browser WebGL pada saat klik interaksi pertama (StartScreen).
        /// </summary>
        public void UnlockAudio()
        {
            if (isAudioUnlocked)
            {
                return;
            }

            isAudioUnlocked = true;
            if (bgmSource != null && SettingsScreen.IsMusicEnabled && !bgmSource.isPlaying)
            {
                bgmSource.Play();
            }
        }

        private void HandleControlInputChanged(RocketControlInput input)
        {
            if (thrusterSource == null || !SettingsScreen.IsSfxEnabled)
            {
                return;
            }

            if (input.Thrust)
            {
                if (!thrusterSource.isPlaying)
                {
                    thrusterSource.Play();
                }
            }
            else
            {
                if (thrusterSource.isPlaying)
                {
                    thrusterSource.Stop();
                }
            }
        }

        private void HandleRocketDestroyed()
        {
            if (thrusterSource != null && thrusterSource.isPlaying)
            {
                thrusterSource.Stop();
            }

            PlayOneShot(crashClip);
        }

        private void HandleLevelCompleted()
        {
            if (thrusterSource != null && thrusterSource.isPlaying)
            {
                thrusterSource.Stop();
            }

            PlayOneShot(winClip);
        }

        private void HandleSettingsChanged()
        {
            ApplySettings();
        }

        private void ApplySettings()
        {
            float musicVolume = SettingsScreen.MusicVolume;
            float sfxVolume = SettingsScreen.SfxVolume;

            if (bgmSource != null)
            {
                bgmSource.volume = musicVolume;
                bgmSource.mute = musicVolume <= 0.001f;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = sfxVolume;
                sfxSource.mute = sfxVolume <= 0.001f;
            }

            if (thrusterSource != null)
            {
                thrusterSource.volume = sfxVolume;
                thrusterSource.mute = sfxVolume <= 0.001f;
            }
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && sfxSource != null && SettingsScreen.IsSfxEnabled)
            {
                sfxSource.PlayOneShot(clip, SettingsScreen.SfxVolume);
            }
        }
    }
}
