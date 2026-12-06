using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menggerakkan Transform naik-turun (floating bob) secara halus dan konstan di UI atau World.
    /// Mendukung RectTransform maupun Transform biasa (seperti SpriteRenderer roket menu).
    /// </summary>
    [DisallowMultipleComponent]
    public class UIFloatingBobber : MonoBehaviour
    {
        [Header("Bob Settings")]
        [Tooltip("Jarak naik-turun. Untuk RectTransform dalam satuan pixel/unit canvas, untuk Transform biasa dalam satuan world units.")]
        [SerializeField] private float amplitude = 10f;

        [Tooltip("Kecepatan osilasi gerakan (frekuensi gelombang sinus).")]
        [SerializeField] private float frequency = 1.8f;

        [Tooltip("Fase awal osilasi (dalam radian) agar gerakannya tidak serempak kaku dengan objek lain.")]
        [SerializeField] private float phaseOffset = 0f;

        [Tooltip("Gunakan unscaled time agar tetap bergerak saat game di-pause.")]
        [SerializeField] private bool useUnscaledTime = true;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPosition;
        private Vector3 baseLocalPosition;
        private bool isRectTransform;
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
            ResetPosition();
        }

        private void Update()
        {
            if (!isInitialized || amplitude <= 0f) return;

            float time = useUnscaledTime ? Time.unscaledTime : Time.time;
            float offsetY = Mathf.Sin((time * frequency) + phaseOffset) * amplitude;

            if (isRectTransform)
            {
                rectTransform.anchoredPosition = new Vector2(baseAnchoredPosition.x, baseAnchoredPosition.y + offsetY);
            }
            else
            {
                transform.localPosition = new Vector3(baseLocalPosition.x, baseLocalPosition.y + offsetY, baseLocalPosition.z);
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;

            rectTransform = GetComponent<RectTransform>();
            isRectTransform = rectTransform != null;

            if (isRectTransform)
            {
                baseAnchoredPosition = rectTransform.anchoredPosition;
            }
            else
            {
                baseLocalPosition = transform.localPosition;
            }

            isInitialized = true;
        }

        private void ResetPosition()
        {
            if (!isInitialized) return;

            if (isRectTransform && rectTransform != null)
            {
                rectTransform.anchoredPosition = baseAnchoredPosition;
            }
            else if (transform != null)
            {
                transform.localPosition = baseLocalPosition;
            }
        }
    }
}
