using System;
using ProjectRocket.Data;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Menyimpan pengali volume linear (0 sampai 1) per bus audio, misalnya dari slider Musik dan SFX.
    /// </summary>
    public sealed class AudioBusVolumes
    {
        /// <summary>Pengali volume per bus, diindeks dengan nilai enum <see cref="AudioBus"/>.</summary>
        private readonly float[] gains;

        /// <summary>
        /// Membuat penyimpan volume dengan semua bus pada volume penuh.
        /// </summary>
        public AudioBusVolumes()
        {
            gains = new float[Enum.GetValues(typeof(AudioBus)).Length];
            for (int index = 0; index < gains.Length; index++)
            {
                gains[index] = 1f;
            }
        }

        /// <summary>
        /// Mengatur volume satu bus. Nilai dijepit ke rentang 0 sampai 1.
        /// </summary>
        /// <param name="bus">Bus yang diatur.</param>
        /// <param name="linearGain">Pengali volume linear.</param>
        public void SetGain(AudioBus bus, float linearGain)
        {
            gains[(int)bus] = Math.Max(0f, Math.Min(1f, linearGain));
        }

        /// <summary>
        /// Membaca volume satu bus.
        /// </summary>
        /// <param name="bus">Bus yang dibaca.</param>
        /// <returns>Pengali volume linear (0 sampai 1).</returns>
        public float GetGain(AudioBus bus)
        {
            return gains[(int)bus];
        }
    }
}
