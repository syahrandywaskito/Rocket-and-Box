using System.Collections.Generic;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar pemilihan level dengan grid 5x3 ubin bernomor dan navigasi halaman.
    /// </summary>
    public class LevelSelectScreen : MonoBehaviour
    {
        private const int TilesPerPage = 15;

        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan level yang dipilih pemain.</summary>
        [SerializeField] private LevelDataEventChannel onLevelSelectedChannel;

        [Header("Data References")]

        /// <summary>Katalog seluruh level permainan.</summary>
        [SerializeField] private LevelCatalog levelCatalog;

        [Header("UI Grid & Components")]

        [SerializeField] private Transform tilesParent;
        [SerializeField] private LevelTileView tilePrefab;
        [SerializeField] private LevelSelectPager pager;
        [SerializeField] private Button backButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private readonly List<LevelTileView> activeTiles = new List<LevelTileView>(TilesPerPage);
        private int currentPageIndex;
        private IProgressReader progressReader;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }

            if (pager != null)
            {
                pager.OnPrevClicked += HandlePrevPage;
                pager.OnNextClicked += HandleNextPage;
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
            ProgressReaderScope.OnCurrentChanged += RefreshGrid;
            RefreshGrid();
        }

        private void OnDisable()
        {
            ProgressReaderScope.OnCurrentChanged -= RefreshGrid;
        }

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(HandleBackClicked);
            if (pager != null)
            {
                pager.OnPrevClicked -= HandlePrevPage;
                pager.OnNextClicked -= HandleNextPage;
            }
        }

        private void HandleBackClicked()
        {
            if (screenRouter != null)
            {
                screenRouter.ShowMainMenu();
            }
        }

        private void HandlePrevPage()
        {
            if (currentPageIndex > 0)
            {
                currentPageIndex--;
                RefreshGrid();
            }
        }

        private void HandleNextPage()
        {
            int totalLevels = levelCatalog != null ? levelCatalog.TotalLevels : 0;
            int totalPages = Mathf.CeilToInt((float)totalLevels / TilesPerPage);
            if (currentPageIndex < totalPages - 1)
            {
                currentPageIndex++;
                RefreshGrid();
            }
        }

        /// <summary>
        /// Mengaitkan penyedia pembaca progress (IProgressReader) untuk menampilkan status terkunci/terbuka/selesai pada grid (A-55).
        /// </summary>
        /// <param name="reader">Instance pembaca progress.</param>
        public void BindProgressReader(IProgressReader reader)
        {
            progressReader = reader;
            RefreshGrid();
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
        /// Mengisi ubin-ubin grid sesuai halaman yang sedang aktif.
        /// </summary>
        public void RefreshGrid()
        {
            int totalLevels = levelCatalog != null ? levelCatalog.TotalLevels : 0;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)totalLevels / TilesPerPage));

            if (pager != null)
            {
                pager.UpdatePageInfo(currentPageIndex, totalPages);
            }

            if (tilesParent == null || tilePrefab == null || levelCatalog == null)
            {
                return;
            }

            int startIndex = currentPageIndex * TilesPerPage;
            int endIndex = Mathf.Min(startIndex + TilesPerPage, totalLevels);

            // Pastikan jumlah instance tile mencukupi
            while (activeTiles.Count < TilesPerPage)
            {
                LevelTileView newTile = Instantiate(tilePrefab, tilesParent);
                activeTiles.Add(newTile);
            }

            int highestCompleted = GetHighestCompletedLevel();

            for (int i = 0; i < TilesPerPage; i++)
            {
                int levelIndex = startIndex + i;
                LevelTileView tile = activeTiles[i];

                if (levelIndex < endIndex)
                {
                    tile.gameObject.SetActive(true);
                    LevelData data = levelCatalog.GetLevelData(levelIndex);

                    LevelTileStatus status = LevelProgression.GetLevelStatus(levelIndex, highestCompleted);
                    tile.Bind(data, levelIndex, status, HandleTileSelected);
                }
                else
                {
                    tile.gameObject.SetActive(false);
                }
            }
        }

        private void HandleTileSelected(LevelData selectedLevel)
        {
            if (onLevelSelectedChannel != null && selectedLevel != null)
            {
                onLevelSelectedChannel.RaiseEvent(selectedLevel);
            }
        }
    }
}
