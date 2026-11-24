using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mode perangkat input navigasi yang sedang aktif.
    /// </summary>
    public enum NavigationInputMode
    {
        Mouse,
        Keyboard
    }

    /// <summary>
    /// Singleton pengatur fokus navigasi UI khusus untuk Web browser PC:
    /// - Saat ada aktivitas mouse (gerakan atau klik), langsung menghapus fokus dari tombol UI di semua scene & screen.
    /// - Saat ada input navigasi keyboard (panah, WASD, tab, enter, space), langsung mengembalikan fokus ke tombol UI aktif.
    /// - Bekerja otomatis lintas scene (DontDestroyOnLoad) tanpa perlu konfigurasi manual di setiap scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class WebPCNavigationFocusDetector : MonoBehaviour
    {
        public static WebPCNavigationFocusDetector Instance { get; private set; }

        [Header("Platform & Editor Settings")]
        [Tooltip("Aktifkan detector saat pengujian di Unity Editor.")]
        [SerializeField] private bool enableInEditor = true;

        [Header("Mouse Motion Tuning")]
        [Tooltip("Ambang batas kuadrat pergerakan mouse dalam pixel untuk mendeteksi mouse motion.")]
        [SerializeField] private float mouseMoveThresholdSq = 1.0f;

        private NavigationInputMode currentInputMode = NavigationInputMode.Mouse;
        private bool mouseActivityThisFrame;
        private static readonly Selectable[] SelectablesBuffer = new Selectable[128];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        /// <summary>Mode input yang sedang aktif (Mouse / Keyboard).</summary>
        public NavigationInputMode CurrentInputMode => currentInputMode;

        /// <summary>Apakah detector aktif pada platform dan lingkungan saat ini.</summary>
        public bool IsActivePlatform =>
            (Application.platform == RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform && !MobileNavigationUtility.IsMobile)
            || (Application.isEditor && enableInEditor);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer && !Application.isEditor)
            {
                return;
            }

            if (Instance == null)
            {
                var existing = Object.FindAnyObjectByType<WebPCNavigationFocusDetector>();
                if (existing != null)
                {
                    Instance = existing;
                }
                else
                {
                    var go = new GameObject("[WebPCNavigationFocusDetector]");
                    Instance = go.AddComponent<WebPCNavigationFocusDetector>();
                    DontDestroyOnLoad(go);
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            Instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsActivePlatform) return;

            mouseActivityThisFrame = DetectMouseActivity();
            bool keyboardNavPressed = DetectKeyboardNavActivity();

            if (mouseActivityThisFrame)
            {
                currentInputMode = NavigationInputMode.Mouse;
                ClearSelectionFocus();
            }
            else if (keyboardNavPressed)
            {
                currentInputMode = NavigationInputMode.Keyboard;

                // Jangan kembalikan fokus jika sedang di in-game gameplay (agar WASD dan tombol panah roket tidak bertabrakan dengan tombol HUD)
                if (IsInGameplayHud())
                {
                    ClearSelectionFocus();
                    return;
                }

                var es = EventSystem.current;
                if (es != null && es.currentSelectedGameObject == null)
                {
                    RestoreNavigationFocus();
                }
            }
        }

        private void LateUpdate()
        {
            if (!IsActivePlatform) return;

            // Jika dalam mode mouse atau sedang di gameplay HUD aktif, pastikan fokus tombol tidak tertinggal sticky
            if (currentInputMode == NavigationInputMode.Mouse || mouseActivityThisFrame || IsInGameplayHud())
            {
                ClearSelectionFocus();
            }
        }

        /// <summary>
        /// Mendeteksi apakah ada gerakan atau klik mouse pada frame ini.
        /// </summary>
        public bool DetectMouseActivity()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude >= mouseMoveThresholdSq)
                {
                    return true;
                }

                if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                    mouse.middleButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Mendeteksi apakah ada tombol navigasi keyboard yang ditekan pada frame ini.
        /// </summary>
        public bool DetectKeyboardNavActivity()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame ||
                    kb.downArrowKey.wasPressedThisFrame ||
                    kb.leftArrowKey.wasPressedThisFrame ||
                    kb.rightArrowKey.wasPressedThisFrame ||
                    kb.wKey.wasPressedThisFrame ||
                    kb.sKey.wasPressedThisFrame ||
                    kb.aKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame ||
                    kb.tabKey.wasPressedThisFrame ||
                    kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame ||
                    kb.spaceKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Menghilangkan fokus dari tombol UI saat ini.
        /// </summary>
        public void ClearSelectionFocus(EventSystem customEventSystem = null)
        {
            var es = customEventSystem != null ? customEventSystem : EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null)
            {
                es.SetSelectedGameObject(null);
            }
        }

        /// <summary>
        /// Mengembalikan fokus ke tombol default pada screen/scene yang sedang aktif.
        /// </summary>
        public void RestoreNavigationFocus(EventSystem customEventSystem = null, System.Collections.Generic.IReadOnlyList<Selectable> targetSelectables = null)
        {
            var es = customEventSystem != null ? customEventSystem : EventSystem.current;
            if (es == null) return;

            // Jika sedang di gameplay HUD murni tanpa pause menu, jangan fokuskan tombol apapun
            if (IsInGameplayHud())
            {
                ClearSelectionFocus(es);
                return;
            }

            // 1. Prioritaskan ScreenRouter aktif jika tersedia (hanya saat runtime normal tanpa custom EventSystem)
            if (ScreenRouter.Instance != null && customEventSystem == null)
            {
                ScreenRouter.Instance.FocusActiveScreenDefault();
                if (es.currentSelectedGameObject != null) return;
            }

            // 2. Fallback: cari elemen Selectable aktif pertama di hierarchy scene yang mengizinkan navigasi (bukan None)
            if (targetSelectables != null)
            {
                for (int i = 0; i < targetSelectables.Count; i++)
                {
                    var s = targetSelectables[i];
                    if (s != null && s.isActiveAndEnabled && s.IsInteractable() && s.gameObject.activeInHierarchy && s.navigation.mode != Navigation.Mode.None)
                    {
                        es.SetSelectedGameObject(s.gameObject);
                        break;
                    }
                }
                return;
            }

            int selectableCount = Selectable.AllSelectablesNoAlloc(SelectablesBuffer);
            for (int i = 0; i < selectableCount; i++)
            {
                var s = SelectablesBuffer[i];
                if (s != null && s.isActiveAndEnabled && s.IsInteractable() && s.gameObject.activeInHierarchy && s.navigation.mode != Navigation.Mode.None)
                {
                    es.SetSelectedGameObject(s.gameObject);
                    break;
                }
            }
        }

        /// <summary>
        /// Mengecek apakah sedang berada di gameplay HUD tanpa pause menu aktif.
        /// </summary>
        public bool IsInGameplayHud()
        {
            return ScreenRouter.Instance != null && ScreenRouter.Instance.IsGameplayHudActive;
        }

        /// <summary>
        /// Mengatur mode pengujian di Editor secara dinamis.
        /// </summary>
        public void SetEnableInEditor(bool enable)
        {
            enableInEditor = enable;
        }

        /// <summary>
        /// Mengatur mode input secara manual (berguna untuk testing).
        /// </summary>
        public void SetInputMode(NavigationInputMode mode)
        {
            currentInputMode = mode;
        }

        /// <summary>
        /// Inisialisasi eksplisit untuk unit testing di EditMode.
        /// </summary>
        public void InitializeForTest()
        {
            Instance = this;
        }
    }
}
