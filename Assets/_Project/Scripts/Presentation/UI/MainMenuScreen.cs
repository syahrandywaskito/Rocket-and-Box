using ProjectRocket.Core;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menu utama permainan berisi Play/Continue, navigasi ke Level Select, dan Settings (PRD 8.1, ARCHITECTURE 7.3 & 9.2).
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

        [Header("UI Buttons & Labels")]

        [SerializeField] private Button playButton;
        [SerializeField] private TextMeshProUGUI playButtonLabel;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button settingsButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private IProgressReader progressReader;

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

        private void OnEnable()
        {
            UpdatePlayButtonLabel();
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

        /// <summary>
        /// Mengaitkan penyedia pembaca progress (IProgressReader) untuk menentukan label dan target tombol utama (A-55).
        /// </summary>
        /// <param name="reader">Instance pembaca progress.</param>
        public void BindProgressReader(IProgressReader reader)
        {
            progressReader = reader;
            UpdatePlayButtonLabel();
        }

        /// <summary>
        /// Memperbarui teks tombol utama menjadi PLAY jika belum ada level selesai, atau CONTINUE jika sudah ada (PRD 8.1, A-53).
        /// </summary>
        public void UpdatePlayButtonLabel()
        {
            if (playButtonLabel == null)
            {
                return;
            }

            IProgressReader reader = progressReader ?? ProgressReaderScope.Current;
            int highestCompleted = reader != null ? reader.HighestCompletedLevelNumber : 0;

            playButtonLabel.text = LevelProgression.ShouldShowContinue(highestCompleted) ? "CONTINUE" : "PLAY";
        }

        private void HandlePlayClicked()
        {
            IProgressReader reader = progressReader ?? ProgressReaderScope.Current;
            int highestCompleted = reader != null ? reader.HighestCompletedLevelNumber : 0;
            int totalLevels = levelCatalog != null ? levelCatalog.TotalLevels : 0;

            LevelData targetLevel = null;

            if (LevelProgression.ShouldShowContinue(highestCompleted))
            {
                // Sesuai PRD 8.1 & A-53: Jika semua level sudah selesai, membuka Level Select
                if (LevelProgression.IsAllLevelsCompleted(highestCompleted, totalLevels))
                {
                    if (screenRouter != null)
                    {
                        screenRouter.ShowLevelSelect();
                    }
                    return;
                }

                // Continue: memuat level berikutnya yang terbuka
                int targetIndex = LevelProgression.GetContinueTargetLevelIndex(highestCompleted, totalLevels);
                if (levelCatalog != null && targetIndex >= 0 && targetIndex < totalLevels)
                {
                    targetLevel = levelCatalog.GetLevelData(targetIndex);
                }
            }
            else
            {
                // Play: mulai dari level 1
                if (levelCatalog != null && totalLevels > 0)
                {
                    targetLevel = levelCatalog.GetLevelData(0);
                }
            }

            // Fallback ke level aktif dari sesi jika ada dan belum ditentukan
            if (targetLevel == null && gameSession != null && gameSession.CurrentLevelData != null)
            {
                targetLevel = gameSession.CurrentLevelData;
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
