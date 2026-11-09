using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Pilihan screen yang ingin ditampilkan di Scene View saat editing di Unity Editor.
    /// </summary>
    public enum MainMenuEditorScreen
    {
        MainMenu = 0,
        SelectLevel = 1
    }

    /// <summary>
    /// Mengelola navigasi dan perpindahan antar panel layar (Screen) di UI (SRP: hanya mengurus routing tampilan).
    /// </summary>
    public class ScreenRouter : MonoBehaviour
    {
        /// <summary>Referensi singleton aktif ScreenRouter pada scene saat ini.</summary>
        public static ScreenRouter Instance { get; private set; }

        [Header("Editor Screen Switcher")]

        /// <summary>Pilihan screen yang aktif di Scene View saat proses editing di Unity Editor.</summary>
        [SerializeField] private MainMenuEditorScreen activeEditorScreen = MainMenuEditorScreen.MainMenu;

        /// <summary>Pilihan pratinjau layout platform di Unity Editor untuk gameplay HUD (Auto, PC, atau Mobile).</summary>
        [SerializeField] private PlatformPreviewMode activeEditorPlatform = PlatformPreviewMode.PC;

        /// <summary>Mendapatkan screen yang sedang aktif untuk editor view.</summary>
        public MainMenuEditorScreen ActiveEditorScreen => activeEditorScreen;

        /// <summary>Mendapatkan mode platform yang sedang aktif untuk editor view.</summary>
        public PlatformPreviewMode ActiveEditorPlatform => activeEditorPlatform;

        /// <summary>
        /// Menunjukkan apakah pop-up tutorial sedang aktif terbuka.
        /// </summary>
        public bool IsTutorialPopupActive => tutorialPopupScreen != null && tutorialPopupScreen.IsPopupActive;

        /// <summary>
        /// Menunjukkan apakah gameplay HUD sedang aktif dan permainan tidak sedang dalam menu jeda (pause) atau tutorial popup.
        /// Saat bernilai true, navigasi keyboard tombol UI diabaikan agar kontrol roket (WASD / Panah) tidak bertabrakan.
        /// </summary>
        public bool IsGameplayHudActive => hudScreen != null && hudScreen.gameObject.activeInHierarchy && (pauseMenuScreen == null || !pauseMenuScreen.gameObject.activeInHierarchy) && !IsTutorialPopupActive;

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

        [SerializeField] private MainMenuScreen mainMenuScreen;
        [SerializeField] private LevelSelectScreen levelSelectScreen;
        [SerializeField] private SettingsScreen settingsScreen;
        [SerializeField] private HudScreen hudScreen;
        [SerializeField] private PauseMenuScreen pauseMenuScreen;
        [SerializeField] private TutorialPopupScreen tutorialPopupScreen;
        [SerializeField] private TouchButtonsUI touchButtonsUI;

        [Header("Menu Transitions")]

        /// <summary>Transisi sapuan panel hitam dari bawah ke atas antara MainMenu dan LevelSelect.</summary>
        [SerializeField] private MenuWipeTransition menuWipeTransition;

        [Header("External Objects")]

        /// <summary>Objek visual eksternal (seperti MainMenuRocket) yang hanya boleh aktif saat MainMenu aktif.</summary>
        [SerializeField] private GameObject[] mainMenuOnlyObjects;

        /// <summary>Layar yang sebelumnya aktif sebelum membuka layar sementara (seperti Settings).</summary>
        private MonoBehaviour previousScreen;

        /// <summary>GameObject UI yang sebelumnya terpilih sebelum membuka layar sementara.</summary>
        private GameObject previousSelectedObject;

        private void Awake()
        {
            Instance = this;

            if (tutorialPopupScreen == null)
            {
                tutorialPopupScreen = GetComponentInChildren<TutorialPopupScreen>(true);
                if (tutorialPopupScreen == null)
                {
                    tutorialPopupScreen = UnityEngine.Object.FindAnyObjectByType<TutorialPopupScreen>(FindObjectsInactive.Include);
                }
            }

            if (pauseMenuScreen != null)
            {
                pauseMenuScreen.gameObject.SetActive(false);
            }

            InitializeScreens();
        }

        private void InitializeScreens()
        {
            // Jika berada di scene gameplay murni tanpa menu screens, langsung aktifkan HUD di Awake sebelum LevelLoader.Start()
            if (mainMenuScreen == null && levelSelectScreen == null)
            {
                ShowHUD();
                return;
            }

            if (gameSession != null && gameSession.OpenLevelSelectOnLoad)
            {
                gameSession.OpenLevelSelectOnLoad = false;
                ShowLevelSelect(animate: false);
            }
            else
            {
                ShowMainMenu(animate: false);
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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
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
        /// Menampilkan Main Menu dengan opsi animasi sapuan panel hitam dari bawah ke atas.
        /// </summary>
        public void ShowMainMenu(bool animate = true)
        {
            if (animate && menuWipeTransition != null && levelSelectScreen != null && levelSelectScreen.gameObject.activeSelf)
            {
                menuWipeTransition.PlayTransition(onCovered: () =>
                {
                    SetActiveScreen(mainMenuScreen);
                    if (mainMenuScreen != null)
                    {
                        mainMenuScreen.UpdatePlayButtonLabel();
                    }
                });
                return;
            }

            SetActiveScreen(mainMenuScreen);
            if (mainMenuScreen != null)
            {
                mainMenuScreen.UpdatePlayButtonLabel();
            }
        }

        /// <summary>
        /// Menampilkan grid Level Select dengan opsi animasi sapuan panel hitam dari bawah ke atas.
        /// </summary>
        public void ShowLevelSelect(bool animate = true)
        {
            if (animate && menuWipeTransition != null && mainMenuScreen != null && mainMenuScreen.gameObject.activeSelf)
            {
                menuWipeTransition.PlayTransition(onCovered: () =>
                {
                    SetActiveScreen(levelSelectScreen);
                });
                return;
            }

            SetActiveScreen(levelSelectScreen);
        }

        /// <summary>
        /// Menampilkan menu Settings sebagai popup di atas layar yang sedang aktif.
        /// Layar sebelumnya tetap aktif di latar belakang (dimmed oleh backdrop Settings).
        /// </summary>
        public void ShowSettings(MonoBehaviour returnScreen = null)
        {
            previousScreen = returnScreen;
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                previousSelectedObject = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
            }

            if (settingsScreen != null)
            {
                settingsScreen.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Menutup popup Settings dengan animasi popout dan kembali ke interaksi layar sebelumnya.
        /// </summary>
        public void ReturnFromSettings()
        {
            if (settingsScreen != null)
            {
                settingsScreen.CloseWithPopout(() =>
                {
                    settingsScreen.gameObject.SetActive(false);
                    RestorePreviousFocus();
                    previousScreen = null;
                });
            }
            else
            {
                RestorePreviousFocus();
                previousScreen = null;
            }
        }

        private void RestorePreviousFocus()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            if (previousSelectedObject != null && previousSelectedObject.activeInHierarchy)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(previousSelectedObject);
            }
            else
            {
                FocusActiveScreenDefault();
            }
            previousSelectedObject = null;
        }

        /// <summary>
        /// Memfokuskan elemen interaktif default pada layar yang sedang aktif untuk navigasi keyboard. Nonaktif pada mobile.
        /// </summary>
        public void FocusActiveScreenDefault()
        {
            if (MobileNavigationUtility.IsMobile) return;
            if (UnityEngine.EventSystems.EventSystem.current == null) return;

            if (IsTutorialPopupActive)
            {
                tutorialPopupScreen.FocusDefaultSelectable();
            }
            else if (settingsScreen != null && settingsScreen.gameObject.activeInHierarchy)
            {
                settingsScreen.FocusDefaultSelectable();
            }
            else if (pauseMenuScreen != null && pauseMenuScreen.gameObject.activeInHierarchy)
            {
                pauseMenuScreen.FocusDefaultSelectable();
            }
            else if (levelSelectScreen != null && levelSelectScreen.gameObject.activeInHierarchy)
            {
                levelSelectScreen.FocusDefaultSelectable();
            }
            else if (mainMenuScreen != null && mainMenuScreen.gameObject.activeInHierarchy)
            {
                mainMenuScreen.FocusDefaultSelectable();
            }
        }

        private void Update()
        {
            if (MobileNavigationUtility.IsMobile) return;

            // Jangan lakukan auto-focus jika sedang di gameplay HUD murni tanpa pause menu atau tutorial popup
            if (IsGameplayHudActive)
            {
                return;
            }

            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return;

            // Jika fokus hilang (misal akibat klik pointer pada area kosong) dan pemain menekan tombol navigasi keyboard
            if (es.currentSelectedGameObject == null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null)
                {
                    bool navPressed = kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
                                      kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                                      kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                                      kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                                      kb.tabKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                                      kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

                    if (navPressed)
                    {
                        FocusActiveScreenDefault();
                    }
                }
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
            bool isMainMenu = mainMenuScreen == activeScreen;
            if (mainMenuScreen != null) mainMenuScreen.gameObject.SetActive(isMainMenu);
            if (levelSelectScreen != null) levelSelectScreen.gameObject.SetActive(levelSelectScreen == activeScreen);
            if (hudScreen != null) hudScreen.gameObject.SetActive(hudScreen == activeScreen);
            if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(pauseMenuScreen == activeScreen);

            // Tutup popup settings saat berpindah screen utama
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);

            if (MobileNavigationUtility.IsMobile)
            {
                MobileNavigationUtility.ApplyMobileNavigation();
            }

            UpdateMainMenuOnlyObjects(isMainMenu);
        }

        private void UpdateMainMenuOnlyObjects(bool isMainMenu)
        {
            if (mainMenuOnlyObjects == null) return;

            for (int i = 0; i < mainMenuOnlyObjects.Length; i++)
            {
                if (mainMenuOnlyObjects[i] != null)
                {
                    mainMenuOnlyObjects[i].SetActive(isMainMenu);
                }
            }
        }

        /// <summary>
        /// Menonaktifkan seluruh panel layar UI.
        /// </summary>
        public void HideAll()
        {
            if (mainMenuScreen != null) mainMenuScreen.gameObject.SetActive(false);
            if (levelSelectScreen != null) levelSelectScreen.gameObject.SetActive(false);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
            if (hudScreen != null) hudScreen.gameObject.SetActive(false);
            if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(false);

            UpdateMainMenuOnlyObjects(false);
        }

        /// <summary>
        /// Menerapkan visibilitas screen dan objek terkait langsung di Editor sesuai pilihan Inspector (seperti BoxSpawnPad).
        /// </summary>
        public void ApplyEditorScreen(MainMenuEditorScreen screen)
        {
            activeEditorScreen = screen;

            if (mainMenuScreen == null && levelSelectScreen == null)
            {
                if (hudScreen != null) hudScreen.gameObject.SetActive(true);
                if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(false);
                if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
                ApplyEditorPlatform(activeEditorPlatform);
                return;
            }

            bool isMainMenu = screen == MainMenuEditorScreen.MainMenu;

            if (mainMenuScreen != null) mainMenuScreen.gameObject.SetActive(isMainMenu);
            if (levelSelectScreen != null) levelSelectScreen.gameObject.SetActive(!isMainMenu);
            if (settingsScreen != null) settingsScreen.gameObject.SetActive(false);
            if (hudScreen != null) hudScreen.gameObject.SetActive(false);
            if (pauseMenuScreen != null) pauseMenuScreen.gameObject.SetActive(false);

            UpdateMainMenuOnlyObjects(isMainMenu);
        }

        /// <summary>
        /// Menerapkan pratinjau layout platform di Unity Editor (Mobile vs PC).
        /// </summary>
        /// <param name="platform">Mode platform yang dipilih.</param>
        public void ApplyEditorPlatform(PlatformPreviewMode platform)
        {
            activeEditorPlatform = platform;

            if (hudScreen == null)
            {
                hudScreen = GetComponentInChildren<HudScreen>(true);
            }
            if (hudScreen != null)
            {
                hudScreen.ApplyPlatformPreview(platform);
            }

            if (touchButtonsUI == null)
            {
                touchButtonsUI = GetComponentInChildren<TouchButtonsUI>(true);
            }
            if (touchButtonsUI != null)
            {
                bool isMobile = platform == PlatformPreviewMode.Mobile;
                touchButtonsUI.gameObject.SetActive(isMobile);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            ApplyEditorScreen(activeEditorScreen);
            ApplyEditorPlatform(activeEditorPlatform);
        }
#endif
    }
}
