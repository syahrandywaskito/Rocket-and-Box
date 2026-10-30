using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menghadirkan respon tactile & visual pada tombol UI:
    /// - Hover: Scale up sedikit (1.05x) dan tilt rotasi mikro secara dinamis (acak sedikit ke kiri/kanan atau stabil).
    /// - Press down: Posisi bergeser turun sedikit (-Y) dan scale down (0.95x).
    /// - Release / Exit: Transisi kembali mulus ke skala, posisi, dan rotasi semula.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class MenuButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Hover Tuning")]
        [Tooltip("Skala membesar saat kursor/pointer berada di atas tombol.")]
        [SerializeField] private float hoverScale = 1.05f;

        [Tooltip("Sudut kemiringan maksimum saat hover (derajat). Bisa acak miring sedikit ke kiri atau kanan.")]
        [SerializeField] private float maxTiltAngle = 2.5f;

        [Tooltip("Peluang tombol mengalami tilt saat di-hover (0.0 = tidak pernah, 1.0 = selalu tilt).")]
        [SerializeField, Range(0f, 1f)] private float tiltProbability = 0.65f;

        [Header("Press Tuning")]
        [Tooltip("Skala memipih/mengecil saat tombol ditekan.")]
        [SerializeField] private float pressScale = 0.95f;

        [Tooltip("Jarak tombol amblas ke bawah saat ditekan (dalam pixel).")]
        [SerializeField] private float pressDownDistance = 6f;

        [Header("Animation")]
        [Tooltip("Durasi transisi tween (detik).")]
        [SerializeField] private float transitionDuration = 0.12f;

        [Tooltip("Gunakan unscaled time agar tetap responsif saat game pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPosition;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private bool isInitialized;

        private bool isHovered;
        private bool isPressed;
        private float currentTargetTilt;
        private Coroutine transitionRoutine;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
            ResetImmediate();
        }

        private void OnDisable()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            ResetImmediate();
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            baseAnchoredPosition = rectTransform.anchoredPosition;
            baseScale = rectTransform.localScale;
            baseRotation = rectTransform.localRotation;
            isInitialized = true;
        }

        private void ResetImmediate()
        {
            if (!isInitialized || rectTransform == null) return;

            isHovered = false;
            isPressed = false;
            currentTargetTilt = 0f;
            rectTransform.anchoredPosition = baseAnchoredPosition;
            rectTransform.localScale = baseScale;
            rectTransform.localRotation = baseRotation;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;

            // Tentukan tilt acak saat kursor masuk
            if (Random.value < tiltProbability)
            {
                // Miring acak antara -maxTiltAngle dan +maxTiltAngle (tidak 0)
                float sign = Random.value < 0.5f ? -1f : 1f;
                currentTargetTilt = sign * Random.Range(maxTiltAngle * 0.5f, maxTiltAngle);
            }
            else
            {
                currentTargetTilt = 0f;
            }

            AnimateToState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            currentTargetTilt = 0f;
            AnimateToState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            AnimateToState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            AnimateToState();
        }

        private void AnimateToState()
        {
            if (!gameObject.activeInHierarchy) return;

            Vector2 targetPos = baseAnchoredPosition;
            Vector3 targetScale = baseScale;
            Quaternion targetRot = baseRotation;

            if (isPressed)
            {
                // Saat ditekan: Posisi turun sedikit, scale down
                targetPos = new Vector2(baseAnchoredPosition.x, baseAnchoredPosition.y - pressDownDistance);
                targetScale = baseScale * pressScale;
                targetRot = baseRotation; // Ditekan kembali stabil
            }
            else if (isHovered)
            {
                // Saat di-hover: Posisi normal, scale up, tilt acak
                targetScale = baseScale * hoverScale;
                targetRot = Quaternion.Euler(0f, 0f, currentTargetTilt);
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            transitionRoutine = StartCoroutine(TransitionCoroutine(targetPos, targetScale, targetRot));
        }

        private IEnumerator TransitionCoroutine(Vector2 targetPos, Vector3 targetScale, Quaternion targetRot)
        {
            Vector2 startPos = rectTransform.anchoredPosition;
            Vector3 startScale = rectTransform.localScale;
            Quaternion startRot = rectTransform.localRotation;

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
                rectTransform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);
                rectTransform.localRotation = Quaternion.Slerp(startRot, targetRot, smoothT);

                yield return null;
            }

            rectTransform.anchoredPosition = targetPos;
            rectTransform.localScale = targetScale;
            rectTransform.localRotation = targetRot;
            transitionRoutine = null;
        }
    }
}
