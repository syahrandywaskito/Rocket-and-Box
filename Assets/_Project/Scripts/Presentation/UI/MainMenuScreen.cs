using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menu utama permainan berisi Play/Continue, navigasi ke Level Select, dan Settings.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk meminta pemuatan level terpilih.</summary>
        [SerializeField] private LevelDataEventChannel onLevelSelectedChannel;

        [Header("Data References")]

        /// <summary>Wadah data sesi aktif permainan.</summary>
        [SerializeField] private GameSession gameSession;

        /// <summary>Katalog seluruh level permainan.</summary>
        [SerializeField] private LevelCatalog levelCatalog;

        [Header("UI Buttons")]

        [SerializeField] private Button playButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button settingsButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private void Awake()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.AddListener(HandleLevelSelectClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(HandleSettingsClicked);
            }
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(HandlePlayClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(HandleLevelSelectClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
        }

        private void Start()
        {
            if (gameSession != null && gameSession.OpenLevelSelectOnLoad)
            {
                gameSession.OpenLevelSelectOnLoad = false;
                HandleLevelSelectClicked();
            }
        }

        private void HandlePlayClicked()
        {
            LevelData targetLevel = null;

            // Prioritaskan level terakhir dari sesi aktif jika ada
            if (gameSession != null && gameSession.CurrentLevelData != null)
            {
                targetLevel = gameSession.CurrentLevelData;
            }
            else if (levelCatalog != null && levelCatalog.TotalLevels > 0)
            {
                targetLevel = levelCatalog.GetLevelData(0);
            }

            if (targetLevel != null && onLevelSelectedChannel != null)
            {
                onLevelSelectedChannel.RaiseEvent(targetLevel);
            }
        }

        private void HandleLevelSelectClicked()
        {
            if (screenRouter != null)
            {
                screenRouter.ShowLevelSelect();
            }
        }

        private void HandleSettingsClicked()
        {
            if (screenRouter != null)
            {
                screenRouter.ShowSettings(this);
            }
        }
    }
}
