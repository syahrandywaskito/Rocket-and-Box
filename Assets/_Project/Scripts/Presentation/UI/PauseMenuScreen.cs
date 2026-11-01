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

        /// <summary>Wadah panel menu jeda (opsional, jika ingin mengontrol visibilitas child container).</summary>
        [SerializeField] private GameObject menuContainer;

        /// <summary>Layar popup Settings terintegrasi di dalam menu pause.</summary>
        [SerializeField] private SettingsScreen settingsScreen;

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

        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }

            // Saat komponen/objek ini diaktifkan (misal oleh ScreenRouter), pastikan menuContainer juga aktif
            SetMenuActive(true);
            StartCoroutine(FocusDefaultNextFrame());
        }

        /// <summary>
        /// Memfokuskan tombol utama (Resume) saat menu Pause aktif.
        /// </summary>
        public void FocusDefaultSelectable()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            if (resumeButton != null && resumeButton.gameObject.activeInHierarchy && resumeButton.interactable)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
            else if (restartButton != null && restartButton.gameObject.activeInHierarchy && restartButton.interactable)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
            }
        }

        private System.Collections.IEnumerator FocusDefaultNextFrame()
        {
            yield return null;
            FocusDefaultSelectable();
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
            // Tombol Esc atau P menutup Pause Menu dan melanjutkan permainan (toggle unpause) (PRD 9.8, A-46)
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
            {
                // Jika popup Settings sedang terbuka, biarkan SettingsScreen yang menangani tombol Esc/Back
                if (settingsScreen != null && settingsScreen.gameObject.activeSelf)
                {
                    return;
                }

                if (resumeButton != null)
                {
                    MenuButtonJuice juice = resumeButton.GetComponent<MenuButtonJuice>();
                    if (juice != null)
                    {
                        juice.TriggerPressFeedback();
                    }
                }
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
            if (state == GameState.Paused)
            {
                SetMenuActive(true);
            }
            else
            {
                SetMenuActive(false);
            }
        }

        private void SetMenuActive(bool active)
        {
            if (menuContainer != null)
            {
                menuContainer.SetActive(active);
            }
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
            else
            {
                gameObject.SetActive(false);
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
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void HandleSettingsClicked()
        {
            if (settingsScreen != null)
            {
                settingsScreen.gameObject.SetActive(true);
            }
            else if (screenRouter != null)
            {
                screenRouter.ShowSettings(this);
            }
        }

        private void HandleLevelSelectClicked()
        {
            SetMenuActive(false);
            gameObject.SetActive(false);

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.RaiseEvent();
            }
        }
    }
}
