using System.Collections;
using ProjectRocket.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menampilkan pop-up tutorial (animasi di tengah, deskripsi di bawah) sesuai ControlScheme (PRD 9.7, ARCHITECTURE 9.4).
    /// Mendukung tombol navigasi Keyboard (Enter/Esc) serta tombol Continue di Touch.
    /// Me-raise OnTutorialClosed saat ditutup.
    /// Mendukung transisi animasi pop-in dan pop-out menggunakan unscaled time.
    /// </summary>
    public class TutorialPopupScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        [SerializeField] private TutorialDataEventChannel onTutorialRequestedChannel;
        [SerializeField] private TutorialDataEventChannel onTutorialClosedChannel;
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("UI Elements")]

        [SerializeField] private GameObject popupContainer;
        [SerializeField] private RectTransform dialogPanel;
        [SerializeField] private Image animationDisplay;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button confirmButton;

        [Header("Animation Settings")]
        [SerializeField] private float popInDuration = 0.32f;
        [SerializeField] private float popOutDuration = 0.22f;
        [SerializeField] private float popInOvershoot = 1.12f;
        [SerializeField] private Image backdropImage;

        private TutorialData currentTutorial;
        private ControlScheme currentScheme = ControlScheme.Keyboard;
        private Coroutine animationRoutine;
        private Coroutine transitionRoutine;
        private bool isClosing;
        private float displayTime;
        private float targetBackdropAlpha = 0.7f;
        private const float InputIgnoreGraceSeconds = 0.25f;

        /// <summary>Menunjukkan apakah pop-up tutorial sedang aktif terbuka dan belum ditutup.</summary>
        public bool IsPopupActive => popupContainer != null && popupContainer.activeSelf && !isClosing;

        /// <summary>Tombol konfirmasi/continue tutorial.</summary>
        public Button ConfirmButton => confirmButton;

        /// <summary>
        /// Memberikan fokus navigasi keyboard/gamepad pada tombol continue pop-up tutorial.
        /// </summary>
        public void FocusDefaultSelectable()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (confirmButton != null && confirmButton.isActiveAndEnabled && confirmButton.interactable && UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
            }
        }

        private void Awake()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(CloseTutorial);

                if (confirmButton.GetComponent<MenuButtonJuice>() == null)
                {
                    confirmButton.gameObject.AddComponent<MenuButtonJuice>();
                }
            }

            if (backdropImage == null && popupContainer != null)
            {
                backdropImage = popupContainer.GetComponent<Image>();
            }

            if (backdropImage != null)
            {
                targetBackdropAlpha = backdropImage.color.a;
            }

            if (popupContainer != null)
            {
                popupContainer.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (onTutorialRequestedChannel != null)
            {
                onTutorialRequestedChannel.OnEventRaised += HandleTutorialRequested;
            }

            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }

            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }
        }

        private void OnDisable()
        {
            if (onTutorialRequestedChannel != null)
            {
                onTutorialRequestedChannel.OnEventRaised -= HandleTutorialRequested;
            }

            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }

            StopAnimation();

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }

            Transform target = GetTargetTransform();
            if (target != null)
            {
                target.localScale = Vector3.one;
            }

            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, targetBackdropAlpha);
            }

            if (isClosing)
            {
                FinishCloseTutorial();
            }
        }

        private void OnDestroy()
        {
            if (confirmButton != null) confirmButton.onClick.RemoveListener(CloseTutorial);
        }

        private void Update()
        {
            CheckKeyboardDismiss();
        }

        private void HandleTutorialRequested(TutorialData data)
        {
            if (data == null)
            {
                return;
            }

            currentTutorial = data;
            displayTime = Time.unscaledTime;
            isClosing = false;

            UpdateUIContent();

            if (confirmButton != null)
            {
                confirmButton.interactable = true;
            }

            if (popupContainer != null)
            {
                popupContainer.SetActive(true);
            }

            if (!MobileNavigationUtility.IsMobile && confirmButton != null && confirmButton.gameObject.activeInHierarchy && UnityEngine.EventSystems.EventSystem.current != null)
            {
                if (WebPCNavigationFocusDetector.Instance == null || WebPCNavigationFocusDetector.Instance.CurrentInputMode == NavigationInputMode.Keyboard)
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
                }
            }

            StartAnimation();
            StartPopInTransition();
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            currentScheme = scheme;
            if (popupContainer != null && popupContainer.activeSelf)
            {
                UpdateUIContent();
            }
        }

        private void UpdateUIContent()
        {
            if (currentTutorial == null)
            {
                return;
            }

            if (descriptionText != null)
            {
                descriptionText.text = currentTutorial.GetDescription(currentScheme);
            }
        }

        private void StartAnimation()
        {
            StopAnimation();

            if (currentTutorial != null && currentTutorial.AnimationFrames != null && currentTutorial.AnimationFrames.Length > 0)
            {
                if (animationDisplay != null)
                {
                    animationDisplay.gameObject.SetActive(true);
                    animationDisplay.sprite = currentTutorial.AnimationFrames[0];
                }

                animationRoutine = StartCoroutine(PlaySpriteSequenceRoutine());
            }
            else
            {
                if (animationDisplay != null)
                {
                    animationDisplay.gameObject.SetActive(false);
                    animationDisplay.sprite = null;
                }
            }
        }

        private void StopAnimation()
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }
        }

        private IEnumerator PlaySpriteSequenceRoutine()
        {
            Sprite[] frames = currentTutorial.AnimationFrames;
            float frameInterval = currentTutorial.FramesPerSecond > 0f ? 1f / currentTutorial.FramesPerSecond : 0.125f;
            int currentFrameIndex = 0;

            while (true)
            {
                if (animationDisplay != null && frames.Length > 0)
                {
                    animationDisplay.sprite = frames[currentFrameIndex];
                }

                currentFrameIndex = (currentFrameIndex + 1) % frames.Length;
                float elapsed = 0f;
                while (elapsed < frameInterval)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }

        private void StartPopInTransition()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            Transform target = GetTargetTransform();
            if (target != null)
            {
                target.localScale = Vector3.zero;
            }

            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, 0f);
            }

            if (isActiveAndEnabled)
            {
                transitionRoutine = StartCoroutine(PopInRoutine());
            }
            else
            {
                if (target != null)
                {
                    target.localScale = Vector3.one;
                }

                if (backdropImage != null)
                {
                    Color c = backdropImage.color;
                    backdropImage.color = new Color(c.r, c.g, c.b, targetBackdropAlpha);
                }
            }
        }

        private IEnumerator PopInRoutine()
        {
            Transform target = GetTargetTransform();
            if (target == null)
            {
                yield break;
            }

            target.localScale = Vector3.zero;
            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, 0f);
            }
            yield return null;

            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, popInDuration);
            Vector3 normalScale = Vector3.one;
            Vector3 overshootScale = normalScale * popInOvershoot;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (backdropImage != null)
                {
                    float alpha = Mathf.Lerp(0f, targetBackdropAlpha, t);
                    Color c = backdropImage.color;
                    backdropImage.color = new Color(c.r, c.g, c.b, alpha);
                }

                if (t < 0.65f)
                {
                    float factor = t / 0.65f;
                    target.localScale = Vector3.LerpUnclamped(Vector3.zero, overshootScale, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.65f) / 0.35f;
                    target.localScale = Vector3.LerpUnclamped(overshootScale, normalScale, Mathf.SmoothStep(0f, 1f, factor));
                }

                yield return null;
            }

            target.localScale = normalScale;
            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, targetBackdropAlpha);
            }

            transitionRoutine = null;
        }

        private void CheckKeyboardDismiss()
        {
            if (isClosing || MobileNavigationUtility.IsMobile || popupContainer == null || !popupContainer.activeSelf)
            {
                return;
            }

            // Abaikan input sesaat setelah pop-up muncul (A-34)
            if (Time.unscaledTime - displayTime < InputIgnoreGraceSeconds)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseTutorial();
            }
        }

        public void CloseTutorial()
        {
            if (isClosing)
            {
                return;
            }

            if (!isActiveAndEnabled || popupContainer == null || !popupContainer.activeSelf)
            {
                FinishCloseTutorial();
                return;
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            transitionRoutine = StartCoroutine(PopOutRoutine());
        }

        private IEnumerator PopOutRoutine()
        {
            isClosing = true;

            if (confirmButton != null)
            {
                confirmButton.interactable = false;
            }

            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }

            Transform target = GetTargetTransform();
            if (target == null)
            {
                FinishCloseTutorial();
                yield break;
            }

            Vector3 startScale = target.localScale;
            float startAlpha = backdropImage != null ? backdropImage.color.a : targetBackdropAlpha;
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, popOutDuration);
            Vector3 anticipationScale = startScale * 1.06f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (backdropImage != null)
                {
                    float alpha = Mathf.Lerp(startAlpha, 0f, t);
                    Color c = backdropImage.color;
                    backdropImage.color = new Color(c.r, c.g, c.b, alpha);
                }

                if (t < 0.25f)
                {
                    float factor = t / 0.25f;
                    target.localScale = Vector3.LerpUnclamped(startScale, anticipationScale, Mathf.SmoothStep(0f, 1f, factor));
                }
                else
                {
                    float factor = (t - 0.25f) / 0.75f;
                    float ease = factor * factor;
                    target.localScale = Vector3.LerpUnclamped(anticipationScale, Vector3.zero, ease);
                }

                yield return null;
            }

            target.localScale = Vector3.zero;
            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, 0f);
            }

            transitionRoutine = null;
            FinishCloseTutorial();
        }

        private void FinishCloseTutorial()
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }

            Transform target = GetTargetTransform();
            if (target != null)
            {
                target.localScale = Vector3.one;
            }

            if (backdropImage != null)
            {
                Color c = backdropImage.color;
                backdropImage.color = new Color(c.r, c.g, c.b, targetBackdropAlpha);
            }

            if (confirmButton != null)
            {
                confirmButton.interactable = true;
            }

            if (popupContainer != null)
            {
                popupContainer.SetActive(false);
            }

            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }

            StopAnimation();
            if (animationDisplay != null)
            {
                animationDisplay.sprite = null;
            }

            isClosing = false;

            TutorialData closedData = currentTutorial;
            currentTutorial = null;

            if (onTutorialClosedChannel != null && closedData != null)
            {
                onTutorialClosedChannel.RaiseEvent(closedData);
            }
        }

        private Transform GetTargetTransform()
        {
            if (dialogPanel != null)
            {
                return dialogPanel;
            }

            if (popupContainer != null)
            {
                Transform found = popupContainer.transform.Find("DialogPanel");
                if (found != null)
                {
                    dialogPanel = found as RectTransform;
                    return dialogPanel;
                }

                if (popupContainer.transform.childCount > 0)
                {
                    dialogPanel = popupContainer.transform.GetChild(0) as RectTransform;
                    return dialogPanel;
                }

                return popupContainer.transform;
            }

            return null;
        }
    }
}
