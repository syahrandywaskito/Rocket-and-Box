using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar pengaturan audio (Music/SFX toggle) dan petunjuk rebinding tombol keyboard.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan bahwa preferensi pengaturan telah berubah.</summary>
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

        /// <summary>Event channel untuk mendengarkan skema kontrol yang aktif.</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private TMPro.TMP_Dropdown qualityDropdown;
        [SerializeField] private Button lowQualityButton;
        [SerializeField] private Button mediumQualityButton;
        [SerializeField] private Button highQualityButton;
        [SerializeField] private GameObject keyboardRebindingPanel;
        [SerializeField] private Button backButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private const string GraphicsQualityKey = "Settings_GraphicsQuality";

        public static bool IsMusicEnabled { get; private set; } = true;
        public static bool IsSfxEnabled { get; private set; } = true;
        public static GraphicsQuality CurrentQuality { get; private set; } = GraphicsQuality.High;

        private void Awake()
        {
            CurrentQuality = (GraphicsQuality)PlayerPrefs.GetInt(GraphicsQualityKey, (int)GraphicsQuality.High);
            if (musicToggle != null)
            {
                musicToggle.isOn = IsMusicEnabled;
                musicToggle.onValueChanged.AddListener(HandleMusicToggled);
            }

            if (sfxToggle != null)
            {
                sfxToggle.isOn = IsSfxEnabled;
                sfxToggle.onValueChanged.AddListener(HandleSfxToggled);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }

            if (qualityDropdown != null)
            {
                qualityDropdown.value = (int)CurrentQuality;
                qualityDropdown.onValueChanged.AddListener(HandleQualityDropdownChanged);
            }

            if (lowQualityButton != null)
            {
                lowQualityButton.onClick.AddListener(() => SetGraphicsQuality(GraphicsQuality.Low));
            }

            if (mediumQualityButton != null)
            {
                mediumQualityButton.onClick.AddListener(() => SetGraphicsQuality(GraphicsQuality.Medium));
            }

            if (highQualityButton != null)
            {
                highQualityButton.onClick.AddListener(() => SetGraphicsQuality(GraphicsQuality.High));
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
            if (musicToggle != null) musicToggle.onValueChanged.RemoveListener(HandleMusicToggled);
            if (sfxToggle != null) sfxToggle.onValueChanged.RemoveListener(HandleSfxToggled);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBackClicked);
            if (qualityDropdown != null) qualityDropdown.onValueChanged.RemoveListener(HandleQualityDropdownChanged);
        }

        private void HandleQualityDropdownChanged(int index)
        {
            SetGraphicsQuality((GraphicsQuality)index);
        }

        /// <summary>
        /// Mengatur kualitas grafis aktif, menyimpan ke preferensi, dan menyiarkan event perubahan.
        /// </summary>
        public void SetGraphicsQuality(GraphicsQuality quality)
        {
            CurrentQuality = quality;
            PlayerPrefs.SetInt(GraphicsQualityKey, (int)quality);
            PlayerPrefs.Save();

            if (qualityDropdown != null && qualityDropdown.value != (int)quality)
            {
                qualityDropdown.value = (int)quality;
            }

            NotifySettingsChanged();
        }

        private void HandleMusicToggled(bool isOn)
        {
            IsMusicEnabled = isOn;
            NotifySettingsChanged();
        }

        private void HandleSfxToggled(bool isOn)
        {
            IsSfxEnabled = isOn;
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
