using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menggerakkan RectTransform naik-turun (floating bob) secara halus dan konstan.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UIFloatingBobber : MonoBehaviour
    {
        [Header("Bob Settings")]
        [Tooltip("Jarak naik-turun dalam pixel.")]
        [SerializeField] private float amplitude = 10f;

        [Tooltip("Kecepatan osilasi gerakan.")]
        [SerializeField] private float frequency = 1.8f;

        [Tooltip("Gunakan unscaled time agar tetap bergerak saat game di-pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPosition;
        private bool isInitialized;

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
            if (isInitialized && rectTransform != null)
            {
                rectTransform.anchoredPosition = baseAnchoredPosition;
            }
        }

        private void Update()
        {
            if (!isInitialized) return;

            float time = useUnscaledTime ? Time.unscaledTime : Time.time;
            float offsetY = Mathf.Sin(time * frequency) * amplitude;
            rectTransform.anchoredPosition = new Vector2(baseAnchoredPosition.x, baseAnchoredPosition.y + offsetY);
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                baseAnchoredPosition = rectTransform.anchoredPosition;
                isInitialized = true;
            }
        }
    }
}
