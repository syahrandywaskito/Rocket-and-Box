using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar pengaturan audio (slider volume Musik dan SFX) dan petunjuk rebinding tombol keyboard (PRD 9.5, ARCHITECTURE 0.15).
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan bahwa preferensi pengaturan telah berubah.</summary>
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

        /// <summary>Event channel untuk mendengarkan skema kontrol yang aktif.</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("Audio UI Elements")]

        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("UI Panels & Buttons")]

        [SerializeField] private GameObject keyboardRebindingPanel;
        [SerializeField] private Button backButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        public const string MusicVolumeKey = "Settings_MusicVolume";
        public const string SfxVolumeKey = "Settings_SfxVolume";

        public static float MusicVolume { get; private set; } = 1.0f;
        public static float SfxVolume { get; private set; } = 1.0f;

        public static bool IsMusicEnabled => MusicVolume > 0.001f;
        public static bool IsSfxEnabled => SfxVolume > 0.001f;

        private void Awake()
        {
            MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1.0f);
            SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1.0f);

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
                musicVolumeSlider.value = MusicVolume;
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.value = SfxVolume;
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }
        }

        private void OnEnable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }
        }

        private void OnDisable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }
        }

        private void OnDestroy()
        {
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBackClicked);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackClicked();
            }
        }

        private void HandleMusicVolumeChanged(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            PlayerPrefs.Save();
            NotifySettingsChanged();
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
            PlayerPrefs.Save();
            NotifySettingsChanged();
        }

        private void HandleBackClicked()
        {
            if (screenRouter != null)
            {
                screenRouter.ReturnFromSettings();
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            // Panel rebinding keyboard hanya relevan saat bermain dengan keyboard (PRD 9.6)
            if (keyboardRebindingPanel != null)
            {
                keyboardRebindingPanel.SetActive(scheme == ControlScheme.Keyboard);
            }
        }

        private void NotifySettingsChanged()
        {
            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.RaiseEvent();
            }
        }
    }
}
