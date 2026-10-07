using System.Collections.Generic;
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

        private void OnEnable()
        {
            RefreshGrid();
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

            for (int i = 0; i < TilesPerPage; i++)
            {
                int levelIndex = startIndex + i;
                LevelTileView tile = activeTiles[i];

                if (levelIndex < endIndex)
                {
                    tile.gameObject.SetActive(true);
                    LevelData data = levelCatalog.GetLevelData(levelIndex);

                    // MVP: Level 0 selalu terbuka, sisanya unlocked jika terdaftar (atau sesuai progression)
                    LevelTileStatus status = levelIndex == 0 ? LevelTileStatus.Unlocked : LevelTileStatus.Unlocked;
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

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
            }
        }
    }
}
