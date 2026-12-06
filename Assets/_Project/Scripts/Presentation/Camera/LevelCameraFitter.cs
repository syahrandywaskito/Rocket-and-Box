using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Status mode framing kamera di dalam level.
    /// </summary>
    public enum CameraFramingMode
    {
        /// <summary>Kamera statis membingkai seluruh Level Frame (32 x 18 unit) untuk inspeksi rute puzzle.</summary>
        Overview,

        /// <summary>Kamera sedang bertransisi mulus memperbesar (zoom-in) dari overview menuju roket.</summary>
        TransitioningToRocket,

        /// <summary>Kamera memperbesar dan mengikuti roket secara halus dengan dead zone dan batas clamping level.</summary>
        FollowRocket,

        /// <summary>Kamera sedang bertransisi kembali ke overview peta penuh.</summary>
        TransitioningToOverview
    }

    /// <summary>
    /// Mengatur posisi dan ukuran orthographic kamera agar seluruh Level Frame (32 x 18 unit) terlihat optimal di PC,
    /// serta menyediakan mode Hybrid Camera (Preview Overview + Soft-Follow Clamped) saat dimainkan di mobile.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class LevelCameraFitter : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Komponen kamera yang dikendalikan ukuran orthographic-nya.</summary>
        [SerializeField] private UnityEngine.Camera targetCamera;

        /// <summary>Data konfigurasi dimensi Level Frame acuan.</summary>
        [SerializeField] private LevelFrameConfig frameConfig;

        [Header("Data & Session")]

        /// <summary>Data sesi aktif untuk membaca referensi transform atau posisi terakhir roket.</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal bahwa level baru telah dimuat untuk memperbarui ukuran kamera.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        /// <summary>Event channel penerima sinyal saat roket hancur untuk memicu efek guncangan kamera (screen shake).</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        /// <summary>Event channel penerima input kendali roket untuk mendeteksi aksi pertama pemain.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Event channel penerima sinyal pergantian skema kendali (Keyboard vs Touch).</summary>
        [SerializeField] private ControlSchemeEventChannel controlSchemeChangedChannel;

        [Header("Mobile Hybrid Framing")]

        /// <summary>Aktifkan sistem kamera hybrid (Overview lalu Zoom-Follow) khusus perangkat mobile.</summary>
        [SerializeField] private bool enableMobileHybridCamera = true;

        /// <summary>Paksa mode kamera mobile selalu aktif di Unity Editor untuk memudahkan pengujian (default false agar PC normal one screen).</summary>
        [SerializeField] private bool forceHybridInEditor = false;

        /// <summary>Ukuran ortografik kamera saat zoomed-in di mobile (Rekomendasi riset: 6.8).</summary>
        [SerializeField] private float mobileZoomOrthoSize = 6.8f;

        /// <summary>Durasi transisi interpolasi kamera dari overview ke roket (detik).</summary>
        [SerializeField] private float zoomTransitionDuration = 0.65f;

        /// <summary>Waktu peredaman halus saat kamera mengikuti roket (SmoothDamp).</summary>
        [SerializeField] private float followSmoothTime = 0.28f;

        /// <summary>Ukuran dead zone di mana roket dapat bergerak tanpa menggeser kamera (world unit).</summary>
        [SerializeField] private Vector2 deadZoneSize = new Vector2(0.8f, 0.8f);

        /// <summary>Otomatis zoom-in saat pemain pertama kali menekan tombol kemudi roket.</summary>
        [SerializeField] private bool zoomOnFirstInput = true;

        /// <summary>Durasi jeda preview otomatis (detik) sebelum kamera otomatis zoom-in. Disetel 0 untuk menunggu input pertama.</summary>
        [SerializeField] private float autoPreviewDuration = 0f;

        [Header("Screen Shake Tuning")]

        /// <summary>Simpangan posisi maksimum guncangan kamera saat roket meledak (dalam satuan world unit).</summary>
        [SerializeField] private float shakeAmplitude = 0.42f;

        /// <summary>Sudut kemiringan mikro maksimum kamera saat hentakan awal ledakan (derajat).</summary>
        [SerializeField] private float shakeRollDegrees = 1.15f;

        /// <summary>Durasi total guncangan kamera sebelum mereda penuh (detik).</summary>
        [SerializeField] private float shakeDuration = 0.30f;

        /// <summary>Frekuensi osilasi guncangan kamera (Hz).</summary>
        [SerializeField] private float shakeFrequency = 42f;

        /// <summary>Posisi dasar default kamera di pusat Level Frame.</summary>
        private readonly Vector3 baseCameraPosition = new Vector3(0f, 0f, -10f);

        /// <summary>Lebar piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar.</summary>
        private int lastScreenWidth;

        /// <summary>Tinggi piksel layar pada frame sebelumnya untuk mendeteksi perubahan ukuran layar.</summary>
        private int lastScreenHeight;

        /// <summary>Ukuran ortografik saat mode Overview (menampilkan seluruh frame 32x18).</summary>
        private float overviewOrthoSize = 9f;

        /// <summary>Mode framing kamera saat ini.</summary>
        private CameraFramingMode currentFramingMode = CameraFramingMode.Overview;

        /// <summary>Skema kontrol aktif saat ini (Keyboard / Touch).</summary>
        private ControlScheme currentControlScheme = ControlScheme.Keyboard;

        /// <summary>Posisi kamera yang sedang diproses sebelum ditambahkan offset screen shake.</summary>
        private Vector3 currentCameraPosition = new Vector3(0f, 0f, -10f);

        /// <summary>Kecepatan perpindahan kamera saat ini untuk peredaman Vector3.SmoothDamp.</summary>
        private Vector3 followVelocity = Vector3.zero;

        /// <summary>Titik jangkar dead zone saat ini.</summary>
        private Vector2 deadZoneAnchor = Vector2.zero;

        /// <summary>Flag penanda apakah zoom-in sudah pernah dipicu pada level yang aktif saat ini.</summary>
        private bool hasTriggeredZoomForCurrentLevel;

        /// <summary>Penghitung waktu preview otomatis sejak level dimuat.</summary>
        private float previewTimer;

        /// <summary>Waktu awal dimulainya transisi zoom.</summary>
        private float transitionStartTime;

        /// <summary>Ukuran ortografik awal saat transisi dimulai.</summary>
        private float transitionStartOrthoSize;

        /// <summary>Posisi kamera awal saat transisi dimulai.</summary>
        private Vector3 transitionStartPosition;

        /// <summary>Waktu tersisa guncangan kamera saat ini.</summary>
        private float shakeTimeRemaining;

        /// <summary>Durasi aktif guncangan saat ini.</summary>
        private float activeShakeDuration;

        /// <summary>Amplitudo aktif guncangan saat ini.</summary>
        private float activeShakeAmplitude;

        /// <summary>Biji acak (seed) guncangan kamera.</summary>
        private float shakeSeed;

        /// <summary>Offset simpangan posisi guncangan kamera frame ini.</summary>
        private Vector3 currentShakeOffset = Vector3.zero;

        /// <summary>Sudut rotasi roll mikro guncangan kamera frame ini.</summary>
        private float currentShakeRoll;

        /// <summary>Mendapatkan mode framing kamera saat ini.</summary>
        public CameraFramingMode CurrentFramingMode => currentFramingMode;

        /// <summary>Mendapatkan status apakah kamera sedang dalam keadaan zoomed-in (atau sedang bertransisi ke roket).</summary>
        public bool IsZoomedIn => currentFramingMode == CameraFramingMode.FollowRocket || currentFramingMode == CameraFramingMode.TransitioningToRocket;

        /// <summary>
        /// Menginisialisasi komponen dan mencari referensi kamera otomatis jika belum terpasang.
        /// </summary>
        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
            }

            currentCameraPosition = baseCameraPosition;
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

            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised += HandleControlInput;
            }

            if (controlSchemeChangedChannel != null)
            {
                controlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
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

            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised -= HandleControlInput;
            }

            if (controlSchemeChangedChannel != null)
            {
                controlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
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
        /// Memeriksa perubahan resolusi layar, timer preview, dan memperbarui trauma screen shake pada setiap frame.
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

            CheckAutoPreviewTimer();
            UpdateScreenShakeTrauma();
        }

        /// <summary>
        /// Memperbarui posisi dan framing kamera di LateUpdate agar halus dan sinkron dengan pergerakan roket.
        /// </summary>
        private void LateUpdate()
        {
            if (!IsMobileFramingActive())
            {
                // Versi PC Desktop: Kamera 100% normal satu layar penuh (statis di pusat frame 32x18)
                targetCamera.orthographicSize = overviewOrthoSize;
                currentCameraPosition = baseCameraPosition;
                currentFramingMode = CameraFramingMode.Overview;
                ApplyCameraTransformWithShake();
                return;
            }

            UpdateFramingAndFollow();
            ApplyCameraTransformWithShake();
        }

        /// <summary>
        /// Menangani event saat level selesai dimuat untuk mengembalikan kamera ke mode overview preview peta penuh.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            ResetToOverview();
            FitCameraToFrame();
            FitBackgroundToCamera();
        }

        /// <summary>
        /// Menangani event saat roket hancur untuk memicu screen shake.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            TriggerScreenShake(shakeAmplitude, shakeDuration);
        }

        /// <summary>
        /// Menangani masukan kemudi roket untuk mendeteksi penekanan pertama pemain.
        /// </summary>
        /// <param name="input">Data masukan tombol kemudi roket.</param>
        private void HandleControlInput(RocketControlInput input)
        {
            if (!zoomOnFirstInput || hasTriggeredZoomForCurrentLevel || !input.HasAnyInput)
            {
                return;
            }

            if (IsMobileFramingActive())
            {
                TriggerFocusRocket();
            }
        }

        /// <summary>
        /// Menangani pergantian skema kontrol aktif (Keyboard desktop vs Touch mobile).
        /// </summary>
        /// <param name="scheme">Skema kontrol baru.</param>
        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            currentControlScheme = scheme;

            if (!IsMobileFramingActive() && currentFramingMode != CameraFramingMode.Overview)
            {
                SetOverviewMode(true);
            }
        }

        /// <summary>
        /// Memeriksa apakah mode kamera hybrid mobile sedang aktif berdasarkan platform dan skema kontrol.
        /// Di PC (desktop / kendali keyboard) selalu bernilai false agar gameplay tetap normal satu layar (one screen).
        /// </summary>
        private bool IsMobileFramingActive()
        {
            if (forceHybridInEditor && Application.isEditor)
            {
                return true;
            }

            bool isTouch = currentControlScheme == ControlScheme.Touch;
            bool isMobilePlatform = Application.isMobilePlatform;
            return LevelCameraMath.IsMobileFramingEligible(isMobilePlatform, isTouch, enableMobileHybridCamera);
        }

        /// <summary>
        /// Memeriksa penghitung waktu preview otomatis untuk zoom-in jika durasi preview disetel lebih dari 0.
        /// </summary>
        private void CheckAutoPreviewTimer()
        {
            if (autoPreviewDuration <= 0f || hasTriggeredZoomForCurrentLevel || currentFramingMode != CameraFramingMode.Overview)
            {
                return;
            }

            if (!IsMobileFramingActive())
            {
                return;
            }

            previewTimer += Time.deltaTime;
            if (previewTimer >= autoPreviewDuration)
            {
                TriggerFocusRocket();
            }
        }

        /// <summary>
        /// Memicu transisi zoom-in halus mendekati roket (hanya aktif di mobile/touch).
        /// </summary>
        public void TriggerFocusRocket()
        {
            if (!IsMobileFramingActive())
            {
                return;
            }

            hasTriggeredZoomForCurrentLevel = true;
            transitionStartTime = Time.time;
            transitionStartOrthoSize = targetCamera != null ? targetCamera.orthographicSize : overviewOrthoSize;
            transitionStartPosition = currentCameraPosition;

            // Inisialisasi jangkar dead zone awal tepat di posisi roket
            if (TryGetTargetPosition(out Vector3 initialPos))
            {
                deadZoneAnchor = initialPos;
            }

            currentFramingMode = CameraFramingMode.TransitioningToRocket;
        }

        /// <summary>
        /// Mengatur mode overview (preview peta penuh) secara manual (hanya aktif di mobile/touch).
        /// </summary>
        /// <param name="overview">True untuk kembali ke overview; false untuk kembali zoom-in ke roket.</param>
        public void SetOverviewMode(bool overview)
        {
            if (!IsMobileFramingActive())
            {
                return;
            }

            transitionStartTime = Time.time;
            transitionStartOrthoSize = targetCamera != null ? targetCamera.orthographicSize : overviewOrthoSize;
            transitionStartPosition = currentCameraPosition;

            if (overview)
            {
                currentFramingMode = CameraFramingMode.TransitioningToOverview;
            }
            else
            {
                currentFramingMode = CameraFramingMode.TransitioningToRocket;
            }
        }

        /// <summary>
        /// Beralih bolak-balik antara mode overview dan mode follow roket.
        /// </summary>
        public void ToggleOverview()
        {
            bool goingToOverview = currentFramingMode == CameraFramingMode.FollowRocket || currentFramingMode == CameraFramingMode.TransitioningToRocket;
            SetOverviewMode(goingToOverview);
        }

        /// <summary>
        /// Memperbarui logika interpolasi transisi atau pergerakan kamera mengikuti roket.
        /// </summary>
        private void UpdateFramingAndFollow()
        {
            if (targetCamera == null)
            {
                return;
            }

            float screenAspect = (float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height);
            float frameWidth = frameConfig != null ? frameConfig.FrameWidth : 32f;
            float frameHeight = frameConfig != null ? frameConfig.FrameHeight : 18f;

            switch (currentFramingMode)
            {
                case CameraFramingMode.Overview:
                    targetCamera.orthographicSize = overviewOrthoSize;
                    currentCameraPosition = baseCameraPosition;
                    break;

                case CameraFramingMode.TransitioningToRocket:
                    UpdateTransitionToRocket(screenAspect, frameWidth, frameHeight);
                    break;

                case CameraFramingMode.FollowRocket:
                    UpdateFollowRocket(screenAspect, frameWidth, frameHeight);
                    break;

                case CameraFramingMode.TransitioningToOverview:
                    UpdateTransitionToOverview();
                    break;
            }
        }

        /// <summary>
        /// Memperbarui interpolasi transisi dari overview ke roket.
        /// </summary>
        private void UpdateTransitionToRocket(float screenAspect, float frameWidth, float frameHeight)
        {
            float duration = Mathf.Max(0.05f, zoomTransitionDuration);
            float elapsed = Time.time - transitionStartTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            targetCamera.orthographicSize = Mathf.Lerp(transitionStartOrthoSize, mobileZoomOrthoSize, smoothProgress);

            Vector3 targetPos = baseCameraPosition;
            if (TryGetTargetPosition(out Vector3 rocketPos))
            {
                deadZoneAnchor = LevelCameraMath.ApplyDeadZone(deadZoneAnchor, (Vector2)rocketPos, deadZoneSize);
                targetPos = LevelCameraMath.ClampCameraPosition(deadZoneAnchor, targetCamera.orthographicSize, screenAspect, frameWidth, frameHeight, baseCameraPosition.z);
            }

            currentCameraPosition = Vector3.Lerp(transitionStartPosition, targetPos, smoothProgress);

            if (progress >= 1f)
            {
                currentFramingMode = CameraFramingMode.FollowRocket;
                followVelocity = Vector3.zero;
            }
        }

        /// <summary>
        /// Memperbarui kamera saat aktif mengikuti roket dengan peredaman halus dan clamping level.
        /// </summary>
        private void UpdateFollowRocket(float screenAspect, float frameWidth, float frameHeight)
        {
            targetCamera.orthographicSize = mobileZoomOrthoSize;

            if (TryGetTargetPosition(out Vector3 rocketPos))
            {
                deadZoneAnchor = LevelCameraMath.ApplyDeadZone(deadZoneAnchor, (Vector2)rocketPos, deadZoneSize);
                Vector3 clampedTarget = LevelCameraMath.ClampCameraPosition(deadZoneAnchor, mobileZoomOrthoSize, screenAspect, frameWidth, frameHeight, baseCameraPosition.z);
                currentCameraPosition = Vector3.SmoothDamp(currentCameraPosition, clampedTarget, ref followVelocity, followSmoothTime);
            }
        }

        /// <summary>
        /// Memperbarui interpolasi transisi saat kembali ke overview peta penuh.
        /// </summary>
        private void UpdateTransitionToOverview()
        {
            float duration = Mathf.Max(0.05f, zoomTransitionDuration);
            float elapsed = Time.time - transitionStartTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            targetCamera.orthographicSize = Mathf.Lerp(transitionStartOrthoSize, overviewOrthoSize, smoothProgress);
            currentCameraPosition = Vector3.Lerp(transitionStartPosition, baseCameraPosition, smoothProgress);

            if (progress >= 1f)
            {
                currentFramingMode = CameraFramingMode.Overview;
                currentCameraPosition = baseCameraPosition;
            }
        }

        private Transform cachedFallbackRocket;
        private float lastFallbackSearchTime = -10f;

        /// <summary>
        /// Mengambil posisi dunia target roket saat ini dari GameSession atau fallback pencarian objek (di-cache agar tidak memanggil FindWithTag setiap frame).
        /// </summary>
        private bool TryGetTargetPosition(out Vector3 position)
        {
            if (gameSession != null && gameSession.TryGetRocketWorldPosition(out position))
            {
                return true;
            }

            if (cachedFallbackRocket == null && Time.unscaledTime - lastFallbackSearchTime >= 0.5f)
            {
                lastFallbackSearchTime = Time.unscaledTime;
                var rocket = GameObject.FindWithTag("Player");
                if (rocket != null)
                {
                    cachedFallbackRocket = rocket.transform;
                }
            }

            if (cachedFallbackRocket != null)
            {
                position = cachedFallbackRocket.position;
                return true;
            }

            position = currentCameraPosition;
            return false;
        }

        /// <summary>
        /// Menerapkan posisi dan rotasi akhir kamera yang digabungkan dengan simpangan guncangan layar.
        /// </summary>
        private void ApplyCameraTransformWithShake()
        {
            transform.position = currentCameraPosition + currentShakeOffset;
            transform.rotation = Quaternion.Euler(0f, 0f, currentShakeRoll);
        }

        /// <summary>
        /// Menghitung trauma dan offset guncangan layar per frame dengan peluruhan eksponensial.
        /// </summary>
        private void UpdateScreenShakeTrauma()
        {
            if (shakeTimeRemaining <= 0f)
            {
                currentShakeOffset = Vector3.zero;
                currentShakeRoll = 0f;
                return;
            }

            shakeTimeRemaining -= Time.unscaledDeltaTime;
            if (shakeTimeRemaining <= 0f)
            {
                currentShakeOffset = Vector3.zero;
                currentShakeRoll = 0f;
                return;
            }

            float normalizedRemaining = Mathf.Clamp01(shakeTimeRemaining / activeShakeDuration);
            float trauma = normalizedRemaining * normalizedRemaining;
            float elapsed = (activeShakeDuration - shakeTimeRemaining) * shakeFrequency;

            float offsetX = (Mathf.PerlinNoise(shakeSeed, elapsed) * 2f - 1f) * activeShakeAmplitude * trauma;
            float offsetY = (Mathf.PerlinNoise(shakeSeed + 37.5f, elapsed) * 2f - 1f) * activeShakeAmplitude * trauma;
            float rollZ = Mathf.Sin(elapsed * 1.35f) * shakeRollDegrees * trauma;

            currentShakeOffset = new Vector3(offsetX, offsetY, 0f);
            currentShakeRoll = rollZ;
        }

        /// <summary>
        /// Memicu efek guncangan kamera dengan peluruhan trauma kuadratik.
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
        /// Mereset status kamera ke mode overview di pusat Level Frame.
        /// </summary>
        private void ResetToOverview()
        {
            shakeTimeRemaining = 0f;
            currentShakeOffset = Vector3.zero;
            currentShakeRoll = 0f;
            currentFramingMode = CameraFramingMode.Overview;
            hasTriggeredZoomForCurrentLevel = false;
            previewTimer = 0f;
            followVelocity = Vector3.zero;
            currentCameraPosition = baseCameraPosition;
            transform.position = baseCameraPosition;
            transform.rotation = Quaternion.identity;
        }

        /// <summary>
        /// Mengembalikan transformasi posisi dan rotasi kamera ke pusat Level Frame.
        /// </summary>
        private void ResetCameraTransform()
        {
            ResetToOverview();
        }

        /// <summary>
        /// Menghitung dan menetapkan ukuran orthographic kamera untuk mode overview berdasarkan rasio layar terkini.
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

            float frameWidth = frameConfig != null ? frameConfig.FrameWidth : 32f;
            float frameHeight = frameConfig != null ? frameConfig.FrameHeight : 18f;
            float screenAspect = (float)lastScreenWidth / lastScreenHeight;

            overviewOrthoSize = LevelCameraMath.CalculateFitOrthoSize(frameWidth, frameHeight, screenAspect);
            targetCamera.orthographic = true;

            if (currentFramingMode == CameraFramingMode.Overview)
            {
                targetCamera.orthographicSize = overviewOrthoSize;
            }
        }

        /// <summary>
        /// Menyesuaikan skala background sprite level agar menutup seluruh viewport kamera secara konsisten pada semua rasio layar (16:9, ultra-wide, maupun tall/portrait).
        /// Menggunakan rasio cover simetris tanpa zoom paksa arbitrer agar piksel 1:1 tajam dan tidak melompat saat level restart.
        /// </summary>
        public void FitBackgroundToCamera()
        {
            if (targetCamera == null)
            {
                return;
            }

            float screenAspect = (float)Mathf.Max(1, lastScreenWidth) / Mathf.Max(1, lastScreenHeight);
            float baseOrtho = overviewOrthoSize > 0f ? overviewOrthoSize : targetCamera.orthographicSize;
            float cameraHeight = baseOrtho * 2f;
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
                        float baseHeight = sr.sprite.rect.height / sr.sprite.pixelsPerUnit;

                        float scaleX = baseWidth > 0f ? cameraWidth / baseWidth : 1f;
                        float scaleY = baseHeight > 0f ? cameraHeight / baseHeight : 1f;
                        float targetScale = Mathf.Max(1f, Mathf.Max(scaleX, scaleY));

                        Vector3 s = sr.transform.localScale;
                        sr.transform.localScale = new Vector3(targetScale, targetScale, s.z);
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

            mobileZoomOrthoSize = Mathf.Clamp(mobileZoomOrthoSize, 3f, 15f);
            zoomTransitionDuration = Mathf.Max(0.05f, zoomTransitionDuration);
            followSmoothTime = Mathf.Max(0.01f, followSmoothTime);
            deadZoneSize = new Vector2(Mathf.Max(0f, deadZoneSize.x), Mathf.Max(0f, deadZoneSize.y));
        }
    }
}
