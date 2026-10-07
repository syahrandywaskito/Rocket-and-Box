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

        [Header("UI Controls")]

        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private GameObject keyboardRebindingPanel;
        [SerializeField] private Button backButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        public static bool IsMusicEnabled { get; private set; } = true;
        public static bool IsSfxEnabled { get; private set; } = true;

        private void Awake()
        {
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
