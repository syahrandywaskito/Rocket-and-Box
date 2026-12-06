using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Mengelola pemuatan, pembersihan, dan instansiasi ulang prefab level dan roket secara aman.
    /// </summary>
    public class LevelLoader : MonoBehaviour
    {
        [Header("Data Catalogs")]

        /// <summary>Katalog berisi seluruh daftar level game.</summary>
        [SerializeField] private LevelCatalog levelCatalog;

        [Header("Scene References")]

        /// <summary>Transform wadah penampung objek instansiasi prefab level.</summary>
        [SerializeField] private Transform levelContainer;

        /// <summary>Prefab roket yang akan disalin dan dilahirkan di StartPad.</summary>
        [SerializeField] private GameObject rocketPrefab;

        [Header("Event Channels")]

        /// <summary>Event channel penyiar bahwa level baru telah berhasil dimuat.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        /// <summary>Event channel pendengar permintaan restart level yang sama.</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel pendengar permintaan pindah ke level berikutnya.</summary>
        [SerializeField] private VoidEventChannel onNextLevelRequestedChannel;

        /// <summary>Event channel pendengar bahwa layar transisi telah tertutup penuh.</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionCoveredChannel;

        [Header("Outgoing Event Channels")]

        /// <summary>Event channel peminta kembali ke pemilihan level jika seluruh level telah selesai.</summary>
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        [Header("Configuration")]

        /// <summary>Wadah sesi aktif permainan untuk membaca level terpilih antar scene.</summary>
        [SerializeField] private GameSession gameSession;

        /// <summary>Indeks level awal yang dimuat jika tidak ada sesi level terpilih (0-indexed).</summary>
        [SerializeField] private int initialLevelIndex = 0;

        /// <summary>Indeks level aktif saat ini (0-indexed).</summary>
        private int currentLevelIndex;

        /// <summary>Instansiasi GameObject level yang sedang aktif di scene.</summary>
        private GameObject currentLevelInstance;

        /// <summary>Instansiasi GameObject roket yang sedang aktif di scene.</summary>
        private GameObject currentRocketInstance;

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.OnEventRaised += HandleRestartRequested;
            }

            if (onNextLevelRequestedChannel != null)
            {
                onNextLevelRequestedChannel.OnEventRaised += HandleNextLevelRequested;
            }

            if (onLevelTransitionCoveredChannel != null)
            {
                onLevelTransitionCoveredChannel.OnEventRaised += HandleLevelTransitionCovered;
            }
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.OnEventRaised -= HandleRestartRequested;
            }

            if (onNextLevelRequestedChannel != null)
            {
                onNextLevelRequestedChannel.OnEventRaised -= HandleNextLevelRequested;
            }

            if (onLevelTransitionCoveredChannel != null)
            {
                onLevelTransitionCoveredChannel.OnEventRaised -= HandleLevelTransitionCovered;
            }
        }

        /// <summary>
        /// Memuat level awal atau level terpilih dari sesi saat scene dimulai.
        /// </summary>
        private void Start()
        {
            currentLevelIndex = ResolveInitialLevelIndex();
            LoadLevel(currentLevelIndex);
        }

        /// <summary>
        /// Menentukan indeks level awal: mengambil dari GameSession jika valid, atau fallback ke initialLevelIndex.
        /// </summary>
        private int ResolveInitialLevelIndex()
        {
            if (gameSession != null && gameSession.CurrentLevelData != null && levelCatalog != null)
            {
                int sessionIndex = levelCatalog.IndexOf(gameSession.CurrentLevelData);
                if (sessionIndex >= 0)
                {
                    return sessionIndex;
                }
            }

            return initialLevelIndex;
        }

        /// <summary>
        /// Menangani permintaan muat ulang untuk mengulang level saat ini.
        /// </summary>
        private void HandleRestartRequested()
        {
            LoadLevel(currentLevelIndex);
        }

        /// <summary>
        /// Menangani permintaan perpindahan ke level berikutnya.
        /// </summary>
        private void HandleNextLevelRequested()
        {
            AdvanceToNextLevel();
        }

        /// <summary>
        /// Menangani sinyal bahwa layar transisi telah tertutup penuh untuk memuat level selanjutnya.
        /// </summary>
        private void HandleLevelTransitionCovered()
        {
            AdvanceToNextLevel();
        }

        private int lastAdvanceFrame = -1;

        /// <summary>
        /// Menghitung indeks level berikutnya menggunakan aturan Core LevelProgression dan memuatnya, atau meminta kembali ke pemilihan level jika sudah level terakhir area/game.
        /// </summary>
        private void AdvanceToNextLevel()
        {
            if (lastAdvanceFrame == Time.frameCount) return;
            lastAdvanceFrame = Time.frameCount;

            if (levelCatalog == null) return;

            LevelData currentData = levelCatalog.GetLevelData(currentLevelIndex);
            if (currentData != null && levelCatalog.TryGetLevelLocation(currentData, out int areaIndex, out int levelIndexInArea))
            {
                var area = levelCatalog.GetArea(areaIndex);
                // Jika sudah di level terakhir area bersangkutan, kembali ke Level/Area Select (PRD v0.37)
                if (area != null && levelIndexInArea + 1 >= area.TotalLevels)
                {
                    if (onLevelSelectRequestedChannel != null)
                    {
                        onLevelSelectRequestedChannel.RaiseEvent();
                    }
                    return;
                }
            }

            int totalLevels = levelCatalog.TotalLevels;
            if (LevelProgression.HasNextLevel(currentLevelIndex, totalLevels))
            {
                currentLevelIndex = LevelProgression.GetNextLevelIndex(currentLevelIndex, totalLevels);
                LoadLevel(currentLevelIndex);
            }
            else
            {
                if (onLevelSelectRequestedChannel != null)
                {
                    onLevelSelectRequestedChannel.RaiseEvent();
                }
            }
        }

        /// <summary>
        /// Menjalankan prosedur pemuatan level: menonaktifkan level lama, instansiasi level & roket, dan siarkan event.
        /// </summary>
        /// <param name="levelIndex">Indeks level yang akan dimuat.</param>
        public void LoadLevel(int levelIndex)
        {
            if (levelCatalog == null)
            {
                return;
            }

            LevelData levelData = levelCatalog.GetLevelData(levelIndex);
            if (levelData == null || levelData.LevelPrefab == null)
            {
                return;
            }

            CleanupCurrentInstances();
            SpawnLevelAndRocket(levelData);

            if (gameSession != null)
            {
                gameSession.CurrentLevelData = levelData;
                gameSession.SetCurrentRocketTransform(currentRocketInstance != null ? currentRocketInstance.transform : null);
                gameSession.HasNextLevelInCatalog = LevelProgression.HasNextLevel(levelIndex, levelCatalog.TotalLevels);
            }

            BroadcastLevelLoaded(levelData);
        }

        /// <summary>
        /// Mematikan dan menghancurkan instansiasi level dan roket lama untuk mencegah pemicu tabrakan ganda.
        /// </summary>
        private void CleanupCurrentInstances()
        {
            if (currentLevelInstance != null)
            {
                currentLevelInstance.SetActive(false);
                Destroy(currentLevelInstance);
                currentLevelInstance = null;
            }

            if (currentRocketInstance != null)
            {
                currentRocketInstance.SetActive(false);
                Destroy(currentRocketInstance);
                currentRocketInstance = null;
            }
        }

        /// <summary>
        /// Membuat instansiasi baru prefab level dan meletakkan roket tepat di titik StartPad level.
        /// </summary>
        /// <param name="levelData">Data level yang sedang dimuat.</param>
        private void SpawnLevelAndRocket(LevelData levelData)
        {
            currentLevelInstance = Instantiate(levelData.LevelPrefab, levelContainer);

            LevelRoot levelRoot = currentLevelInstance.GetComponent<LevelRoot>();
            Vector3 spawnPosition = Vector3.zero;
            Quaternion spawnRotation = Quaternion.identity;

            if (levelRoot != null && levelRoot.StartPad != null)
            {
                spawnPosition = levelRoot.StartPad.GetSpawnPosition();
                spawnRotation = levelRoot.StartPad.GetSpawnRotation();
            }

            if (rocketPrefab != null)
            {
                currentRocketInstance = Instantiate(rocketPrefab, spawnPosition, spawnRotation);
            }
        }

        /// <summary>
        /// Menyiarkan sinyal event bahwa level telah siap dimainkan ke event channel.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void BroadcastLevelLoaded(LevelData levelData)
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.RaiseEvent(levelData);
            }
        }
    }
}
