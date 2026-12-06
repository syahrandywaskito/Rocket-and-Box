using ProjectRocket.Data;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Memilih indeks klip untuk satu event suara (acak tanpa pengulangan langsung, atau berurutan).
    /// Satu selector per event; menyimpan state pemilihan yang sebelumnya ada di asset event Godot.
    /// </summary>
    public sealed class AudioClipSelector
    {
        /// <summary>Nilai kembalian jika tidak ada klip untuk dipilih.</summary>
        public const int NoClipIndex = -1;

        /// <summary>Pengacak yang dipakai pemilihan acak.</summary>
        private readonly AudioRandomizer randomizer;

        /// <summary>Indeks klip yang dipilih terakhir; dipakai untuk mencegah pengulangan langsung.</summary>
        private int lastClipIndex = NoClipIndex;

        /// <summary>Indeks klip berikutnya pada mode berurutan.</summary>
        private int sequentialIndex;

        /// <summary>
        /// Membuat selector.
        /// </summary>
        /// <param name="randomizer">Pengacak untuk pemilihan acak.</param>
        public AudioClipSelector(AudioRandomizer randomizer)
        {
            this.randomizer = randomizer;
        }

        /// <summary>
        /// Memilih indeks klip berikutnya.
        /// </summary>
        /// <param name="clipCount">Jumlah klip pada event.</param>
        /// <param name="mode">Mode pemilihan.</param>
        /// <param name="noImmediateRepeat">True agar mode acak tidak mengulang klip yang sama berturut-turut.</param>
        /// <returns>Indeks klip, atau <see cref="NoClipIndex"/> jika clipCount tidak positif.</returns>
        public int PickIndex(int clipCount, AudioSelectionMode mode, bool noImmediateRepeat)
        {
            if (clipCount <= 0)
            {
                return NoClipIndex;
            }

            int index = mode == AudioSelectionMode.Sequential
                ? PickSequentialIndex(clipCount)
                : PickRandomIndex(clipCount, noImmediateRepeat);

            lastClipIndex = index;
            return index;
        }

        /// <summary>
        /// Memilih indeks berikutnya secara berurutan, lalu kembali ke awal.
        /// </summary>
        /// <param name="clipCount">Jumlah klip.</param>
        /// <returns>Indeks klip.</returns>
        private int PickSequentialIndex(int clipCount)
        {
            int index = sequentialIndex % clipCount;
            sequentialIndex = (index + 1) % clipCount;
            return index;
        }

        /// <summary>
        /// Memilih indeks acak. Jika dilarang mengulang, indeks terakhir dilewati tanpa perulangan coba-lagi.
        /// </summary>
        /// <param name="clipCount">Jumlah klip.</param>
        /// <param name="noImmediateRepeat">True jika klip terakhir tidak boleh terpilih lagi.</param>
        /// <returns>Indeks klip.</returns>
        private int PickRandomIndex(int clipCount, bool noImmediateRepeat)
        {
            if (randomizer == null)
            {
                return 0;
            }

            bool canSkipLast = noImmediateRepeat && clipCount > 1 && lastClipIndex >= 0 && lastClipIndex < clipCount;
            if (!canSkipLast)
            {
                return randomizer.NextIndex(clipCount);
            }

            int index = randomizer.NextIndex(clipCount - 1);
            return index >= lastClipIndex ? index + 1 : index;
        }
    }
}
