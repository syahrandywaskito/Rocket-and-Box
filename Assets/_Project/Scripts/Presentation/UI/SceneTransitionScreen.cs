using System.Collections;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menampilkan animasi transisi sapuan (wipe) dari kiri ke kanan khusus saat perpindahan antar scene (MainMenu dan Game).
    /// Menerapkan 4 prinsip animasi (OQ-35): Slow In/Out, Overlapping Action (tirai berlapis), Anticipation, dan Squash & Stretch.
    /// </summary>
    public class SceneTransitionScreen : MonoBehaviour
    {
        [Header("References")]

        /// <summary>CanvasGroup utama untuk memblokir raycast selama transisi scene berlangsung.</summary>
        [SerializeField] private CanvasGroup canvasGroup;

        /// <summary>RectTransform wadah kanvas referensi untuk menghitung lebar sapuan layar.</summary>
        [SerializeField] private RectTransform canvasRectTransform;

        /// <summary>RectTransform panel tirai utama penutup penuh viewport.</summary>
        [SerializeField] private RectTransform mainCurtainRect;

        /// <summary>Komponen Image pada panel tirai untuk menampilkan warna atau asset sprite transisi.</summary>
        [SerializeField] private Image curtainImage;

        /// <summary>Asset sprite kustom (misal ukuran 1280x720) yang akan digunakan sebagai visual tirai transisi.</summary>
        [Tooltip("Asset sprite kustom (ukuran 1280x720). Jika diisi, akan otomatis dipasang ke Image tirai.")]
        [SerializeField] private Sprite transitionSprite;

        /// <summary>Warna panel tirai transisi saat tidak menggunakan sprite kustom (default #140A34).</summary>
        [Tooltip("Warna panel tirai transisi (default #140A34).")]
        [SerializeField] private Color curtainColor = new Color32(20, 10, 52, 255);

        /// <summary>Data sesi aktif untuk menandakan status transisi scene sedang berjalan.</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Loading Session Indicator")]

        /// <summary>Objek visual indikator pemuatan (opsional), ditampilkan jika proses muat async di WebGL mobile melebihi ambang batas waktu.</summary>
        [SerializeField] private GameObject loadingIndicator;

        /// <summary>Komponen teks status pemuatan (opsional) untuk menampilkan label informatif.</summary>
        [SerializeField] private TextMeshProUGUI loadingText;

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal dimulainya transisi perpindahan scene.</summary>
        [SerializeField] private VoidEventChannel onSceneTransitionStartedChannel;

        /// <summary>Event channel penyiar sinyal bahwa tirai telah menutup layar sepenuhnya dan scene siap dimuat.</summary>
        [SerializeField] private VoidEventChannel onSceneTransitionCoveredChannel;

        [Header("Timing Settings (Unscaled Seconds)")]

        /// <summary>Durasi fase antisipasi singkat di tepi kiri sebelum tirai melesat (Prinsip Anticipation).</summary>
        [SerializeField] private float anticipationDuration = 0.09f;

        /// <summary>Durasi sapuan menutup layar dari kiri ke tengah (Prinsip Slow In & Slow Out).</summary>
        [SerializeField] private float coverDuration = 0.55f;

        /// <summary>Durasi tahan singkat saat layar tertutup penuh ketika scene baru sedang dimuat.</summary>
        [SerializeField] private float coveredHoldDuration = 0.08f;

        /// <summary>Durasi sapuan membuka layar dari tengah keluar ke kanan (Prinsip Slow In & Slow Out).</summary>
        [SerializeField] private float revealDuration = 0.55f;

        [Header("Juice Animation Settings")]

        /// <summary>Jarak nongol awal di tepi kiri saat fase Anticipation sebagai proporsi lebar layar (0..0.2).</summary>
        [SerializeField] private float anticipationPeekNormalized = 0.05f;

        /// <summary>Coroutine transisi yang sedang aktif berjalan.</summary>
        private Coroutine activeTransitionCoroutine;

        /// <summary>Lebar fallback jika RectTransform kanvas belum terinisialisasi.</summary>
        private const float DefaultReferenceWidth = 1920f;

        /// <summary>
        /// Menyembunyikan tirai di sebelah kiri luar layar saat komponen pertama kali dibuat.
        /// </summary>
        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (canvasRectTransform == null)
            {
                canvasRectTransform = GetComponent<RectTransform>();
            }

            if (curtainImage == null && mainCurtainRect != null)
            {
                curtainImage = mainCurtainRect.GetComponent<Image>();
            }

            ApplyTransitionVisual();
            HideOffscreenLeft();
        }

        /// <summary>
        /// Memperbarui visual tirai saat nilai di Inspector diubah saat Edit Mode.
        /// </summary>
        private void OnValidate()
        {
            if (curtainImage == null && mainCurtainRect != null)
            {
                curtainImage = mainCurtainRect.GetComponent<Image>();
            }

            ApplyTransitionVisual();
        }

        /// <summary>
        /// Memasang sprite kustom atau warna panel ke Image tirai.
        /// </summary>
        private void ApplyTransitionVisual()
        {
            if (curtainImage == null)
            {
                return;
            }

            if (transitionSprite != null)
            {
                curtainImage.sprite = transitionSprite;
                curtainImage.color = Color.white;
            }
            else
            {
                curtainImage.color = curtainColor;
            }
        }

        /// <summary>
        /// Berlangganan ke event channel dimulainya transisi scene saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onSceneTransitionStartedChannel != null)
            {
                onSceneTransitionStartedChannel.OnEventRaised += HandleSceneTransitionStarted;
            }
        }

        /// <summary>
        /// Berhenti berlangganan dari event channel saat komponen dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            if (onSceneTransitionStartedChannel != null)
            {
                onSceneTransitionStartedChannel.OnEventRaised -= HandleSceneTransitionStarted;
            }

            // Hanya reset flag jika instance ini yang sedang menjalankan coroutine transisi aktif
            // (mencegah salinan duplikat yang dihancurkan PersistAcrossScenes mereset flag milik instance utama)
            if (activeTransitionCoroutine != null)
            {
                activeTransitionCoroutine = null;
                if (gameSession != null)
                {
                    gameSession.IsSceneTransitionActive = false;
                }
            }
        }

        /// <summary>
        /// Menangani permintaan mulai transisi antar scene dengan menjalankan coroutine sapuan kiri ke kanan.
        /// </summary>
        private void HandleSceneTransitionStarted()
        {
            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
            }

            if (gameSession != null)
            {
                gameSession.IsSceneTransitionActive = true;
            }

            activeTransitionCoroutine = StartCoroutine(RunLeftToRightWipeRoutine());
        }

        /// <summary>
        /// Menjalankan rangkaian lengkap transisi sapuan dari kiri ke tengah (Cover), memuat scene secara async, lalu menyapu keluar ke kanan (Reveal).
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator RunLeftToRightWipeRoutine()
        {
            if (gameSession != null)
            {
                gameSession.IsSceneTransitionActive = true;
            }

            string initialSceneName = SceneManager.GetActiveScene().name;

            try
            {
                PrepareTransitionVisible();
                SetLoadingIndicatorActive(false);

                yield return RunAnticipationPhase();
                yield return RunCoverPhase();

                // Pasang listener agar tirai tetap menutup sampai scene baru benar-benar selesai dimuat (Async Loading Session)
                bool sceneLoaded = false;
                void OnSceneLoaded(Scene scene, LoadSceneMode mode)
                {
                    sceneLoaded = true;
                }

                SceneManager.sceneLoaded += OnSceneLoaded;

                try
                {
                    if (onSceneTransitionCoveredChannel != null)
                    {
                        onSceneTransitionCoveredChannel.RaiseEvent();
                    }

                    // Tampilkan loading indicator jika proses loading scene di mobile browser membutuhkan waktu
                    float elapsed = 0f;
                    const float loadingPromptDelay = 0.35f;
                    const float maxSafetyTimeout = 4f;

                    while (!sceneLoaded && elapsed < maxSafetyTimeout)
                    {
                        elapsed += Time.unscaledDeltaTime;

                        // Dobel proteksi: jika scene aktif sudah berganti ke scene baru, lanjut
                        if (elapsed > 0.05f && SceneManager.GetActiveScene().name != initialSceneName)
                        {
                            sceneLoaded = true;
                            break;
                        }

                        if (elapsed >= loadingPromptDelay)
                        {
                            SetLoadingIndicatorActive(true);
                        }
                        yield return null;
                    }
                }
                finally
                {
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    SetLoadingIndicatorActive(false);
                }

                yield return WaitUnscaledSeconds(coveredHoldDuration);
                yield return null;

                yield return RunRevealPhase();
            }
            finally
            {
                HideOffscreenLeft();

                if (gameSession != null)
                {
                    gameSession.IsSceneTransitionActive = false;
                }

                activeTransitionCoroutine = null;
            }
        }

        /// <summary>
        /// Menampilkan atau menyembunyikan indikator pemuatan saat tirai menutup layar.
        /// Jika belum ada GameObject indikator di Inspector, dibuat dinamis di bawah mainCurtainRect.
        /// </summary>
        /// <param name="active">True jika indikator aktif ditampilkan.</param>
        private void SetLoadingIndicatorActive(bool active)
        {
            try
            {
                if (loadingIndicator == null && active && mainCurtainRect != null)
                {
                    Transform existing = mainCurtainRect.Find("LoadingIndicator");
                    if (existing != null)
                    {
                        loadingIndicator = existing.gameObject;
                        loadingText = loadingIndicator.GetComponent<TextMeshProUGUI>();
                    }
                    else
                    {
                        GameObject go = new GameObject("LoadingIndicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                        go.transform.SetParent(mainCurtainRect, false);

                        RectTransform rt = go.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.sizeDelta = new Vector2(400f, 60f);
                        rt.anchoredPosition = new Vector2(0f, -40f);

                        loadingText = go.GetComponent<TextMeshProUGUI>();
                        if (loadingText != null)
                        {
                            loadingText.text = "Loading...";
                            loadingText.fontSize = 24f;
                            loadingText.alignment = TextAlignmentOptions.Center;
                            loadingText.color = new Color(0.9f, 0.9f, 0.92f, 0.85f);
                        }

                        loadingIndicator = go;
                    }
                }

                if (loadingIndicator != null)
                {
                    loadingIndicator.SetActive(active);
                }
            }
            catch (System.Exception)
            {
                // Fallback aman: jika ada kegagalan UI di mobile browser, transisi tetap berjalan normal
            }
        }

        /// <summary>
        /// Fase 1 (Anticipation): menampilkan sedikit ujung depan di sisi kiri lalu menarik ancang-ancang singkat.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator RunAnticipationPhase()
        {
            if (anticipationDuration <= 0f)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < anticipationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / anticipationDuration);
                float curve = Mathf.Sin(t * Mathf.PI);
                float offset = -1f + (anticipationPeekNormalized * curve);

                ApplyCurtainPosition(offset);
                yield return null;
            }
        }

        /// <summary>
        /// Fase 2 (Cover): menyapu layar dari kiri (-1) ke tengah (0) dengan satu tirai solid mulus tanpa interferensi layer.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator RunCoverPhase()
        {
            float duration = Mathf.Max(0.01f, coverDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = EvaluateEaseInOutCubic(t);

                float normalizedX = Mathf.Lerp(-1f, 0f, eased);
                ApplyCurtainPosition(normalizedX);
                yield return null;
            }

            ApplyCurtainPosition(0f);
        }

        /// <summary>
        /// Fase 3 (Reveal): menyapu layar dari tengah (0) keluar ke kanan (+1) mulus tanpa jeda layer.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator RunRevealPhase()
        {
            float duration = Mathf.Max(0.01f, revealDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = EvaluateEaseOutCubic(t);

                float normalizedX = Mathf.Lerp(0f, 1.2f, eased);
                ApplyCurtainPosition(normalizedX);
                yield return null;
            }

            ApplyCurtainPosition(1.2f);
        }

        /// <summary>
        /// Mengatur posisi horizontal panel tirai utama tunggal.
        /// </summary>
        /// <param name="normalizedX">Posisi ternormalisasi (-1 = kiri luar, 0 = tengah menutup, +1 = kanan luar).</param>
        private void ApplyCurtainPosition(float normalizedX)
        {
            float spanWidth = GetViewportSpanWidth();
            float x = normalizedX * spanWidth;

            if (mainCurtainRect != null)
            {
                mainCurtainRect.anchoredPosition = new Vector2(x, 0f);
            }
        }



        /// <summary>
        /// Mengaktifkan tampilan kanvas transisi dan memblokir input UI di bawahnya.
        /// </summary>
        private void PrepareTransitionVisible()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = false;
            }

            ApplyCurtainPosition(-1f);
        }

        /// <summary>
        /// Menyembunyikan tirai kembali ke luar sisi kiri layar dan membuka blokir raycast.
        /// </summary>
        private void HideOffscreenLeft()
        {
            ApplyCurtainPosition(-1.2f);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Menghitung lebar rentang sapuan sesuai lebar kanvas agar tepi tirai sejajar presisi dengan tepi kepala roket.
        /// </summary>
        /// <returns>Lebar sapuan dalam satuan piksel kanvas.</returns>
        private float GetViewportSpanWidth()
        {
            if (canvasRectTransform != null && canvasRectTransform.rect.width > 10f)
            {
                return canvasRectTransform.rect.width;
            }

            return DefaultReferenceWidth;
        }

        /// <summary>
        /// Menunggu selama durasi waktu tanpa skala (unscaled time).
        /// </summary>
        /// <param name="seconds">Durasi tunggu dalam detik.</param>
        /// <returns>Enumerator coroutine.</returns>
        private static IEnumerator WaitUnscaledSeconds(float seconds)
        {
            if (seconds <= 0f)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// Mengevaluasi kurva Ease-In-Out Cubic (Slow In & Slow Out).
        /// </summary>
        /// <param name="t">Nilai progres 0..1.</param>
        /// <returns>Nilai hasil kurva 0..1.</returns>
        private static float EvaluateEaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        /// <summary>
        /// Mengevaluasi kurva Ease-Out Cubic.
        /// </summary>
        /// <param name="t">Nilai progres 0..1.</param>
        /// <returns>Nilai hasil kurva 0..1.</returns>
        private static float EvaluateEaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - (inv * inv * inv);
        }
    }
}
