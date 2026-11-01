using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Memberikan respon visual skala elastis pada handle/knob slider:
    /// - Hover: Membesar (scale up).
    /// - Grab / Drag: Membesar selama sedang digunakan.
    /// - Lepas / Pointer Exit: Mengecil kembali ke ukuran normal.
    /// Meneruskan pointer & drag events ke parent Slider agar slider tetap berfungsi normal saat knob di-drag.
    /// </summary>
    [DisallowMultipleComponent]
    public class SliderKnobJuice : MonoBehaviour, 
        IPointerEnterHandler, 
        IPointerExitHandler, 
        IPointerDownHandler, 
        IPointerUpHandler, 
        IDragHandler, 
        IInitializePotentialDragHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [Header("References")]
        [SerializeField] private Slider parentSlider;

        [Header("Scale Tuning")]
        [Tooltip("Skala handle saat pointer berada di atasnya (hover) atau sedang digeser (drag).")]
        [SerializeField] private float activeScale = 1.35f;

        [Tooltip("Durasi transisi perubahan skala.")]
        [SerializeField] private float duration = 0.12f;

        [Tooltip("Gunakan unscaled time agar tetap responsif saat game pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private Vector3 baseScale;
        private bool isHovered;
        private bool isPressed;
        private bool isSelected;
        private bool isInitialized;
        private Coroutine scaleRoutine;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
            transform.localScale = baseScale;
            isHovered = false;
            isPressed = false;
            isSelected = false;
        }

        private void OnDisable()
        {
            if (scaleRoutine != null)
            {
                StopCoroutine(scaleRoutine);
                scaleRoutine = null;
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
            if (parentSlider == null)
            {
                parentSlider = GetComponentInParent<Slider>(true);
            }

            if (parentSlider != null)
            {
                var forwarder = parentSlider.GetComponent<SliderSelectForwarder>();
                if (forwarder == null)
                {
                    forwarder = parentSlider.gameObject.AddComponent<SliderSelectForwarder>();
                }
                forwarder.target = this;
            }

            isInitialized = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            UpdateScaleState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            UpdateScaleState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            isSelected = true;
            UpdateScaleState();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            UpdateScaleState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            UpdateScaleState();

            if (parentSlider != null)
            {
                parentSlider.OnPointerDown(eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            UpdateScaleState();

            if (parentSlider != null)
            {
                parentSlider.OnPointerUp(eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (parentSlider != null)
            {
                parentSlider.OnDrag(eventData);
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (parentSlider != null)
            {
                parentSlider.OnInitializePotentialDrag(eventData);
            }
        }

        private void UpdateScaleState()
        {
            if (!gameObject.activeInHierarchy) return;

            bool isActive = isHovered || isPressed || isSelected;
            Vector3 targetScale = isActive ? baseScale * activeScale : baseScale;

            if (scaleRoutine != null)
            {
                StopCoroutine(scaleRoutine);
            }

            scaleRoutine = StartCoroutine(ScaleCoroutine(targetScale));
        }

        private IEnumerator ScaleCoroutine(Vector3 target)
        {
            Vector3 start = transform.localScale;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                transform.localScale = Vector3.Lerp(start, target, smoothT);
                yield return null;
            }

            transform.localScale = target;
            scaleRoutine = null;
        }
    }

    /// <summary>
    /// Meneruskan event OnSelect dan OnDeselect dari parent Slider ke <see cref="SliderKnobJuice"/>
    /// agar knob/handle slider merespon saat dinavigasi via keyboard/gamepad.
    /// </summary>
    public class SliderSelectForwarder : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        public SliderKnobJuice target;

        public void OnSelect(BaseEventData eventData)
        {
            if (target != null) target.OnSelect(eventData);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (target != null) target.OnDeselect(eventData);
        }
    }
}
