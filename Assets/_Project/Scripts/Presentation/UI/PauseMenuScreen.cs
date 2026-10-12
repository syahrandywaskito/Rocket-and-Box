using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menu jeda permainan: Resume, Restart, Settings, dan Main Menu.
    /// </summary>
    public class PauseMenuScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk meminta pelanjutan permainan (Resume).</summary>
        [SerializeField] private VoidEventChannel onResumeRequestedChannel;

        /// <summary>Event channel untuk meminta pengulangan ronde (Restart).</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel untuk meminta kembali ke layar Level Select (PRD 9.8, A-48).</summary>
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        [Header("UI Buttons")]

        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button levelSelectButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(HandleResumeClicked);
            if (restartButton != null) restartButton.onClick.AddListener(HandleRestartClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(HandleLevelSelectClicked);
        }

        private void Update()
        {
            // Tombol Esc menutup Pause Menu dan melanjutkan permainan (PRD 9.8, A-46)
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleResumeClicked();
            }
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResumeClicked);
            if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestartClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(HandleLevelSelectClicked);
        }

        private void HandleResumeClicked()
        {
            gameObject.SetActive(false);

            if (onResumeRequestedChannel != null)
            {
                onResumeRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
            }
        }

        private void HandleRestartClicked()
        {
            gameObject.SetActive(false);

            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
            }
        }

        private void HandleSettingsClicked()
        {
            if (screenRouter != null)
            {
                screenRouter.ShowSettings(this);
            }
        }

        private void HandleLevelSelectClicked()
        {
            gameObject.SetActive(false);

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowLevelSelect();
            }
        }
    }
}
