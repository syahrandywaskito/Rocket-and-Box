using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Mengatur posisi dan ukuran orthographic kamera agar seluruh Level Frame (32 x 18 unit) selalu terlihat penuh di layar tanpa terpotong.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class LevelCameraFitter : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Komponen kamera yang dikendalikan ukuran orthographic-nya.</summary>
        [SerializeField] private UnityEngine.Camera targetCamera;

        /// <summary>Data konfigurasi dimensi Level Frame acuan.</summary>
        [SerializeField] private LevelFrameConfig frameConfig;

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal bahwa level baru telah dimuat untuk memperbarui ukuran kamera.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        /// <summary>Lebar piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar tanpa alokasi GC.</summary>
        private int lastScreenWidth;

        /// <summary>Tinggi piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar tanpa alokasi GC.</summary>
        private int lastScreenHeight;

        /// <summary>
        /// Menginisialisasi komponen dan mencari referensi kamera otomatis jika belum terpasang.
        /// </summary>
        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
            }
        }

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Menyesuaikan ukuran kamera pada awal eksekusi.
        /// </summary>
        private void Start()
        {
            FitCameraToFrame();
        }

        /// <summary>
        /// Memeriksa perubahan resolusi layar pada setiap frame dan menyesuaikan kamera jika ukuran berubah.
        /// </summary>
        private void Update()
        {
            int currentWidth = Screen.width;
            int currentHeight = Screen.height;

            if (currentWidth != lastScreenWidth || currentHeight != lastScreenHeight)
            {
                FitCameraToFrame();
            }
        }

        /// <summary>
        /// Menangani event saat level selesai dimuat untuk memastikan posisi dan ukuran kamera akurat.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            FitCameraToFrame();
        }

        /// <summary>
        /// Menghitung dan menerapkan posisi dan ukuran orthographic kamera berdasarkan rasio layar terkini dan LevelFrameConfig.
        /// </summary>
        public void FitCameraToFrame()
        {
            if (targetCamera == null)
            {
                return;
            }

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            if (lastScreenWidth <= 0 || lastScreenHeight <= 0)
            {
                return;
            }

            // Kunci posisi kamera tepat di pusat (0, 0, -10)
            transform.position = new Vector3(0f, 0f, -10f);

            float frameWidth = frameConfig != null ? frameConfig.FrameWidth : 32f;
            float frameHeight = frameConfig != null ? frameConfig.FrameHeight : 18f;

            float screenAspect = (float)lastScreenWidth / lastScreenHeight;

            // Seluruh frame selalu terlihat penuh di rasio layar apa pun:
            // orthographicSize = max(tinggiFrame / 2, lebarFrame / (2 * rasioLayar))
            float requiredSizeByHeight = frameHeight * 0.5f;
            float requiredSizeByWidth = (frameWidth * 0.5f) / screenAspect;

            targetCamera.orthographic = true;
            targetCamera.orthographicSize = Mathf.Max(requiredSizeByHeight, requiredSizeByWidth);
        }

        /// <summary>
        /// Validasi otomatis di Inspector Editor saat nilai diubah.
        /// </summary>
        private void OnValidate()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
            }
        }
    }
}
