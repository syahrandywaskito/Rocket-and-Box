namespace ProjectRocket.Data
{
    /// <summary>
    /// Kategori bus audio. Dipakai untuk routing event dan pengaturan volume per kategori
    /// (slider Musik dan slider SFX di Settings).
    /// </summary>
    public enum AudioBus
    {
        /// <summary>Efek suara gameplay (thruster, ledakan, grab, pintu).</summary>
        Sfx = 0,

        /// <summary>Musik latar. Event pada bus ini diputar lewat crossfade musik.</summary>
        Music = 1,

        /// <summary>Suara antarmuka (klik tombol, pop-up).</summary>
        Ui = 2
    }
}
