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
    /// Alat otomatisasi satu klik untuk membuat prefab PauseMenuScreen dan memasangnya di scene Game.unity (M8b.m, PRD 9.8, ARCHITECTURE 9.6).
    /// Menu: Tools/Rocket/Setup/Setup Pause Menu Prefab and Scene
    /// </summary>
    public static class SetupPauseMenu
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/UI";
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/PauseMenuScreen.prefab";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string FontPath = "Assets/_Project/Font/verdanab SDF.asset";
        private const string EventChannelsDir = "Assets/_Project/Data/EventChannels";

        [MenuItem("Tools/Rocket/Setup/Setup Pause Menu Prefab and Scene", false, 56)]
        public static void ExecuteSetup()
        {
            // 1. Pastikan folder prefab ada
            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");
            }

            // 2. Muat Font dan Event Channels
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            GameStateEventChannel gameStateChannel = AssetDatabase.LoadAssetAtPath<GameStateEventChannel>($"{EventChannelsDir}/GameStateEventChannel.asset");
            VoidEventChannel onResumeRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnResumeRequested.asset");
            VoidEventChannel onRestartRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnRestartRequested.asset");
            VoidEventChannel onLevelSelectRequestedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>($"{EventChannelsDir}/OnLevelSelectRequested.asset");

            if (gameStateChannel == null)
            {
                Debug.LogError($"[SetupPauseMenu] {EventChannelsDir}/GameStateEventChannel.asset tidak ditemukan!");
                return;
            }

            // 3. Bangun struktur GameObject prefab di scene sementara.
            // Root selalu aktif (agar menerima event state) dan TANPA grafis; overlay gelap + panel ada di child yang di-toggle.
            GameObject rootGo = new GameObject("PauseMenuScreen", typeof(RectTransform), typeof(PauseMenuScreen));
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.pivot = new Vector2(0.5f, 0.5f);

            // Child: Overlay layar penuh (container yang di-toggle)
            GameObject overlayGo = new GameObject("Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayGo.transform.SetParent(rootGo.transform, false);
            RectTransform overlayRt = overlayGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image overlayImage = overlayGo.GetComponent<Image>();
            overlayImage.color = new Color(0f, 0f, 0f, 0.75f);
            overlayImage.raycastTarget = true;

            // Child Overlay: Panel menu
            GameObject panelGo = new GameObject("MenuPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            panelGo.transform.SetParent(overlayGo.transform, false);

            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(300f, 380f);
            panelRt.anchoredPosition = Vector2.zero;

            Image panelImage = panelGo.GetComponent<Image>();
            panelImage.color = new Color(0.12f, 0.12f, 0.16f, 0.95f);
            panelImage.raycastTarget = true;

            VerticalLayoutGroup layout = panelGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(24, 24, 28, 28);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Child Panel: Title Text
            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleGo.transform.SetParent(panelGo.transform, false);
            TextMeshProUGUI titleText = titleGo.GetComponent<TextMeshProUGUI>();
            titleText.text = "PAUSED";
            titleText.fontSize = 32f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            if (font != null) titleText.font = font;

            LayoutElement titleLe = titleGo.GetComponent<LayoutElement>();
            titleLe.preferredHeight = 44f;

            // Child Panel: Buttons
            Button resumeBtn = CreateMenuButton(panelGo.transform, "ResumeButton", "Resume", font);
            Button restartBtn = CreateMenuButton(panelGo.transform, "RestartButton", "Restart", font);
            Button settingsBtn = CreateMenuButton(panelGo.transform, "SettingsButton", "Settings", font);
            Button levelSelectBtn = CreateMenuButton(panelGo.transform, "LevelSelectButton", "Level Select", font);

            // Prefab root default inactive di scene permainan sampai Pause dipicu oleh ScreenRouter
            rootGo.SetActive(false);

            // 4. Sambungkan komponen PauseMenuScreen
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

            // 5. Simpan sebagai Prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, PrefabPath);
            Object.DestroyImmediate(rootGo);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SetupPauseMenu] Prefab berhasil dibuat di: {PrefabPath}");

            // 6. Pasang / Sinkronkan ke Game.unity
            SetupInGameScene(prefab);

            EditorUtility.DisplayDialog("Setup Pause Menu", "Prefab PauseMenuScreen berhasil dibuat dan dipasang ke scene Game.unity dengan tombol Level Select terhubung!", "OK");
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, TMP_FontAsset font)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(0.24f, 0.28f, 0.36f, 1f);
            img.raycastTarget = true;

            Button btn = btnGo.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = new Color(0.24f, 0.28f, 0.36f, 1f);
            colors.highlightedColor = new Color(0.35f, 0.42f, 0.54f, 1f);
            colors.pressedColor = new Color(0.18f, 0.21f, 0.27f, 1f);
            colors.selectedColor = new Color(0.35f, 0.42f, 0.54f, 1f);
            btn.colors = colors;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = 44f;
            le.minHeight = 40f;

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
            tmp.fontSize = 20f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (font != null) tmp.font = font;

            return btn;
        }

        private static void SetupInGameScene(GameObject prefab)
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

            PauseMenuScreen existingInScene = canvas.GetComponentInChildren<PauseMenuScreen>(true);
            if (existingInScene != null)
            {
                Object.DestroyImmediate(existingInScene.gameObject);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            instance.name = "PauseMenuScreen";
            RectTransform rt = instance.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            existingInScene = instance.GetComponent<PauseMenuScreen>();
            instance.SetActive(false);
            Debug.Log("[SetupPauseMenu] PauseMenuScreen di-instantiate ke UICanvas di Game.unity.");

            // Pasang ScreenRouter di UICanvas jika belum ada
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
            routerSo.FindProperty("pauseMenuScreen").objectReferenceValue = existingInScene;
            routerSo.ApplyModifiedProperties();

            // Sambungkan screenRouter balik ke PauseMenuScreen
            SerializedObject pauseSo = new SerializedObject(existingInScene);
            pauseSo.FindProperty("screenRouter").objectReferenceValue = router;
            pauseSo.ApplyModifiedProperties();

            EditorUtility.SetDirty(existingInScene);
            EditorUtility.SetDirty(router);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetupPauseMenu] Scene Game.unity berhasil disimpan.");
        }
    }
}
