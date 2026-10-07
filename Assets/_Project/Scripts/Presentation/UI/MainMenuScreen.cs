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

        private void HandlePlayClicked()
        {
            if (levelCatalog != null && levelCatalog.TotalLevels > 0)
            {
                LevelData targetLevel = levelCatalog.GetLevelData(0);
                if (onLevelSelectedChannel != null && targetLevel != null)
                {
                    onLevelSelectedChannel.RaiseEvent(targetLevel);
                }
            }

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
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
