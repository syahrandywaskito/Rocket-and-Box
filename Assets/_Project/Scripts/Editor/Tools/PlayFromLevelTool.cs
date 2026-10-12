using ProjectRocket.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Tool untuk langsung menjalankan play mode dari level yang sedang dibuka atau dipilih tanpa harus melewati Main Menu (ARCHITECTURE 7.5).
    /// </summary>
    public static class PlayFromLevelTool
    {
        private const string GameplayScenePath = "Assets/_Project/Scenes/Game.unity";

        /// <summary>
        /// Memulai permainan langsung pada level yang sedang aktif dipilih di Project atau Hierarchy.
        /// </summary>
        [MenuItem("Tools/Project Rocket/Play Active Level %&p", false, 20)]
        public static void PlayActiveLevel()
        {
            LevelData targetLevel = FindActiveOrSelectedLevelData();

            if (targetLevel == null)
            {
                Debug.LogWarning("[PlayFromLevelTool] Tidak ada LevelData yang dipilih atau terdeteksi. Silakan pilih LevelData di Project view atau buka prefab level.");
                return;
            }

            PlayLevel(targetLevel);
        }

        /// <summary>
        /// Menjalankan permainan dengan level tertentu yang diteruskan.
        /// </summary>
        /// <param name="levelData">Level target untuk dimainkan.</param>
        public static void PlayLevel(LevelData levelData)
        {
            if (levelData == null)
            {
                Debug.LogError("[PlayFromLevelTool] LevelData bernilai null.");
                return;
            }

            GameSession session = GetGameSession();
            if (session == null)
            {
                Debug.LogError("[PlayFromLevelTool] GameSession.asset tidak ditemukan di project.");
                return;
            }

            // Simpan perubahan scene saat ini jika ada
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Set level aktif di GameSession
            session.SetSelectedLevel(levelData);
            EditorUtility.SetDirty(session);
            AssetDatabase.SaveAssets();

            Debug.Log($"[PlayFromLevelTool] Memulai permainan langsung dari Level {levelData.LevelNumber}: {levelData.LevelDisplayName}...");

            // Buka scene Gameplay dan aktifkan Play mode
            EditorSceneManager.OpenScene(GameplayScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Assets/Project Rocket/Play This Level", false, 30)]
        private static void PlaySelectedAsset()
        {
            LevelData data = Selection.activeObject as LevelData;
            if (data != null)
            {
                PlayLevel(data);
                return;
            }

            GameObject go = Selection.activeObject as GameObject;
            if (go != null)
            {
                LevelData matched = FindLevelDataForPrefab(go);
                if (matched != null)
                {
                    PlayLevel(matched);
                    return;
                }
            }

            Debug.LogWarning("[PlayFromLevelTool] Objek yang dipilih bukan LevelData atau Level Prefab yang sah.");
        }

        [MenuItem("Assets/Project Rocket/Play This Level", true)]
        private static bool ValidatePlaySelectedAsset()
        {
            if (Selection.activeObject is LevelData) return true;
            if (Selection.activeObject is GameObject) return true;
            return false;
        }

        private static LevelData FindActiveOrSelectedLevelData()
        {
            // 1. Cek jika objek yang dipilih adalah LevelData
            if (Selection.activeObject is LevelData data)
            {
                return data;
            }

            // 2. Cek jika objek yang dipilih adalah prefab level
            if (Selection.activeObject is GameObject go)
            {
                LevelData matched = FindLevelDataForPrefab(go);
                if (matched != null) return matched;
            }

            // 3. Cek jika developer sedang membuka Prefab Stage
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                string assetPath = stage.assetPath;
                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefabAsset != null)
                {
                    LevelData matched = FindLevelDataForPrefab(prefabAsset);
                    if (matched != null) return matched;
                }
            }

            // 4. Fallback ke level pertama dari katalog jika ada
            LevelCatalog catalog = GetLevelCatalog();
            if (catalog != null && catalog.TotalLevels > 0)
            {
                return catalog.GetLevelData(0);
            }

            return null;
        }

        private static LevelData FindLevelDataForPrefab(GameObject prefab)
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData");
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelData ld = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (ld != null && ld.LevelPrefab == prefab)
                {
                    return ld;
                }
            }
            return null;
        }

        private static GameSession GetGameSession()
        {
            string[] guids = AssetDatabase.FindAssets("t:GameSession");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<GameSession>(path);
            }
            return null;
        }

        private static LevelCatalog GetLevelCatalog()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelCatalog");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<LevelCatalog>(path);
            }
            return null;
        }
    }
}
