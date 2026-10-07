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

        /// <summary>Status apakah pintu saat ini sedang dalam kondisi terbuka.</summary>
        private bool isOpen;

        /// <summary>Event lokal saat status pintu berubah (true = terbuka, false = tertutup).</summary>
        public event System.Action<bool> OnDoorStateChanged;

        /// <summary>
        /// Mendapatkan status apakah pintu saat ini sedang terbuka.
        /// </summary>
        public bool IsOpen => isOpen;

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
                Color color = doorRenderer.color;
                color.a = open ? 0.2f : 1.0f;
                doorRenderer.color = color;
            }

            OnDoorStateChanged?.Invoke(isOpen);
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
