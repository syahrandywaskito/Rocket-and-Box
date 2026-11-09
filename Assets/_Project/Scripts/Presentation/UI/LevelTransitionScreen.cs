using System.Collections;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengelola efek transisi antar level berupa lubang transparan (cutout) berbentuk siluet roket
    /// yang mengikuti posisi roket saat menang di LandingZone (OQ-36 s/d OQ-38, A-64 s/d A-67).
    /// </summary>
    public class LevelTransitionScreen : MonoBehaviour
    {
        [Header("References")]

        /// <summary>CanvasGroup untuk pemblokiran raycast dan fallback alpha jika material cutout tidak tersedia.</summary>
        [SerializeField] private CanvasGroup canvasGroup;

        /// <summary>Image penuh layar yang menggunakan material shader UIRocketCutout.</summary>
        [SerializeField] private Image cutoutOverlayImage;

        /// <summary>Tekstur siluet roket untuk bentuk lubang cutout (OQ-36).</summary>
        [SerializeField] private Texture2D rocketSilhouetteTexture;

        /// <summary>Data sesi aktif untuk membaca posisi dunia roket terakhir tanpa melanggar batas layer (A-64).</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal dimulainya penutupan transisi level.</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionStartedChannel;

        /// <summary>Event channel penyiar sinyal bahwa layar telah tertutup penuh.</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionCoveredChannel;

        /// <summary>Event channel penerima sinyal bahwa level baru telah dimuat dan siap ditampilkan.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        [Header("Cutout Timing Settings (A-66)")]

        /// <summary>Durasi mengecilkan cutout dari layar penuh hingga membingkai roket di LandingZone (detik).</summary>
        [SerializeField] private float shrinkToHoldDuration = 0.65f;

        /// <summary>Durasi berhenti sejenak membingkai roket (Hold Framing gaya kartun, OQ-38 Opsi B) dalam detik.</summary>
        [SerializeField] private float holdFrameDuration = 0.30f;

        /// <summary>Durasi menutup cutout dari bingkai roket hingga tertutup hitam penuh (detik).</summary>
        [SerializeField] private float closeFromHoldDuration = 0.35f;

        /// <summary>Durasi membuka kembali cutout dari posisi roket baru di StartPad hingga layar penuh (detik, OQ-37).</summary>
        [SerializeField] private float revealDuration = 0.75f;

        [Header("Cutout Scale & Visual Settings (A-66, A-67)")]

        /// <summary>Skala cutout maksimum yang menjamin seluruh viewport terbuka penuh.</summary>
        [SerializeField] private float maxCutoutScale = 7f;

        /// <summary>Skala cutout saat berhenti membingkai badan roket di LandingZone (OQ-38).</summary>
        [SerializeField] private float holdFrameScale = 0.24f;

        /// <summary>Warna area di luar lubang cutout (default cel-shaded outline #140A34, A-67).</summary>
        [SerializeField] private Color outsideColor = new Color32(20, 10, 52, 255);

        /// <summary>Instance material runtime agar perubahan properti shader tidak mengotori asset material di disk.</summary>
        private Material runtimeCutoutMaterial;

        /// <summary>Coroutine transisi yang sedang berjalan.</summary>
        private Coroutine activeTransitionCoroutine;

        /// <summary>Menandakan apakah layar sedang tertutup oleh transisi kemenangan level (agar Restart tetap instan, A-63).</summary>
        private bool isCoveredByTransition;

        /// <summary>Kamera utama yang di-cache untuk mengonversi posisi dunia roket ke koordinat viewport.</summary>
        private Camera cachedMainCamera;

        private static readonly int CutoutTexPropertyId = Shader.PropertyToID("_CutoutTex");
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        private static readonly int CutoutCenterPropertyId = Shader.PropertyToID("_CutoutCenter");
        private static readonly int CutoutScalePropertyId = Shader.PropertyToID("_CutoutScale");
        private static readonly int CutoutAspectPropertyId = Shader.PropertyToID("_CutoutAspect");
        private static readonly int ScreenAspectPropertyId = Shader.PropertyToID("_ScreenAspect");

        /// <summary>
        /// Menginisialisasi komponen, membuat instance material runtime, dan membuka layar di awal.
        /// </summary>
        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (cutoutOverlayImage == null)
            {
                cutoutOverlayImage = GetComponent<Image>();
            }

            InitializeCutoutMaterial();
            SetOverlayOpenImmediate();
        }

        private void OnValidate()
        {
            if (runtimeCutoutMaterial != null)
            {
                UpdateMaterialStaticProperties();
            }
        }

        /// <summary>
        /// Mendaftarkan listener ke event channel transisi level saat aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onLevelTransitionStartedChannel != null)
            {
                onLevelTransitionStartedChannel.OnEventRaised += HandleTransitionStarted;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Melepaskan listener dari event channel saat nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onLevelTransitionStartedChannel != null)
            {
                onLevelTransitionStartedChannel.OnEventRaised -= HandleTransitionStarted;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }

            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
                activeTransitionCoroutine = null;
            }

            if (gameSession != null)
            {
                gameSession.IsLevelTransitionActive = false;
            }
        }

        /// <summary>
        /// Membersihkan instance material runtime saat objek dihancurkan.
        /// </summary>
        private void OnDestroy()
        {
            if (runtimeCutoutMaterial != null)
            {
                Destroy(runtimeCutoutMaterial);
                runtimeCutoutMaterial = null;
            }
        }

        /// <summary>
        /// Menangani sinyal awal transisi level setelah menang dengan mengecilkan cutout ke posisi roket di LandingZone.
        /// </summary>
        private void HandleTransitionStarted()
        {
            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
            }

            if (gameSession != null)
            {
                gameSession.IsLevelTransitionActive = true;
            }

            activeTransitionCoroutine = StartCoroutine(CutoutCoverRoutine());
        }

        /// <summary>
        /// Menangani sinyal pemuatan level selesai. Hanya membuka cutout jika sebelumnya ditutup oleh transisi menang (A-63).
        /// </summary>
        /// <param name="levelData">Data level baru yang dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            if (!isCoveredByTransition)
            {
                if (gameSession != null)
                {
                    gameSession.IsLevelTransitionActive = false;
                }

                SetOverlayOpenImmediate();
                return;
            }

            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
            }

            activeTransitionCoroutine = StartCoroutine(CutoutRevealRoutine());
        }

        /// <summary>
        /// Menjalankan animasi penutupan cutout 3 tahap: mengecil ke bingkai roket -> Hold Framing (OQ-38) -> menutup penuh -> raise Covered.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator CutoutCoverRoutine()
        {
            isCoveredByTransition = true;
            if (gameSession != null)
            {
                gameSession.IsLevelTransitionActive = true;
            }

            EnableOverlayBlocking();

            if (runtimeCutoutMaterial != null)
            {
                UpdateMaterialStaticProperties();

                // Tahap 1: Mengecil dari layar penuh menuju bingkai roket di LandingZone
                yield return AnimateCutoutScaleRoutine(maxCutoutScale, holdFrameScale, shrinkToHoldDuration, true);

                // Tahap 2: Hold Framing (berhenti sejenak membingkai roket, OQ-38 Opsi B)
                float holdElapsed = 0f;
                while (holdElapsed < holdFrameDuration)
                {
                    holdElapsed += Time.unscaledDeltaTime;
                    UpdateRocketViewportCenter();
                    SetCutoutScale(holdFrameScale);
                    yield return null;
                }

                // Tahap 3: Menutup rapat dari bingkai roket ke 0 (hitam penuh)
                yield return AnimateCutoutScaleRoutine(holdFrameScale, 0f, closeFromHoldDuration, false);
                SetCutoutScale(0f);
            }
            else
            {
                yield return FallbackFadeRoutine(0f, 1f, shrinkToHoldDuration + closeFromHoldDuration);
            }

            if (onLevelTransitionCoveredChannel != null)
            {
                onLevelTransitionCoveredChannel.RaiseEvent();
            }

            activeTransitionCoroutine = null;
        }

        /// <summary>
        /// Menjalankan animasi pembukaan cutout dari titik posisi roket baru di StartPad (OQ-37) hingga seluruh layar terlihat.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator CutoutRevealRoutine()
        {
            yield return null;

            if (runtimeCutoutMaterial != null)
            {
                UpdateMaterialStaticProperties();
                UpdateRocketViewportCenter();
                yield return AnimateCutoutScaleRoutine(0f, maxCutoutScale, revealDuration, false);
            }
            else
            {
                yield return FallbackFadeRoutine(1f, 0f, revealDuration);
            }

            isCoveredByTransition = false;
            if (gameSession != null)
            {
                gameSession.IsLevelTransitionActive = false;
            }

            SetOverlayOpenImmediate();
            activeTransitionCoroutine = null;
        }

        /// <summary>
        /// Menginterpolasi skala cutout dari nilai awal ke nilai target menggunakan kurva easing halus.
        /// </summary>
        /// <param name="startScale">Skala cutout awal.</param>
        /// <param name="targetScale">Skala cutout tujuan.</param>
        /// <param name="duration">Durasi interpolasi dalam detik.</param>
        /// <param name="useEaseOut">True untuk Ease-Out Cubic; false untuk Ease-In-Out Cubic.</param>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator AnimateCutoutScaleRoutine(float startScale, float targetScale, float duration, bool useEaseOut)
        {
            if (duration <= 0f)
            {
                UpdateRocketViewportCenter();
                SetCutoutScale(targetScale);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float curvedT = useEaseOut ? EvaluateEaseOutCubic(t) : EvaluateEaseInOutCubic(t);

                UpdateRocketViewportCenter();
                SetCutoutScale(Mathf.Lerp(startScale, targetScale, curvedT));
                yield return null;
            }

            SetCutoutScale(targetScale);
        }

        /// <summary>
        /// Membuat instance material runtime dengan shader ProjectRocket/UIRocketCutout jika tersedia.
        /// </summary>
        private void InitializeCutoutMaterial()
        {
            if (cutoutOverlayImage == null)
            {
                return;
            }

            Shader cutoutShader = null;
            if (cutoutOverlayImage.material != null && cutoutOverlayImage.material.shader != null &&
                cutoutOverlayImage.material.shader.name == "ProjectRocket/UIRocketCutout")
            {
                runtimeCutoutMaterial = new Material(cutoutOverlayImage.material);
            }
            else
            {
                cutoutShader = Shader.Find("ProjectRocket/UIRocketCutout");
                if (cutoutShader != null)
                {
                    runtimeCutoutMaterial = new Material(cutoutShader);
                }
            }

            if (runtimeCutoutMaterial != null)
            {
                cutoutOverlayImage.material = runtimeCutoutMaterial;
                cutoutOverlayImage.color = Color.white;
                UpdateMaterialStaticProperties();
            }
        }

        /// <summary>
        /// Memperbarui tekstur siluet roket, warna luar, rasio aspek sprite, dan rasio layar pada material cutout.
        /// </summary>
        private void UpdateMaterialStaticProperties()
        {
            if (runtimeCutoutMaterial == null)
            {
                return;
            }

            runtimeCutoutMaterial.SetColor(ColorPropertyId, outsideColor);

            float screenAspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1.7778f;
            runtimeCutoutMaterial.SetFloat(ScreenAspectPropertyId, screenAspect);

            if (rocketSilhouetteTexture != null)
            {
                runtimeCutoutMaterial.SetTexture(CutoutTexPropertyId, rocketSilhouetteTexture);
                float texAspect = rocketSilhouetteTexture.height > 0
                    ? (float)rocketSilhouetteTexture.width / rocketSilhouetteTexture.height
                    : 0.6667f;
                runtimeCutoutMaterial.SetFloat(CutoutAspectPropertyId, texAspect);
            }
        }

        /// <summary>
        /// Membaca posisi dunia roket dari GameSession dan mengonversinya menjadi koordinat UV viewport (0..1) pada material cutout.
        /// </summary>
        private void UpdateRocketViewportCenter()
        {
            if (runtimeCutoutMaterial == null)
            {
                return;
            }

            Vector2 viewportCenter = new Vector2(0.5f, 0.5f);
            if (gameSession != null && gameSession.TryGetRocketWorldPosition(out Vector3 rocketWorldPos))
            {
                Camera cam = GetMainCamera();
                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(rocketWorldPos);
                    viewportCenter = new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
                }
            }

            runtimeCutoutMaterial.SetVector(CutoutCenterPropertyId, new Vector4(viewportCenter.x, viewportCenter.y, 0f, 0f));
        }

        /// <summary>
        /// Mengatur nilai skala lubang cutout pada material runtime.
        /// </summary>
        /// <param name="scale">Skala lubang cutout.</param>
        private void SetCutoutScale(float scale)
        {
            if (runtimeCutoutMaterial != null)
            {
                runtimeCutoutMaterial.SetFloat(CutoutScalePropertyId, scale);
            }
        }

        /// <summary>
        /// Mengaktifkan visibilitas overlay cutout dan memblokir raycast UI selama transisi berlangsung.
        /// </summary>
        private void EnableOverlayBlocking()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = false;
            }

            if (cutoutOverlayImage != null)
            {
                cutoutOverlayImage.enabled = true;
            }
        }

        /// <summary>
        /// Membuka penuh layar transisi dan menonaktifkan pemblokiran raycast secara instan.
        /// </summary>
        private void SetOverlayOpenImmediate()
        {
            SetCutoutScale(maxCutoutScale);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Mengambil referensi Camera utama dengan caching agar tidak memanggil Camera.main berulang kali.
        /// </summary>
        /// <returns>Instance Camera utama.</returns>
        private Camera GetMainCamera()
        {
            if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
            {
                cachedMainCamera = Camera.main;
            }

            return cachedMainCamera;
        }

        /// <summary>
        /// Coroutine fallback fade alpha biasa apabila shader cutout belum terpasang.
        /// </summary>
        private IEnumerator FallbackFadeRoutine(float startAlpha, float targetAlpha, float duration)
        {
            if (canvasGroup == null)
            {
                yield break;
            }

            if (duration <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
        }

        /// <summary>
        /// Mengevaluasi kurva Ease-Out Cubic.
        /// </summary>
        private static float EvaluateEaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - (inv * inv * inv);
        }

        /// <summary>
        /// Mengevaluasi kurva Ease-In-Out Cubic.
        /// </summary>
        private static float EvaluateEaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }
    }
}
