using System.Collections;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Menutup layar saat transisi level dimulai, menyiarkan sinyal penutupan penuh, dan membuka layar kembali setelah level selesai dimuat.
    /// </summary>
    public class LevelTransitionScreen : MonoBehaviour
    {
        [Header("References")]

        /// <summary>CanvasGroup yang mengatur tingkat transparansi dan pemblokiran raycast layar transisi.</summary>
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal dimulainya penutupan transisi level.</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionStartedChannel;

        /// <summary>Event channel penyiar sinyal bahwa layar telah tertutup penuh (curtain tertutup).</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionCoveredChannel;

        /// <summary>Event channel penerima sinyal bahwa level baru telah dimuat dan siap ditampilkan.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        [Header("Animation Settings")]

        /// <summary>Durasi animasi fade in menutup dan fade out membuka dalam detik.</summary>
        [SerializeField] private float fadeDuration = 0.35f;

        /// <summary>Coroutine transisi yang sedang berjalan.</summary>
        private Coroutine activeTransitionCoroutine;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        private void OnEnable()
        {
            if (onLevelTransitionStartedChannel != null)
            {
                onLevelTransitionStartedChannel.OnEventRaised += HandleTransitionStarted;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }
        }

        private void OnDisable()
        {
            if (onLevelTransitionStartedChannel != null)
            {
                onLevelTransitionStartedChannel.OnEventRaised -= HandleTransitionStarted;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }

            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
                activeTransitionCoroutine = null;
            }
        }

        /// <summary>
        /// Menangani sinyal awal transisi dengan menggelapkan layar hingga tertutup penuh.
        /// </summary>
        private void HandleTransitionStarted()
        {
            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
            }

            activeTransitionCoroutine = StartCoroutine(FadeToCoverRoutine());
        }

        /// <summary>
        /// Menangani sinyal pemuatan level selesai dengan membuka kembali tirai penutup layar.
        /// </summary>
        /// <param name="levelData">Data level baru yang dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            if (activeTransitionCoroutine != null)
            {
                StopCoroutine(activeTransitionCoroutine);
            }

            activeTransitionCoroutine = StartCoroutine(FadeToRevealRoutine());
        }

        /// <summary>
        /// Menjalankan animasi fade menutup layar (alpha 0 -> 1) lalu menyiarkan event OnLevelTransitionCovered.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator FadeToCoverRoutine()
        {
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                yield return FadeRoutine(canvasGroup.alpha, 1f, fadeDuration);
                canvasGroup.alpha = 1f;
            }

            if (onLevelTransitionCoveredChannel != null)
            {
                onLevelTransitionCoveredChannel.RaiseEvent();
            }

            activeTransitionCoroutine = null;
        }

        /// <summary>
        /// Menjalankan animasi fade membuka layar (alpha 1 -> 0) setelah level berhasil disiapkan.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator FadeToRevealRoutine()
        {
            if (canvasGroup != null)
            {
                yield return FadeRoutine(canvasGroup.alpha, 0f, fadeDuration);
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }

            activeTransitionCoroutine = null;
        }

        /// <summary>
        /// Menginterpolasi alpha CanvasGroup secara linier dari nilai awal ke target.
        /// </summary>
        /// <param name="startAlpha">Alpha awal.</param>
        /// <param name="targetAlpha">Alpha tujuan.</param>
        /// <param name="duration">Durasi interpolasi.</param>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator FadeRoutine(float startAlpha, float targetAlpha, float duration)
        {
            if (duration <= 0f)
            {
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = targetAlpha;
                }
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                }
                yield return null;
            }
        }
    }
}
