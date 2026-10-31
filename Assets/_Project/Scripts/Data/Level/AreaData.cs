using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan data konfigurasi satu Area permainan, termasuk daftar 10 level di dalamnya.
    /// Sesuai PRD v0.37: 10 level per area (8 level wajib untuk buka area berikutnya, 2 level opsional).
    /// </summary>
    [CreateAssetMenu(fileName = "AreaData", menuName = "Project Rocket/Data/Area Data")]
    public class AreaData : ScriptableObject
    {
        [Tooltip("Nomor urutan area (1-indexed).")]
        [SerializeField] private int areaNumber = 1;

        [Tooltip("Nama tampilan area (contoh: Area 1).")]
        [SerializeField] private string areaDisplayName = "Area 1";

        [Tooltip("Jumlah level minimal yang harus selesai untuk membuka area selanjutnya (default 8).")]
        [SerializeField] private int requiredLevelsToUnlockNext = 8;

        [Tooltip("Daftar level di dalam area ini.")]
        [SerializeField] private List<LevelData> levels = new List<LevelData>();

        /// <summary>Nomor urutan area (1-indexed).</summary>
        public int AreaNumber => areaNumber;

        /// <summary>Nama tampilan area untuk UI.</summary>
        public string AreaDisplayName => areaDisplayName;

        /// <summary>Jumlah level minimal yang harus selesai untuk membuka area berikutnya.</summary>
        public int RequiredLevelsToUnlockNext => requiredLevelsToUnlockNext;

        /// <summary>Daftar seluruh level di dalam area ini.</summary>
        public IReadOnlyList<LevelData> Levels => levels;

        /// <summary>Total level di dalam area ini.</summary>
        public int TotalLevels => levels != null ? levels.Count : 0;

        /// <summary>
        /// Mengambil level data berdasarkan indeks di dalam area (0-indexed).
        /// </summary>
        public LevelData GetLevelData(int indexInArea)
        {
            if (levels == null || indexInArea < 0 || indexInArea >= levels.Count)
            {
                return null;
            }
            return levels[indexInArea];
        }

        /// <summary>
        /// Mencari indeks urutan dari LevelData tertentu di dalam area.
        /// </summary>
        public int IndexOf(LevelData levelData)
        {
            if (levels == null || levelData == null)
            {
                return -1;
            }
            return levels.IndexOf(levelData);
        }
    }
}
