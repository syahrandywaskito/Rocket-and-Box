using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan metadata informasi dan referensi prefab untuk satu level game.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelData", menuName = "Project Rocket/Data/Level Data")]
    public class LevelData : ScriptableObject
    {
        /// <summary>Nomor urutan level global (1-indexed).</summary>
        [SerializeField] private int levelNumber = 1;

        /// <summary>Nomor area dari level ini (1-indexed).</summary>
        [SerializeField] private int areaNumber = 1;

        /// <summary>Nomor urutan level di dalam area bersangkutan (1-indexed, misal 1 sampai 10).</summary>
        [SerializeField] private int levelInAreaNumber = 1;

        /// <summary>Nama tampilan level untuk UI layar atau HUD.</summary>
        [SerializeField] private string levelDisplayName = "1-1";

        /// <summary>Prefab level yang memuat geometri terrain, pad, dan rintangan.</summary>
        [SerializeField] private GameObject levelPrefab;

        /// <summary>Daftar tutorial untuk mekanik baru yang diperkenalkan di level ini (PRD 9.7, A-33).</summary>
        [SerializeField] private System.Collections.Generic.List<TutorialData> tutorials = new System.Collections.Generic.List<TutorialData>();

        /// <summary>
        /// Mendapatkan nomor urutan level global.
        /// </summary>
        public int LevelNumber => levelNumber;

        /// <summary>
        /// Mendapatkan nomor area dari level ini.
        /// </summary>
        public int AreaNumber => areaNumber;

        /// <summary>
        /// Mendapatkan nomor urutan level di dalam areanya.
        /// </summary>
        public int LevelInAreaNumber => levelInAreaNumber;

        /// <summary>
        /// Mendapatkan label tampilan level berformat Area-Level (contoh: 1-1, 1-2).
        /// </summary>
        public string FormattedLevelLabel => !string.IsNullOrEmpty(levelDisplayName) && levelDisplayName.Contains("-") 
            ? levelDisplayName 
            : $"{areaNumber}-{levelInAreaNumber}";

        /// <summary>
        /// Mendapatkan nama tampilan level.
        /// </summary>
        public string LevelDisplayName => FormattedLevelLabel;

        /// <summary>
        /// Mendapatkan referensi prefab level.
        /// </summary>
        public GameObject LevelPrefab => levelPrefab;

        /// <summary>
        /// Mendapatkan daftar tutorial mekanik baru pada level ini.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<TutorialData> Tutorials => tutorials;
    }
}
