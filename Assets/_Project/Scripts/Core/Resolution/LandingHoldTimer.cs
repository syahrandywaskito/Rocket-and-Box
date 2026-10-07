using System;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Menghitung durasi roket berada di Area Pendaratan dan menyatakan hold selesai (syarat Win).
    /// Memiliki toleransi singkat (exit grace) jika roket keluar-masuk sesaat agar tidak langsung reset.
    /// </summary>
    public class LandingHoldTimer
    {
        private readonly float holdDurationSeconds;
        private readonly float exitGraceSeconds;

        private float currentHoldDuration;
        private float currentGraceDuration;
        private bool isHoldComplete;

        /// <summary>
        /// Membuat instansiasi timer penahan pendaratan dengan durasi target dan toleransi keluar area.
        /// </summary>
        /// <param name="holdDurationSeconds">Durasi wajib bertahan terus-menerus di area pendaratan (detik).</param>
        /// <param name="exitGraceSeconds">Toleransi waktu roket berada di luar area sebelum timer di-reset (detik).</param>
        public LandingHoldTimer(float holdDurationSeconds = 0.2f, float exitGraceSeconds = 0.05f)
        {
            this.holdDurationSeconds = Math.Max(0f, holdDurationSeconds);
            this.exitGraceSeconds = Math.Max(0f, exitGraceSeconds);
        }

        /// <summary>Target durasi wajib hold untuk memicu pendaratan sah (detik).</summary>
        public float HoldDurationSeconds => holdDurationSeconds;

        /// <summary>Toleransi waktu jeda saat keluar dari area pendaratan (detik).</summary>
        public float ExitGraceSeconds => exitGraceSeconds;

        /// <summary>Akumulasi durasi hold saat ini (detik).</summary>
        public float CurrentHoldDuration => currentHoldDuration;

        /// <summary>Durasi jeda toleransi keluar area saat ini (detik).</summary>
        public float CurrentGraceDuration => currentGraceDuration;

        /// <summary>Status apakah durasi hold telah terpenuhi.</summary>
        public bool IsHoldComplete => isHoldComplete;

        /// <summary>
        /// Progres hold saat ini dalam rentang 0.0 sampai 1.0.
        /// </summary>
        public float HoldProgress
        {
            get
            {
                if (holdDurationSeconds <= 0f)
                {
                    return 1f;
                }

                float progress = currentHoldDuration / holdDurationSeconds;
                if (progress < 0f) return 0f;
                if (progress > 1f) return 1f;
                return progress;
            }
        }

        /// <summary>
        /// Memperbarui perhitungan waktu hold setiap frame atau fixed physics step.
        /// </summary>
        /// <param name="isInsideArea">Status apakah bagian roket sedang berada di dalam trigger Area Pendaratan.</param>
        /// <param name="deltaTime">Delta waktu langkah fisika atau frame (detik).</param>
        /// <returns>True jika durasi hold telah berhasil terpenuhi.</returns>
        public bool Update(bool isInsideArea, float deltaTime)
        {
            if (isHoldComplete)
            {
                return true;
            }

            if (deltaTime <= 0f)
            {
                return isHoldComplete;
            }

            if (isInsideArea)
            {
                // Roket berada di area: reset toleransi jeda keluar dan tambahkan durasi hold
                currentGraceDuration = 0f;
                currentHoldDuration += deltaTime;

                if (currentHoldDuration >= holdDurationSeconds)
                {
                    isHoldComplete = true;
                    return true;
                }
            }
            else
            {
                // Roket keluar dari area: jika sebelumnya sudah mulai hold, hitung grace period
                if (currentHoldDuration > 0f)
                {
                    currentGraceDuration += deltaTime;

                    if (currentGraceDuration > exitGraceSeconds)
                    {
                        // Melebihi batas toleransi: reset akumulasi hold
                        currentHoldDuration = 0f;
                        currentGraceDuration = 0f;
                    }
                }
            }

            return isHoldComplete;
        }

        /// <summary>
        /// Mengatur ulang seluruh perhitungan timer hold dan grace ke kondisi awal.
        /// </summary>
        public void Reset()
        {
            currentHoldDuration = 0f;
            currentGraceDuration = 0f;
            isHoldComplete = false;
        }
    }
}
