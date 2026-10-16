namespace ProjectRocket.Core
{
    /// <summary>
    /// Pembungkus pengacak untuk sistem audio. Dipisah agar pemilihan klip dan variasi bisa dites dengan seed tetap.
    /// </summary>
    public sealed class AudioRandomizer
    {
        /// <summary>Sumber angka acak.</summary>
        private readonly System.Random random;

        /// <summary>
        /// Membuat pengacak dengan seed acak.
        /// </summary>
        public AudioRandomizer()
        {
            random = new System.Random();
        }

        /// <summary>
        /// Membuat pengacak dengan seed tetap (untuk tes).
        /// </summary>
        /// <param name="seed">Seed pengacak.</param>
        public AudioRandomizer(int seed)
        {
            random = new System.Random(seed);
        }

        /// <summary>
        /// Memilih indeks acak dari 0 sampai count - 1.
        /// </summary>
        /// <param name="count">Jumlah pilihan.</param>
        /// <returns>Indeks acak; 0 jika count kurang dari 2.</returns>
        public int NextIndex(int count)
        {
            return count <= 1 ? 0 : random.Next(count);
        }

        /// <summary>
        /// Memilih angka acak di antara min dan max.
        /// </summary>
        /// <param name="min">Batas bawah.</param>
        /// <param name="max">Batas atas.</param>
        /// <returns>Angka acak; min jika max tidak lebih besar dari min.</returns>
        public float NextRange(float min, float max)
        {
            if (max <= min)
            {
                return min;
            }

            return min + (float)random.NextDouble() * (max - min);
        }

        /// <summary>
        /// Memilih angka acak di antara -magnitude dan +magnitude.
        /// </summary>
        /// <param name="magnitude">Besar maksimum penyimpangan.</param>
        /// <returns>Angka acak simetris; 0 jika magnitude tidak positif.</returns>
        public float NextSignedOffset(float magnitude)
        {
            return magnitude <= 0f ? 0f : NextRange(-magnitude, magnitude);
        }
    }
}
