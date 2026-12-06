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

        [Header("Area Visual Elements")]

        [Tooltip("Teks nama area yang sedang aktif (misal AreaName di atas ubin).")]
        [SerializeField] private TMPro.TextMeshProUGUI areaNameText;

        [Tooltip("Image latar belakang layar Level Select untuk area ini (misal LevelSelectBackground).")]
        [SerializeField] private Image areaBackgroundImage;

        [Tooltip("Image planet di layar Level Select untuk area ini (misal Planet).")]
        [SerializeField] private Image planetImage;

        [Tooltip("Particle System latar belakang bintang melayang untuk Level Select.")]
        [SerializeField] private ParticleSystem backgroundParticles;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private readonly List<LevelTileView> activeTiles = new List<LevelTileView>(TilesPerPage);
        private int currentPageIndex;
        private int currentAreaIndex;
        private IProgressReader progressReader;

        private void Awake()
        {
            if (areaNameText == null)
            {
                var areaObj = transform.Find("AreaName");
                if (areaObj != null) areaNameText = areaObj.GetComponent<TMPro.TextMeshProUGUI>();
            }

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

            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }

            StartCoroutine(FocusDefaultNextFrame());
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

        private void Update()
        {
            if (MobileNavigationUtility.IsMobile) return;

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    HandleBackClicked();
                }
                else if (keyboard.qKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame)
                {
                    HandlePrevPage();
                }
                else if (keyboard.eKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame)
                {
                    HandleNextPage();
                }
            }
        }

        /// <summary>
        /// Memfokuskan ubin level aktif terakhir (atau tombol Back) untuk navigasi keyboard/gamepad. Nonaktif pada mobile.
        /// </summary>
        public void FocusDefaultSelectable()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            LevelTileView targetTile = null;
            for (int i = activeTiles.Count - 1; i >= 0; i--)
            {
                var tile = activeTiles[i];
                if (tile != null && tile.gameObject.activeInHierarchy)
                {
                    var btn = tile.GetComponent<Button>();
                    if (btn != null && btn.interactable)
                    {
                        targetTile = tile;
                        break;
                    }
                }
            }

            if (targetTile != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(targetTile.gameObject);
            }
            else if (backButton != null && backButton.gameObject.activeInHierarchy)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
        }

        private System.Collections.IEnumerator FocusDefaultNextFrame()
        {
            yield return null;
            FocusDefaultSelectable();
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
                    StartCoroutine(FocusDefaultNextFrame());
                }
                return;
            }

            if (currentPageIndex > 0)
            {
                currentPageIndex--;
                RefreshGrid();
                StartCoroutine(FocusDefaultNextFrame());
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
                        StartCoroutine(FocusDefaultNextFrame());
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
                StartCoroutine(FocusDefaultNextFrame());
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

        private DirectSaveDataFallback cachedFallbackData;

        private bool IsLevelCompleted(LevelData levelData)
        {
            if (levelData == null) return false;

            IProgressReader reader = progressReader ?? ProgressReaderScope.Current;
            if (reader != null)
            {
                if (reader.IsLevelKeyCompleted(levelData.FormattedLevelLabel)) return true;
                if (reader.IsLevelCompleted(levelData.LevelNumber)) return true;
            }

            DirectSaveDataFallback data = cachedFallbackData ?? LoadFallbackSaveData();
            if (data != null)
            {
                if (data.completedLevelKeys != null && data.completedLevelKeys.Contains(levelData.FormattedLevelLabel)) return true;
                if (data.completedLevelNumbers != null && data.completedLevelNumbers.Contains(levelData.LevelNumber)) return true;
            }

            return false;
        }

        private static DirectSaveDataFallback LoadFallbackSaveData()
        {
            if (!PlayerPrefs.HasKey("ProjectRocket_SaveData")) return null;
            try
            {
                string json = PlayerPrefs.GetString("ProjectRocket_SaveData", string.Empty);
                return !string.IsNullOrEmpty(json) ? JsonUtility.FromJson<DirectSaveDataFallback>(json) : null;
            }
            catch
            {
                return null;
            }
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

            cachedFallbackData = (progressReader ?? ProgressReaderScope.Current) == null ? LoadFallbackSaveData() : null;
            try
            {
                RefreshGridInternal();
            }
            finally
            {
                cachedFallbackData = null;
            }
        }

        private void RefreshGridInternal()
        {

            if (activeTiles.Count == 0)
            {
                for (int c = 0; c < tilesParent.childCount; c++)
                {
                    LevelTileView tile = tilesParent.GetChild(c).GetComponent<LevelTileView>();
                    if (tile != null && !activeTiles.Contains(tile))
                    {
                        activeTiles.Add(tile);
                    }
                }
            }

            // Mode 1: Struktur Area-Based (PRD v0.37)
            if (levelCatalog.TotalAreas > 0)
            {
                AreaData area = levelCatalog.GetArea(currentAreaIndex);
                if (area == null) return;

                UpdateAreaVisuals(area);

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

                        string label = (i + 1).ToString();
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
                    string label = (levelIndex + 1).ToString();
                    tile.Bind(data, levelIndex, status, HandleTileSelected, label);
                }
                else
                {
                    tile.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Menerapkan aset visual modular untuk area yang sedang aktif (Background, Planet, dan Warna Partikel).
        /// </summary>
        /// <param name="area">Data area aktif.</param>
        private void UpdateAreaVisuals(AreaData area)
        {
            if (area == null) return;

            if (areaNameText != null)
            {
                areaNameText.text = !string.IsNullOrEmpty(area.AreaDisplayName) ? area.AreaDisplayName.ToUpper() : $"AREA {area.AreaNumber}";
            }

            if (areaBackgroundImage != null && area.AreaBackgroundSprite != null)
            {
                areaBackgroundImage.sprite = area.AreaBackgroundSprite;
            }

            if (planetImage != null && area.PlanetSprite != null)
            {
                planetImage.sprite = area.PlanetSprite;
            }

            if (backgroundParticles != null && area.BackgroundParticleColors != null && area.BackgroundParticleColors.Count > 0)
            {
                ApplyParticleColors(backgroundParticles, area.BackgroundParticleColors);
            }
        }

        /// <summary>
        /// Menerapkan skema warna modular ke ParticleSystem (min 1 warna, max 3 warna).
        /// </summary>
        private static void ApplyParticleColors(ParticleSystem ps, IReadOnlyList<Color> colors)
        {
            if (ps == null || colors == null || colors.Count == 0) return;

            var main = ps.main;
            int count = Mathf.Clamp(colors.Count, 1, 3);

            if (count == 1)
            {
                main.startColor = new ParticleSystem.MinMaxGradient(colors[0]);
            }
            else
            {
                SharedParticleGradient.mode = GradientMode.Fixed;
                GradientColorKey[] colorKeys = count == 2 ? SharedColorKeys2 : SharedColorKeys3;

                for (int i = 0; i < count; i++)
                {
                    float time = (float)(i + 1) / count;
                    colorKeys[i] = new GradientColorKey(colors[i], time);
                }

                SharedParticleGradient.SetKeys(colorKeys, SharedParticleAlphaKeys);
                main.startColor = new ParticleSystem.MinMaxGradient(SharedParticleGradient)
                {
                    mode = ParticleSystemGradientMode.RandomColor
                };
            }
        }

        private static readonly Gradient SharedParticleGradient = new Gradient();
        private static readonly GradientColorKey[] SharedColorKeys2 = new GradientColorKey[2];
        private static readonly GradientColorKey[] SharedColorKeys3 = new GradientColorKey[3];
        private static readonly GradientAlphaKey[] SharedParticleAlphaKeys =
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(1f, 1f)
        };

        private void HandleTileSelected(LevelData selectedLevel)
        {
            if (onLevelSelectedChannel != null && selectedLevel != null)
            {
                onLevelSelectedChannel.RaiseEvent(selectedLevel);
            }
        }
    }
}
