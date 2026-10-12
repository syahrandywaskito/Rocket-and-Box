using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menu jeda permainan: Resume, Restart, Settings, dan Level Select (PRD 9.8, ARCHITECTURE 9.6).
    /// </summary>
    public class PauseMenuScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk mendengarkan perubahan status permainan.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel untuk meminta pelanjutan permainan (Resume).</summary>
        [SerializeField] private VoidEventChannel onResumeRequestedChannel;

        /// <summary>Event channel untuk meminta pengulangan ronde (Restart).</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel untuk meminta kembali ke layar Level Select (PRD 9.8, A-48).</summary>
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        [Header("UI Panels")]

        /// <summary>Wadah panel menu jeda (jika ada, diaktifkan/dinonaktifkan tanpa mematikan GameObject root).</summary>
        [SerializeField] private GameObject menuContainer;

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

        /// <summary>True setelah Start; membedakan aktivasi pertama scene dari aktivasi ulang oleh ScreenRouter saat Paused.</summary>
        private bool started;

        private void Start()
        {
            started = true;
        }

        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }

            // ScreenRouter hanya mengaktifkan ulang objek ini saat Paused (event Paused terlewat karena objek nonaktif)
            if (started)
            {
                SetMenuActive(true);
            }
        }

        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }
        }

        private void Update()
        {
            if (!IsMenuActive())
            {
                return;
            }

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

        private void HandleGameStateChanged(GameState state)
        {
            SetMenuActive(state == GameState.Paused);
        }

        private void SetMenuActive(bool active)
        {
            if (menuContainer != null)
            {
                menuContainer.SetActive(active);
            }
            else
            {
                gameObject.SetActive(active);
            }
        }

        private bool IsMenuActive()
        {
            return menuContainer != null ? menuContainer.activeSelf : gameObject.activeSelf;
        }

        private void HandleResumeClicked()
        {
            SetMenuActive(false);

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
            SetMenuActive(false);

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
            SetMenuActive(false);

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
