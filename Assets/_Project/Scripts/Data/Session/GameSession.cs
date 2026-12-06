using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan state sesi aktif game saat runtime antar pergantian scene (ScriptableObject persistent data holder).
    /// </summary>
    [CreateAssetMenu(fileName = "GameSession", menuName = "Project Rocket/Data/Game Session")]
    public class GameSession : ScriptableObject
    {
        [Header("Active Session")]

        /// <summary>Data level yang sedang aktif atau dipilih pemain.</summary>
        [SerializeField] private LevelData currentLevelData;

        /// <summary>Flag runtime untuk membuka langsung layar Level Select saat scene MainMenu dimuat.</summary>
        [System.NonSerialized] private bool openLevelSelectOnLoad;

        /// <summary>Referensi Transform roket yang sedang aktif di level saat ini (A-64).</summary>
        [System.NonSerialized] private Transform currentRocketTransform;

        /// <summary>Posisi dunia terakhir roket yang tercatat sebagai cadangan jika objek roket telah dihancurkan.</summary>
        [System.NonSerialized] private Vector3 lastKnownRocketWorldPosition;

        /// <summary>Flag runtime penanda apakah tercatat sudah ada posisi roket yang valid.</summary>
        [System.NonSerialized] private bool hasRocketPosition;

        /// <summary>Flag runtime penanda apakah masih ada level berikutnya di katalog setelah level aktif saat ini (OQ-39).</summary>
        [System.NonSerialized] private bool hasNextLevelInCatalog = true;

        /// <summary>Flag runtime penanda apakah transisi antar scene (SceneTransitionScreen) sedang aktif menutup/membuka layar.</summary>
        [System.NonSerialized] private bool isSceneTransitionActive;

        /// <summary>Flag runtime penanda apakah transisi antar level (LevelTransitionScreen) sedang aktif menutup/membuka layar.</summary>
        [System.NonSerialized] private bool isLevelTransitionActive;

        /// <summary>
        /// Mereset state non-serialized saat ScriptableObject diaktifkan.
        /// </summary>
        private void OnEnable()
        {
            openLevelSelectOnLoad = false;
            currentRocketTransform = null;
            lastKnownRocketWorldPosition = Vector3.zero;
            hasRocketPosition = false;
            hasNextLevelInCatalog = true;
            isSceneTransitionActive = false;
            isLevelTransitionActive = false;
        }

        /// <summary>
        /// Data level yang sedang aktif atau dipilih pemain.
        /// </summary>
        public LevelData CurrentLevelData
        {
            get => currentLevelData;
            set => currentLevelData = value;
        }

        /// <summary>
        /// Flag untuk membuka langsung layar Level Select saat scene MainMenu dimuat (PRD 9.8, ARCHITECTURE 7.3).
        /// </summary>
        public bool OpenLevelSelectOnLoad
        {
            get => openLevelSelectOnLoad;
            set => openLevelSelectOnLoad = value;
        }

        /// <summary>
        /// Menandakan apakah level aktif saat ini masih memiliki level lanjutan di katalog (OQ-39).
        /// </summary>
        public bool HasNextLevelInCatalog
        {
            get => hasNextLevelInCatalog;
            set => hasNextLevelInCatalog = value;
        }

        /// <summary>
        /// Menandakan apakah animasi SceneTransitionScreen sedang berlangsung.
        /// </summary>
        public bool IsSceneTransitionActive
        {
            get => isSceneTransitionActive;
            set => isSceneTransitionActive = value;
        }

        /// <summary>
        /// Menandakan apakah animasi LevelTransitionScreen sedang berlangsung.
        /// </summary>
        public bool IsLevelTransitionActive
        {
            get => isLevelTransitionActive;
            set => isLevelTransitionActive = value;
        }

        /// <summary>
        /// Bernilai true jika salah satu transisi layar (scene atau level) masih berjalan.
        /// </summary>
        public bool IsAnyTransitionActive => isSceneTransitionActive || isLevelTransitionActive;

        /// <summary>
        /// Menetapkan level yang dipilih.
        /// </summary>
        /// <param name="levelData">Data level target.</param>
        public void SetSelectedLevel(LevelData levelData)
        {
            currentLevelData = levelData;
        }

        /// <summary>
        /// Menyimpan referensi Transform roket aktif agar posisinya dapat dibaca oleh sistem transisi UI tanpa melanggar batas layer (A-64).
        /// </summary>
        /// <param name="rocketTransform">Transform instance roket yang baru di-spawn.</param>
        public void SetCurrentRocketTransform(Transform rocketTransform)
        {
            currentRocketTransform = rocketTransform;
            if (rocketTransform != null)
            {
                lastKnownRocketWorldPosition = rocketTransform.position;
                hasRocketPosition = true;
            }
        }

        /// <summary>
        /// Mengambil posisi dunia roket saat ini (atau posisi terakhir yang tercatat jika Transform sudah tidak aktif).
        /// </summary>
        /// <param name="worldPosition">Output posisi dunia roket.</param>
        /// <returns>True jika posisi roket tersedia; false jika belum pernah ada roket yang di-spawn.</returns>
        public bool TryGetRocketWorldPosition(out Vector3 worldPosition)
        {
            if (currentRocketTransform != null)
            {
                lastKnownRocketWorldPosition = currentRocketTransform.position;
                hasRocketPosition = true;
            }

            worldPosition = lastKnownRocketWorldPosition;
            return hasRocketPosition;
        }

        /// <summary>
        /// Mengosongkan data sesi saat reset sesi atau kembali ke kondisi awal.
        /// </summary>
        public void ClearSession()
        {
            currentLevelData = null;
            openLevelSelectOnLoad = false;
            currentRocketTransform = null;
            lastKnownRocketWorldPosition = Vector3.zero;
            hasRocketPosition = false;
            hasNextLevelInCatalog = true;
            isSceneTransitionActive = false;
            isLevelTransitionActive = false;
        }
    }
}
