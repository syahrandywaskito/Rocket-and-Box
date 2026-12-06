using System.Collections;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengelola interaksi easter egg roket pada Screen Level Select:
    /// - Squish saat di-klik (maks 7 kali klik)
    /// - Pada klik ke-7, roket meluncur ke arah pojok kiri atas (offscreen)
    /// - Memicu screen shake dan suara ledakan saat mencapai target offscreen
    /// - Respawn di posisi awal dengan animasi elastis pop-out setelah ledakan selesai.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class LevelSelectRocketInteraction : MonoBehaviour, IPointerClickHandler
    {
        [Header("Click Settings")]
        [SerializeField] private int maxClicks = 7;
        [SerializeField] private ClickSquishEffect squishEffect;

        [Header("Launch Flight Settings")]
        [Tooltip("Offset perpindahan roket ke pojok kiri atas canvas.")]
        [SerializeField] private Vector2 targetLaunchOffset = new Vector2(-1700f, 1000f);
        [SerializeField] private float launchDuration = 0.85f;
        [SerializeField] private float respawnDelay = 1.3f;

        [Header("Popout Animation Settings")]
        [SerializeField] private float popoutDuration = 0.45f;
        [SerializeField] private float popoutOvershootScale = 1.25f;

        [Header("Shake Settings")]
        [SerializeField] private SimpleCameraShake cameraShake;
        [SerializeField] private float explosionShakeAmplitude = 0.65f;
        [SerializeField] private float explosionShakeDuration = 0.45f;

        [Header("Audio Settings")]
        [SerializeField] private AudioPlayRequestEventChannel audioPlayChannel;
        [SerializeField] private string explosionAudioId = "sfx_explosion";
        [SerializeField] private string clickAudioId = "ui_click";

        private RectTransform rectTransform;
        private UIFloatingBobber bobber;
        private Graphic[] graphics;
        private Renderer[] renderers;
        private ParticleSystem[] particles;
        private Vector2 initialAnchoredPosition;
        private Vector3 initialScale;
        private Quaternion initialRotation;
        private int currentClickCount;
        private bool isBusy;
        private Coroutine sequenceRoutine;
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
            ResetRocketState();
        }

        private void OnDisable()
        {
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
                sequenceRoutine = null;
            }

            if (isInitialized)
            {
                ResetRocketState();
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            bobber = GetComponent<UIFloatingBobber>();
            if (squishEffect == null)
            {
                squishEffect = GetComponent<ClickSquishEffect>();
            }

            graphics = GetComponentsInChildren<Graphic>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            particles = GetComponentsInChildren<ParticleSystem>(true);

            initialAnchoredPosition = rectTransform.anchoredPosition;
            initialScale = rectTransform.localScale;
            initialRotation = rectTransform.localRotation;

            EnsureCameraShake();
            isInitialized = true;
        }

        private void EnsureCameraShake()
        {
            if (cameraShake == null)
            {
                cameraShake = SimpleCameraShake.Instance;
                if (cameraShake == null && UnityEngine.Camera.main != null)
                {
                    cameraShake = UnityEngine.Camera.main.GetComponent<SimpleCameraShake>();
                }
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            HandleClick();
        }

        /// <summary>
        /// Memicu interaksi klik pada roket.
        /// </summary>
        public void HandleClick()
        {
            InitializeIfNeeded();
            if (isBusy) return;

            currentClickCount++;

            if (squishEffect != null)
            {
                squishEffect.TriggerSquish();
            }

            if (currentClickCount < maxClicks)
            {
                PlayAudio(clickAudioId);
            }
            else
            {
                isBusy = true;
                if (sequenceRoutine != null) StopCoroutine(sequenceRoutine);
                sequenceRoutine = StartCoroutine(LaunchAndRespawnSequence());
            }
        }

        private IEnumerator LaunchAndRespawnSequence()
        {
            // Matikan sementara bobber agar roket bergerak lurus tanpa osilasi Y
            if (bobber != null)
            {
                bobber.enabled = false;
            }

            Vector2 startPos = rectTransform.anchoredPosition;
            Vector2 endPos = initialAnchoredPosition + targetLaunchOffset;
            float elapsed = 0f;

            // 1. Gerak lurus dipercepat (ease-in quad) ke pojok kiri atas (offscreen)
            while (elapsed < launchDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / launchDuration);
                float easeT = t * t;
                rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, easeT);
                yield return null;
            }

            rectTransform.anchoredPosition = endPos;

            // 2. Roket mencapai offscreen: sembunyikan visual & partikel
            SetVisualsActive(false);

            // Memicu screen shake dan suara ledakan
            TriggerExplosionShake();
            PlayAudio(explosionAudioId);

            // 3. Tunggu durasi ledakan di luar layar sebelum muncul kembali
            float respawnElapsed = 0f;
            while (respawnElapsed < respawnDelay)
            {
                respawnElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // 4. Reset posisi ke awal tapi mulai dari skala 0 pada bidang 2D (X, Y) untuk efek elastis popout.
            // Sumbu Z dipertahankan konstan (initialScale.z) agar child Thruster/ParticleSystem tidak terdorong
            // ke belakang kamera (Z < -10) akibat offset localPosition.z yang besar pada Canvas.
            rectTransform.anchoredPosition = initialAnchoredPosition;
            rectTransform.localRotation = initialRotation;
            rectTransform.localScale = new Vector3(0f, 0f, initialScale.z);

            SetVisualsActive(true);

            // 5. Animasi Popout: dari 0 -> membesar (overshoot) -> elastis kembali ke normal
            elapsed = 0f;
            float targetOvershoot = popoutOvershootScale;

            while (elapsed < popoutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popoutDuration);

                float currentScaleXY;
                if (t < 0.6f)
                {
                    float factor = t / 0.6f;
                    currentScaleXY = Mathf.Lerp(0f, targetOvershoot, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.6f) / 0.4f;
                    currentScaleXY = Mathf.Lerp(targetOvershoot, 1f, Mathf.SmoothStep(0f, 1f, factor));
                }

                rectTransform.localScale = new Vector3(
                    initialScale.x * currentScaleXY,
                    initialScale.y * currentScaleXY,
                    initialScale.z
                );

                yield return null;
            }

            rectTransform.localScale = initialScale;

            // 6. Reset status dan nyalakan kembali bobber
            ResetRocketState();
            sequenceRoutine = null;
        }

        private void TriggerExplosionShake()
        {
            EnsureCameraShake();
            if (cameraShake != null)
            {
                cameraShake.TriggerShake(explosionShakeAmplitude, explosionShakeDuration);
            }
            else if (SimpleCameraShake.Instance != null)
            {
                SimpleCameraShake.Instance.TriggerShake(explosionShakeAmplitude, explosionShakeDuration);
            }
        }

        private void PlayAudio(string audioId)
        {
            if (audioPlayChannel != null && !string.IsNullOrEmpty(audioId))
            {
                audioPlayChannel.RaiseEvent(AudioPlayRequest.CreateAt(audioId, transform.position));
            }
        }

        private void SetVisualsActive(bool active)
        {
            if (graphics != null)
            {
                for (int i = 0; i < graphics.Length; i++)
                {
                    if (graphics[i] != null)
                    {
                        graphics[i].enabled = active;
                    }
                }
            }

            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].enabled = active;
                    }
                }
            }

            if (active && particles != null)
            {
                for (int i = 0; i < particles.Length; i++)
                {
                    if (particles[i] != null && !particles[i].isPlaying)
                    {
                        particles[i].Play(true);
                    }
                }
            }
        }

        /// <summary>
        /// Mengembalikan status roket ke kondisi awal.
        /// </summary>
        public void ResetRocketState()
        {
            InitializeIfNeeded();
            isBusy = false;
            currentClickCount = 0;

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = initialAnchoredPosition;
                rectTransform.localRotation = initialRotation;
                rectTransform.localScale = initialScale;
            }

            SetVisualsActive(true);

            if (bobber != null)
            {
                bobber.enabled = true;
            }
        }
    }
}
