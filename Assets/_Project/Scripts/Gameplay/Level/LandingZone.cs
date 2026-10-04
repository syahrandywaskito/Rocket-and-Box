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
        private bool IsRocketBodyLayer(int layer)
        {
            // Semua bagian roket (termasuk Tip) sah mendarat di Safe Zone
            int tipLayer = LayerMask.NameToLayer("Tip");
            if (tipLayer != -1 && layer == tipLayer)
            {
                return true;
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

        /// <summary>
        /// Mengatur ulang status zona pendaratan untuk ronde baru.
        /// </summary>
        public void ResetZone()
        {
            hasReportedLanding = false;
        }
    }
}
