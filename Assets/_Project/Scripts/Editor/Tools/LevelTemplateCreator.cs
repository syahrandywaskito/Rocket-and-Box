using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Wizard Editor untuk membuat level baru dari Level_Template.prefab beserta LevelData-nya secara otomatis (ARCHITECTURE 7.4 & 7.5).
    /// </summary>
    public class LevelTemplateCreator : EditorWindow
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Levels";
        private const string DataFolder = "Assets/_Project/Data/Levels";
        private const string TemplatePrefabPath = "Assets/_Project/Prefabs/Levels/Level_Template.prefab";

        private int levelNumber = 4;
        private string levelName = "Level 4";
        private bool autoAddToCatalog = true;

        [MenuItem("Tools/Project Rocket/Create Level from Template...", false, 30)]
        public static void OpenWindow()
        {
            var window = GetWindow<LevelTemplateCreator>("Create Level");
            window.minSize = new Vector2(360, 200);
            window.InitDefaults();
        }

        private void InitDefaults()
        {
            LevelCatalog catalog = GetLevelCatalog();
            if (catalog != null)
            {
                levelNumber = catalog.TotalLevels + 1;
                levelName = $"Level {levelNumber}";
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Level Creator Wizard", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Membuat prefab level baru dari template, membuat asset LevelData, dan mendaftarkannya ke LevelCatalog.", UnityEditor.MessageType.Info);

            EditorGUILayout.Space(8);
            levelNumber = EditorGUILayout.IntField("Nomor Level", levelNumber);
            levelName = EditorGUILayout.TextField("Nama Level", levelName);
            autoAddToCatalog = EditorGUILayout.Toggle("Tambah ke LevelCatalog", autoAddToCatalog);

            EditorGUILayout.Space(12);
            if (GUILayout.Button("Create Level", GUILayout.Height(32)))
            {
                CreateLevel();
            }

            EditorGUILayout.Space(6);
            if (!System.IO.File.Exists(TemplatePrefabPath))
            {
                if (GUILayout.Button("Generate Default Level_Template.prefab"))
                {
                    GenerateDefaultTemplatePrefab();
                }
            }
        }

        private void CreateLevel()
        {
            EnsureDirectoryExists(PrefabFolder);
            EnsureDirectoryExists(DataFolder);

            // Pastikan template prefab tersedia
            if (!System.IO.File.Exists(TemplatePrefabPath))
            {
                GenerateDefaultTemplatePrefab();
            }

            string numStr = levelNumber.ToString("D2");
            string prefabPath = $"{PrefabFolder}/Level_{numStr}.prefab";
            string dataPath = $"{DataFolder}/LevelData_{numStr}.asset";

            if (System.IO.File.Exists(prefabPath))
            {
                if (!EditorUtility.DisplayDialog("File Exists", $"Prefab '{prefabPath}' sudah ada. Timpa?", "Ya", "Batal"))
                {
                    return;
                }
            }

            // 1. Salin template prefab ke prefab level baru
            AssetDatabase.CopyAsset(TemplatePrefabPath, prefabPath);
            AssetDatabase.ImportAsset(prefabPath);

            GameObject newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (newPrefab != null)
            {
                // Ubah nama root GameObject di dalam prefab
                string instancePath = prefabPath;
                using (var editScope = new PrefabUtility.EditPrefabContentsScope(instancePath))
                {
                    editScope.prefabContentsRoot.name = $"Level_{numStr}";
                }
            }

            // 2. Buat asset LevelData
            LevelData dataAsset = CreateInstance<LevelData>();
            SerializedObject so = new SerializedObject(dataAsset);
            so.FindProperty("levelNumber").intValue = levelNumber;
            so.FindProperty("levelDisplayName").stringValue = levelName;
            so.FindProperty("levelPrefab").objectReferenceValue = newPrefab;
            so.ApplyModifiedProperties();

            AssetDatabase.CreateAsset(dataAsset, dataPath);
            EditorUtility.SetDirty(dataAsset);

            // 3. Tambahkan ke LevelCatalog jika diminta
            if (autoAddToCatalog)
            {
                AddLevelToCatalog(dataAsset);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LevelTemplateCreator] Berhasil membuat Level_{numStr}.prefab dan LevelData_{numStr}.asset!");
            EditorGUIUtility.PingObject(dataAsset);
            Close();
        }

        /// <summary>
        /// Membuat prefab Level_Template standar jika belum pernah ada di project.
        /// </summary>
        public static GameObject GenerateDefaultTemplatePrefab()
        {
            EnsureDirectoryExists(PrefabFolder);

            // Ambil referensi prefab Level_01 sebagai basis jika ada
            string basePrefabPath = $"{PrefabFolder}/Level_01.prefab";
            if (System.IO.File.Exists(basePrefabPath))
            {
                AssetDatabase.CopyAsset(basePrefabPath, TemplatePrefabPath);
                AssetDatabase.ImportAsset(TemplatePrefabPath);

                using (var editScope = new PrefabUtility.EditPrefabContentsScope(TemplatePrefabPath))
                {
                    editScope.prefabContentsRoot.name = "Level_Template";
                }

                AssetDatabase.SaveAssets();
                Debug.Log($"[LevelTemplateCreator] Template dibuat dari basis Level_01 di: {TemplatePrefabPath}");
                return AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefabPath);
            }

            // Jika Level_01 tidak ada, buat secara programatis
            GameObject rootGo = new GameObject("Level_Template");
            rootGo.AddComponent<LevelRoot>();

            GameObject collisionGo = new GameObject("Collision");
            collisionGo.transform.SetParent(rootGo.transform);

            // Buat 4 edge collider boundary
            EdgeCollider2D edge = collisionGo.AddComponent<EdgeCollider2D>();
            edge.points = new Vector2[]
            {
                new Vector2(-16f, -9f),
                new Vector2(16f, -9f),
                new Vector2(16f, 9f),
                new Vector2(-16f, 9f),
                new Vector2(-16f, -9f)
            };
            int boundaryLayer = LayerMask.NameToLayer("Boundary");
            if (boundaryLayer != -1) collisionGo.layer = boundaryLayer;

            GameObject templateAsset = PrefabUtility.SaveAsPrefabAsset(rootGo, TemplatePrefabPath);
            DestroyImmediate(rootGo);

            AssetDatabase.SaveAssets();
            return templateAsset;
        }

        private static void AddLevelToCatalog(LevelData newLevel)
        {
            LevelCatalog catalog = GetLevelCatalog();
            if (catalog == null)
            {
                Debug.LogWarning("[LevelTemplateCreator] LevelCatalog.asset tidak ditemukan. LevelData baru belum dimasukkan ke katalog.");
                return;
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty listProp = so.FindProperty("levels");
            if (listProp != null)
            {
                // Cek apakah sudah ada
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == newLevel)
                    {
                        return;
                    }
                }

                listProp.InsertArrayElementAtIndex(listProp.arraySize);
                listProp.GetArrayElementAtIndex(listProp.arraySize - 1).objectReferenceValue = newLevel;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(catalog);
            }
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

        private static void EnsureDirectoryExists(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
                string sub = System.IO.Path.GetFileName(folder);
                if (!AssetDatabase.IsValidFolder(parent))
                {
                    EnsureDirectoryExists(parent);
                }
                AssetDatabase.CreateFolder(parent, sub);
            }
        }
    }
}
