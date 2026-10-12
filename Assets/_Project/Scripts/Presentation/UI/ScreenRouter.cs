using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengelola navigasi dan perpindahan antar panel layar (Screen) di UI (SRP: hanya mengurus routing tampilan).
    /// </summary>
    public class ScreenRouter : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk mendengarkan perubahan status permainan (Ready, Playing, Paused, Won, Lost).</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel untuk mendengarkan permintaan kembali ke menu utama.</summary>
        [SerializeField] private VoidEventChannel onMainMenuRequestedChannel;

        /// <summary>Event channel untuk mendengarkan permintaan membuka layar level select saat semua level tamat.</summary>
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        [Header("Data References")]

        /// <summary>Wadah data sesi aktif permainan untuk membaca status transisi antar scene.</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Screens")]

        [SerializeField] private StartScreen startScreen;
        [SerializeField] private MainMenuScreen mainMenuScreen;
        [SerializeField] private LevelSelectScreen levelSelectScreen;
        [SerializeField] private SettingsScreen settingsScreen;
        [SerializeField] private HudScreen hudScreen;
        [SerializeField] private PauseMenuScreen pauseMenuScreen;

        /// <summary>Menandakan apakah pemain sudah melewati layar awal (StartScreen) dalam sesi saat ini.</summary>
        public static bool HasPassedStartScreen { get; set; } = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            HasPassedStartScreen = false;
        }

        /// <summary>Layar yang sebelumnya aktif sebelum membuka layar sementara (seperti Settings).</summary>
        private MonoBehaviour previousScreen;

        private void Awake()
        {
            if (pauseMenuScreen != null)
            {
                pauseMenuScreen.gameObject.SetActive(false);
            }

            InitializeScreens();
        }

        private void InitializeScreens()
        {
            // Jika berada di scene gameplay murni tanpa menu screens, abaikan routing menu
            if (mainMenuScreen == null && startScreen == null && levelSelectScreen == null)
            {
                return;
            }

            if (gameSession != null && gameSession.OpenLevelSelectOnLoad)
            {
                gameSession.OpenLevelSelectOnLoad = false;
                HasPassedStartScreen = true;
                if (gameSession != null)
                {
                    gameSession.HasPassedStartScreen = true;
                }
                ShowLevelSelect();
            }
            else if (HasPassedStartScreen || (gameSession != null && gameSession.HasPassedStartScreen) || startScreen == null)
            {
                ShowMainMenu();
            }
            else
            {
                ShowStartScreen();
            }
        }

        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.OnEventRaised += HandleMainMenuRequested;
            }

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.OnEventRaised += HandleLevelSelectRequested;
            }
        }

        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }

            if (onMainMenuRequestedChannel != null)
            {
                onMainMenuRequestedChannel.OnEventRaised -= HandleMainMenuRequested;
            }

            if (onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.OnEventRaised -= HandleLevelSelectRequested;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Spawning:
                case GameState.Playing:
                    ShowHUD();
                    break;
                case GameState.Paused:
                    ShowPause();
                    break;
                case GameState.Won:
                    // Sesuai PRD v0.17 & ARCHITECTURE 7.2: Tidak ada layar win, transisi level otomatis via LevelTransitionScreen
                    break;
                case GameState.Lost:
                    // Sesuai PRD 9.3: Lose tanpa layar penuh (restart otomatis cepat)
                    break;
            }
        }

        private void HandleMainMenuRequested()
        {
            ShowMainMenu();
        }

        private void HandleLevelSelectRequested()
        {
            ShowLevelSelect();
        }

        /// <summary>
        /// Menampilkan layar Start (layar klik awal browser).
        /// </summary>
        public void ShowStartScreen()
        {
            SetActiveScreen(startScreen);
        }

        /// <summary>
        /// Menampilkan Main Menu.
        /// </summary>
        public void ShowMainMenu()
        {
            HasPassedStartScreen = true;
            if (gameSession != null)
            {
                gameSession.HasPassedStartScreen = true;
            }
            SetActiveScreen(mainMenuScreen);
            if (mainMenuScreen != null)
            {
                mainMenuScreen.UpdatePlayButtonLabel();
            }
        }

        /// <summary>
        /// Menampilkan grid Level Select.
        /// </summary>
        public void ShowLevelSelect()
        {
            HasPassedStartScreen = true;
            if (gameSession != null)
            {
                gameSession.HasPassedStartScreen = true;
            }
            SetActiveScreen(levelSelectScreen);
        }

        /// <summary>
        /// Menampilkan menu Settings dan mencatat layar sebelumnya untuk tombol kembali.
        /// </summary>
        public void ShowSettings(MonoBehaviour returnScreen = null)
        {
            previousScreen = returnScreen;
            SetActiveScreen(settingsScreen);
        }

        /// <summary>
        /// Kembali ke layar sebelumnya dari menu Settings.
        /// </summary>
        public void ReturnFromSettings()
        {
            if (previousScreen != null)
            {
                SetActiveScreen(previousScreen);
                previousScreen = null;
            }
            else
            {
                ShowMainMenu();
            }
        }

        /// <summary>
        /// Menampilkan HUD permainan saat ronde berjalan.
        /// </summary>
        public void ShowHUD()
        {
            SetActiveScreen(hudScreen);
        }

        /// <summary>
        /// Menampilkan menu Pause saat permainan dihentikan sementara.
        /// </summary>
        public void ShowPause()
        {
            // HUD tetap bisa terlihat di background jika diinginkan, atau ditutup
            if (pauseMenuScreen != null)
            {
                pauseMenuScreen.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Mengaktifkan layar target dan menonaktifkan layar lainnya.
        /// </summary>
        /// <param name="activeScreen">Komponen layar yang akan diaktifkan.</param>
        private void SetActiveScreen(MonoBehaviour activeScreen)
        {
            if (startScreen != null) startScreen.gameObject.SetActive(startScreen == activeScreen);
            if (mainMenuScreen != null) mainMenuScreen.gameObject.SetActive(mainMenuScreen == activeScreen);
            if (levelSelectScreen != null) levelSelectScreen.gameObject.SetActive(levelSelectScreen == activeScreen);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(settingsScreen == activeScreen);
            if (hudScreen != null) hudScreen.gameObject.SetActive(hudScreen == activeScreen);
            if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(pauseMenuScreen == activeScreen);
        }

        /// <summary>
        /// Menonaktifkan seluruh panel layar UI.
        /// </summary>
        public void HideAll()
        {
            if (startScreen != null) startScreen.gameObject.SetActive(false);
            if (mainMenuScreen != null) mainMenuScreen.gameObject.SetActive(false);
            if (levelSelectScreen != null) levelSelectScreen.gameObject.SetActive(false);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
            if (hudScreen != null) hudScreen.gameObject.SetActive(false);
            if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(false);
        }
    }
}
