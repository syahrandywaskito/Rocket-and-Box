using ProjectRocket.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRocket.App
{
    /// <summary>
    /// Mengelola perpindahan scene (MainMenu dan Game) berdasarkan penerimaan event navigasi.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [Header("Data References")]
        [Tooltip("Wadah penyimpanan sesi aktif untuk mencatat level terpilih.")]
        [SerializeField] private GameSession gameSession;

        [Header("Event Channels")]
        [Tooltip("Event channel penyiar pemilihan level dari menu.")]
        [SerializeField] private LevelDataEventChannel onLevelSelectedChannel;

        [Tooltip("Event channel penyiar permintaan kembali ke menu utama dari dalam game.")]
        [SerializeField] private VoidEventChannel onMainMenuRequestedChannel;

        [Header("Scene Configuration")]
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private void OnEnable()
        {
            if (onLevelSelectedChannel != null)
            {
                onLevelSelectedChannel.OnEventRaised += HandleLevelSelected;
            }

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.OnEventRaised += HandleMainMenuRequested;
            }
        }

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
        }

        /// <summary>
        /// Menangani event saat level dipilih di menu: menyimpan data level dan memuat scene game.
        /// </summary>
        /// <param name="levelData">Level yang dipilih oleh pemain.</param>
        private void HandleLevelSelected(LevelData levelData)
        {
            if (gameSession != null)
            {
                gameSession.SetSelectedLevel(levelData);
            }

            if (!string.IsNullOrEmpty(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
        }

        /// <summary>
        /// Menangani event saat tombol kembali ke menu utama ditekan dari HUD/Pause/Win screen.
        /// </summary>
        private void HandleMainMenuRequested()
        {
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }
    }
}
