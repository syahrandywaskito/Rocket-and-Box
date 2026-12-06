using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mendeteksi benturan fisik pada ujung atas roket (Tip) dan menyiarkan sinyal tabrakan fatal.
    /// </summary>
    public class TipDetector : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan laporan benturan Tip ke sistem pemutus hasil.</summary>
        [SerializeField] private VoidEventChannel onTipCrashedChannel;

        [Header("References")]

        /// <summary>Collider spesifik ujung Tip roket. Jika diisi, tabrakan pada collider lain akan diabaikan.</summary>
        [SerializeField] private Collider2D tipCollider;

        [Header("Hazard Detection")]

        /// <summary>LayerMask lapisan objek berbahaya yang dapat menghancurkan Tip saat bersentuhan.</summary>
        [SerializeField] private LayerMask hazardLayers = 32513;

        /// <summary>Status apakah laporan tabrakan telah dikirimkan pada percobaan ronde ini.</summary>
        private bool hasReportedCrash;

        /// <summary>
        /// Menginisialisasi komponen dan mencari dependensi tipCollider otomatis jika belum diisi.
        /// </summary>
        private void Awake()
        {
            if (tipCollider == null)
            {
                Transform tipChild = transform.Find("Tip");
                if (tipChild != null)
                {
                    tipCollider = tipChild.GetComponent<Collider2D>();
                }
                else
                {
                    tipCollider = GetComponent<Collider2D>();
                }
            }
        }

        /// <summary>
        /// Menangkap kejadian tabrakan fisik solid dengan objek lain.
        /// </summary>
        /// <param name="collision">Data kontak tabrakan 2D.</param>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryEvaluateCollision(collision);
        }

        /// <summary>
        /// Memastikan kontak fisik solid yang berkelanjutan pada Tip tetap terdeteksi.
        /// </summary>
        /// <param name="collision">Data kontak tabrakan 2D.</param>
        private void OnCollisionStay2D(Collision2D collision)
        {
            TryEvaluateCollision(collision);
        }

        private readonly System.Collections.Generic.Dictionary<Collider2D, Box> cachedBoxes =
            new System.Collections.Generic.Dictionary<Collider2D, Box>();

        private void OnDisable()
        {
            cachedBoxes.Clear();
        }

        private void TryEvaluateCollision(Collision2D collision)
        {
            if (hasReportedCrash || collision == null)
            {
                return;
            }

            // Di Unity 2D, collision.otherCollider adalah collider roket kita yang menyentuh rintangan.
            // Jika yang menabrak bukan tipCollider (misal kapsul badan roket atau thruster), abaikan tabrakan ini.
            if (tipCollider != null && collision.otherCollider != null && collision.otherCollider != tipCollider)
            {
                return;
            }

            Collider2D hitCollider = collision.collider;
            if (hitCollider == null || hitCollider.isTrigger)
            {
                return;
            }

            int hitLayer = hitCollider.gameObject.layer;
            if (!IsHazardLayer(hitLayer))
            {
                return;
            }

            // Box yang sedang dibawa roket tidak menghancurkan Tip
            if (!cachedBoxes.TryGetValue(hitCollider, out Box hitBox))
            {
                hitBox = hitCollider.GetComponentInParent<Box>();
                cachedBoxes[hitCollider] = hitBox;
            }

            if (hitBox != null && hitBox.IsCarried)
            {
                return;
            }

            EvaluateContact(hitLayer);
        }

        /// <summary>
        /// Menangkap kejadian masuknya area trigger collider objek lain.
        /// </summary>
        /// <param name="otherCollider">Collider objek yang bersentuhan.</param>
        private void OnTriggerEnter2D(Collider2D otherCollider)
        {
            // Trigger collider adalah area sensor non-solid (mis. LandingArea trigger, Pad trigger) dan bukan rintangan fisik fatal
            if (hasReportedCrash || otherCollider == null || otherCollider.isTrigger)
            {
                return;
            }

            if (tipCollider != null && !tipCollider.IsTouching(otherCollider))
            {
                return;
            }

            Box hitBox = otherCollider.GetComponentInParent<Box>();
            if (hitBox != null && hitBox.IsCarried)
            {
                return;
            }

            EvaluateContact(otherCollider.gameObject.layer);
        }

        /// <summary>
        /// Memeriksa apakah layer objek yang disentuh termasuk dalam kategori rintangan berbahaya.
        /// </summary>
        /// <param name="targetLayer">Nomor layer objek yang disentuh.</param>
        private void EvaluateContact(int targetLayer)
        {
            if (hasReportedCrash)
            {
                return;
            }

            if (IsHazardLayer(targetLayer))
            {
                ReportTipCrash();
            }
        }

        /// <summary>
        /// Menentukan apakah suatu indeks layer terdaftar di dalam LayerMask rintangan solid.
        /// Seluruh objek solid (Platform, Boundary, LandingZone, StartPad, BoxSpawnPad, SwitchPad, Door, Box tidak dibawa) menghancurkan Tip.
        /// </summary>
        /// <param name="layer">Nomor layer yang diuji.</param>
        /// <returns>True jika layer termasuk target rintangan berbahaya.</returns>
        private static int cachedLandingAreaLayer = -2;

        private bool IsHazardLayer(int layer)
        {
            if (cachedLandingAreaLayer == -2)
            {
                cachedLandingAreaLayer = LayerMask.NameToLayer("LandingArea");
            }

            if (cachedLandingAreaLayer != -1 && layer == cachedLandingAreaLayer)
            {
                return false;
            }

            return (hazardLayers.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// Menandai status tabrakan dan menyiarkan event OnTipCrashed ke event channel.
        /// </summary>
        private void ReportTipCrash()
        {
            hasReportedCrash = true;

            if (onTipCrashedChannel != null)
            {
                onTipCrashedChannel.RaiseEvent();
            }
        }

        /// <summary>
        /// Mengatur ulang status detektor untuk memulai ronde percobaan baru.
        /// </summary>
        public void ResetDetector()
        {
            hasReportedCrash = false;
        }
    }
}
