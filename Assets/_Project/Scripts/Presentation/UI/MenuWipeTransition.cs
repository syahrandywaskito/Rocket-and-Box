using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menangani transisi sapuan (wipe) panel hitam dari bawah ke atas saat berpindah antar layar menu (MainMenu dan LevelSelect).
    /// </summary>
    public class MenuWipeTransition : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform curtainRect;
        [SerializeField] private Image curtainImage;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Canvas transitionCanvas;

        [Header("Visual & Color")]
        [Tooltip("Warna panel tirai transisi menu (default cel-shaded outline #140A34).")]
        [SerializeField] private Color curtainColor = new Color32(20, 10, 52, 255);

        [Header("Sorting")]
        [Tooltip("Sorting order kanvas transisi agar selalu berada di paling depan seluruh UI dan objek 2D (Titlegame, ButtonPanel, MainMenuRocket).")]
        [SerializeField] private int sortingOrder = 900;

        [Header("Animation Tuning")]
        [Tooltip("Durasi sapuan menutup layar dari bawah ke tengah (detik).")]
        [SerializeField] private float coverDuration = 0.28f;

        [Tooltip("Durasi jeda singkat saat layar tertutup penuh sebelum membuka (detik).")]
        [SerializeField] private float holdDuration = 0.04f;

        [Tooltip("Durasi sapuan membuka layar dari tengah ke atas (detik).")]
        [SerializeField] private float revealDuration = 0.28f;

        public bool IsTransitioning { get; private set; }

        private Coroutine transitionRoutine;
        private RectTransform parentCanvasRect;
        private bool isInitialized;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnValidate()
        {
            if (curtainImage == null && curtainRect != null)
            {
                curtainImage = curtainRect.GetComponent<Image>();
            }

            if (curtainImage != null)
            {
                curtainImage.color = curtainColor;
            }
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;
            InitializeComponents();
            ResetCurtainOffscreen();
        }

        private void InitializeComponents()
        {
            if (curtainRect == null)
            {
                curtainRect = transform.Find("CurtainPanel") as RectTransform ?? GetComponent<RectTransform>();
            }

            if (curtainImage == null && curtainRect != null)
            {
                curtainImage = curtainRect.GetComponent<Image>();
            }

            if (curtainImage != null)
            {
                curtainImage.color = curtainColor;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (transitionCanvas == null)
            {
                transitionCanvas = GetComponent<Canvas>();
                if (transitionCanvas == null) transitionCanvas = gameObject.AddComponent<Canvas>();
            }

            if (transitionCanvas != null)
            {
                transitionCanvas.overrideSorting = true;
                transitionCanvas.sortingOrder = sortingOrder;
            }

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas != null)
            {
                parentCanvasRect = rootCanvas.GetComponent<RectTransform>();
            }
        }

        private void OnDisable()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }
            IsTransitioning = false;
            ResetCurtainOffscreen();
        }

        public void PlayTransition(Action onCovered, Action onFinished = null)
        {
            if (IsTransitioning)
            {
                return;
            }

            InitializeIfNeeded();

            if (curtainImage != null)
            {
                curtainImage.color = curtainColor;
            }

            gameObject.SetActive(true);

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            transitionRoutine = StartCoroutine(TransitionRoutine(onCovered, onFinished));
        }

        private IEnumerator TransitionRoutine(Action onCovered, Action onFinished)
        {
            IsTransitioning = true;

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
            }

            float travelDistance = GetTravelDistance();
            Vector2 startPos = new Vector2(0f, -travelDistance);
            Vector2 midPos = Vector2.zero;
            Vector2 endPos = new Vector2(0f, travelDistance);

            if (curtainRect != null)
            {
                curtainRect.anchoredPosition = startPos;
            }

            // 1. Wipe In (Bawah ke Tengah)
            float elapsed = 0f;
            while (elapsed < coverDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / coverDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (curtainRect != null)
                {
                    curtainRect.anchoredPosition = Vector2.Lerp(startPos, midPos, smoothT);
                }

                yield return null;
            }

            if (curtainRect != null)
            {
                curtainRect.anchoredPosition = midPos;
            }

            // Ganti layar saat tertutup penuh
            onCovered?.Invoke();

            if (holdDuration > 0f)
            {
                float holdElapsed = 0f;
                while (holdElapsed < holdDuration)
                {
                    holdElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            // 2. Wipe Out (Tengah ke Atas)
            elapsed = 0f;
            while (elapsed < revealDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / revealDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (curtainRect != null)
                {
                    curtainRect.anchoredPosition = Vector2.Lerp(midPos, endPos, smoothT);
                }

                yield return null;
            }

            if (curtainRect != null)
            {
                curtainRect.anchoredPosition = endPos;
            }

            ResetCurtainOffscreen();
            gameObject.SetActive(false);

            IsTransitioning = false;
            transitionRoutine = null;

            onFinished?.Invoke();
        }

        private float GetTravelDistance()
        {
            float canvasHeight = 720f;
            if (parentCanvasRect != null)
            {
                canvasHeight = Mathf.Max(parentCanvasRect.rect.height, 720f);
            }

            return canvasHeight + 350f;
        }

        private void ResetCurtainOffscreen()
        {
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
            }

            if (curtainRect != null)
            {
                float travelDistance = GetTravelDistance();
                curtainRect.anchoredPosition = new Vector2(0f, -travelDistance);
            }
        }
    }
}
