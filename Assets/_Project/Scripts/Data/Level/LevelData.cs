using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan metadata informasi dan referensi prefab untuk satu level game.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData", menuName = "Project Rocket/Data/Level Data")]
    public class LevelData : ScriptableObject
    {
        /// <summary>Nomor urutan level (1-indexed).</summary>
        [SerializeField] private int levelNumber = 1;

        /// <summary>Nama tampilan level untuk UI layar atau HUD.</summary>
        [SerializeField] private string levelDisplayName = "Level 01";

        /// <summary>Prefab level yang memuat geometri terrain, pad, dan rintangan.</summary>
        [SerializeField] private GameObject levelPrefab;

        /// <summary>
        /// Mendapatkan nomor urutan level.
        /// </summary>
        public int LevelNumber => levelNumber;

        /// <summary>
        /// Mendapatkan nama tampilan level.
        /// </summary>
        public string LevelDisplayName => levelDisplayName;

        /// <summary>
        /// Mendapatkan referensi prefab level.
        /// </summary>
        public GameObject LevelPrefab => levelPrefab;
    }
}
