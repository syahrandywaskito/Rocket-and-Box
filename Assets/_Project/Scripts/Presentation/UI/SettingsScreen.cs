using System;
using System.Collections;
using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Layar pengaturan audio (slider volume Musik dan SFX) dan petunjuk rebinding tombol keyboard (PRD 9.5, ARCHITECTURE 0.15).
    /// Mendukung animasi popout (scale & alpha fade) saat dibuka dan ditutup.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan bahwa preferensi pengaturan telah berubah.</summary>
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

        /// <summary>Event channel untuk mendengarkan skema kontrol yang aktif.</summary>
        [SerializeField] private ControlSchemeEventChannel onControlSchemeChangedChannel;

        [Header("Audio UI Elements")]

        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;

        [Header("UI Panels & Buttons")]

        [SerializeField] private GameObject keyboardRebindingPanel;
        [SerializeField] private Button backButton;

        [Header("Popup Animation")]

        [Tooltip("Transform jendela popup yang mengalami animasi popout.")]
        [SerializeField] private RectTransform windowTransform;

        [Tooltip("Image latar belakang gelap (backdrop) untuk efek fade in/out.")]
        [SerializeField] private Image backdropImage;

        [SerializeField] private float openDuration = 0.26f;
        [SerializeField] private float closeDuration = 0.18f;
        [SerializeField] private float openOvershootScale = 1.08f;

        [Header("Router Reference")]

        [SerializeField] private ScreenRouter screenRouter;

        public const string MusicVolumeKey = "Settings_MusicVolume";
        public const string SfxVolumeKey = "Settings_SfxVolume";

        public static float MusicVolume { get; private set; } = 1.0f;
        public static float SfxVolume { get; private set; } = 1.0f;

        public static bool IsMusicEnabled => MusicVolume > 0.001f;
        public static bool IsSfxEnabled => SfxVolume > 0.001f;

        private Color targetBackdropColor;
        private Coroutine animationRoutine;
        private bool isClosing;

        private void Awake()
        {
            MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1.0f);
            SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1.0f);

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
                musicVolumeSlider.value = MusicVolume;
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.value = SfxVolume;
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(HandleBackClicked);
            }

            if (backdropImage == null)
            {
                backdropImage = GetComponent<Image>();
            }

            if (backdropImage != null)
            {
                targetBackdropColor = backdropImage.color;
            }

            if (windowTransform == null)
            {
                var win = transform.Find("Window");
                if (win != null) windowTransform = win.GetComponent<RectTransform>();
            }
        }

        private void OnEnable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised += HandleControlSchemeChanged;
            }

            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }

            SetupExplicitNavigation();
            isClosing = false;
            PlayOpenAnimation();
            StartCoroutine(FocusDefaultNextFrame());
        }

        /// <summary>
        /// Mengisolasi navigasi keyboard/gamepad di dalam popup Settings agar tidak bocor ke tombol di belakangnya. Nonaktif pada mobile.
        /// </summary>
        public void SetupExplicitNavigation()
        {
            if (MobileNavigationUtility.IsMobile)
            {
                Navigation noneNav = new Navigation { mode = Navigation.Mode.None };
                if (musicVolumeSlider != null) musicVolumeSlider.navigation = noneNav;
                if (sfxVolumeSlider != null) sfxVolumeSlider.navigation = noneNav;
                if (backButton != null) backButton.navigation = noneNav;
                return;
            }

            if (musicVolumeSlider != null && sfxVolumeSlider != null && backButton != null)
            {
                Navigation musicNav = new Navigation { mode = Navigation.Mode.Explicit };
                musicNav.selectOnDown = sfxVolumeSlider;
                musicNav.selectOnUp = backButton;
                musicVolumeSlider.navigation = musicNav;

                Navigation sfxNav = new Navigation { mode = Navigation.Mode.Explicit };
                sfxNav.selectOnUp = musicVolumeSlider;
                sfxNav.selectOnDown = backButton;
                sfxVolumeSlider.navigation = sfxNav;

                Navigation backNav = new Navigation { mode = Navigation.Mode.Explicit };
                backNav.selectOnUp = sfxVolumeSlider;
                backNav.selectOnDown = musicVolumeSlider;
                backButton.navigation = backNav;
            }
        }

        /// <summary>
        /// Memfokuskan elemen interaktif utama saat layar Settings aktif. Nonaktif pada mobile.
        /// </summary>
        public void FocusDefaultSelectable()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            GameObject target = musicVolumeSlider != null ? musicVolumeSlider.gameObject : (backButton != null ? backButton.gameObject : null);
            if (target != null && target.activeInHierarchy)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(target);
            }
        }

        private IEnumerator FocusDefaultNextFrame()
        {
            yield return null;
            FocusDefaultSelectable();
        }

        private void OnDisable()
        {
            if (onControlSchemeChangedChannel != null)
            {
                onControlSchemeChangedChannel.OnEventRaised -= HandleControlSchemeChanged;
            }

            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }
        }

        private void OnDestroy()
        {
            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBackClicked);
        }

        private void Update()
        {
            if (MobileNavigationUtility.IsMobile) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackClicked();
            }
        }

        public void PlayOpenAnimation()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(OpenAnimationRoutine());
        }

        public void CloseWithPopout(Action onClosed)
        {
            if (isClosing) return;
            isClosing = true;

            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(CloseAnimationRoutine(onClosed));
        }

        private IEnumerator OpenAnimationRoutine()
        {
            float elapsed = 0f;
            Vector3 normalScale = Vector3.one;
            Vector3 overshoot = Vector3.one * openOvershootScale;

            if (windowTransform != null)
            {
                windowTransform.localScale = Vector3.zero;
            }

            if (backdropImage != null)
            {
                Color c = targetBackdropColor;
                c.a = 0f;
                backdropImage.color = c;
            }

            while (elapsed < openDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / openDuration);

                // Backdrop fade in
                if (backdropImage != null)
                {
                    Color c = targetBackdropColor;
                    c.a = Mathf.Lerp(0f, targetBackdropColor.a, Mathf.SmoothStep(0f, 1f, t));
                    backdropImage.color = c;
                }

                // Window popout (0 -> overshoot -> 1)
                if (windowTransform != null)
                {
                    if (t < 0.65f)
                    {
                        float factor = t / 0.65f;
                        windowTransform.localScale = Vector3.Lerp(Vector3.zero, overshoot, Mathf.SmoothStep(0f, 1f, factor));
                    }
                    else
                    {
                        float factor = (t - 0.65f) / 0.35f;
                        windowTransform.localScale = Vector3.Lerp(overshoot, normalScale, Mathf.SmoothStep(0f, 1f, factor));
                    }
                }

                yield return null;
            }

            if (windowTransform != null) windowTransform.localScale = normalScale;
            if (backdropImage != null) backdropImage.color = targetBackdropColor;
            animationRoutine = null;
        }

        private IEnumerator CloseAnimationRoutine(Action onClosed)
        {
            float elapsed = 0f;
            Vector3 startScale = windowTransform != null ? windowTransform.localScale : Vector3.one;
            Color startColor = backdropImage != null ? backdropImage.color : targetBackdropColor;

            while (elapsed < closeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / closeDuration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (windowTransform != null)
                {
                    windowTransform.localScale = Vector3.Lerp(startScale, Vector3.zero, smoothT);
                }

                if (backdropImage != null)
                {
                    Color c = startColor;
                    c.a = Mathf.Lerp(startColor.a, 0f, smoothT);
                    backdropImage.color = c;
                }

                yield return null;
            }

            if (windowTransform != null) windowTransform.localScale = Vector3.zero;

            isClosing = false;
            animationRoutine = null;
            onClosed?.Invoke();
        }

        private void HandleMusicVolumeChanged(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            NotifySettingsChanged();
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
            NotifySettingsChanged();
        }

        private void OnDisable()
        {
            PlayerPrefs.Save();
        }

        private void HandleBackClicked()
        {
            if (isClosing) return;

            if (screenRouter != null)
            {
                screenRouter.ReturnFromSettings();
            }
            else
            {
                CloseWithPopout(() => gameObject.SetActive(false));
            }
        }

        private void HandleControlSchemeChanged(ControlScheme scheme)
        {
            // Panel rebinding keyboard hanya relevan saat bermain dengan keyboard (PRD 9.6)
            if (keyboardRebindingPanel != null)
            {
                keyboardRebindingPanel.SetActive(scheme == ControlScheme.Keyboard);
            }
        }

        private void NotifySettingsChanged()
        {
            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.RaiseEvent();
            }
        }
    }
}
