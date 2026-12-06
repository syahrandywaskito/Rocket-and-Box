using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Area zona pendaratan akhir yang mendeteksi sentuhan badan roket yang sah untuk memicu kondisi menang.
    /// </summary>
    public class LandingZone : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan laporan bahwa roket telah menyentuh zona pendaratan.</summary>
        [SerializeField] private VoidEventChannel onLandingZoneReachedChannel;

        [Header("Detection Settings")]

        /// <summary>LayerMask lapisan badan roket yang sah untuk memicu pendaratan.</summary>
        [SerializeField] private LayerMask rocketBodyLayers;

        /// <summary>Status apakah laporan pendaratan telah terkirim pada ronde ini.</summary>
        private bool hasReportedLanding;

        /// <summary>
        /// Menangkap tabrakan fisik solid dengan objek lain.
        /// </summary>
        /// <param name="collision">Data kontak tabrakan 2D.</param>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            EvaluateContact(collision.gameObject.layer);
        }

        /// <summary>
        /// Menangkap kontak trigger collider dengan objek lain.
        /// </summary>
        /// <param name="otherCollider">Collider objek yang masuk ke area.</param>
        private void OnTriggerEnter2D(Collider2D otherCollider)
        {
            EvaluateContact(otherCollider.gameObject.layer);
        }

        /// <summary>
        /// Memeriksa apakah layer objek yang menyentuh zona adalah badan roket yang sah.
        /// </summary>
        /// <param name="targetLayer">Nomor layer objek yang bersentuhan.</param>
        private void EvaluateContact(int targetLayer)
        {
            // Jika LandingArea tersedia, pendaratan sah hanya dipicu via trigger LandingArea dengan hold timer (PRD 3.3)
            if (landingArea != null)
            {
                return;
            }

            if (hasReportedLanding)
            {
                return;
            }

            if (IsRocketBodyLayer(targetLayer))
            {
                ReportLanding();
            }
        }

        /// <summary>
        /// Memeriksa apakah layer terdaftar di dalam LayerMask badan roket.
        /// </summary>
        /// <param name="layer">Nomor layer yang diuji.</param>
        /// <returns>True jika layer termasuk badan roket yang sah.</returns>
        private static int cachedTipLayer = -2;

        private bool IsRocketBodyLayer(int layer)
        {
            if (cachedTipLayer == -2)
            {
                cachedTipLayer = LayerMask.NameToLayer("Tip");
            }

            if (cachedTipLayer != -1 && layer == cachedTipLayer)
            {
                return false;
            }

            return (rocketBodyLayers.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// Menandai status pendaratan dan menembakkan event ke event channel.
        /// </summary>
        private void ReportLanding()
        {
            hasReportedLanding = true;

            if (onLandingZoneReachedChannel != null)
            {
                onLandingZoneReachedChannel.RaiseEvent();
            }
        }

        [Header("Landing Area")]

        /// <summary>Komponen LandingArea (trigger pendaratan dengan hold timer) pada child LandingZone.</summary>
        [SerializeField] private LandingArea landingArea;

        /// <summary>Mendapatkan referensi ke LandingArea trigger.</summary>
        public LandingArea Area => landingArea;

        /// <summary>
        /// Menginisialisasi referensi LandingArea otomatis dari child jika belum di-assign.
        /// </summary>
        private void Awake()
        {
            if (landingArea == null)
            {
                landingArea = GetComponentInChildren<LandingArea>();
            }
        }

        /// <summary>
        /// Mengatur ulang status zona pendaratan dan child area untuk ronde baru.
        /// </summary>
        public void ResetZone()
        {
            hasReportedLanding = false;
            if (landingArea != null)
            {
                landingArea.ResetArea();
            }
        }
    }
}
