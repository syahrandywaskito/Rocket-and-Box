namespace ProjectRocket.Core
{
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
    }
}
