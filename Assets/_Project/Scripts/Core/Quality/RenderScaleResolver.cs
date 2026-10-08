using ProjectRocket.Data;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Logika murni penentuan batas devicePixelRatio berdasarkan tingkat kualitas grafis (PRD 9.5, ARCHITECTURE 9.5, A-36).
    /// </summary>
    public static class RenderScaleResolver
    {
        /// <summary>Batas devicePixelRatio untuk resolusi Low (1.0x).</summary>
        public const float LowRatioLimit = 1.0f;

        /// <summary>Batas devicePixelRatio untuk resolusi Medium (1.5x).</summary>
        public const float MediumRatioLimit = 1.5f;

        /// <summary>Batas devicePixelRatio untuk resolusi High (2.0x).</summary>
        public const float HighRatioLimit = 2.0f;

        /// <summary>
        /// Mengonversi nilai enum GraphicsQuality ke nilai batas devicePixelRatio float (PRD A-36).
        /// </summary>
        /// <param name="quality">Tingkat kualitas grafis yang dipilih pemain.</param>
        /// <returns>Nilai float pengali batas rasio piksel.</returns>
        public static float ResolvePixelRatioLimit(GraphicsQuality quality)
        {
            switch (quality)
            {
                case GraphicsQuality.Low:
                    return LowRatioLimit;
                case GraphicsQuality.Medium:
                    return MediumRatioLimit;
                case GraphicsQuality.High:
                default:
                    return HighRatioLimit;
            }
        }
    }
}
