using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menghasilkan efek squish (squash & stretch) kenyal saat objek di-klik.
    /// Kompatibel dengan UI Canvas (IPointerClickHandler) maupun Collider2D di World.
    /// </summary>
    [DisallowMultipleComponent]
    public class ClickSquishEffect : MonoBehaviour, IPointerClickHandler
    {
        [Header("Squish Tuning")]
        [Tooltip("Skala deformasi saat squish (X membesar, Y memipih).")]
        [SerializeField] private Vector3 squishScale = new Vector3(1.22f, 0.80f, 1f);

        [Tooltip("Durasi animasi squish hingga kembali normal (detik).")]
        [SerializeField] private float duration = 0.28f;

        [Tooltip("Gunakan unscaled time agar efek squish tetap berjalan saat pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private Vector3 baseScale;
        private Coroutine squishRoutine;
        private bool isInitialized;

        public event System.Action OnSquishClicked;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
        }

        private void OnDisable()
        {
            if (squishRoutine != null)
            {
                StopCoroutine(squishRoutine);
                squishRoutine = null;
            }

            if (isInitialized)
            {
                transform.localScale = baseScale;
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            baseScale = transform.localScale;
            isInitialized = true;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            TriggerSquish();
        }

        private void OnMouseDown()
        {
            // Fallback untuk World Collider jika Physics2DRaycaster tidak ada di Main Camera
            if (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject())
            {
                TriggerSquish();
            }
        }

        /// <summary>
        /// Memicu animasi squish secara terprogram.
        /// </summary>
        public void TriggerSquish()
        {
            InitializeIfNeeded();

            if (squishRoutine != null)
            {
                StopCoroutine(squishRoutine);
            }

            squishRoutine = StartCoroutine(SquishCoroutine());
            OnSquishClicked?.Invoke();
        }

        private IEnumerator SquishCoroutine()
        {
            float elapsed = 0f;

            // Target squish relatif terhadap baseScale
            Vector3 targetSquish = new Vector3(
                baseScale.x * squishScale.x,
                baseScale.y * squishScale.y,
                baseScale.z * squishScale.z
            );

            // Rebound overshoot sedikit (stretch) sebelum kembali normal
            Vector3 overshoot = new Vector3(
                baseScale.x * (2f - squishScale.x * 0.9f),
                baseScale.y * (2f - squishScale.y * 0.9f),
                baseScale.z
            );

            while (elapsed < duration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);

                // Kurva elastis spring-damped
                // 0 -> 0.35: squish masuk
                // 0.35 -> 0.70: rebound stretch
                // 0.70 -> 1.0: settle kembali ke baseScale
                if (t < 0.35f)
                {
                    float factor = t / 0.35f;
                    transform.localScale = Vector3.Lerp(baseScale, targetSquish, Mathf.SmoothStep(0f, 1f, factor));
                }
                else if (t < 0.70f)
                {
                    float factor = (t - 0.35f) / 0.35f;
                    transform.localScale = Vector3.Lerp(targetSquish, overshoot, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.70f) / 0.30f;
                    transform.localScale = Vector3.Lerp(overshoot, baseScale, Mathf.SmoothStep(0f, 1f, factor));
                }

                yield return null;
            }

            transform.localScale = baseScale;
            squishRoutine = null;
        }
    }
}
