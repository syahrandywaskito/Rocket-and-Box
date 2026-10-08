namespace ProjectRocket.Data
{
    /// <summary>
    /// Tingkat resolusi render grafis untuk perangkat WebGL (PRD 9.5, ARCHITECTURE 9.5, A-36).
    /// Memetakan batas devicePixelRatio pada canvas browser WebGL.
    /// </summary>
    public enum GraphicsQuality
    {
        /// <summary>Resolusi rendah, membatasi devicePixelRatio ke 1.0 untuk performa maksimal di perangkat hemat daya.</summary>
        Low = 0,

        /// <summary>Resolusi sedang, membatasi devicePixelRatio ke 1.5 sebagai keseimbangan performa dan ketajaman visual.</summary>
        Medium = 1,

        /// <summary>Resolusi tinggi, membatasi devicePixelRatio ke 2.0 (atau native) untuk ketajaman visual maksimal.</summary>
        High = 2
    }
}
