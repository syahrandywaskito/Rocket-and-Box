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
    /// </summary>
    public class TutorialPopupScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        [SerializeField] private TutorialDataEventChannel onTutorialRequestedChannel;
        [SerializeField] private TutorialDataEventChannel onTutorialClosedChannel;
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("UI Elements")]

        [SerializeField] private GameObject popupContainer;
        [SerializeField] private Image animationDisplay;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button confirmButton;

        private TutorialData currentTutorial;
        private ControlScheme currentScheme = ControlScheme.Keyboard;
        private Coroutine animationRoutine;
        private float displayTime;
        private const float InputIgnoreGraceSeconds = 0.25f;

        private void Awake()
        {
            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(CloseTutorial);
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

            UpdateUIContent();

            if (popupContainer != null)
            {
                popupContainer.SetActive(true);
            }

            if (!MobileNavigationUtility.IsMobile && confirmButton != null && confirmButton.gameObject.activeInHierarchy && UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
            }

            StartAnimation();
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
                animationRoutine = StartCoroutine(PlaySpriteSequenceRoutine());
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

        private void CheckKeyboardDismiss()
        {
            if (MobileNavigationUtility.IsMobile || popupContainer == null || !popupContainer.activeSelf)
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
            if (popupContainer != null)
            {
                popupContainer.SetActive(false);
            }

            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }

            StopAnimation();

            TutorialData closedData = currentTutorial;
            currentTutorial = null;

            if (onTutorialClosedChannel != null && closedData != null)
            {
                onTutorialClosedChannel.RaiseEvent(closedData);
            }
        }
    }
}
