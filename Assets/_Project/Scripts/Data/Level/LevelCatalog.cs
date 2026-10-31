using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan katalog daftar seluruh area dan level game secara berurutan.
    /// Mendukung struktur hierarkis Area -> Level, sekaligus akses flat linear untuk kompatibilitas.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Project Rocket/Data/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        [Tooltip("Daftar seluruh area permainan (PRD v0.37).")]
        [SerializeField] private List<AreaData> areas = new List<AreaData>();

        /// <summary>Daftar data level fallback flat yang diurutkan sesuai progresi permainan.</summary>
        [SerializeField] private List<LevelData> levels = new List<LevelData>();

        /// <summary>Daftar seluruh Area dalam katalog.</summary>
        public IReadOnlyList<AreaData> Areas => areas;

        /// <summary>Jumlah total area yang terdaftar.</summary>
        public int TotalAreas => areas != null ? areas.Count : 0;

        /// <summary>
        /// Mendapatkan jumlah total level yang terdaftar dalam katalog.
        /// Jika areas ada, menjumlahkan total level di seluruh area. Jika tidak, memakai daftar flat levels.
        /// </summary>
        public int TotalLevels
        {
            get
            {
                if (areas != null && areas.Count > 0)
                {
                    int sum = 0;
                    for (int i = 0; i < areas.Count; i++)
                    {
                        if (areas[i] != null) sum += areas[i].TotalLevels;
                    }
                    return sum;
                }
                return levels != null ? levels.Count : 0;
            }
        }

        /// <summary>
        /// Mengambil data area berdasarkan indeks (0-indexed).
        /// </summary>
        public AreaData GetArea(int areaIndex)
        {
            if (areas == null || areaIndex < 0 || areaIndex >= areas.Count)
            {
                return null;
            }
            return areas[areaIndex];
        }

        /// <summary>
        /// Mengambil data level spesifik dari Area tertentu.
        /// </summary>
        public LevelData GetLevelData(int areaIndex, int levelIndexInArea)
        {
            var area = GetArea(areaIndex);
            if (area == null) return null;
            return area.GetLevelData(levelIndexInArea);
        }

        /// <summary>
        /// Mengambil data level berdasarkan indeks flat global (0-indexed).
        /// </summary>
        public LevelData GetLevelData(int index)
        {
            if (areas != null && areas.Count > 0)
            {
                int accumulated = 0;
                for (int a = 0; a < areas.Count; a++)
                {
                    var area = areas[a];
                    if (area == null) continue;

                    int count = area.TotalLevels;
                    if (index >= accumulated && index < accumulated + count)
                    {
                        return area.GetLevelData(index - accumulated);
                    }
                    accumulated += count;
                }
                return null;
            }

            if (!IsValidIndex(index))
            {
                return null;
            }

            return levels[index];
        }

        /// <summary>
        /// Memeriksa apakah indeks level global berada di dalam rentang daftar katalog.
        /// </summary>
        public bool IsValidIndex(int index)
        {
            return index >= 0 && index < TotalLevels;
        }

        /// <summary>
        /// Mencari indeks global urutan dari LevelData tertentu dalam katalog.
        /// </summary>
        public int IndexOf(LevelData levelData)
        {
            if (levelData == null) return -1;

            if (areas != null && areas.Count > 0)
            {
                int accumulated = 0;
                for (int a = 0; a < areas.Count; a++)
                {
                    var area = areas[a];
                    if (area == null) continue;

                    int idx = area.IndexOf(levelData);
                    if (idx >= 0)
                    {
                        return accumulated + idx;
                    }
                    accumulated += area.TotalLevels;
                }
                return -1;
            }

            if (levels == null) return -1;
            return levels.IndexOf(levelData);
        }

        /// <summary>
        /// Mencari lokasi Area dan indeks Level di dalam Area untuk suatu LevelData.
        /// </summary>
        public bool TryGetLevelLocation(LevelData levelData, out int areaIndex, out int levelIndexInArea)
        {
            areaIndex = -1;
            levelIndexInArea = -1;
            if (levelData == null || areas == null) return false;

            for (int a = 0; a < areas.Count; a++)
            {
                var area = areas[a];
                if (area == null) continue;

                int idx = area.IndexOf(levelData);
                if (idx >= 0)
                {
                    areaIndex = a;
                    levelIndexInArea = idx;
                    return true;
                }
            }
            return false;
        }
    }
}
