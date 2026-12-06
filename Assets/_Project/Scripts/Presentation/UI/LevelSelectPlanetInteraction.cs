using System.Collections;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengelola interaksi easter egg Planet pada Screen Level Select:
    /// - Setiap kali di-klik, memicu efek squash dan mengecil sebanyak 10%
    /// - Pada klik ke-5, langsung hilang dengan cara mengecil hingga 0
    /// - Setelah jeda singkat, planet muncul kembali di posisi awal dan tetap berotasi
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class LevelSelectPlanetInteraction : MonoBehaviour, IPointerClickHandler
    {
        [Header("Click Shrink & Squash Settings")]
        [SerializeField] private int maxClicks = 5;
        [Tooltip("Persentase pengecilan setiap klik (0.10 = 10%).")]
        [SerializeField] private float shrinkPerClickPercent = 0.10f;
        [Tooltip("Durasi animasi mengecil dan squash setiap klik (detik).")]
        [SerializeField] private float clickShrinkDuration = 0.22f;
        [Tooltip("Rasio deformasi squash saat ditekan (X membesar, Y memipih).")]
        [SerializeField] private Vector3 squashRatio = new Vector3(1.16f, 0.84f, 1f);

        [Header("Vanish & Respawn Settings")]
        [Tooltip("Durasi animasi menghilang mengecil ke 0 pada klik maksimal (detik).")]
        [SerializeField] private float vanishDuration = 0.30f;
        [Tooltip("Jeda waktu saat hilang sebelum planet muncul kembali (detik).")]
        [SerializeField] private float respawnDelay = 0.85f;
        [Tooltip("Durasi animasi elastis pop-in saat muncul kembali (detik).")]
        [SerializeField] private float popoutDuration = 0.45f;
        [SerializeField] private float popoutOvershootScale = 1.20f;

        [Header("Audio Settings")]
        [SerializeField] private AudioPlayRequestEventChannel audioPlayChannel;
        [SerializeField] private string clickAudioId = "ui_click";

        private RectTransform rectTransform;
        private Image planetImage;
        private Vector2 initialAnchoredPosition;
        private Vector3 initialScale;
        private int currentClickCount;
        private bool isBusy;
        private Coroutine currentRoutine;
        private bool isInitialized;

        public int CurrentClickCount => currentClickCount;
        public bool IsBusy => isBusy;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
            ResetPlanetState();
        }

        private void OnDisable()
        {
            if (currentRoutine != null)
            {
                StopCoroutine(currentRoutine);
                currentRoutine = null;
            }

            if (isInitialized)
            {
                ResetPlanetState();
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            planetImage = GetComponent<Image>();

            initialAnchoredPosition = rectTransform.anchoredPosition;
            initialScale = rectTransform.localScale;

            isInitialized = true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            HandleClick();
        }

        /// <summary>
        /// Memicu interaksi klik pada planet.
        /// </summary>
        public void HandleClick()
        {
            InitializeIfNeeded();
            if (isBusy) return;

            currentClickCount++;
            PlayAudio(clickAudioId);

            if (currentClickCount < maxClicks)
            {
                // Hitung skala target: mengecil 10% tiap klik
                float targetMultiplier = Mathf.Max(0.05f, 1f - (currentClickCount * shrinkPerClickPercent));
                Vector3 targetScale = initialScale * targetMultiplier;

                if (currentRoutine != null)
                {
                    StopCoroutine(currentRoutine);
                }
                currentRoutine = StartCoroutine(ShrinkAndSquashRoutine(targetScale));
            }
            else
            {
                isBusy = true;
                if (currentRoutine != null)
                {
                    StopCoroutine(currentRoutine);
                }
                currentRoutine = StartCoroutine(VanishAndRespawnRoutine());
            }
        }

        private IEnumerator ShrinkAndSquashRoutine(Vector3 targetScale)
        {
            Vector3 startScale = rectTransform.localScale;
            Vector3 squashedScale = new Vector3(
                targetScale.x * squashRatio.x,
                targetScale.y * squashRatio.y,
                targetScale.z * squashRatio.z);

            float elapsed = 0f;

            while (elapsed < clickShrinkDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / clickShrinkDuration);

                // 0 -> 0.35: squash punch cepat (melebar X, memipih Y)
                // 0.35 -> 1.0: rebound kenyal ke target scale baru
                if (t < 0.35f)
                {
                    float factor = t / 0.35f;
                    rectTransform.localScale = Vector3.Lerp(startScale, squashedScale, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.35f) / 0.65f;
                    rectTransform.localScale = Vector3.Lerp(squashedScale, targetScale, Mathf.SmoothStep(0f, 1f, factor));
                }

                yield return null;
            }

            rectTransform.localScale = targetScale;
            currentRoutine = null;
        }

        private IEnumerator VanishAndRespawnRoutine()
        {
            Vector3 startScale = rectTransform.localScale;
            Vector3 squashedScale = new Vector3(
                startScale.x * squashRatio.x,
                startScale.y * squashRatio.y,
                startScale.z);

            // Squash awal sejenak sebelum menghilang
            float squashElapsed = 0f;
            float squashDuration = 0.08f;
            while (squashElapsed < squashDuration)
            {
                squashElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(squashElapsed / squashDuration);
                rectTransform.localScale = Vector3.Lerp(startScale, squashedScale, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            float elapsed = 0f;

            // 1. Mengecil mulus hingga 0 (hilang)
            while (elapsed < vanishDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / vanishDuration);
                float easeIn = t * t;
                rectTransform.localScale = Vector3.Lerp(squashedScale, Vector3.zero, easeIn);
                yield return null;
            }

            rectTransform.localScale = Vector3.zero;

            if (planetImage != null)
            {
                planetImage.enabled = false;
            }

            // 2. Jeda saat hilang
            float respawnElapsed = 0f;
            while (respawnElapsed < respawnDelay)
            {
                respawnElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // 3. Reset ke posisi awal dan hidupkan kembali image
            rectTransform.anchoredPosition = initialAnchoredPosition;

            if (planetImage != null)
            {
                planetImage.enabled = true;
            }

            // 4. Animasi elastis pop-in: 0 -> membesar (overshoot) -> kembali ke skala normal
            elapsed = 0f;
            Vector3 overshoot = initialScale * popoutOvershootScale;

            while (elapsed < popoutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popoutDuration);

                if (t < 0.6f)
                {
                    float factor = t / 0.6f;
                    rectTransform.localScale = Vector3.Lerp(Vector3.zero, overshoot, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.6f) / 0.4f;
                    rectTransform.localScale = Vector3.Lerp(overshoot, initialScale, Mathf.SmoothStep(0f, 1f, factor));
                }

                yield return null;
            }

            rectTransform.localScale = initialScale;

            // 5. Buka kembali kunci interaksi
            isBusy = false;
            currentClickCount = 0;
            currentRoutine = null;
        }

        private void PlayAudio(string audioId)
        {
            if (audioPlayChannel != null && !string.IsNullOrEmpty(audioId))
            {
                audioPlayChannel.RaiseEvent(AudioPlayRequest.CreateAt(audioId, transform.position));
            }
        }

        public void ResetPlanetState()
        {
            InitializeIfNeeded();
            isBusy = false;
            currentClickCount = 0;

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = initialAnchoredPosition;
                rectTransform.localScale = initialScale;
            }

            if (planetImage != null)
            {
                planetImage.enabled = true;
            }
        }
    }
}
