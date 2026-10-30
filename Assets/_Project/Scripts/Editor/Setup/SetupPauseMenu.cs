using ProjectRocket.App;
using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectRocket.Editor.Setup
{
    /// <summary>
    /// Alat otomatisasi satu klik untuk membuat prefab PauseMenuScreen & SettingsScreen serta memasangnya lengkap di scene Game.unity (M8b.m, PRD 9.8, ARCHITECTURE 9.6).
    /// Menu: Tools/Rocket/Setup/Setup Pause Menu Prefab and Scene
    /// </summary>
    public static class SetupPauseMenu
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/UI";
        private const string PausePrefabPath = "Assets/_Project/Prefabs/UI/PauseMenuScreen.prefab";
        private const string SettingsPrefabPath = "Assets/_Project/Prefabs/UI/SettingsScreen.prefab";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string FontPath = "Assets/_Project/Font/Fredoka-VariableFont_wdth,wght SDF.asset";
        private const string EventChannelsDir = "Assets/_Project/Data/EventChannels";

        [MenuItem("Tools/Rocket/Setup/Setup Pause Menu Prefab and Scene", false, 56)]
        public static void ExecuteSetup()
        {
            // 1. Pastikan folder prefab ada
            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            // 2. Buat / Perbarui Prefab PauseMenuScreen
            GameObject pausePrefab = SetupPauseMenuPrefab(font);

            // 3. Buat / Perbarui Prefab SettingsScreen
            GameObject settingsPrefab = SetupSettingsScreenPrefab(font);

            // 4. Pasang & Konfigurasikan ke Game.unity
            SetupInGameScene(pausePrefab, settingsPrefab);

            EditorUtility.DisplayDialog("Setup Pause Menu & Gameplay UI",
                "PauseMenuScreen, SettingsScreen, dan SceneLoader berhasil dipasang dan disambungkan di Game.unity!", "OK");
        }

        private static GameObject SetupPauseMenuPrefab(TMP_FontAsset font)
        {
            GameStateEventChannel gameStateChannel = AssetDatabase.LoadAssetAtPath<GameStateEventChannel>($"{EventChannelsDir}/GameStateEventChannel.asset");
            VoidEventChannel onResumeRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnResumeRequested.asset");
            VoidEventChannel onRestartRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnRestartRequested.asset");
            VoidEventChannel onLevelSelectRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnLevelSelectRequested.asset");

            GameObject rootGo = new GameObject("PauseMenuScreen", typeof(RectTransform), typeof(PauseMenuScreen));
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.pivot = new Vector2(0.5f, 0.5f);

            // Child: Overlay layar penuh
            GameObject overlayGo = new GameObject("Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayGo.transform.SetParent(rootGo.transform, false);
            RectTransform overlayRt = overlayGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image overlayImage = overlayGo.GetComponent<Image>();
            overlayImage.color = new Color(0.04f, 0.05f, 0.08f, 0.82f);
            overlayImage.raycastTarget = true;

            // Child Overlay: Panel menu
            GameObject panelGo = new GameObject("MenuPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            panelGo.transform.SetParent(overlayGo.transform, false);

            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(340f, 410f);
            panelRt.anchoredPosition = Vector2.zero;

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Image panelImage = panelGo.GetComponent<Image>();
            if (uiSprite != null)
            {
                panelImage.sprite = uiSprite;
                panelImage.type = Image.Type.Sliced;
            }
            panelImage.color = new Color(0.09f, 0.11f, 0.16f, 0.98f);
            panelImage.raycastTarget = true;

            VerticalLayoutGroup layout = panelGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(28, 28, 28, 28);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Title
            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleGo.transform.SetParent(panelGo.transform, false);
            TextMeshProUGUI titleText = titleGo.GetComponent<TextMeshProUGUI>();
            titleText.text = "PAUSED";
            titleText.fontSize = 28f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.characterSpacing = 4f;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(0.96f, 0.98f, 1f, 1f);
            if (font != null) titleText.font = font;
            titleGo.GetComponent<LayoutElement>().preferredHeight = 44f;

            // Buttons (Resume as primary accent, others secondary)
            Button resumeBtn = CreateMenuButton(panelGo.transform, "ResumeButton", "Resume", font, isPrimary: true);
            Button restartBtn = CreateMenuButton(panelGo.transform, "RestartButton", "Restart", font, isPrimary: false);
            Button settingsBtn = CreateMenuButton(panelGo.transform, "SettingsButton", "Settings", font, isPrimary: false);
            Button levelSelectBtn = CreateMenuButton(panelGo.transform, "LevelSelectButton", "Level Select", font, isPrimary: false);

            // Connect component
            PauseMenuScreen screen = rootGo.GetComponent<PauseMenuScreen>();
            SerializedObject so = new SerializedObject(screen);
            so.FindProperty("gameStateChannel").objectReferenceValue = gameStateChannel;
            so.FindProperty("onResumeRequestedChannel").objectReferenceValue = onResumeRequestedChannel;
            so.FindProperty("onRestartRequestedChannel").objectReferenceValue = onRestartRequestedChannel;
            so.FindProperty("onLevelSelectRequestedChannel").objectReferenceValue = onLevelSelectRequestedChannel;
            so.FindProperty("menuContainer").objectReferenceValue = overlayGo;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("levelSelectButton").objectReferenceValue = levelSelectBtn;
            so.ApplyModifiedProperties();

            rootGo.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, PausePrefabPath);
            Object.DestroyImmediate(rootGo);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SetupPauseMenu] Prefab berhasil dibuat di: {PausePrefabPath}");
            return prefab;
        }

        private static GameObject SetupSettingsScreenPrefab(TMP_FontAsset font)
        {
            GameObject rootGo = new GameObject("SettingsScreen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SettingsScreen));
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.pivot = new Vector2(0.5f, 0.5f);

            Image rootImg = rootGo.GetComponent<Image>();
            rootImg.color = new Color(0f, 0f, 0f, 0.85f);
            rootImg.raycastTarget = true;

            // Panel
            GameObject panelGo = new GameObject("SettingsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            panelGo.transform.SetParent(rootGo.transform, false);

            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(340f, 400f);
            panelRt.anchoredPosition = Vector2.zero;

            Image panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0.12f, 0.12f, 0.16f, 0.95f);
            panelImg.raycastTarget = true;

            VerticalLayoutGroup layout = panelGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Title
            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleGo.transform.SetParent(panelGo.transform, false);
            TextMeshProUGUI titleText = titleGo.GetComponent<TextMeshProUGUI>();
            titleText.text = "SETTINGS";
            titleText.fontSize = 30f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            if (font != null) titleText.font = font;
            titleGo.GetComponent<LayoutElement>().preferredHeight = 40f;

            // Music
            CreateLabel(panelGo.transform, "MusicLabel", "Music Volume", font);
            Slider musicSlider = CreateSlider(panelGo.transform, "MusicSlider");

            // SFX
            CreateLabel(panelGo.transform, "SfxLabel", "SFX Volume", font);
            Slider sfxSlider = CreateSlider(panelGo.transform, "SfxSlider");

            // Back Button
            Button backBtn = CreateMenuButton(panelGo.transform, "BackButton", "Back", font);

            // Connect component
            SettingsScreen screen = rootGo.GetComponent<SettingsScreen>();
            SerializedObject so = new SerializedObject(screen);
            so.FindProperty("onSettingsChangedChannel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnSettingsChanged.asset");
            so.FindProperty("onControlSchemeChangedChannel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ControlSchemeEventChannel>($"{EventChannelsDir}/EC_ControlSchemeChanged.asset");
            so.FindProperty("musicVolumeSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxVolumeSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedProperties();

            rootGo.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, SettingsPrefabPath);
            Object.DestroyImmediate(rootGo);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SetupPauseMenu] SettingsScreen prefab berhasil dibuat di: {SettingsPrefabPath}");
            return prefab;
        }

        private static Slider CreateSlider(Transform parent, string name)
        {
            DefaultControls.Resources uiResources = new DefaultControls.Resources();
            GameObject sliderGo = DefaultControls.CreateSlider(uiResources);
            sliderGo.name = name;
            sliderGo.transform.SetParent(parent, false);

            LayoutElement le = sliderGo.AddComponent<LayoutElement>();
            le.preferredHeight = 28f;
            le.preferredWidth = 260f;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static void CreateLabel(Transform parent, string name, string text, TMP_FontAsset font)
        {
            GameObject labelGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labelGo.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = labelGo.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (font != null) tmp.font = font;
            labelGo.GetComponent<LayoutElement>().preferredHeight = 24f;
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, TMP_FontAsset font, bool isPrimary = false)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ProjectRocket.Presentation.Audio.AudioButtonClick));
            btnGo.transform.SetParent(parent, false);

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Color normalColor = isPrimary
                ? new Color(0.18f, 0.42f, 0.82f, 1f)  // Primary action vibrant blue
                : new Color(0.18f, 0.22f, 0.32f, 1f); // Secondary sleek dark slate

            Color highlightedColor = isPrimary
                ? new Color(0.25f, 0.52f, 0.95f, 1f)
                : new Color(0.26f, 0.32f, 0.46f, 1f);

            Color pressedColor = isPrimary
                ? new Color(0.12f, 0.32f, 0.65f, 1f)
                : new Color(0.12f, 0.15f, 0.22f, 1f);

            Image img = btnGo.GetComponent<Image>();
            if (uiSprite != null)
            {
                img.sprite = uiSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = normalColor;
            img.raycastTarget = true;

            Button btn = btnGo.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = highlightedColor;
            colors.pressedColor = pressedColor;
            colors.selectedColor = highlightedColor;
            btn.colors = colors;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = isPrimary ? 50f : 46f;
            le.minHeight = isPrimary ? 46f : 42f;

            // Audio Click
            ProjectRocket.Presentation.Audio.AudioButtonClick audioClick = btnGo.GetComponent<ProjectRocket.Presentation.Audio.AudioButtonClick>();
            SerializedObject audioClickSo = new SerializedObject(audioClick);
            ProjectRocket.Data.AudioPlayRequestEventChannel playReqChannel = AssetDatabase.LoadAssetAtPath<ProjectRocket.Data.AudioPlayRequestEventChannel>("Assets/_Project/Data/Audio/Events/OnAudioPlayRequested.asset");
            audioClickSo.FindProperty("playRequestedChannel").objectReferenceValue = playReqChannel;
            audioClickSo.FindProperty("eventId").stringValue = "ui_click";
            audioClickSo.ApplyModifiedProperties();

            // Child Text
            GameObject textGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(btnGo.transform, false);

            RectTransform textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = isPrimary ? 20f : 18f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = isPrimary ? Color.white : new Color(0.92f, 0.95f, 0.98f, 1f);
            if (font != null) tmp.font = font;

            return btn;
        }

        private static void SetupInGameScene(GameObject pausePrefab, GameObject settingsPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SetupPauseMenu] Gagal membuka scene: {GameScenePath}");
                return;
            }

            Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            if (canvas == null)
            {
                Debug.LogError("[SetupPauseMenu] Canvas tidak ditemukan di Game.unity!");
                return;
            }

            // 1. Instance PauseMenuScreen
            PauseMenuScreen existingPause = canvas.GetComponentInChildren<PauseMenuScreen>(true);
            if (existingPause != null)
            {
                Object.DestroyImmediate(existingPause.gameObject);
            }

            GameObject pauseInstance = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab, canvas.transform);
            pauseInstance.name = "PauseMenuScreen";
            RectTransform prt = pauseInstance.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            existingPause = pauseInstance.GetComponent<PauseMenuScreen>();
            pauseInstance.SetActive(false);

            // 2. Instance SettingsScreen
            SettingsScreen existingSettings = canvas.GetComponentInChildren<SettingsScreen>(true);
            if (existingSettings != null)
            {
                Object.DestroyImmediate(existingSettings.gameObject);
            }

            GameObject settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas.transform);
            settingsInstance.name = "SettingsScreen";
            RectTransform srt = settingsInstance.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
            existingSettings = settingsInstance.GetComponent<SettingsScreen>();
            settingsInstance.SetActive(false);

            // 3. ScreenRouter di UICanvas
            ScreenRouter router = canvas.GetComponent<ScreenRouter>();
            if (router == null)
            {
                router = canvas.gameObject.AddComponent<ScreenRouter>();
            }

            HudScreen hud = canvas.GetComponentInChildren<HudScreen>(true);
            GameStateEventChannel gameStateChannel = AssetDatabase.LoadAssetAtPath<GameStateEventChannel>($"{EventChannelsDir}/GameStateEventChannel.asset");
            VoidEventChannel onLevelSelectRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnLevelSelectRequested.asset");

            SerializedObject routerSo = new SerializedObject(router);
            routerSo.FindProperty("gameStateChannel").objectReferenceValue = gameStateChannel;
            routerSo.FindProperty("onLevelSelectRequestedChannel").objectReferenceValue = onLevelSelectRequestedChannel;
            routerSo.FindProperty("hudScreen").objectReferenceValue = hud;
            routerSo.FindProperty("pauseMenuScreen").objectReferenceValue = existingPause;
            routerSo.FindProperty("settingsScreen").objectReferenceValue = existingSettings;
            routerSo.ApplyModifiedProperties();

            // Sambungkan screenRouter balik ke PauseMenuScreen & SettingsScreen
            SerializedObject pauseSo = new SerializedObject(existingPause);
            pauseSo.FindProperty("screenRouter").objectReferenceValue = router;
            pauseSo.ApplyModifiedProperties();

            SerializedObject settingsSo = new SerializedObject(existingSettings);
            settingsSo.FindProperty("screenRouter").objectReferenceValue = router;
            settingsSo.ApplyModifiedProperties();

            // 4. Pasang SceneLoader di UICanvas
            SceneLoader sceneLoader = canvas.GetComponent<SceneLoader>();
            if (sceneLoader == null)
            {
                sceneLoader = canvas.gameObject.AddComponent<SceneLoader>();
            }

            SerializedObject loaderSo = new SerializedObject(sceneLoader);
            loaderSo.FindProperty("gameSession").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameSession>("Assets/_Project/Data/Session/GameSession.asset");
            loaderSo.FindProperty("onLevelSelectedChannel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelDataEventChannel>($"{EventChannelsDir}/OnLevelSelected.asset");
            loaderSo.FindProperty("onMainMenuRequestedChannel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnMainMenuRequested.asset");
            loaderSo.FindProperty("onLevelSelectRequestedChannel").objectReferenceValue = onLevelSelectRequestedChannel;
            loaderSo.FindProperty("gameSceneName").stringValue = "Game";
            loaderSo.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            loaderSo.ApplyModifiedProperties();

            EditorUtility.SetDirty(existingPause);
            EditorUtility.SetDirty(existingSettings);
            EditorUtility.SetDirty(router);
            EditorUtility.SetDirty(sceneLoader);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetupPauseMenu] Scene Game.unity berhasil dikonfigurasi & disimpan.");
        }
    }
}
