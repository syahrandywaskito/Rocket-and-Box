using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengelola pembuatan dan pelepasan 2D joint untuk menggantung kargo Box pada titik GrabPoint roket.
    /// </summary>
    public class BoxAttachment : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D utama roket yang menahan kaitan beban kargo.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Transform titik jangkar pengait (GrabPoint) tempat kargo digantung.</summary>
        [SerializeField] private Transform grabAnchorPoint;

        [SerializeField] private Collider2D[] rocketCollidersToIgnore;

        /// <summary>Konfigurasi parameter roket untuk tuning joint gantung kargo.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan event penautan kargo dengan payload RopeAnchors (PRD A-40, ARCHITECTURE 5.1).</summary>
        [SerializeField] private RopeAnchorsEventChannel onBoxGrabbedChannel;

        /// <summary>Event channel untuk menyiarkan event pelepasan kargo.</summary>
        [SerializeField] private VoidEventChannel onBoxReleasedChannel;

        /// <summary>Komponen joint fisika aktif yang menghubungkan roket dan kargo.</summary>
        private SpringJoint2D activeJoint;

        /// <summary>Referensi kargo Box yang saat ini sedang terkait pada roket.</summary>
        private Box currentAttachedBox;

        /// <summary>Event lokal saat kargo berhasil dikaitkan.</summary>
        public event System.Action<Box> OnBoxAttached;

        /// <summary>Event lokal saat kargo berhasil dilepaskan.</summary>
        public event System.Action<Box> OnBoxDetached;

        /// <summary>
        /// Mendapatkan status apakah roket sedang membawa kargo.
        /// </summary>
        public bool IsAttached => currentAttachedBox != null;

        /// <summary>
        /// Mendapatkan referensi kargo yang sedang dibawa (null jika tidak ada).
        /// </summary>
        public Box AttachedBox => currentAttachedBox;

        /// <summary>
        /// Menginisialisasi komponen dan mencari referensi collider roket secara otomatis.
        /// </summary>
        private void Awake()
        {
            if (grabAnchorPoint == null)
            {
                grabAnchorPoint = transform;
            }

            if (rocketBody == null)
            {
                rocketBody = GetComponentInParent<Rigidbody2D>();
            }

            if (rocketCollidersToIgnore == null || rocketCollidersToIgnore.Length == 0)
            {
                if (rocketBody != null)
                {
                    rocketCollidersToIgnore = rocketBody.GetComponentsInChildren<Collider2D>(true);
                }
            }
        }

        private void OnDisable()
        {
            if (currentAttachedBox != null)
            {
                DetachBox();
            }
        }

        /// <summary>
        /// Mengaitkan Box ke titik jangkar roket menggunakan HingeJoint2D agar kargo dapat berayun bebas.
        /// </summary>
        /// <param name="box">Objek Box yang akan dikaitkan.</param>
        public void AttachBox(Box box)
        {
            if (box == null || currentAttachedBox != null || box.Rigidbody == null)
            {
                return;
            }

            currentAttachedBox = box;

            // 1. Abaikan tabrakan antara seluruh collider roket (termasuk Tip) dengan Box yang dibawa
            SetRocketCollisionIgnored(box.Collider, true);

            // 2. Gunakan kembali SpringJoint2D pada GameObject rocketBody agar kargo menggantung dengan jarak dan terasa memantul (PRD 3.2 & ARCHITECTURE 7.4)
            GameObject jointHost = rocketBody != null ? rocketBody.gameObject : gameObject;
            if (activeJoint == null)
            {
                activeJoint = jointHost.GetComponent<SpringJoint2D>();
                if (activeJoint == null)
                {
                    activeJoint = jointHost.AddComponent<SpringJoint2D>();
                }
            }
            activeJoint.enabled = true;
            activeJoint.connectedBody = box.Rigidbody;
            activeJoint.autoConfigureConnectedAnchor = false;
            activeJoint.autoConfigureDistance = false;

            float distance = config != null ? config.GrabJointDistance : 0.8f;
            float frequency = config != null ? config.GrabJointFrequency : 4.0f;
            float dampingRatio = config != null ? config.GrabJointDampingRatio : 0.5f;

            activeJoint.distance = distance;
            activeJoint.frequency = frequency;
            activeJoint.dampingRatio = dampingRatio;

            // Anchor dihitung relatif terhadap sumbu lokal badan roket
            Vector2 localAnchor = jointHost.transform.InverseTransformPoint(grabAnchorPoint.position);
            activeJoint.anchor = localAnchor;

            // Hubungkan tepat di bagian atas tengah kargo (pakai ukuran lokal BoxCollider2D agar kebal rotasi)
            float boxTopOffset = 0.5f;
            if (box.Collider is BoxCollider2D boxCol)
            {
                boxTopOffset = (boxCol.size.y * 0.5f) + boxCol.offset.y;
            }
            else if (box.Collider != null)
            {
                boxTopOffset = box.Collider.bounds.extents.y;
            }
            activeJoint.connectedAnchor = new Vector2(0f, boxTopOffset);
            activeJoint.enableCollision = false;

            // 3. Perbarui status kargo
            box.SetCarrier(this);
            OnBoxAttached?.Invoke(box);

            if (onBoxGrabbedChannel != null)
            {
                onBoxGrabbedChannel.RaiseEvent(new RopeAnchors(grabAnchorPoint, box.transform));
            }
        }

        /// <summary>
        /// Melepaskan kaitan Box dari roket dan mengembalikan deteksi tabrakan fisik ke keadaan normal.
        /// </summary>
        public void DetachBox()
        {
            // 1. Nonaktifkan joint fisika tanpa Destroy agar tidak memicu alokasi/GC berulang
            if (activeJoint != null)
            {
                activeJoint.connectedBody = null;
                activeJoint.enabled = false;
            }

            if (currentAttachedBox == null)
            {
                return;
            }

            Box detachedBox = currentAttachedBox;

            // 2. Pulihkan deteksi tabrakan fisik dengan roket
            SetRocketCollisionIgnored(detachedBox.Collider, false);

            // 3. Perbarui status kargo
            currentAttachedBox = null;
            detachedBox.SetCarrier(null);
            OnBoxDetached?.Invoke(detachedBox);

            if (onBoxReleasedChannel != null)
            {
                onBoxReleasedChannel.RaiseEvent();
            }
        }

        /// <summary>
        /// Mengatur apakah seluruh collider roket mengabaikan tabrakan dengan collider kargo.
        /// </summary>
        /// <param name="boxCollider">Collider kargo target.</param>
        /// <param name="ignore">True untuk mengabaikan tabrakan, false untuk memulihkannya.</param>
        private void SetRocketCollisionIgnored(Collider2D boxCollider, bool ignore)
        {
            if (boxCollider == null || rocketCollidersToIgnore == null)
            {
                return;
            }

            int count = rocketCollidersToIgnore.Length;
            for (int i = 0; i < count; i++)
            {
                Collider2D rocketCollider = rocketCollidersToIgnore[i];
                if (rocketCollider != null && rocketCollider != boxCollider)
                {
                    Physics2D.IgnoreCollision(rocketCollider, boxCollider, ignore);
                }
            }
        }
    }
}
