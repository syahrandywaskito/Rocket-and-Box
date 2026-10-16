using System;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Mengubah desibel ke pengali volume linear untuk AudioSource.volume.
    /// </summary>
    public static class AudioDecibelConverter
    {
        /// <summary>Batas bawah desibel yang dianggap hening.</summary>
        public const float SilenceDecibels = -80f;

        /// <summary>
        /// Mengubah desibel ke pengali linear.
        /// </summary>
        /// <param name="decibels">Nilai dalam desibel.</param>
        /// <returns>Pengali linear; 0 jika di bawah atau sama dengan <see cref="SilenceDecibels"/>.</returns>
        public static float ToLinear(float decibels)
        {
            if (decibels <= SilenceDecibels)
            {
                return 0f;
            }

            return (float)Math.Pow(10.0, decibels / 20.0);
        }
    }
}
