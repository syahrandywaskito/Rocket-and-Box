using System.Runtime.InteropServices;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Memantau visibilitas tab browser pada WebGL dan memicu pause otomatis jika pemain meninggalkan tab saat bermain (PRD 9.8, A-49, ARCHITECTURE 7.4).
    /// Tanpa resume otomatis (pemain harus menekan Resume secara manual saat kembali).
    /// </summary>
    public class TabVisibilityWatcher : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk mendengarkan perubahan status permainan saat ini.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel untuk meminta jeda permainan (Pause).</summary>
        [SerializeField] private VoidEventChannel onPauseRequestedChannel;

        private GameState currentGameState = GameState.Spawning;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebGL_RegisterVisibilityListener(string gameObjectName, string methodName);

        [DllImport("__Internal")]
        private static extern void WebGL_UnregisterVisibilityListener();
#endif

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                WebGL_RegisterVisibilityListener(gameObject.name, nameof(OnTabVisibilityChanged));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[TabVisibilityWatcher] Gagal mendaftarkan listener visibilitychange: {ex.Message}");
            }
#endif
        }

        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }
        }

        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }
        }

        private void OnDestroy()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                WebGL_UnregisterVisibilityListener();
            }
            catch (System.Exception)
            {
            }
#endif
        }

        private void HandleGameStateChanged(GameState newState)
        {
            currentGameState = newState;
        }

        /// <summary>
        /// Dipanggil dari plugin JavaScript PlatformSignals.jslib saat terjadi event visibilitychange di browser.
        /// </summary>
        /// <param name="isHidden">1 jika tab tersembunyi / diminimize, 0 jika tab aktif kembali.</param>
        public void OnTabVisibilityChanged(int isHidden)
        {
            if (isHidden == 1)
            {
                RequestPauseIfPlaying();
            }
            // Sesuai PRD 9.8 & A-49: Tidak ada resume otomatis saat isHidden == 0
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                RequestPauseIfPlaying();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                RequestPauseIfPlaying();
            }
        }

        private void RequestPauseIfPlaying()
        {
            // Auto-pause hanya jika permainan sedang berjalan (Spawning atau Playing)
            if (currentGameState == GameState.Spawning || currentGameState == GameState.Playing)
            {
                if (onPauseRequestedChannel != null)
                {
                    onPauseRequestedChannel.RaiseEvent();
                }
            }
        }
    }
}
