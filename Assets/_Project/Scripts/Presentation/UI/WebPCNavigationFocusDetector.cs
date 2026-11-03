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

        /// <summary>Mode input yang sedang aktif (Mouse / Keyboard).</summary>
        public NavigationInputMode CurrentInputMode => currentInputMode;

        /// <summary>Apakah detector aktif pada platform dan lingkungan saat ini.</summary>
        public bool IsActivePlatform =>
            (Application.platform == RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform && !MobileNavigationUtility.IsMobile)
            || (Application.isEditor && enableInEditor);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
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

            // Jika dalam mode mouse atau mouse berinteraksi pada frame ini, pastikan fokus tombol tidak tertinggal sticky
            if (currentInputMode == NavigationInputMode.Mouse || mouseActivityThisFrame)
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
        public void RestoreNavigationFocus(EventSystem customEventSystem = null)
        {
            var es = customEventSystem != null ? customEventSystem : EventSystem.current;
            if (es == null) return;

            // 1. Prioritaskan ScreenRouter aktif jika tersedia
            if (ScreenRouter.Instance != null)
            {
                ScreenRouter.Instance.FocusActiveScreenDefault();
                if (es.currentSelectedGameObject != null) return;
            }

            // 2. Fallback: cari elemen Selectable aktif pertama di hierarchy scene
            var allSelectables = Selectable.allSelectablesArray;
            for (int i = 0; i < allSelectables.Length; i++)
            {
                var s = allSelectables[i];
                if (s != null && s.isActiveAndEnabled && s.IsInteractable() && s.gameObject.activeInHierarchy)
                {
                    es.SetSelectedGameObject(s.gameObject);
                    break;
                }
            }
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
