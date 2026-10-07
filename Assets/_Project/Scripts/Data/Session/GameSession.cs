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

        /// <summary>
        /// Data level yang sedang aktif atau dipilih pemain.
        /// </summary>
        public LevelData CurrentLevelData
        {
            get => currentLevelData;
            set => currentLevelData = value;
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
        }
    }
}
