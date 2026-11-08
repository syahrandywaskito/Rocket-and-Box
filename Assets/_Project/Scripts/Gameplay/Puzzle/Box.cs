using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Entitas kargo berfisika yang dapat diangkut roket dan digunakan untuk memicu pad sakelar berpasangan warna.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Box : MonoBehaviour, IBoxStateProvider, IPuzzleColorEntity
    {
        [Header("Color & Identity")]

        /// <summary>Pilihan tipe warna dari Inspector (otomatis menyelaraskan ColorDefinition).</summary>
        [SerializeField] private BoxColorType colorType = BoxColorType.Red;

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

        /// <summary>Status apakah kargo ini telah terkunci permanen di dalam SwitchPad.</summary>
        private bool isLocked;

        /// <summary>Event lokal saat kargo Box muncul/di-spawn di level.</summary>
        public event System.Action OnBoxSpawned;

        /// <summary>Event lokal saat status pengangkutan kargo berubah (true = dibawa, false = dilepas).</summary>
        public event System.Action<bool> OnCarriedStateChanged;

        /// <summary>Event lokal saat definisi warna berubah (editor/runtime).</summary>
        public event System.Action OnColorDefinitionChanged;

        /// <summary>Event dari interface IPuzzleColorEntity.</summary>
        public event System.Action OnColorChanged;

        public Color GetCurrentModulateColor()
        {
            if (colorDefinition != null) return colorDefinition.ModulateColor;
            return BoxColorDefinition.GetDefaultColor(colorType);
        }

        public Sprite GetCurrentSymbolSprite()
        {
            if (colorDefinition != null) return colorDefinition.SymbolSprite;
            return null;
        }

        /// <summary>
        /// Mendapatkan enum tipe warna.
        /// </summary>
        public BoxColorType ColorType => colorType;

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
        /// Mendapatkan status apakah kargo telah terkunci di dalam SwitchPad (tidak bisa diambil dan dibekukan).
        /// </summary>
        public bool IsLocked => isLocked;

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

            SyncColorDefinition();
        }

        private void Start()
        {
            OnBoxSpawned?.Invoke();
        }

        private void OnValidate()
        {
            SyncColorDefinition();
        }

        /// <summary>
        /// Menyelaraskan ColorDefinition dari colorType atau sebaliknya.
        /// </summary>
        public void SyncColorDefinition()
        {
            if (colorDefinition == null || colorDefinition.ColorType != colorType)
            {
                var palette = BoxColorPalette.Instance;
                if (palette != null)
                {
                    var def = palette.GetDefinition(colorType);
                    if (def != null)
                    {
                        colorDefinition = def;
                    }
                }
            }
            else if (colorDefinition != null && colorDefinition.ColorType != colorType)
            {
                colorType = colorDefinition.ColorType;
            }

            OnColorDefinitionChanged?.Invoke();
            OnColorChanged?.Invoke();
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
            if (colorDefinition != null)
            {
                colorType = colorDefinition.ColorType;
            }
            OnColorDefinitionChanged?.Invoke();
            OnColorChanged?.Invoke();
        }

        /// <summary>
        /// Mengatur tipe warna kargo secara dinamis lewat enum.
        /// </summary>
        /// <param name="newType">Tipe warna baru.</param>
        public void SetColorType(BoxColorType newType)
        {
            colorType = newType;
            SyncColorDefinition();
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
            if (isCarried || isLocked || other == null)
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

        /// <summary>
        /// Mengunci Box saat sudah masuk ke dalam SwitchPad: tidak dapat diambil lagi oleh roket dan langsung dibekukan pergerakannya.
        /// </summary>
        public void LockOnSwitchPad()
        {
            if (isLocked)
            {
                return;
            }

            isLocked = true;

            if (isCarried)
            {
                ReleaseFromCarrier();
            }

            if (boxBody != null)
            {
                boxBody.linearVelocity = new Vector2(0f, Mathf.Min(0f, boxBody.linearVelocity.y));
                boxBody.angularVelocity = 0f;
                boxBody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            }

            transform.rotation = Quaternion.identity;

            if (boxCollider != null && boxCollider.IsTouchingLayers())
            {
                FreezeCompletely();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isLocked && collision != null && collision.collider != null && !collision.collider.isTrigger)
            {
                FreezeCompletely();
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (isLocked && collision != null && collision.collider != null && !collision.collider.isTrigger)
            {
                FreezeCompletely();
            }
        }

        private void FreezeCompletely()
        {
            if (boxBody == null)
            {
                return;
            }

            boxBody.linearVelocity = Vector2.zero;
            boxBody.angularVelocity = 0f;
            boxBody.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }
}
