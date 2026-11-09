using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Pintu rintangan solid (layer Door) yang membuka jalurnya hanya saat sakelar SwitchPad pasangannya sedang aktif.
    /// </summary>
    public class Door : MonoBehaviour, IDoorStateProvider
    {
        [Header("References")]

        /// <summary>Komponen SwitchPad pengendali pintu ini.</summary>
        [SerializeField] private SwitchPad switchPad;

        /// <summary>Collider2D solid pintu yang menghalangi pergerakan dan membahayakan Tip saat pintu tertutup.</summary>
        [SerializeField] private Collider2D doorCollider;

        /// <summary>SpriteRenderer visual pintu untuk menampilkan indikator buka/tutup.</summary>
        [SerializeField] private SpriteRenderer doorRenderer;

        [Header("Animation")]

        /// <summary>Frame animasi sprite saat pintu tertutup (WallClose_F1, WallClose_F2).</summary>
        [SerializeField] private Sprite[] closedSprites;

        /// <summary>Frame animasi sprite saat pintu terbuka (WallOpen_F1, WallOpen_F2).</summary>
        [SerializeField] private Sprite[] openSprites;

        /// <summary>Kecepatan pergantian frame animasi pintu (frame per detik).</summary>
        [SerializeField] private float animationFps = 4f;

        /// <summary>Status apakah pintu saat ini sedang dalam kondisi terbuka.</summary>
        private bool isOpen;

        private float animationTimer;
        private int currentFrameIndex;

        /// <summary>Event lokal saat status pintu berubah (true = terbuka, false = tertutup).</summary>
        public event System.Action<bool> OnDoorStateChanged;

        /// <summary>
        /// Mendapatkan status apakah pintu saat ini sedang terbuka.
        /// </summary>
        public bool IsOpen => isOpen;

        /// <summary>
        /// Mendapatkan komponen SwitchPad pengendali pintu ini (jika ada).
        /// </summary>
        public SwitchPad SwitchPad => switchPad;

        /// <summary>
        /// Mendapatkan warna modulasi sakelar SwitchPad pengendali atau putih jika netral.
        /// </summary>
        public Color LockColor => (switchPad != null) ? switchPad.GetCurrentModulateColor() : Color.white;

        public Color GetLockColor() => LockColor;

        /// <summary>
        /// Menginisialisasi komponen dan mencari dependensi secara otomatis jika belum diisi di Inspector.
        /// </summary>
        private void Awake()
        {
            if (doorCollider == null)
            {
                doorCollider = GetComponent<Collider2D>();
            }

            if (doorRenderer == null)
            {
                doorRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            EnsureSlicedTilingSetup();
        }

        private void OnValidate()
        {
            if (doorCollider == null)
            {
                doorCollider = GetComponent<Collider2D>();
            }

            if (doorRenderer == null)
            {
                doorRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            EnsureSlicedTilingSetup();
        }

        private void EnsureSlicedTilingSetup()
        {
            if (doorRenderer != null && doorRenderer.sprite != null && doorRenderer.sprite.border != Vector4.zero)
            {
                if (doorRenderer.drawMode == SpriteDrawMode.Simple)
                {
                    doorRenderer.drawMode = SpriteDrawMode.Sliced;
                }
            }

            if (doorCollider is BoxCollider2D boxCollider && !boxCollider.autoTiling)
            {
                boxCollider.autoTiling = true;
            }
        }

        /// <summary>
        /// Mendaftarkan listener event ke SwitchPad saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (switchPad != null)
            {
                switchPad.OnSwitchStateChanged += HandleSwitchStateChanged;
            }
        }

        /// <summary>
        /// Melepaskan listener event dari SwitchPad saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (switchPad != null)
            {
                switchPad.OnSwitchStateChanged -= HandleSwitchStateChanged;
            }
        }

        /// <summary>
        /// Menginisialisasi status awal pintu saat permainan dimulai berdasarkan kondisi SwitchPad.
        /// </summary>
        private void Start()
        {
            bool initialOpenState = switchPad != null && switchPad.IsActive;
            SetOpen(initialOpenState);
        }

        private void Update()
        {
            Sprite[] activeSprites = isOpen ? openSprites : closedSprites;
            if (doorRenderer == null || activeSprites == null || activeSprites.Length == 0 || animationFps <= 0f)
            {
                return;
            }

            animationTimer += Time.deltaTime;
            float frameDuration = 1f / animationFps;
            if (animationTimer >= frameDuration)
            {
                animationTimer -= frameDuration;
                currentFrameIndex = (currentFrameIndex + 1) % activeSprites.Length;
                ApplyCurrentSprite(activeSprites);
            }
        }

        /// <summary>
        /// Menangani pembaruan status sakelar dari SwitchPad dan menyesuaikan keadaan pintu.
        /// </summary>
        /// <param name="isSwitchActive">True jika sakelar sedang aktif ditekan Box yang cocok.</param>
        private void HandleSwitchStateChanged(bool isSwitchActive)
        {
            SetOpen(isSwitchActive);
        }

        /// <summary>
        /// Mengubah status buka atau tutup pintu serta mengaktifkan/menonaktifkan collider solidnya.
        /// </summary>
        /// <param name="open">True untuk membuka pintu (collider mati), false untuk menutup pintu (collider aktif).</param>
        public void SetOpen(bool open)
        {
            isOpen = open;

            if (doorCollider != null)
            {
                doorCollider.enabled = !open;
            }

            if (doorRenderer != null)
            {
                Sprite[] activeSprites = open ? openSprites : closedSprites;
                bool hasCustomSprites = activeSprites != null && activeSprites.Length > 0;

                Color color = doorRenderer.color;
                color.a = (open && !hasCustomSprites) ? 0.2f : 1.0f;
                doorRenderer.color = color;

                if (hasCustomSprites)
                {
                    currentFrameIndex %= activeSprites.Length;
                    ApplyCurrentSprite(activeSprites);
                }
            }

            OnDoorStateChanged?.Invoke(isOpen);
        }

        private void ApplyCurrentSprite(Sprite[] activeSprites)
        {
            Sprite nextSprite = activeSprites[currentFrameIndex];
            if (nextSprite != null && doorRenderer.sprite != nextSprite)
            {
                Vector2 currentSize = doorRenderer.size;
                doorRenderer.sprite = nextSprite;
                if (doorRenderer.drawMode != SpriteDrawMode.Simple)
                {
                    doorRenderer.size = currentSize;
                }
            }
        }

        /// <summary>
        /// Menghubungkan komponen SwitchPad pengendali pintu secara dinamis (misal pada pengujian atau setup instansiasi).
        /// </summary>
        /// <param name="targetSwitchPad">Komponen SwitchPad yang menjadi pengendali.</param>
        public void ConnectSwitchPad(SwitchPad targetSwitchPad)
        {
            if (switchPad != null)
            {
                switchPad.OnSwitchStateChanged -= HandleSwitchStateChanged;
            }

            switchPad = targetSwitchPad;

            if (switchPad != null && isActiveAndEnabled)
            {
                switchPad.OnSwitchStateChanged += HandleSwitchStateChanged;
                SetOpen(switchPad.IsActive);
            }
        }
    }
}
