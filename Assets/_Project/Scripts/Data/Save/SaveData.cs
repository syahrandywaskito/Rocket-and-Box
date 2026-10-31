using System;
using System.Collections.Generic;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Struktur data serializable simpanan permainan (progress level, tutorial, dan volume audio) sesuai PRD 8.1 dan ARCHITECTURE 8.1.
    /// Versi 2: Mendukung struktur berbasis Area dan level opsional (PRD v0.37).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Versi skema simpanan untuk kebutuhan migrasi format di masa depan.</summary>
        public int saveVersion = 2;

        /// <summary>Nomor level tertinggi yang telah berhasil diselesaikan pemain (1-indexed; 0 jika belum ada level tamat).</summary>
        public int highestCompletedLevelNumber = 0;

        /// <summary>Daftar seluruh nomor level yang telah ditamatkan pemain.</summary>
        public List<int> completedLevelNumbers = new List<int>();

        /// <summary>Daftar key level yang telah ditamatkan pemain berformat "Area-Level", misal "1-1", "1-8".</summary>
        public List<string> completedLevelKeys = new List<string>();

        /// <summary>Daftar ID mekanik tutorial yang sudah pernah dilihat pemain.</summary>
        public List<string> seenTutorialIds = new List<string>();

        /// <summary>Preferensi volume musik latar (0.0 sampai 1.0).</summary>
        public float musicVolume = 1.0f;

        /// <summary>Preferensi volume efek suara SFX (0.0 sampai 1.0).</summary>
        public float sfxVolume = 1.0f;
    }
}
