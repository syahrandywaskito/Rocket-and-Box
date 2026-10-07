using System.Runtime.InteropServices;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Membaca sinyal kapabilitas platform dari Unity Engine dan browser WebGL (lewat PlatformSignals.jslib).
    /// </summary>
    public static class PlatformSignalReader
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int WebGL_HasCoarsePointer();

        [DllImport("__Internal")]
        private static extern int WebGL_GetMaxTouchPoints();

        [DllImport("__Internal")]
        private static extern int WebGL_IsMobileUserAgent();
#endif

        /// <summary>
        /// Mengumpulkan seluruh sinyal perangkat dan lingkungan runtime saat ini.
        /// </summary>
        /// <returns>PlatformSignalData berisi sinyal platform, pointer, touch count, dan user agent.</returns>
        public static PlatformSignalData ReadSignals()
        {
            bool isMobilePlatform = Application.isMobilePlatform;
            bool isCoarsePointer = false;
            int touchPointCount = 0;
            bool isMobileUserAgent = false;

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                isCoarsePointer = WebGL_HasCoarsePointer() == 1;
                touchPointCount = WebGL_GetMaxTouchPoints();
                isMobileUserAgent = WebGL_IsMobileUserAgent() == 1;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[PlatformSignalReader] Gagal membaca sinyal WebGL browser: {exception.Message}");
            }
#else
            // Di Unity Editor atau standalone platform non-WebGL:
            // Sinyal sekunder disimulasikan dari flag mobile bawaan Unity
            isCoarsePointer = isMobilePlatform;
            touchPointCount = isMobilePlatform ? 5 : 0;
            isMobileUserAgent = isMobilePlatform;
#endif

            return new PlatformSignalData(isMobilePlatform, isCoarsePointer, touchPointCount, isMobileUserAgent);
        }
    }
}
