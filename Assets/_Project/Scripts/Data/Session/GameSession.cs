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
        [SerializeField] private LevelData currentLevelData;
        [System.NonSerialized] private bool openLevelSelectOnLoad;
        [System.NonSerialized] private bool hasPassedStartScreen;

        private void OnEnable()
        {
            openLevelSelectOnLoad = false;
            hasPassedStartScreen = false;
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
        /// Menandakan apakah layar awal (StartScreen) sudah pernah dilewati dalam sesi permainan saat ini.
        /// </summary>
        public bool HasPassedStartScreen
        {
            get => hasPassedStartScreen;
            set => hasPassedStartScreen = value;
        }

        /// <summary>
        /// Menetapkan level yang dipilih.
        /// </summary>
        /// <param name="levelData">Data level target.</param>
        public void SetSelectedLevel(LevelData levelData)
        {
            currentLevelData = levelData;
        }

        /// <summary>
        /// Mengosongkan data sesi saat reset sesi atau kembali ke kondisi awal.
        /// </summary>
        public void ClearSession()
        {
            currentLevelData = null;
            openLevelSelectOnLoad = false;
            hasPassedStartScreen = false;
        }
    }
}
