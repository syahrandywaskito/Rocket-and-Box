using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengatur logika deteksi pengambilan otomatis kargo Box dan pelepasan kargo saat menerima sinyal dari pad.
    /// </summary>
    public class Grabber : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Komponen pengait fisik joint yang menghubungkan dan melepas kargo.</summary>
        [SerializeField] private BoxAttachment boxAttachment;

        /// <summary>Konfigurasi parameter roket untuk membaca durasi jeda waktu pengambilan kembali (regrab cooldown).</summary>
        [SerializeField] private RocketConfig config;

        /// <summary>Timer sisa durasi pendinginan sebelum roket diizinkan mengambil kargo kembali.</summary>
        private float regrabTimer;

        /// <summary>
        /// Mendapatkan status apakah roket saat ini sedang membawa kargo.
        /// </summary>
        public bool IsCarrying => boxAttachment != null && boxAttachment.IsAttached;

        /// <summary>
        /// Mendapatkan referensi kargo Box yang sedang dibawa roket saat ini (null jika tidak ada).
        /// </summary>
        public Box CarriedBox => boxAttachment != null ? boxAttachment.AttachedBox : null;

        /// <summary>
        /// Mendapatkan status apakah pengait siap mengambil kargo baru.
        /// </summary>
        public bool CanGrab => regrabTimer <= 0f && !IsCarrying;

        /// <summary>
        /// Menginisialisasi komponen dan mencari dependensi BoxAttachment otomatis jika belum diisi.
        /// </summary>
        private void Awake()
        {
            if (boxAttachment == null)
            {
                boxAttachment = GetComponent<BoxAttachment>();
            }
        }

        /// <summary>
        /// Mendaftarkan listener event detachment saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (boxAttachment != null)
            {
                boxAttachment.OnBoxDetached += HandleBoxDetached;
            }
        }

        /// <summary>
        /// Melepaskan listener event detachment saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            cachedBoxes.Clear();
            if (boxAttachment != null)
            {
                boxAttachment.OnBoxDetached -= HandleBoxDetached;
            }
        }

        /// <summary>
        /// Mengatur timer jeda regrab saat kargo terlepas dari pengait.
        /// </summary>
        /// <param name="detachedBox">Kargo yang baru terlepas.</param>
        private void HandleBoxDetached(Box detachedBox)
        {
            float cooldownDuration = config != null ? config.RegrabCooldownSeconds : 0.5f;
            regrabTimer = cooldownDuration;
        }

        /// <summary>
        /// Mengurangi timer pendinginan regrab pada setiap frame.
        /// </summary>
        private void Update()
        {
            if (regrabTimer > 0f)
            {
                regrabTimer -= Time.deltaTime;
            }
        }

        /// <summary>
        /// Memeriksa kontak dengan objek kargo saat collider pengait menyentuh objek lain.
        /// </summary>
        /// <param name="other">Collider objek yang bersentuhan.</param>
        private void OnTriggerEnter2D(Collider2D other)
        {
            TryGrabBoxFromCollider(other);
        }

        /// <summary>
        /// Memastikan kargo yang masih berada di dalam area pengait diambil begitu masa jeda regrab berakhir.
        /// </summary>
        /// <param name="other">Collider objek yang berada di dalam trigger.</param>
        private void OnTriggerStay2D(Collider2D other)
        {
            TryGrabBoxFromCollider(other);
        }

        private readonly System.Collections.Generic.Dictionary<Collider2D, Box> cachedBoxes =
            new System.Collections.Generic.Dictionary<Collider2D, Box>();

        /// <summary>
        /// Mencoba mendeteksi komponen Box pada collider target dan mengaitkannya jika syarat terpenuhi.
        /// </summary>
        /// <param name="targetCollider">Collider objek kandidat.</param>
        private void TryGrabBoxFromCollider(Collider2D targetCollider)
        {
            if (!CanGrab || targetCollider == null)
            {
                return;
            }

            if (!cachedBoxes.TryGetValue(targetCollider, out Box candidateBox))
            {
                candidateBox = targetCollider.GetComponentInParent<Box>();
                cachedBoxes[targetCollider] = candidateBox;
            }

            if (candidateBox != null)
            {
                Grab(candidateBox);
            }
        }

        /// <summary>
        /// Mengaitkan objek kargo Box jika pengait sedang siap mengambil kargo.
        /// </summary>
        /// <param name="box">Objek kargo yang akan diambil.</param>
        /// <returns>True jika kargo berhasil dikaitkan.</returns>
        public bool Grab(Box box)
        {
            if (!CanGrab || box == null || box.IsCarried || box.IsLocked)
            {
                return false;
            }

            if (boxAttachment != null)
            {
                boxAttachment.AttachBox(box);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Melepaskan kargo Box yang sedang dibawa dan memulai masa jeda regrab.
        /// </summary>
        public void ReleaseBox()
        {
            if (!IsCarrying)
            {
                return;
            }

            float cooldownDuration = config != null ? config.RegrabCooldownSeconds : 0.5f;
            regrabTimer = cooldownDuration;

            boxAttachment.DetachBox();
        }
    }
}
