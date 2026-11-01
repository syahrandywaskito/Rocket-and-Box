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

        /// <summary>Event channel penerima sinyal saat roket hancur untuk memicu efek guncangan kamera (screen shake).</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Screen Shake Tuning")]

        /// <summary>Simpangan posisi maksimum guncangan kamera saat roket meledak (dalam satuan world unit).</summary>
        [SerializeField] private float shakeAmplitude = 0.42f;

        /// <summary>Sudut kemiringan mikro maksimum kamera saat hentakan awal ledakan (derajat).</summary>
        [SerializeField] private float shakeRollDegrees = 1.15f;

        /// <summary>Durasi total guncangan kamera sebelum mereda penuh (detik).</summary>
        [SerializeField] private float shakeDuration = 0.30f;

        /// <summary>Frekuensi osilasi guncangan kamera (Hz).</summary>
        [SerializeField] private float shakeFrequency = 42f;

        /// <summary>Lebar piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar tanpa alokasi GC.</summary>
        private int lastScreenWidth;

        /// <summary>Tinggi piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar tanpa alokasi GC.</summary>
        private int lastScreenHeight;

        /// <summary>Posisi dasar kamera di pusat Level Frame.</summary>
        private readonly Vector3 baseCameraPosition = new Vector3(0f, 0f, -10f);

        /// <summary>Waktu tersisa guncangan kamera saat ini.</summary>
        private float shakeTimeRemaining;

        /// <summary>Durasi aktif guncangan saat ini.</summary>
        private float activeShakeDuration;

        /// <summary>Amplitudo aktif guncangan saat ini.</summary>
        private float activeShakeAmplitude;

        /// <summary>Biji acak (seed) guncangan agar arah hentakan bervariasi setiap kali meledak.</summary>
        private float shakeSeed;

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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            ResetCameraTransform();
        }

        /// <summary>
        /// Menyesuaikan ukuran kamera pada awal eksekusi.
        /// </summary>
        private void Start()
        {
            FitCameraToFrame();
            FitBackgroundToCamera();
        }

        /// <summary>
        /// Memeriksa perubahan resolusi layar serta memperbarui offset trauma guncangan kamera pada setiap frame.
        /// </summary>
        private void Update()
        {
            int currentWidth = Screen.width;
            int currentHeight = Screen.height;

            if (currentWidth != lastScreenWidth || currentHeight != lastScreenHeight)
            {
                FitCameraToFrame();
                FitBackgroundToCamera();
            }

            UpdateScreenShake();
        }

        /// <summary>
        /// Menangani event saat level selesai dimuat untuk memastikan posisi dan ukuran kamera akurat.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            ResetCameraTransform();
            FitCameraToFrame();
            FitBackgroundToCamera();
        }

        /// <summary>
        /// Menangani event saat roket hancur untuk memicu trauma screen shake.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            TriggerScreenShake(shakeAmplitude, shakeDuration);
        }

        /// <summary>
        /// Memicu efek guncangan kamera dengan peluruhan eksponensial/kuadratik (trauma decay).
        /// </summary>
        /// <param name="amplitude">Simpangan maksimum dalam satuan world unit.</param>
        /// <param name="duration">Durasi guncangan dalam detik.</param>
        public void TriggerScreenShake(float amplitude, float duration)
        {
            activeShakeAmplitude = Mathf.Max(amplitude, 0.05f);
            activeShakeDuration = Mathf.Max(duration, 0.05f);
            shakeTimeRemaining = activeShakeDuration;
            shakeSeed = Random.Range(10f, 100f);
        }

        /// <summary>
        /// Menghitung offset posisi dan rotasi mikro kamera selama guncangan berlangsung menggunakan waktu unscaled.
        /// </summary>
        private void UpdateScreenShake()
        {
            if (shakeTimeRemaining <= 0f)
            {
                return;
            }

            shakeTimeRemaining -= Time.unscaledDeltaTime;
            if (shakeTimeRemaining <= 0f)
            {
                ResetCameraTransform();
                return;
            }

            float normalizedRemaining = Mathf.Clamp01(shakeTimeRemaining / activeShakeDuration);
            // Peluruhan kuadratik (trauma^2) menghasilkan hentakan tajam di Frame 1 lalu cepat mereda halus
            float trauma = normalizedRemaining * normalizedRemaining;
            float elapsed = (activeShakeDuration - shakeTimeRemaining) * shakeFrequency;

            float offsetX = (Mathf.PerlinNoise(shakeSeed, elapsed) * 2f - 1f) * activeShakeAmplitude * trauma;
            float offsetY = (Mathf.PerlinNoise(shakeSeed + 37.5f, elapsed) * 2f - 1f) * activeShakeAmplitude * trauma;
            float rollZ = Mathf.Sin(elapsed * 1.35f) * shakeRollDegrees * trauma;

            transform.position = baseCameraPosition + new Vector3(offsetX, offsetY, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, rollZ);
        }

        /// <summary>
        /// Mengembalikan posisi dan rotasi kamera ke pusat Level Frame.
        /// </summary>
        private void ResetCameraTransform()
        {
            shakeTimeRemaining = 0f;
            transform.position = baseCameraPosition;
            transform.rotation = Quaternion.identity;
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

            // Kunci posisi dasar kamera tepat di pusat (0, 0, -10) bila sedang tidak berguncang
            if (shakeTimeRemaining <= 0f)
            {
                transform.position = baseCameraPosition;
                transform.rotation = Quaternion.identity;
            }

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
        /// Menyesuaikan skala background sprite level agar menutup seluruh lebar kamera pada rasio ultra-wide (misal 20:9 atau 21:9) tanpa meninggalkan celah kosong.
        /// </summary>
        public void FitBackgroundToCamera()
        {
            if (targetCamera == null)
            {
                return;
            }

            float screenAspect = (float)lastScreenWidth / Mathf.Max(1, lastScreenHeight);
            float cameraHeight = targetCamera.orthographicSize * 2f;
            float cameraWidth = cameraHeight * screenAspect;

            var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr != null && sr.gameObject.name.IndexOf("Background", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (sr.sprite != null)
                    {
                        float baseWidth = sr.sprite.rect.width / sr.sprite.pixelsPerUnit;
                        if (baseWidth > 0f && cameraWidth > baseWidth)
                        {
                            float factor = (cameraWidth / baseWidth) * 1.05f;
                            Vector3 s = sr.transform.localScale;
                            sr.transform.localScale = new Vector3(factor, factor, s.z);
                        }
                    }
                }
            }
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
