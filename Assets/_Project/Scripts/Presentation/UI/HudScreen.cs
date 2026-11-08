using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Tampilan HUD dalam gameplay: nomor level, tombol Pause, tombol Restart, dan shortcut keyboard.
    /// </summary>
    public class HudScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk meminta jeda permainan (Pause).</summary>
        [SerializeField] private VoidEventChannel onPauseRequestedChannel;

        /// <summary>Event channel untuk meminta pelanjutan permainan (Resume/Unpause).</summary>
        [SerializeField] private VoidEventChannel onResumeRequestedChannel;

        /// <summary>Event channel untuk meminta pengulangan ronde (Restart).</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel untuk mendengarkan level yang dimuat.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        /// <summary>Event channel untuk mendengarkan status GameState.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel untuk mendengarkan perubahan skema kontrol (Keyboard vs Touch).</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("UI Elements")]

        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button restartButton;

        [Header("Shortcut Cues (PC Only)")]
        [Tooltip("Petunjuk tombol pintas (cue) pada tombol Pause (misal [P] / [Esc]). Nonaktif di mobile.")]
        [SerializeField] private GameObject pauseCue;

        [Tooltip("Petunjuk tombol pintas (cue) pada tombol Restart (misal [R]). Nonaktif di mobile.")]
        [SerializeField] private GameObject restartCue;

        [Header("Button Juice References (Optional)")]
        [SerializeField] private MenuButtonJuice pauseButtonJuice;
        [SerializeField] private MenuButtonJuice restartButtonJuice;

        private GameState currentGameState = GameState.Spawning;

        private void Awake()
        {
            if (pauseButton != null)
            {
                pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
                pauseButton.onClick.AddListener(RequestPause);
                if (pauseButtonJuice == null)
                {
                    pauseButtonJuice = pauseButton.GetComponent<MenuButtonJuice>();
                }
            }

            if (restartButton != null)
            {
                restartButton.navigation = new Navigation { mode = Navigation.Mode.None };
                restartButton.onClick.AddListener(RequestRestart);
                if (restartButtonJuice == null)
                {
                    restartButtonJuice = restartButton.GetComponent<MenuButtonJuice>();
                }
            }

            if (pauseCue == null && pauseButton != null)
            {
                Transform cueT = pauseButton.transform.Find("Cue");
                if (cueT != null) pauseCue = cueT.gameObject;
            }

            if (restartCue == null && restartButton != null)
            {
                Transform cueT = restartButton.transform.Find("Cue");
                if (cueT != null) restartCue = cueT.gameObject;
            }

            UpdateCueVisibility(MobileNavigationUtility.IsMobile ? ControlScheme.Touch : ControlScheme.Keyboard);
        }

        private void OnEnable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
                if (onLevelLoadedChannel.TryGetLastValue(out LevelData lastLevel) && lastLevel != null)
                {
                    HandleLevelLoaded(lastLevel);
                }
            }

            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }

            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }

            UpdateCueVisibility(MobileNavigationUtility.IsMobile ? ControlScheme.Touch : ControlScheme.Keyboard);
            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }

            if (pauseButton != null)
            {
                pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            if (restartButton != null)
            {
                restartButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            // Pastikan tidak ada tombol UI yang terpilih saat gameplay aktif agar kontrol roket (Space, WASD, Arrow) tidak bentrok
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void OnDisable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }

            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }

            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }
        }

        private void OnDestroy()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(RequestPause);
            if (restartButton != null) restartButton.onClick.RemoveListener(RequestRestart);
        }

        private void Update()
        {
            CheckKeyboardShortcuts();
        }

        /// <summary>
        /// Mengecek shortcut keyboard PC: R untuk restart, Esc atau P untuk pause (PRD 9.3). Nonaktif pada mobile.
        /// </summary>
        private void CheckKeyboardShortcuts()
        {
            if (MobileNavigationUtility.IsMobile)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                if (restartButtonJuice != null)
                {
                    restartButtonJuice.TriggerPressFeedback();
                }
                RequestRestart();
            }

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                if (currentGameState == GameState.Spawning || currentGameState == GameState.Playing)
                {
                    if (pauseButtonJuice != null)
                    {
                        pauseButtonJuice.TriggerPressFeedback();
                    }
                    RequestPause();
                }
                else if (currentGameState == GameState.Paused)
                {
                    if (pauseButtonJuice != null)
                    {
                        pauseButtonJuice.TriggerPressFeedback();
                    }
                    RequestResume();
                }
            }
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            UpdateCueVisibility(scheme);
        }

        private void UpdateCueVisibility(ControlScheme scheme)
        {
            bool isPc = (scheme == ControlScheme.Keyboard) && !MobileNavigationUtility.IsMobile;
            if (pauseCue != null) pauseCue.SetActive(isPc);
            if (restartCue != null) restartCue.SetActive(isPc);
        }

        private void HandleLevelLoaded(LevelData levelData)
        {
            if (levelTitleText != null && levelData != null)
            {
                levelTitleText.text = string.IsNullOrEmpty(levelData.LevelDisplayName) ? levelData.name : levelData.LevelDisplayName;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            currentGameState = state;
        }

        public void RequestPause()
        {
            if (onPauseRequestedChannel != null)
            {
                onPauseRequestedChannel.RaiseEvent();
            }
        }

        public void RequestResume()
        {
            if (onResumeRequestedChannel != null)
            {
                onResumeRequestedChannel.RaiseEvent();
            }
        }

        public void RequestRestart()
        {
            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }
        }
    }
}
