namespace ProjectRocket.Data
{
    /// <summary>
    /// Kontrak kendali sebuah suara yang sedang diputar. Diimplementasi oleh pemutar di Presentation
    /// sehingga <see cref="AudioHandle"/> (di Data) tidak perlu mengenal AudioSource.
    /// Parameter generation mencegah handle lama menghentikan suara baru yang memakai pemutar yang sama.
    /// </summary>
    public interface IAudioVoiceControl
    {
        /// <summary>Menyatakan apakah suara dengan generation ini masih diputar (termasuk sedang tertunda).</summary>
        /// <param name="generation">Nomor generasi yang dicatat handle saat suara dimulai.</param>
        bool IsPlaying(int generation);

        /// <summary>Menghentikan suara dengan generation ini seketika. Diabaikan jika generation sudah usang.</summary>
        /// <param name="generation">Nomor generasi yang dicatat handle saat suara dimulai.</param>
        void Stop(int generation);

        /// <summary>Memudarkan suara dengan generation ini lalu menghentikannya. Diabaikan jika generation sudah usang.</summary>
        /// <param name="generation">Nomor generasi yang dicatat handle saat suara dimulai.</param>
        /// <param name="fadeSeconds">Durasi pudar (detik). Nilai negatif memakai fade out bawaan event.</param>
        void FadeOut(int generation, float fadeSeconds);
    }
}
