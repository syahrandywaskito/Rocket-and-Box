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
        private int currentAreaIndex;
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
            public List<int> completedLevelNumbers;
            public List<string> completedLevelKeys;
        }
#pragma warning restore CS0649

        private void OnEnable()
        {
            ProgressReaderScope.OnCurrentChanged += RefreshGrid;
            AutoSelectLatestUnlockedArea();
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

        private void AutoSelectLatestUnlockedArea()
        {
            if (levelCatalog != null && levelCatalog.TotalAreas > 0)
            {
                int targetArea = 0;
                for (int a = 0; a < levelCatalog.TotalAreas; a++)
                {
                    var area = levelCatalog.GetArea(a);
                    if (area == null) break;
                    targetArea = a;
                    int completed = GetCompletedLevelCountInArea(area);
                    if (!LevelProgression.CanUnlockNextArea(completed, area.RequiredLevelsToUnlockNext))
                    {
                        break;
                    }
                }
                currentAreaIndex = targetArea;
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
            if (levelCatalog != null && levelCatalog.TotalAreas > 0)
            {
                if (currentAreaIndex > 0)
                {
                    currentAreaIndex--;
                    RefreshGrid();
                }
                return;
            }

            if (currentPageIndex > 0)
            {
                currentPageIndex--;
                RefreshGrid();
            }
        }

        private void HandleNextPage()
        {
            if (levelCatalog != null && levelCatalog.TotalAreas > 0)
            {
                int totalAreas = levelCatalog.TotalAreas;
                if (currentAreaIndex < totalAreas - 1)
                {
                    var area = levelCatalog.GetArea(currentAreaIndex);
                    int completed = GetCompletedLevelCountInArea(area);
                    int req = area != null ? area.RequiredLevelsToUnlockNext : LevelProgression.DefaultRequiredLevelsToUnlockNextArea;
                    if (LevelProgression.CanUnlockNextArea(completed, req))
                    {
                        currentAreaIndex++;
                        RefreshGrid();
                    }
                }
                return;
            }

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

        private bool IsLevelCompleted(LevelData levelData)
        {
            if (levelData == null) return false;

            IProgressReader reader = progressReader ?? ProgressReaderScope.Current;
            if (reader != null)
            {
                if (reader.IsLevelKeyCompleted(levelData.FormattedLevelLabel)) return true;
                if (reader.IsLevelCompleted(levelData.LevelNumber)) return true;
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
                            if (data.completedLevelKeys != null && data.completedLevelKeys.Contains(levelData.FormattedLevelLabel)) return true;
                            if (data.completedLevelNumbers != null && data.completedLevelNumbers.Contains(levelData.LevelNumber)) return true;
                            if (levelData.LevelNumber <= data.highestCompletedLevelNumber && data.highestCompletedLevelNumber > 0) return true;
                        }
                    }
                }
                catch
                {
                    // Fallback aman jika parsing gagal
                }
            }

            int highestCompleted = GetHighestCompletedLevel();
            return levelData.LevelNumber <= highestCompleted && highestCompleted > 0;
        }

        private int GetCompletedLevelCountInArea(AreaData area)
        {
            if (area == null) return 0;
            int count = 0;
            for (int i = 0; i < area.TotalLevels; i++)
            {
                if (IsLevelCompleted(area.GetLevelData(i)))
                {
                    count++;
                }
            }
            return count;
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
        /// Mengisi ubin-ubin grid sesuai area/halaman yang sedang aktif.
        /// </summary>
        public void RefreshGrid()
        {
            if (tilesParent == null || tilePrefab == null || levelCatalog == null)
            {
                return;
            }

            // Mode 1: Struktur Area-Based (PRD v0.37)
            if (levelCatalog.TotalAreas > 0)
            {
                AreaData area = levelCatalog.GetArea(currentAreaIndex);
                if (area == null) return;

                int completedCount = GetCompletedLevelCountInArea(area);
                bool canUnlockNext = LevelProgression.CanUnlockNextArea(completedCount, area.RequiredLevelsToUnlockNext);

                if (pager != null)
                {
                    pager.UpdateAreaInfo(currentAreaIndex, levelCatalog.TotalAreas, area.AreaDisplayName, canUnlockNext);
                }

                bool isAreaUnlocked = LevelProgression.IsAreaUnlocked(
                    currentAreaIndex, 
                    a => GetCompletedLevelCountInArea(levelCatalog.GetArea(a)), 
                    area.RequiredLevelsToUnlockNext);

                int totalTilesInArea = area.TotalLevels;

                while (activeTiles.Count < totalTilesInArea)
                {
                    LevelTileView newTile = Instantiate(tilePrefab, tilesParent);
                    activeTiles.Add(newTile);
                }

                for (int i = 0; i < activeTiles.Count; i++)
                {
                    LevelTileView tile = activeTiles[i];
                    if (i < totalTilesInArea)
                    {
                        tile.gameObject.SetActive(true);
                        LevelData data = area.GetLevelData(i);
                        LevelTileStatus status = LevelProgression.GetLevelStatusInArea(
                            i, 
                            idx => IsLevelCompleted(area.GetLevelData(idx)), 
                            isAreaUnlocked);

                        string label = data != null ? data.FormattedLevelLabel : $"{currentAreaIndex + 1}-{i + 1}";
                        tile.Bind(data, i, status, HandleTileSelected, label);
                    }
                    else
                    {
                        tile.gameObject.SetActive(false);
                    }
                }
                return;
            }

            // Mode 2: Fallback Flat Pagination (Legacy)
            int totalLevels = levelCatalog.TotalLevels;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)totalLevels / TilesPerPage));

            if (pager != null)
            {
                pager.UpdatePageInfo(currentPageIndex, totalPages);
            }

            int startIndex = currentPageIndex * TilesPerPage;
            int endIndex = Mathf.Min(startIndex + TilesPerPage, totalLevels);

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
