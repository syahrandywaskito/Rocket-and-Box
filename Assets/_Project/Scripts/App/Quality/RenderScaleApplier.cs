using System.Runtime.InteropServices;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Menerapkan batas devicePixelRatio dari pengaturan kualitas grafis (PRD 9.5, ARCHITECTURE 9.5, A-36).
    /// Berkomunikasi dengan template WebGL/browser lewat plugin jslib PlatformSignals.
    /// </summary>
    public class RenderScaleApplier : MonoBehaviour
    {
        [Header("Dependencies")]

        [Tooltip("Layanan penyimpanan untuk membaca preferensi kualitas yang dipilih.")]
        [SerializeField] private SaveService saveService;

        [Header("Event Channels")]

        [Tooltip("Event channel untuk mendengarkan perubahan preferensi pengaturan dari SettingsScreen.")]
        [SerializeField] private VoidEventChannel onSettingsChangedChannel;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebGL_SetDevicePixelRatioLimit(float limit);
#endif

        private void Awake()
        {
            ApplyCurrentQuality();
        }

        private void OnEnable()
        {
            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised += HandleSettingsChanged;
            }
        }

        private void OnDisable()
        {
            if (onSettingsChangedChannel != null)
            {
                onSettingsChangedChannel.OnEventRaised -= HandleSettingsChanged;
            }
        }

        private void HandleSettingsChanged()
        {
            ApplyCurrentQuality();
        }

        /// <summary>
        /// Membaca kualitas aktif dari SaveService lalu menerapkan batas device pixel ratio ke sistem.
        /// </summary>
        public void ApplyCurrentQuality()
        {
            GraphicsQuality quality = saveService != null 
                ? saveService.GetGraphicsQuality() 
                : GraphicsQuality.High;

            float ratioLimit = RenderScaleResolver.ResolvePixelRatioLimit(quality);
            ApplyPixelRatioLimit(ratioLimit);
        }

        /// <summary>
        /// Mengirimkan instruksi pembatasan rasio piksel ke browser WebGL atau runtime engine.
        /// </summary>
        /// <param name="limit">Batas rasio piksel.</param>
        private void ApplyPixelRatioLimit(float limit)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGL_SetDevicePixelRatioLimit(limit);
#else
            QualitySettings.resolutionScalingFixedDPIFactor = Mathf.Clamp(limit / RenderScaleResolver.HighRatioLimit, 0.5f, 1.0f);
#endif
        }
    }
}
