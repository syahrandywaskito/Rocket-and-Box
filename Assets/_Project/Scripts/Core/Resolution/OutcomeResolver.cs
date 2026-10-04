namespace ProjectRocket.Core
{
    /// <summary>
    /// Menampung laporan kontak fisika dalam satu frame dan memutuskan hasil menang atau kalah secara adil.
    /// </summary>
    public class OutcomeResolver
    {
        /// <summary>Status apakah ujung atas roket (Tip) telah dilaporkan menabrak benda solid.</summary>
        private bool hasTipCrashed;

        /// <summary>Status apakah bagian badan roket telah dilaporkan menyentuh Landing Zone.</summary>
        private bool hasLandingZoneReached;

        /// <summary>Status apakah hasil evaluasi ronde ini telah diputuskan dan dikunci.</summary>
        private bool isResolved;

        /// <summary>Hasil keputusan akhir yang tersimpan untuk percobaan saat ini.</summary>
        private OutcomeResult resolvedOutcome = OutcomeResult.None;

        /// <summary>
        /// Mendapatkan status apakah hasil ronde sudah diputuskan dan dikunci.
        /// </summary>
        public bool IsResolved => isResolved;

        /// <summary>
        /// Mendapatkan hasil keputusan akhir yang tersimpan saat ini.
        /// </summary>
        public OutcomeResult ResolvedOutcome => resolvedOutcome;

        /// <summary>
        /// Melaporkan bahwa ujung roket (Tip) mengalami tabrakan dengan rintangan.
        /// </summary>
        public void ReportTipCrash()
        {
            if (isResolved)
            {
                return;
            }

            hasTipCrashed = true;
        }

        /// <summary>
        /// Melaporkan bahwa bagian roket yang sah menyentuh area Landing Zone.
        /// </summary>
        public void ReportLandingZoneReached()
        {
            if (isResolved)
            {
                return;
            }

            hasLandingZoneReached = true;
        }

        /// <summary>
        /// Mengevaluasi seluruh laporan yang terkumpul dan mengunci keputusan menang atau kalah.
        /// </summary>
        /// <returns>Hasil evaluasi ronde percobaan.</returns>
        public OutcomeResult ResolveOutcome()
        {
            if (isResolved)
            {
                return resolvedOutcome;
            }

            if (hasLandingZoneReached)
            {
                isResolved = true;
                resolvedOutcome = OutcomeResult.Win;
                return resolvedOutcome;
            }

            if (hasTipCrashed)
            {
                isResolved = true;
                resolvedOutcome = OutcomeResult.Lose;
                return resolvedOutcome;
            }

            return OutcomeResult.None;
        }

        /// <summary>
        /// Mengatur ulang seluruh laporan dan status keputusan untuk memulai percobaan baru.
        /// </summary>
        public void Reset()
        {
            hasTipCrashed = false;
            hasLandingZoneReached = false;
            isResolved = false;
            resolvedOutcome = OutcomeResult.None;
        }
    }
}
