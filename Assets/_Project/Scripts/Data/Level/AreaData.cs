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

        [Header("Area Visuals (Level Select)")]
        [Tooltip("Sprite background layar Level Select untuk area ini (misal Planet One Background).")]
        [SerializeField] private Sprite areaBackgroundSprite;

        [Tooltip("Sprite planet untuk area ini (misal PlanetOne).")]
        [SerializeField] private Sprite planetSprite;

        [Tooltip("Warna partikel latar belakang untuk area ini (minimal 1 warna, maksimal 3 warna).")]
        [SerializeField] private Color[] backgroundParticleColors = new Color[]
        {
            new Color(0.953f, 0.525f, 1.000f, 1f), // #F386FF
            new Color(0.635f, 0.318f, 0.835f, 1f), // #A251D5
            new Color(0.302f, 0.200f, 0.612f, 1f)  // #4D339C
        };

        /// <summary>Nomor urutan area (1-indexed).</summary>
        public int AreaNumber => areaNumber;

        /// <summary>Nama tampilan area untuk UI.</summary>
        public string AreaDisplayName => areaDisplayName;

        /// <summary>Sprite background layar Level Select khusus area ini.</summary>
        public Sprite AreaBackgroundSprite => areaBackgroundSprite;

        /// <summary>Sprite planet khusus area ini.</summary>
        public Sprite PlanetSprite => planetSprite;

        /// <summary>Warna partikel latar belakang untuk area ini (min 1, max 3 warna).</summary>
        public IReadOnlyList<Color> BackgroundParticleColors => backgroundParticleColors;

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
