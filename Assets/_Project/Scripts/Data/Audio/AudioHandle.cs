namespace ProjectRocket.Data
{
    /// <summary>
    /// Pegangan untuk menghentikan atau memudarkan suara yang sedang diputar dari kode luar,
    /// tanpa perlu tahu pemutar mana yang dipakai. Dibuat oleh pemanggil, diisi oleh pemutar audio.
    /// Satu instance boleh dipakai ulang lewat <see cref="Reset"/> (tanpa alokasi per pemutaran).
    /// </summary>
    public sealed class AudioHandle
    {
        /// <summary>Nilai fade yang berarti "pakai fade out bawaan event".</summary>
        public const float UseEventFadeOut = -1f;

        /// <summary>Pengendali suara yang terikat; null jika permintaan putar ditolak atau belum diproses.</summary>
        private IAudioVoiceControl control;

        /// <summary>Nomor generasi suara saat diikat; dipakai untuk menolak perintah ke suara yang sudah berganti.</summary>
        private int generation;

        /// <summary>True jika handle terikat ke suara (permintaan putar diterima pemutar).</summary>
        public bool IsBound => control != null;

        /// <summary>
        /// Mengikat handle ke suara yang baru dimulai. Dipanggil oleh pemutar audio, bukan oleh pemanggil.
        /// </summary>
        /// <param name="newControl">Pengendali suara.</param>
        /// <param name="newGeneration">Nomor generasi suara saat ini.</param>
        public void Bind(IAudioVoiceControl newControl, int newGeneration)
        {
            control = newControl;
            generation = newGeneration;
        }

        /// <summary>
        /// Melepas ikatan sehingga handle bisa dipakai untuk permintaan putar berikutnya.
        /// </summary>
        public void Reset()
        {
            control = null;
            generation = 0;
        }

        /// <summary>
        /// Menyatakan apakah suara yang diikat masih diputar.
        /// </summary>
        /// <returns>True jika terikat dan suara masih berjalan.</returns>
        public bool IsPlaying()
        {
            return control != null && control.IsPlaying(generation);
        }

        /// <summary>
        /// Menghentikan suara seketika. Aman dipanggil walau handle tidak terikat atau suara sudah selesai.
        /// </summary>
        public void Stop()
        {
            if (control != null)
            {
                control.Stop(generation);
            }
        }

        /// <summary>
        /// Memudarkan suara lalu menghentikannya. Aman dipanggil walau handle tidak terikat.
        /// </summary>
        /// <param name="fadeSeconds">Durasi pudar (detik). Default memakai fade out bawaan event.</param>
        public void FadeOut(float fadeSeconds = UseEventFadeOut)
        {
            if (control != null)
            {
                control.FadeOut(generation, fadeSeconds);
            }
        }
    }
}
