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
        [SerializeField] private float popInDuration = 0.28f;
        [SerializeField] private float popOutDuration = 0.18f;

        private TutorialData currentTutorial;
        private ControlScheme currentScheme = ControlScheme.Keyboard;
        private Coroutine animationRoutine;
        private Coroutine transitionRoutine;
        private bool isClosing;
        private float displayTime;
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
                yield return new WaitForSecondsRealtime(frameInterval);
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
            yield return null;

            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, popInDuration);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float tMinusOne = t - 1f;
                float scale = 1f + c3 * tMinusOne * tMinusOne * tMinusOne + c1 * tMinusOne * tMinusOne;
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            target.localScale = Vector3.one;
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

            Vector3 initialScale = target.localScale;
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, popOutDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t;
                target.localScale = Vector3.LerpUnclamped(initialScale, Vector3.zero, ease);
                yield return null;
            }

            target.localScale = Vector3.zero;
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
