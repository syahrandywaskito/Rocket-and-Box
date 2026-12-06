using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Trigger di sisi atas platform Landing Zone.
    /// Mendeteksi bagian roket mana pun (termasuk Tip) berada di dalam area,
    /// memperbarui LandingHoldTimer setiap langkah fisika (0,2 detik hold terus-menerus),
    /// dan menyiarkan event OnLandingZoneReached saat hold selesai.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LandingArea : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan laporan bahwa hold pendaratan telah berhasil terpenuhi.</summary>
        [SerializeField] private VoidEventChannel onLandingZoneReachedChannel;

        [Header("Hold Settings")]

        /// <summary>Durasi wajib berada di area pendaratan secara stabil terus-menerus (detik).</summary>
        [SerializeField] private float holdDurationSeconds = 0.2f;

        /// <summary>Toleransi waktu roket keluar area sesaat sebelum timer di-reset (detik).</summary>
        [SerializeField] private float exitGraceSeconds = 0.05f;

        [Header("Detection Settings")]

        /// <summary>LayerMask lapisan badan roket yang sah untuk memicu timer pendaratan.</summary>
        [SerializeField] private LayerMask rocketBodyLayers;

        /// <summary>Timer murni perhitungan durasi penahanan pendaratan.</summary>
        private LandingHoldTimer holdTimer;

        /// <summary>Kumpulan collider roket yang saat ini sedang tumpang tindih di dalam area trigger.</summary>
        private readonly System.Collections.Generic.HashSet<Collider2D> activeRocketColliders = new System.Collections.Generic.HashSet<Collider2D>();

        /// <summary>Status apakah kemenangan pendaratan telah berhasil dilaporkan pada ronde ini.</summary>
        private bool hasReportedLanding;

        /// <summary>Cache collider trigger area pendaratan agar tidak lookup di FixedUpdate.</summary>
        private Collider2D areaCollider;

        /// <summary>Cache collider fisik solid platform LandingZone tempat kedua thruster wajib menapak.</summary>
        private Collider2D platformCollider;

        /// <summary>Nilai progres hold saat ini (0.0 sampai 1.0) untuk kebutuhan umpan balik visual.</summary>
        public float HoldProgress => holdTimer?.HoldProgress ?? 0f;

        /// <summary>Status apakah durasi hold telah berhasil terpenuhi.</summary>
        public bool IsHoldComplete => holdTimer?.IsHoldComplete ?? false;

        /// <summary>Status apakah seluruh bagian roket (body, tip, thruster kiri & kanan) saat ini berada di dalam area.</summary>
        public bool AreAllPartsInside => CheckAllPartsInside();

        /// <summary>
        /// Menginisialisasi timer dan memastikan trigger collider aktif saat komponen dibangkitkan.
        /// </summary>
        private void Awake()
        {
            holdTimer = new LandingHoldTimer(holdDurationSeconds, exitGraceSeconds);

            areaCollider = GetComponent<Collider2D>();
            if (areaCollider != null)
            {
                areaCollider.isTrigger = true;
            }

            ResolvePlatformCollider();
        }

        private bool hasSearchedPlatformCollider;

        private void ResolvePlatformCollider()
        {
            if (platformCollider != null || hasSearchedPlatformCollider || transform.parent == null)
            {
                return;
            }

            hasSearchedPlatformCollider = true;
            Collider2D[] parentColliders = transform.parent.GetComponents<Collider2D>();
            for (int i = 0; i < parentColliders.Length; i++)
            {
                if (parentColliders[i] != null && !parentColliders[i].isTrigger)
                {
                    platformCollider = parentColliders[i];
                    break;
                }
            }
        }

        /// <summary>
        /// Menangkap masuknya collider roket ke dalam Area Pendaratan.
        /// </summary>
        /// <param name="other">Collider objek yang masuk.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsRocketCollider(other))
            {
                activeRocketColliders.Add(other);
            }
        }

        /// <summary>
        /// Menangkap keluarnya collider roket dari Area Pendaratan.
        /// </summary>
        /// <param name="other">Collider objek yang keluar.</param>
        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsRocketCollider(other))
            {
                activeRocketColliders.Remove(other);
            }
        }

        /// <summary>
        /// Memeriksa apakah collider merupakan bagian dari roket pemain (Body, Tip, atau Thruster).
        /// </summary>
        private bool IsRocketCollider(Collider2D col)
        {
            if (col == null) return false;
            if (IsRocketLayer(col.gameObject.layer)) return true;
            return col.GetComponentInParent<RocketThrustMotor>() != null;
        }

        /// <summary>
        /// Memperbarui timer hold pada setiap langkah fisika (FixedUpdate).
        /// </summary>
        private void FixedUpdate()
        {
            if (hasReportedLanding)
            {
                return;
            }

            if (holdTimer == null)
            {
                holdTimer = new LandingHoldTimer(holdDurationSeconds, exitGraceSeconds);
            }

            bool isInside = CheckAllPartsInside();
            if (holdTimer.Update(isInside, Time.fixedDeltaTime))
            {
                ReportLanding();
            }
        }

        /// <summary>
        /// Memeriksa apakah semua bagian krusial roket (Body, Tip, ThrusterLeft, ThrusterRight)
        /// berada di dalam area pendaratan secara bersamaan dan tidak keluar batas horizontal pad.
        /// </summary>
        /// <returns>True jika seluruh bagian roket lengkap berada di dalam landing pad.</returns>
        private enum RocketPartKind { Unknown, Body, Tip, ThrusterLeft, ThrusterRight }
        private readonly System.Collections.Generic.Dictionary<Collider2D, RocketPartKind> cachedPartKinds = new System.Collections.Generic.Dictionary<Collider2D, RocketPartKind>();
        private static int cachedTipLayer = -2;

        private RocketPartKind GetPartKind(Collider2D col)
        {
            if (cachedPartKinds.TryGetValue(col, out RocketPartKind kind))
            {
                return kind;
            }

            string objName = col.gameObject.name;
            if (objName == "Rocket" || col.GetComponent<RocketBodyActivator>() != null)
            {
                kind = RocketPartKind.Body;
            }
            else if (objName == "Tip" || col.GetComponent<TipDetector>() != null)
            {
                kind = RocketPartKind.Tip;
            }
            else if (objName == "ThrusterLeft")
            {
                kind = RocketPartKind.ThrusterLeft;
            }
            else if (objName == "ThrusterRight")
            {
                kind = RocketPartKind.ThrusterRight;
            }
            else
            {
                kind = RocketPartKind.Unknown;
            }

            cachedPartKinds[col] = kind;
            return kind;
        }

        public bool CheckAllPartsInside()
        {
            if (activeRocketColliders.Count == 0)
            {
                return false;
            }

            bool hasBody = false;
            bool hasTip = false;
            bool hasThrusterLeft = false;
            bool hasThrusterRight = false;

            if (areaCollider == null) areaCollider = GetComponent<Collider2D>();
            ResolvePlatformCollider();
            Bounds areaBounds = areaCollider != null ? areaCollider.bounds : default;

            foreach (Collider2D col in activeRocketColliders)
            {
                if (col == null) continue;

                // Pastikan pusat collider tidak berada di luar batas horizontal area pendaratan
                if (areaCollider != null)
                {
                    float centerX = col.bounds.center.x;
                    if (centerX < areaBounds.min.x || centerX > areaBounds.max.x)
                    {
                        continue;
                    }
                }

                RocketPartKind kind = GetPartKind(col);
                if (kind == RocketPartKind.Body)
                {
                    hasBody = true;
                }
                else if (kind == RocketPartKind.Tip)
                {
                    // Jika Tip menyentuh permukaan solid LandingZone, pendaratan tidak sah (roket hancur)
                    if (platformCollider != null && col.IsTouching(platformCollider))
                    {
                        return false;
                    }
                    hasTip = true;
                }
                else if (kind == RocketPartKind.ThrusterLeft)
                {
                    // Pendaratan wajib menggunakan kedua thruster menapak pada permukaan solid LandingZone
                    if (platformCollider == null || col.IsTouching(platformCollider))
                    {
                        hasThrusterLeft = true;
                    }
                }
                else if (kind == RocketPartKind.ThrusterRight)
                {
                    if (platformCollider == null || col.IsTouching(platformCollider))
                    {
                        hasThrusterRight = true;
                    }
                }
            }

            return hasBody && hasTip && hasThrusterLeft && hasThrusterRight;
        }

        /// <summary>
        /// Memeriksa apakah layer tergolong bagian roket (Badan roket atau Tip roket).
        /// Box atau rintangan lain tidak dihitung.
        /// </summary>
        /// <param name="layer">Nomor layer objek.</param>
        /// <returns>True jika layer merupakan bagian roket yang sah.</returns>
        private bool IsRocketLayer(int layer)
        {
            if (cachedTipLayer == -2)
            {
                cachedTipLayer = LayerMask.NameToLayer("Tip");
            }

            if (cachedTipLayer != -1 && layer == cachedTipLayer)
            {
                return true;
            }

            return (rocketBodyLayers.value & (1 << layer)) != 0;
        }

        /// <summary>
        /// Menandai keberhasilan hold pendaratan dan menyiarkan sinyal ke event channel.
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
        /// Mengatur ulang timer dan status area pendaratan untuk ronde percobaan baru.
        /// </summary>
        public void ResetArea()
        {
            hasReportedLanding = false;
            activeRocketColliders.Clear();
            cachedPartKinds.Clear();
            holdTimer?.Reset();
        }

        /// <summary>
        /// Menggambar visual batas Area Pendaratan di Scene view saat objek dipilih.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }
        }
    }
}
