using ProjectRocket.Data;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Kumpulan sinyal platform dan kapabilitas browser/perangkat untuk penentuan skema kontrol.
    /// </summary>
    public readonly struct PlatformSignalData
    {
        /// <summary>Flag Application.isMobilePlatform dari engine Unity.</summary>
        public readonly bool IsMobilePlatform;

        /// <summary>Flag media query CSS (pointer: coarse) yang mengindikasikan layar sentuh primer.</summary>
        public readonly bool IsCoarsePointer;

        /// <summary>Jumlah titik sentuh maksimum (navigator.maxTouchPoints di browser).</summary>
        public readonly int TouchPointCount;

        /// <summary>Flag apakah user agent mengindikasikan perangkat mobile / tablet.</summary>
        public readonly bool IsMobileUserAgent;

        public PlatformSignalData(bool isMobilePlatform, bool isCoarsePointer, int touchPointCount, bool isMobileUserAgent)
        {
            IsMobilePlatform = isMobilePlatform;
            IsCoarsePointer = isCoarsePointer;
            TouchPointCount = touchPointCount;
            IsMobileUserAgent = isMobileUserAgent;
        }
    }

    /// <summary>
    /// Logika murni penentuan ControlScheme (Keyboard atau Touch) berdasarkan sinyal platform dan masukan aktual pemain.
    /// Memenuhi spesifikasi PRD 9.6 dan ARCHITECTURE 9.7 tanpa dependensi langsung ke runtime Unity/browser.
    /// </summary>
    public class ControlSchemeResolver
    {
        private ControlScheme currentScheme;

        /// <summary>
        /// Membuat instansiasi ControlSchemeResolver dengan skema default awal.
        /// </summary>
        /// <param name="initialScheme">Skema kendali awal.</param>
        public ControlSchemeResolver(ControlScheme initialScheme = ControlScheme.Keyboard)
        {
            currentScheme = initialScheme;
        }

        /// <summary>Skema kendali yang aktif saat ini.</summary>
        public ControlScheme CurrentScheme => currentScheme;

        /// <summary>
        /// Menentukan skema awal dari gabungan sinyal platform dan browser.
        /// Aturan PRD 9.6: Touch jika (mobile platform) ATAU (mobile user agent) ATAU (pointer kasar DAN ada titik sentuh); selain itu Keyboard.
        /// </summary>
        /// <param name="signals">Data sinyal perangkat / browser.</param>
        /// <returns>Skema kendali yang dievaluasi.</returns>
        public static ControlScheme ResolveInitial(PlatformSignalData signals)
        {
            if (signals.IsMobilePlatform || signals.IsMobileUserAgent || (signals.IsCoarsePointer && signals.TouchPointCount > 0))
            {
                return ControlScheme.Touch;
            }

            return ControlScheme.Keyboard;
        }

        /// <summary>
        /// Mengatur skema kendali awal berdasarkan sinyal platform.
        /// </summary>
        /// <param name="signals">Data sinyal perangkat / browser.</param>
        /// <returns>Skema kendali yang aktif setelah evaluasi.</returns>
        public ControlScheme InitializeFromSignals(PlatformSignalData signals)
        {
            currentScheme = ResolveInitial(signals);
            return currentScheme;
        }

        /// <summary>
        /// Memperbarui skema kendali saat ada interaksi input aktual dari pemain.
        /// PRD 9.6: Jika sentuhan diterima saat Keyboard -> ubah ke Touch; jika tombol keyboard ditekan saat Touch -> ubah ke Keyboard.
        /// </summary>
        /// <param name="incomingScheme">Jenis skema sumber input yang terdeteksi aktif.</param>
        /// <param name="hasChanged">True jika skema berubah dari sebelumnya.</param>
        /// <returns>Skema kendali aktif saat ini.</returns>
        public ControlScheme OnInputActivity(ControlScheme incomingScheme, out bool hasChanged)
        {
            if (currentScheme != incomingScheme)
            {
                currentScheme = incomingScheme;
                hasChanged = true;
            }
            else
            {
                hasChanged = false;
            }

            return currentScheme;
        }

        /// <summary>
        /// Menetapkan paksa skema kendali tertentu (misal untuk pengujian di Editor).
        /// </summary>
        /// <param name="scheme">Skema kendali yang dipaksakan.</param>
        public void ForceScheme(ControlScheme scheme)
        {
            currentScheme = scheme;
        }
    }
}
