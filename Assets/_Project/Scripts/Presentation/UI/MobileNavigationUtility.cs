using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ProjectRocket.Data;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Utilitas manajemen navigasi UI khusus untuk platform mobile/touch:
    /// - Mendeteksi apakah perangkat/runtime merupakan mobile (Android, iOS, atau browser WebGL mobile).
    /// - Menonaktifkan navigasi keyboard (EventSystem navigation events & Selectable navigation mode None).
    /// - Mencegah sticky focus / selected state visual pada tombol saat disentuh.
    /// </summary>
    public static class MobileNavigationUtility
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int WebGL_IsMobileUserAgent();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int WebGL_GetMaxTouchPoints();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int WebGL_HasCoarsePointer();
#endif

        private static bool? forcedMobileOverride = null;
        private static bool? cachedWebGLMobile = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            forcedMobileOverride = null;
            cachedWebGLMobile = null;
        }

        /// <summary>
        /// Mengatur paksa mode mobile (misal saat event ControlScheme berubah).
        /// </summary>
        public static void SetForcedMobile(bool? forced)
        {
            forcedMobileOverride = forced;
            if (IsMobile)
            {
                ApplyMobileNavigation();
            }
        }

        /// <summary>
        /// Mengembalikan true jika platform saat ini adalah mobile/touch.
        /// </summary>
        public static bool IsMobile
        {
            get
            {
                if (forcedMobileOverride.HasValue)
                {
                    return forcedMobileOverride.Value;
                }

                if (Application.isMobilePlatform)
                {
                    return true;
                }

#if UNITY_WEBGL && !UNITY_EDITOR
                if (cachedWebGLMobile.HasValue)
                {
                    return cachedWebGLMobile.Value;
                }

                try
                {
                    bool result = WebGL_IsMobileUserAgent() == 1
                        || (WebGL_HasCoarsePointer() == 1 && WebGL_GetMaxTouchPoints() > 0);
                    cachedWebGLMobile = result;
                    return result;
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[MobileNavigationUtility] Gagal membaca sinyal WebGL: {ex.Message}");
                }
#endif
                return false;
            }
        }

        /// <summary>
        /// Mematikan sistem navigasi keyboard untuk seluruh tombol/UI selectable di scene.
        /// </summary>
        public static void ApplyMobileNavigation()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = false;
                EventSystem.current.SetSelectedGameObject(null);
            }

            Selectable[] selectables = Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include);
            Navigation noneNav = new Navigation { mode = Navigation.Mode.None };
            for (int i = 0; i < selectables.Length; i++)
            {
                if (selectables[i] != null)
                {
                    selectables[i].navigation = noneNav;
                }
            }
        }
    }
}
