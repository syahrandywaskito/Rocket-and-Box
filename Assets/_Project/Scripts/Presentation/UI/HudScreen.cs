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

        /// <summary>Event channel untuk meminta pengulangan ronde (Restart).</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel untuk mendengarkan level yang dimuat.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        /// <summary>Event channel untuk mendengarkan status GameState.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        [Header("UI Elements")]

        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button restartButton;

        private GameState currentGameState = GameState.Spawning;

        private void Awake()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(RequestPause);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RequestRestart);
            }
        }

        private void OnEnable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }

            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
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
        /// Mengecek shortcut keyboard PC: R untuk restart, Esc atau P untuk pause (PRD 9.3).
        /// </summary>
        private void CheckKeyboardShortcuts()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                RequestRestart();
            }

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)
            {
                if (currentGameState == GameState.Spawning || currentGameState == GameState.Playing)
                {
                    RequestPause();
                }
            }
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

        public void RequestRestart()
        {
            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }
        }
    }
}
