using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRocket.App
{
    /// <summary>
    /// Mengelola perpindahan scene (MainMenu dan Game) berdasarkan penerimaan event navigasi dan berkoordinasi dengan transisi layar antar scene.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [Header("Data References")]

        /// <summary>Wadah penyimpanan sesi aktif untuk mencatat level terpilih.</summary>
        [Tooltip("Wadah penyimpanan sesi aktif untuk mencatat level terpilih.")]
        [SerializeField] private GameSession gameSession;

        [Header("Incoming Event Channels")]

        /// <summary>Event channel penyiar pemilihan level dari menu.</summary>
        [Tooltip("Event channel penyiar pemilihan level dari menu.")]
        [SerializeField] private LevelDataEventChannel onLevelSelectedChannel;

        /// <summary>Event channel penyiar permintaan kembali ke menu utama dari dalam game.</summary>
        [Tooltip("Event channel penyiar permintaan kembali ke menu utama dari dalam game.")]
        [SerializeField] private VoidEventChannel onMainMenuRequestedChannel;

        /// <summary>Event channel penyiar permintaan kembali ke layar pemilihan level saat seluruh level selesai atau dari menu jeda.</summary>
        [Tooltip("Event channel penyiar permintaan kembali ke layar pemilihan level saat seluruh level selesai.")]
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        /// <summary>Event channel penerima sinyal bahwa tirai transisi scene telah menutup viewport sepenuhnya.</summary>
        [Tooltip("Event channel penerima sinyal bahwa tirai transisi scene telah menutup viewport sepenuhnya.")]
        [SerializeField] private VoidEventChannel onSceneTransitionCoveredChannel;

        [Header("Outgoing Event Channels")]

        /// <summary>Event channel penyiar dimulainya animasi sapuan transisi antar scene (kiri ke kanan).</summary>
        [Tooltip("Event channel penyiar dimulainya animasi sapuan transisi antar scene (kiri ke kanan).")]
        [SerializeField] private VoidEventChannel onSceneTransitionStartedChannel;

        [Header("Scene Configuration")]

        /// <summary>Nama scene gameplay.</summary>
        [SerializeField] private string gameSceneName = "Game";

        /// <summary>Nama scene menu utama.</summary>
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        /// <summary>Nama scene tujuan yang sedang menunggu tirai transisi menutup penuh.</summary>
        private string pendingSceneName;

        /// <summary>True jika perpindahan scene sedang berlangsung untuk mencegah pemanggilan ganda.</summary>
        private bool isTransitioningScene;

        /// <summary>
        /// Mendaftarkan listener ke event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            isTransitioningScene = false;
            pendingSceneName = null;

            if (onLevelSelectedChannel != null)
            {
                onLevelSelectedChannel.OnEventRaised += HandleLevelSelected;
            }

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.OnEventRaised += HandleMainMenuRequested;
            }

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.OnEventRaised += HandleLevelSelectRequested;
            }

            if (onSceneTransitionCoveredChannel != null)
            {
                onSceneTransitionCoveredChannel.OnEventRaised += HandleSceneTransitionCovered;
            }
        }

        /// <summary>
        /// Melepaskan listener dari event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onLevelSelectedChannel != null)
            {
                onLevelSelectedChannel.OnEventRaised -= HandleLevelSelected;
            }

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.OnEventRaised -= HandleMainMenuRequested;
            }

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.OnEventRaised -= HandleLevelSelectRequested;
            }

            if (onSceneTransitionCoveredChannel != null)
            {
                onSceneTransitionCoveredChannel.OnEventRaised -= HandleSceneTransitionCovered;
            }
        }

        /// <summary>
        /// Menangani event saat level dipilih di menu: menyimpan data level dan memulai transisi ke scene game.
        /// </summary>
        /// <param name="levelData">Level yang dipilih oleh pemain.</param>
        private void HandleLevelSelected(LevelData levelData)
        {
            if (isTransitioningScene)
            {
                return;
            }

            if (gameSession != null)
            {
                gameSession.SetSelectedLevel(levelData);
            }

            RequestSceneLoad(gameSceneName);
        }

        /// <summary>
        /// Menangani event saat tombol kembali ke menu utama ditekan.
        /// </summary>
        private void HandleMainMenuRequested()
        {
            if (isTransitioningScene)
            {
                return;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;

            RequestSceneLoad(mainMenuSceneName);
        }

        /// <summary>
        /// Menangani event saat kembali ke menu level select dari pause atau saat seluruh level ditamatkan.
        /// </summary>
        private void HandleLevelSelectRequested()
        {
            if (isTransitioningScene)
            {
                return;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (gameSession != null)
            {
                gameSession.OpenLevelSelectOnLoad = true;
            }

            RequestSceneLoad(mainMenuSceneName);
        }

        /// <summary>
        /// Memulai proses perpindahan scene melalui transisi layar jika tersedia, atau memuat async langsung sebagai fallback.
        /// </summary>
        /// <param name="targetSceneName">Nama scene tujuan.</param>
        private void RequestSceneLoad(string targetSceneName)
        {
            if (string.IsNullOrEmpty(targetSceneName))
            {
                return;
            }

            if (onSceneTransitionStartedChannel != null && onSceneTransitionCoveredChannel != null)
            {
                isTransitioningScene = true;
                pendingSceneName = targetSceneName;
                onSceneTransitionStartedChannel.RaiseEvent();
            }
            else
            {
                SceneManager.LoadSceneAsync(targetSceneName);
            }
        }

        /// <summary>
        /// Memuat scene tujuan secara asynchronous tepat ketika tirai transisi antar scene telah menutup layar sepenuhnya.
        /// </summary>
        private void HandleSceneTransitionCovered()
        {
            if (!isTransitioningScene || string.IsNullOrEmpty(pendingSceneName))
            {
                return;
            }

            string sceneToLoad = pendingSceneName;
            pendingSceneName = null;

            // Memuat scene secara asynchronous tanpa memblokir thread WebGL mobile
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneToLoad);
            if (loadOp != null)
            {
                loadOp.completed += _ => isTransitioningScene = false;
            }
            else
            {
                isTransitioningScene = false;
            }
        }
    }
}
