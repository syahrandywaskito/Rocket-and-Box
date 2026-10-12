namespace ProjectRocket.Core
{
    /// <summary>
    /// Antarmuka read-only untuk membaca data progress level, tutorial, dan pengaturan audio tanpa dependensi ke layer App (ARCHITECTURE 7.3, A-55).
    /// </summary>
    public interface IProgressReader
    {
        /// <summary>Nomor level tertinggi yang telah diselesaikan (1-indexed; 0 jika belum ada level tamat).</summary>
        int HighestCompletedLevelNumber { get; }

        /// <summary>Memeriksa apakah mekanik tutorial tertentu sudah pernah dilihat pemain.</summary>
        /// <param name="mechanicId">ID mekanik tutorial.</param>
        /// <returns>True jika sudah pernah dilihat.</returns>
        bool HasSeenTutorial(string mechanicId);

        /// <summary>Nilai preferensi volume musik latar yang tersimpan (0.0 sampai 1.0).</summary>
        float MusicVolume { get; }

        /// <summary>Nilai preferensi volume efek suara (SFX) yang tersimpan (0.0 sampai 1.0).</summary>
        float SfxVolume { get; }
    }

    /// <summary>
    /// Wadah penyimpanan referensi aktif IProgressReader saat runtime agar Presentation dapat membacanya tanpa dependensi ke layer App.
    /// </summary>
    public static class ProgressReaderScope
    {
        /// <summary>Referensi instance aktif penyedia data progress permainan.</summary>
        public static IProgressReader Current { get; set; }
    }
}
