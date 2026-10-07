using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Entitas kargo berfisika yang dapat diangkut roket dan digunakan untuk memicu pad sakelar berpasangan warna.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Box : MonoBehaviour, IBoxStateProvider
    {
        [Header("Color & Identity")]

        /// <summary>Definisi warna dan identitas puzzle untuk kargo ini.</summary>
        [SerializeField] private BoxColorDefinition colorDefinition;

        [Header("References")]

        /// <summary>Rigidbody2D kargo untuk interaksi fisika dan kaitan joint.</summary>
        [SerializeField] private Rigidbody2D boxBody;

        /// <summary>Collider2D kargo untuk deteksi kontak pad dan rintangan.</summary>
        [SerializeField] private Collider2D boxCollider;

        /// <summary>SpriteRenderer visual kargo untuk menerapkan warna dari BoxColorDefinition.</summary>
        [SerializeField] private SpriteRenderer boxRenderer;

        /// <summary>Status apakah kargo ini sedang dikaitkan dan dibawa oleh roket.</summary>
        private bool isCarried;

        /// <summary>Event lokal saat status pengangkutan kargo berubah (true = dibawa, false = dilepas).</summary>
        public event System.Action<bool> OnCarriedStateChanged;

        /// <summary>
        /// Mendapatkan definisi warna dan identitas kargo.
        /// </summary>
        public BoxColorDefinition ColorDefinition => colorDefinition;

        /// <summary>
        /// Mendapatkan komponen Rigidbody2D kargo.
        /// </summary>
        public Rigidbody2D Rigidbody => boxBody;

        /// <summary>
        /// Mendapatkan komponen Collider2D kargo.
        /// </summary>
        public Collider2D Collider => boxCollider;

        /// <summary>
        /// Mendapatkan status apakah kargo sedang dibawa oleh roket.
        /// </summary>
        public bool IsCarried => isCarried;

        /// <summary>
        /// Menginisialisasi komponen dan mencari dependensi secara otomatis jika belum diisi.
        /// </summary>
        private void Awake()
        {
            if (boxBody == null)
            {
                boxBody = GetComponent<Rigidbody2D>();
            }

            if (boxCollider == null)
            {
                boxCollider = GetComponent<Collider2D>();
            }

            if (boxRenderer == null)
            {
                boxRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        /// <summary>
        /// Menerapkan warna visual awal berdasarkan BoxColorDefinition.
        /// </summary>
        private void Start()
        {
            ApplyColorVisual();
        }

        /// <summary>
        /// Mengatur warna SpriteRenderer sesuai warna identitas BoxColorDefinition.
        /// </summary>
        public void ApplyColorVisual()
        {
            if (boxRenderer != null && colorDefinition != null)
            {
                boxRenderer.color = colorDefinition.DisplayColor;
            }
        }

        /// <summary>Referensi komponen BoxAttachment yang saat ini membawa kargo ini.</summary>
        private BoxAttachment currentCarrier;

        /// <summary>
        /// Mengaitkan referensi pengangkut ke kargo.
        /// </summary>
        /// <param name="carrier">Komponen BoxAttachment pembawa.</param>
        public void SetCarrier(BoxAttachment carrier)
        {
            currentCarrier = carrier;
            SetCarried(carrier != null);
        }

        /// <summary>
        /// Meminta pengangkut untuk melepaskan kargo ini jika sedang dibawa.
        /// </summary>
        public void ReleaseFromCarrier()
        {
            if (currentCarrier != null)
            {
                currentCarrier.DetachBox();
            }
        }

        /// <summary>
        /// Mengatur status pengangkutan kargo dan memicu event perubahan status.
        /// </summary>
        /// <param name="carried">True jika kargo berhasil dikaitkan ke roket, false jika dilepaskan.</param>
        public void SetCarried(bool carried)
        {
            isCarried = carried;
            if (!carried)
            {
                currentCarrier = null;
            }
            OnCarriedStateChanged?.Invoke(isCarried);
        }

        /// <summary>
        /// Mengatur definisi warna kargo secara dinamis (misalnya saat pengujian atau instansiasi runtime).
        /// </summary>
        /// <param name="newColorDefinition">Definisi warna baru.</param>
        public void SetColorDefinition(BoxColorDefinition newColorDefinition)
        {
            colorDefinition = newColorDefinition;
            ApplyColorVisual();
        }

        /// <summary>
        /// Mendeteksi saat collider kargo bersentuhan dengan trigger pengait roket.
        /// </summary>
        /// <param name="other">Collider objek yang bersentuhan.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            CheckGrabberContact(other);
        }

        /// <summary>
        /// Memastikan kargo diambil jika roket berada di dekat kargo saat jeda regrab selesai.
        /// </summary>
        /// <param name="other">Collider objek yang berada dalam area trigger.</param>
        private void OnTriggerStay2D(Collider2D other)
        {
            CheckGrabberContact(other);
        }

        /// <summary>
        /// Memeriksa apakah collider yang menyentuh kargo memiliki komponen Grabber roket.
        /// </summary>
        /// <param name="other">Collider kandidat pengait.</param>
        private void CheckGrabberContact(Collider2D other)
        {
            if (isCarried || other == null)
            {
                return;
            }

            Grabber grabber = other.GetComponent<Grabber>();
            if (grabber == null)
            {
                grabber = other.GetComponentInParent<Grabber>();
            }

            if (grabber != null && grabber.CanGrab)
            {
                grabber.Grab(this);
            }
        }
    }
}
