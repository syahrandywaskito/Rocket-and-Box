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

#pragma warning disable CS0649
        [System.Serializable]
        private class DirectSaveDataFallback
        {
            public int highestCompletedLevelNumber;
        }
#pragma warning restore CS0649

        private void OnEnable()
        {
            ProgressReaderScope.OnCurrentChanged += UpdatePlayButtonLabel;
            UpdatePlayButtonLabel();

            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }

            StartCoroutine(FocusDefaultNextFrame());
        }

        /// <summary>
        /// Memfokuskan tombol utama (Play/Continue) untuk navigasi keyboard/gamepad. Nonaktif pada mobile.
        /// </summary>
        public void FocusDefaultSelectable()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            if (playButton != null && playButton.gameObject.activeInHierarchy && playButton.interactable)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            }
            else if (levelSelectButton != null && levelSelectButton.gameObject.activeInHierarchy && levelSelectButton.interactable)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(levelSelectButton.gameObject);
            }
        }

        private System.Collections.IEnumerator FocusDefaultNextFrame()
        {
            yield return null;
            FocusDefaultSelectable();
        }

        private void OnDisable()
        {
            ProgressReaderScope.OnCurrentChanged -= UpdatePlayButtonLabel;
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(HandlePlayClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(HandleLevelSelectClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
        }

        private void Start()
        {
            UpdatePlayButtonLabel();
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

        private int GetHighestCompletedLevel()
        {
            IProgressReader reader = progressReader ?? ProgressReaderScope.Current;
            if (reader != null)
            {
                return reader.HighestCompletedLevelNumber;
            }

            if (PlayerPrefs.HasKey("ProjectRocket_SaveData"))
            {
                try
                {
                    string json = PlayerPrefs.GetString("ProjectRocket_SaveData", string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        var data = JsonUtility.FromJson<DirectSaveDataFallback>(json);
                        if (data != null)
                        {
                            return data.highestCompletedLevelNumber;
                        }
                    }
                }
                catch
                {
                    // Fallback aman jika parsing gagal
                }
            }

            return 0;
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

            int highestCompleted = GetHighestCompletedLevel();
            playButtonLabel.text = LevelProgression.ShouldShowContinue(highestCompleted) ? "CONTINUE" : "PLAY";
        }

        private void HandlePlayClicked()
        {
            int highestCompleted = GetHighestCompletedLevel();
            int totalLevels = levelCatalog != null ? levelCatalog.TotalLevels : 0;

            LevelData targetLevel = null;

            if (LevelProgression.ShouldShowContinue(highestCompleted))
            {
                // Continue: memuat level berikutnya yang terbuka (atau level terakhir jika semua telah tamat)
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

            // Fallback ke level pertama katalog jika target masih belum ditentukan
            if (targetLevel == null && levelCatalog != null && totalLevels > 0)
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
