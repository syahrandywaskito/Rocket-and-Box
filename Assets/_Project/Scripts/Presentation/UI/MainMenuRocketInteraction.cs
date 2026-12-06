using System.Collections;
using ProjectRocket.Data;
using ProjectRocket.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengelola interaksi easter egg MainMenuRocket:
    /// - Squish saat di-klik (maks 7 kali klik)
    /// - Pada klik ke-7, roket terkunci (tidak bisa diklik lagi) dan melesat lurus ke target Vector3(6.65, 6.85, 0)
    /// - Setelah mencapai titik (offscreen), memicu screen shake ledakan & suara ledakan
    /// - Sembunyi sesaat, lalu respawn kembali di posisi awal dengan animasi pop-out elastis (kecil -> besar -> normal).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ClickSquishEffect))]
    [RequireComponent(typeof(Collider2D))]
    public class MainMenuRocketInteraction : MonoBehaviour, IPointerClickHandler
    {
        [Header("Click Settings")]
        [SerializeField] private int maxClicks = 7;

        [Header("Launch Flight Settings")]
        [SerializeField] private Vector3 targetLaunchPosition = new Vector3(6.65f, 6.85f, 0f);
        [SerializeField] private float launchDuration = 0.85f;
        [SerializeField] private float respawnDelay = 1.3f;

        [Header("Popout Animation Settings")]
        [SerializeField] private float popoutDuration = 0.45f;
        [SerializeField] private float popoutOvershootScale = 1.25f;

        [Header("Shake Settings")]
        [SerializeField] private SimpleCameraShake cameraShake;
        [SerializeField] private float explosionShakeAmplitude = 0.75f;
        [SerializeField] private float explosionShakeDuration = 0.50f;

        [Header("Audio Settings")]
        [SerializeField] private AudioPlayRequestEventChannel audioPlayChannel;
        [SerializeField] private string explosionAudioId = "sfx_explosion";

        private ClickSquishEffect squishEffect;
        private UIFloatingBobber bobber;
        private Collider2D rocketCollider;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 initialScale;
        private int currentClickCount;
        private bool isBusy;
        private Coroutine sequenceRoutine;

        private void Awake()
        {
            squishEffect = GetComponent<ClickSquishEffect>();
            bobber = GetComponent<UIFloatingBobber>();
            rocketCollider = GetComponent<Collider2D>();

            initialPosition = transform.position;
            initialRotation = transform.rotation;
            initialScale = transform.localScale;

            EnsureCameraShake();
        }

        private void OnEnable()
        {
            EnsureCameraShake();
            ResetRocketState();
        }

        private void OnDisable()
        {
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
                sequenceRoutine = null;
            }
        }

        private void EnsureCameraShake()
        {
            if (cameraShake == null)
            {
                cameraShake = SimpleCameraShake.Instance;
                if (cameraShake == null && UnityEngine.Camera.main != null)
                {
                    cameraShake = UnityEngine.Camera.main.GetComponent<SimpleCameraShake>();
                    if (cameraShake == null)
                    {
                        cameraShake = UnityEngine.Camera.main.gameObject.AddComponent<SimpleCameraShake>();
                    }
                }
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            HandleClick();
        }

        private void OnMouseDown()
        {
            if (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject())
            {
                HandleClick();
            }
        }

        private void HandleClick()
        {
            // Jika roket sedang meluncur atau dalam proses respawn, tolak klik
            if (isBusy) return;

            currentClickCount++;

            // Memicu efek squish
            if (squishEffect != null)
            {
                squishEffect.TriggerSquish();
            }

            // Jika mencapai klik ke-7, kunci interaksi dan luncurkan roket
            if (currentClickCount >= maxClicks)
            {
                isBusy = true;
                if (rocketCollider != null)
                {
                    rocketCollider.enabled = false;
                }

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

            Vector3 startPos = transform.position;
            float elapsed = 0f;

            // 1. Gerak lurus dipercepat (ease in quad) ke titik target offscreen
            while (elapsed < launchDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / launchDuration);
                float easeT = t * t;
                transform.position = Vector3.Lerp(startPos, targetLaunchPosition, easeT);
                yield return null;
            }

            transform.position = targetLaunchPosition;

            // 2. Roket sudah mencapai offscreen titik target: Sembunyikan visual
            SetVisualsActive(false);

            // Memicu Screen Shake kuat
            TriggerExplosionShake();

            // Memicu suara ledakan jika channel audio tersedia
            PlayExplosionAudio();

            // 3. Tunggu beberapa saat di luar layar sebelum muncul kembali
            float respawnElapsed = 0f;
            while (respawnElapsed < respawnDelay)
            {
                respawnElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // 4. Reset posisi ke awal tapi mulai dari scale 0 untuk efek popout
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            transform.localScale = Vector3.zero;

            SetVisualsActive(true);

            // 5. Animasi Popout: Dari kecil (0) -> Membesar melebihi normal (overshoot) -> Kembali normal (initialScale)
            elapsed = 0f;
            Vector3 overshoot = initialScale * popoutOvershootScale;

            while (elapsed < popoutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popoutDuration);

                // 0 -> 0.6: tumbuh cepat dari 0 ke overshoot
                // 0.6 -> 1.0: elastis meredup dari overshoot ke normal
                if (t < 0.6f)
                {
                    float factor = t / 0.6f;
                    transform.localScale = Vector3.Lerp(Vector3.zero, overshoot, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.6f) / 0.4f;
                    transform.localScale = Vector3.Lerp(overshoot, initialScale, Mathf.SmoothStep(0f, 1f, factor));
                }

                yield return null;
            }

            transform.localScale = initialScale;

            // 6. Selesai respawn penuh: Hidupkan kembali collider, bobber, dan buka kunci klik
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

        private void PlayExplosionAudio()
        {
            if (audioPlayChannel != null && !string.IsNullOrEmpty(explosionAudioId))
            {
                audioPlayChannel.RaiseEvent(AudioPlayRequest.CreateAt(explosionAudioId, transform.position));
            }
        }

        private Renderer[] cachedRenderers;

        private void SetVisualsActive(bool active)
        {
            if (cachedRenderers == null)
            {
                cachedRenderers = GetComponentsInChildren<Renderer>(true);
            }
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null)
                {
                    cachedRenderers[i].enabled = active;
                }
            }
        }

        private void ResetRocketState()
        {
            isBusy = false;
            currentClickCount = 0;
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            transform.localScale = initialScale;

            SetVisualsActive(true);

            if (rocketCollider != null)
            {
                rocketCollider.enabled = true;
            }

            if (bobber != null)
            {
                bobber.enabled = true;
            }
        }
    }
}
