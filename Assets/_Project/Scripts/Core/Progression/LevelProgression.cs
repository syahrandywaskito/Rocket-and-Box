namespace ProjectRocket.Core
{
    /// <summary>
    /// Status penyelesaian satu level untuk perhitungan logika progresi dan tampilan grid Level Select (PRD 8.1, ARCHITECTURE 7.3).
    /// </summary>
    public enum LevelTileStatus
    {
        /// <summary>Level terkunci dan belum dapat dimainkan.</summary>
        Locked,

        /// <summary>Level terbuka dan siap dimainkan.</summary>
        Unlocked,

        /// <summary>Level telah berhasil diselesaikan oleh pemain.</summary>
        Completed
    }

    /// <summary>
    /// Menghitung urutan indeks progresi level dan memvalidasi batas katalog level.
    /// </summary>
    public static class LevelProgression
    {
        /// <summary>
        /// Memeriksa apakah masih terdapat level berikutnya setelah level saat ini.
        /// </summary>
        /// <param name="currentIndex">Indeks level saat ini (0-indexed).</param>
        /// <param name="totalLevels">Jumlah total level yang tersedia.</param>
        /// <returns>True jika indeks berikutnya masih berada dalam batas total level.</returns>
        public static bool HasNextLevel(int currentIndex, int totalLevels)
        {
            if (totalLevels <= 0)
            {
                return false;
            }

            return currentIndex >= 0 && currentIndex + 1 < totalLevels;
        }

        /// <summary>
        /// Mengambil indeks level berikutnya dengan batas tidak melampaui indeks maksimum.
        /// </summary>
        /// <param name="currentIndex">Indeks level saat ini (0-indexed).</param>
        /// <param name="totalLevels">Jumlah total level yang tersedia.</param>
        /// <returns>Indeks level berikutnya, atau indeks terakhir jika sudah mencapai akhir katalog.</returns>
        public static int GetNextLevelIndex(int currentIndex, int totalLevels)
        {
            if (totalLevels <= 0)
            {
                return 0;
            }

            int nextIndex = currentIndex + 1;
            return ClampLevelIndex(nextIndex, totalLevels);
        }

        /// <summary>
        /// Membatasi indeks level agar selalu berada dalam rentang katalog yang sah.
        /// </summary>
        /// <param name="targetIndex">Indeks yang ingin dibatasi.</param>
        /// <param name="totalLevels">Jumlah total level yang tersedia.</param>
        /// <returns>Nilai indeks yang telah dibatasi antara 0 dan totalLevels - 1.</returns>
        public static int ClampLevelIndex(int targetIndex, int totalLevels)
        {
            if (totalLevels <= 0)
            {
                return 0;
            }

            if (targetIndex < 0)
            {
                return 0;
            }

            int maxIndex = totalLevels - 1;
            return targetIndex > maxIndex ? maxIndex : targetIndex;
        }

        /// <summary>
        /// Menentukan apakah tombol utama Main Menu harus berlabel Continue (PRD 8.1, A-53).
        /// Bernilai true jika sudah ada minimal 1 level yang selesai.
        /// </summary>
        /// <param name="highestCompletedLevelNumber">Nomor level tertinggi yang selesai (1-indexed; 0 jika belum ada).</param>
        /// <returns>True jika tombol berlabel Continue, false jika Play.</returns>
        public static bool ShouldShowContinue(int highestCompletedLevelNumber)
        {
            return highestCompletedLevelNumber > 0;
        }

        /// <summary>
        /// Memeriksa apakah seluruh level yang tersedia dalam katalog telah berhasil diselesaikan.
        /// </summary>
        /// <param name="highestCompletedLevelNumber">Nomor level tertinggi yang selesai (1-indexed).</param>
        /// <param name="totalLevels">Jumlah total level yang tersedia.</param>
        /// <returns>True jika seluruh level sudah tamat.</returns>
        public static bool IsAllLevelsCompleted(int highestCompletedLevelNumber, int totalLevels)
        {
            if (totalLevels <= 0)
            {
                return false;
            }

            return highestCompletedLevelNumber >= totalLevels;
        }

        /// <summary>
        /// Mengambil indeks level tujuan saat tombol Continue ditekan (PRD 8.1, A-53).
        /// Memuat level berikutnya yang terbuka (highestCompletedLevelNumber + 1), atau level terakhir jika semua selesai.
        /// </summary>
        /// <param name="highestCompletedLevelNumber">Nomor level tertinggi yang selesai (1-indexed; 0 jika belum ada).</param>
        /// <param name="totalLevels">Jumlah total level yang tersedia.</param>
        /// <returns>Indeks level target (0-indexed).</returns>
        public static int GetContinueTargetLevelIndex(int highestCompletedLevelNumber, int totalLevels)
        {
            if (totalLevels <= 0)
            {
                return 0;
            }

            if (highestCompletedLevelNumber <= 0)
            {
                return 0;
            }

            // Jika level 1 selesai (highest = 1), level berikutnya adalah level 2 (indeks 1 = highest)
            int targetIndex = highestCompletedLevelNumber;
            return ClampLevelIndex(targetIndex, totalLevels);
        }

        /// <summary>Jumlah default level yang harus diselesaikan untuk membuka area berikutnya (PRD v0.37).</summary>
        public const int DefaultRequiredLevelsToUnlockNextArea = 8;

        /// <summary>
        /// Memeriksa apakah syarat pembukaan area berikutnya terpenuhi (minimal 8 level selesai di area saat ini).
        /// </summary>
        /// <param name="completedInAreaCount">Jumlah level yang telah diselesaikan di area bersangkutan.</param>
        /// <param name="requiredCount">Batas syarat minimal (default 8).</param>
        /// <returns>True jika area berikutnya berhak dibuka.</returns>
        public static bool CanUnlockNextArea(int completedInAreaCount, int requiredCount = DefaultRequiredLevelsToUnlockNextArea)
        {
            return completedInAreaCount >= requiredCount;
        }

        /// <summary>
        /// Menentukan apakah area dengan indeks tertentu telah terbuka.
        /// Area 0 (Area 1) selalu terbuka. Area N terbuka jika area sebelumnya memenuhi syarat unlock.
        /// </summary>
        public static bool IsAreaUnlocked(int areaIndex, System.Func<int, int> getCompletedCountForArea, int requiredCount = DefaultRequiredLevelsToUnlockNextArea)
        {
            if (areaIndex <= 0)
            {
                return true;
            }

            if (getCompletedCountForArea == null)
            {
                return false;
            }

            for (int a = 0; a < areaIndex; a++)
            {
                if (getCompletedCountForArea(a) < requiredCount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Menentukan status penyelesaian suatu level di dalam Area tertentu.
        /// Level 1 terbuka otomatis jika area terbuka. Level berikutnya terbuka jika level sebelumnya selesai.
        /// </summary>
        public static LevelTileStatus GetLevelStatusInArea(int levelIndexInArea, System.Func<int, bool> isLevelCompleted, bool isAreaUnlocked)
        {
            if (!isAreaUnlocked || levelIndexInArea < 0)
            {
                return LevelTileStatus.Locked;
            }

            if (isLevelCompleted != null && isLevelCompleted(levelIndexInArea))
            {
                return LevelTileStatus.Completed;
            }

            if (levelIndexInArea == 0)
            {
                return LevelTileStatus.Unlocked;
            }

            if (isLevelCompleted != null && isLevelCompleted(levelIndexInArea - 1))
            {
                return LevelTileStatus.Unlocked;
            }

            return LevelTileStatus.Locked;
        }

        /// <summary>
        /// Menentukan status penyelesaian suatu level (Locked, Unlocked, Completed) berdasarkan progress pemain (ARCHITECTURE 7.3).
        /// </summary>
        /// <param name="levelIndex">Indeks level (0-indexed).</param>
        /// <param name="highestCompletedLevelNumber">Nomor level tertinggi yang selesai (1-indexed; 0 jika belum ada).</param>
        /// <returns>Status ubin level.</returns>
        public static LevelTileStatus GetLevelStatus(int levelIndex, int highestCompletedLevelNumber)
        {
            if (levelIndex < 0)
            {
                return LevelTileStatus.Locked;
            }

            if (levelIndex < highestCompletedLevelNumber)
            {
                return LevelTileStatus.Completed;
            }

            if (levelIndex == highestCompletedLevelNumber)
            {
                return LevelTileStatus.Unlocked;
            }

            return LevelTileStatus.Locked;
        }
    }
}
