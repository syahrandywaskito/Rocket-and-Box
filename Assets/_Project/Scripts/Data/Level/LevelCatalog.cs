using System.Collections.Generic;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan katalog daftar seluruh level game secara berurutan.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Project Rocket/Data/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        /// <summary>Daftar data level yang diurutkan sesuai progresi permainan.</summary>
        [SerializeField] private List<LevelData> levels = new List<LevelData>();

        /// <summary>
        /// Mendapatkan jumlah total level yang terdaftar dalam katalog.
        /// </summary>
        public int TotalLevels => levels != null ? levels.Count : 0;

        /// <summary>
        /// Mengambil data level berdasarkan indeks tertentu.
        /// </summary>
        /// <param name="index">Indeks level dalam daftar (0-indexed).</param>
        /// <returns>Objek LevelData jika indeks valid, atau null jika di luar rentang.</returns>
        public LevelData GetLevelData(int index)
        {
            if (!IsValidIndex(index))
            {
                return null;
            }

            return levels[index];
        }

        /// <summary>
        /// Memeriksa apakah indeks level berada di dalam rentang daftar katalog.
        /// </summary>
        /// <param name="index">Indeks yang akan diperiksa.</param>
        /// <returns>True jika indeks berada dalam rentang yang sah.</returns>
        public bool IsValidIndex(int index)
        {
            return levels != null && index >= 0 && index < levels.Count;
        }

        /// <summary>
        /// Mencari indeks urutan dari LevelData tertentu dalam katalog.
        /// </summary>
        /// <param name="levelData">Objek data level yang dicari.</param>
        /// <returns>Indeks level (0-indexed) atau -1 jika tidak ditemukan.</returns>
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
