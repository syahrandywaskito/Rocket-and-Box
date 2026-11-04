using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menghadirkan respon tactile & visual pada tombol UI:
    /// - Hover: Scale up (1.05x) dan tilt rotasi acak (kiri/kanan) tanpa mengubah posisi.
    /// - Press down: Scale down (0.95x) dan rotasi stabil tanpa mengubah posisi.
    /// - Release / Exit: Transisi kembali mulus ke skala dan rotasi normal semula.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class MenuButtonJuice : MonoBehaviour, 
        IPointerEnterHandler, IPointerExitHandler, 
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [Header("Hover Tuning")]
        [Tooltip("Skala membesar saat kursor/pointer berada di atas tombol.")]
        [SerializeField] private float hoverScale = 1.05f;

        [Tooltip("Sudut kemiringan maksimum saat hover (derajat). Selalu acak miring ke kiri atau kanan.")]
        [SerializeField] private float maxTiltAngle = 2.5f;

        [Header("Press Tuning")]
        [Tooltip("Skala mengecil saat tombol ditekan.")]
        [SerializeField] private float pressScale = 0.95f;

        [Header("Animation")]
        [Tooltip("Durasi transisi tween (detik).")]
        [SerializeField] private float transitionDuration = 0.12f;

        [Tooltip("Gunakan unscaled time agar tetap responsif saat game pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private RectTransform rectTransform;
        private UnityEngine.UI.Button button;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private bool isInitialized;

        private bool isHovered;
        private bool isSelected;
        private bool isPressed;
        private float currentTargetTilt;
        private Coroutine transitionRoutine;
        private Coroutine pressFeedbackRoutine;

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
            if (pressFeedbackRoutine != null)
            {
                StopCoroutine(pressFeedbackRoutine);
                pressFeedbackRoutine = null;
            }
            ResetImmediate();
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            button = GetComponent<UnityEngine.UI.Button>();

            // Pastikan base rotation selalu tegak lurus (0 derajat) di kanvas UI
            baseRotation = Quaternion.Euler(0f, 0f, 0f);

            // Normalisasi skala awal jika tersimpan dalam kondisi ter-hover (1.05x) atau tertekan (0.95x) di scene
            Vector3 rawScale = rectTransform.localScale;
            float absX = Mathf.Abs(rawScale.x);
            float absY = Mathf.Abs(rawScale.y);
            float absZ = Mathf.Abs(rawScale.z);

            if (Mathf.Approximately(absX, hoverScale) || Mathf.Approximately(absX, pressScale)) absX = 1f;
            if (Mathf.Approximately(absY, hoverScale) || Mathf.Approximately(absY, pressScale)) absY = 1f;
            if (Mathf.Approximately(absZ, hoverScale) || Mathf.Approximately(absZ, pressScale)) absZ = 1f;

            baseScale = new Vector3(Mathf.Sign(rawScale.x) * absX, absY, absZ);
            isInitialized = true;
        }

        private void ResetImmediate()
        {
            if (!isInitialized || rectTransform == null) return;

            isHovered = false;
            isSelected = false;
            isPressed = false;
            currentTargetTilt = 0f;
            rectTransform.localScale = baseScale;
            rectTransform.localRotation = baseRotation;
        }

        /// <summary>
        /// Memicu efek visual pressed sementara (misal saat tombol diaktifkan lewat shortcut keyboard).
        /// </summary>
        public void TriggerPressFeedback(float duration = 0.15f)
        {
            if (!gameObject.activeInHierarchy) return;

            if (pressFeedbackRoutine != null)
            {
                StopCoroutine(pressFeedbackRoutine);
            }
            pressFeedbackRoutine = StartCoroutine(PressFeedbackCoroutine(duration));
        }

        private IEnumerator PressFeedbackCoroutine(float duration)
        {
            Sprite originalSprite = null;
            if (button != null && button.transition == UnityEngine.UI.Selectable.Transition.SpriteSwap && button.image != null)
            {
                originalSprite = button.image.sprite;
                if (button.spriteState.pressedSprite != null)
                {
                    button.image.sprite = button.spriteState.pressedSprite;
                }
            }

            isPressed = true;
            AnimateToState();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                yield return null;
            }

            if (button != null && button.transition == UnityEngine.UI.Selectable.Transition.SpriteSwap && button.image != null && originalSprite != null)
            {
                button.image.sprite = originalSprite;
            }

            isPressed = false;
            AnimateToState();
            pressFeedbackRoutine = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;

            // Selalu tilt acak saat kursor masuk (kiri atau kanan) jika belum ada tilt aktif
            if (Mathf.Approximately(currentTargetTilt, 0f))
            {
                float sign = Random.value < 0.5f ? -1f : 1f;
                currentTargetTilt = sign * Random.Range(Mathf.Max(1.0f, maxTiltAngle * 0.5f), maxTiltAngle);
            }

            AnimateToState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            currentTargetTilt = 0f;
            AnimateToState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (MobileNavigationUtility.IsMobile) return;

            isSelected = true;
            AnimateToState();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            AnimateToState();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (MobileNavigationUtility.IsMobile) return;
            TriggerPressFeedback();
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

            if (MobileNavigationUtility.IsMobile && EventSystem.current != null)
            {
                if (EventSystem.current.currentSelectedGameObject == gameObject)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }
        }

        private void AnimateToState()
        {
            if (!gameObject.activeInHierarchy) return;
            InitializeIfNeeded();

            Vector3 targetScale = baseScale;
            Quaternion targetRot = baseRotation;

            if (isPressed)
            {
                // Saat ditekan: scale down, rotasi stabil (tanpa geser posisi)
                targetScale = baseScale * pressScale;
                targetRot = baseRotation;
            }
            else if (isHovered)
            {
                // Saat di-hover kursor mouse: scale up, tilt acak
                targetScale = baseScale * hoverScale;
                targetRot = Quaternion.Euler(0f, 0f, currentTargetTilt);
            }
            else if (isSelected)
            {
                // Saat terpilih navigasi keyboard/gamepad: scale up sebagai penanda fokus, rotasi tetap tegak lurus
                targetScale = baseScale * hoverScale;
                targetRot = baseRotation;
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            transitionRoutine = StartCoroutine(TransitionCoroutine(targetScale, targetRot));
        }

        private IEnumerator TransitionCoroutine(Vector3 targetScale, Quaternion targetRot)
        {
            Vector3 startScale = rectTransform.localScale;
            Quaternion startRot = rectTransform.localRotation;

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                rectTransform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);
                rectTransform.localRotation = Quaternion.Slerp(startRot, targetRot, smoothT);

                yield return null;
            }

            rectTransform.localScale = targetScale;
            rectTransform.localRotation = targetRot;
            transitionRoutine = null;
        }
    }
}
