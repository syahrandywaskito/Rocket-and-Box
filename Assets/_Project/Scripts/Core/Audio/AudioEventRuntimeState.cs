namespace ProjectRocket.Core
{
    /// <summary>
    /// State runtime satu event suara: selector klip, waktu putar terakhir, dan jumlah instance yang sedang bunyi.
    /// Dipisah dari asset event agar asset tetap read-only saat runtime.
    /// </summary>
    public sealed class AudioEventRuntimeState
    {
        /// <summary>Waktu (detik) pemutaran terakhir; sangat kecil agar pemutaran pertama tidak terkena cooldown.</summary>
        private double lastPlayTimeSeconds = double.NegativeInfinity;

        /// <summary>
        /// Membuat state runtime.
        /// </summary>
        /// <param name="selector">Selector klip milik event ini.</param>
        public AudioEventRuntimeState(AudioClipSelector selector)
        {
            Selector = selector;
        }

        /// <summary>Selector klip milik event ini.</summary>
        public AudioClipSelector Selector { get; private set; }

        /// <summary>Jumlah instance event ini yang sedang bunyi.</summary>
        public int ActiveInstanceCount { get; private set; }

        /// <summary>
        /// Memutuskan apakah event boleh diputar sekarang (cooldown dan batas instance).
        /// </summary>
        /// <param name="nowSeconds">Waktu sekarang (detik).</param>
        /// <param name="cooldownSeconds">Cooldown event (detik); 0 berarti tanpa cooldown.</param>
        /// <param name="maxInstances">Batas instance bersamaan; 0 atau kurang berarti tanpa batas.</param>
        /// <returns>True jika boleh diputar.</returns>
        public bool CanPlay(double nowSeconds, float cooldownSeconds, int maxInstances)
        {
            if (maxInstances > 0 && ActiveInstanceCount >= maxInstances)
            {
                return false;
            }

            return cooldownSeconds <= 0f || nowSeconds - lastPlayTimeSeconds >= cooldownSeconds;
        }

        /// <summary>
        /// Mencatat bahwa satu instance event mulai diputar.
        /// </summary>
        /// <param name="nowSeconds">Waktu sekarang (detik).</param>
        public void RegisterPlay(double nowSeconds)
        {
            ActiveInstanceCount++;
            lastPlayTimeSeconds = nowSeconds;
        }

        /// <summary>
        /// Mencatat bahwa satu instance event berhenti. Tidak pernah membuat hitungan negatif.
        /// </summary>
        public void RegisterStop()
        {
            if (ActiveInstanceCount > 0)
            {
                ActiveInstanceCount--;
            }
        }
    }
}
