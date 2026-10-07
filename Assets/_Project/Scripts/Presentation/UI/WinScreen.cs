using System.Collections;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar kemenangan (Level Complete) dengan tombol Next Level, Retry, dan Level Select / Main Menu.
    /// </summary>
    public class WinScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk meminta level berikutnya.</summary>
        [SerializeField] private VoidEventChannel onNextLevelRequestedChannel;

        /// <summary>Event channel untuk meminta retry/restart level.</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        /// <summary>Event channel untuk meminta kembali ke menu utama.</summary>
        [SerializeField] private VoidEventChannel onMainMenuRequestedChannel;

        /// <summary>Event channel untuk mendengarkan saat level berhasil diselesaikan.</summary>
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        [Header("Timing")]

        /// <summary>Jeda waktu sebelum layar kemenangan muncul (detik).</summary>
        [SerializeField] private float winScreenDelaySeconds = 0.8f;

        [Header("UI Buttons")]

        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        private Coroutine showDelayCoroutine;

        private void Awake()
        {
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(HandleNextLevelClicked);
            if (retryButton != null) retryButton.onClick.AddListener(HandleRetryClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
        }

        private void OnEnable()
        {
            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised += HandleLevelCompleted;
            }
        }

        private void OnDisable()
        {
            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised -= HandleLevelCompleted;
            }

            if (showDelayCoroutine != null)
            {
                StopCoroutine(showDelayCoroutine);
                showDelayCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(HandleNextLevelClicked);
            if (retryButton != null) retryButton.onClick.RemoveListener(HandleRetryClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
        }

        private void HandleLevelCompleted()
        {
            if (showDelayCoroutine != null)
            {
                StopCoroutine(showDelayCoroutine);
            }
            showDelayCoroutine = StartCoroutine(ShowWithDelayRoutine());
        }

        private IEnumerator ShowWithDelayRoutine()
        {
            yield return new WaitForSeconds(winScreenDelaySeconds);
            gameObject.SetActive(true);
            showDelayCoroutine = null;
        }

        private void HandleNextLevelClicked()
        {
            gameObject.SetActive(false);

            if (onNextLevelRequestedChannel != null)
            {
                onNextLevelRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
            }
        }

        private void HandleRetryClicked()
        {
            gameObject.SetActive(false);

            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowHUD();
            }
        }

        private void HandleMainMenuClicked()
        {
            gameObject.SetActive(false);

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.RaiseEvent();
            }

            if (screenRouter != null)
            {
                screenRouter.ShowMainMenu();
            }
        }
    }
}
