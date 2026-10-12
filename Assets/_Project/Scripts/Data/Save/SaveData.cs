using System;
using System.Collections.Generic;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Struktur data serializable simpanan permainan (progress level, tutorial, dan volume audio) sesuai PRD 8.1 dan ARCHITECTURE 8.1.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Versi skema simpanan untuk kebutuhan migrasi format di masa depan.</summary>
        public int saveVersion = 1;

        /// <summary>Nomor level tertinggi yang telah berhasil diselesaikan pemain (1-indexed; 0 jika belum ada level tamat).</summary>
        public int highestCompletedLevelNumber = 0;

        /// <summary>Daftar ID mekanik tutorial yang sudah pernah dilihat pemain.</summary>
        public List<string> seenTutorialIds = new List<string>();

        /// <summary>Preferensi volume musik latar (0.0 sampai 1.0).</summary>
        public float musicVolume = 1.0f;

        /// <summary>Preferensi volume efek suara SFX (0.0 sampai 1.0).</summary>
        public float sfxVolume = 1.0f;
    }
}
