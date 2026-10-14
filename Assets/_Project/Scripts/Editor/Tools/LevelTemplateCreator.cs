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

        [MenuItem("Tools/Project Rocket/Regenerate Level Template (Tilemap)", false, 32)]
        public static void RegenerateTemplateMenuItem()
        {
            GenerateDefaultTemplatePrefab();
        }

        [InitializeOnLoadMethod]
        private static void AutoEnsureTilemapTemplate()
        {
            if (!System.IO.File.Exists(TemplatePrefabPath) || !IsTilemapTemplate(TemplatePrefabPath))
            {
                GenerateDefaultTemplatePrefab();
            }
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
            EditorGUILayout.HelpBox("Membuat prefab level baru dari template 2D Tilemap, membuat asset LevelData, dan mendaftarkannya ke LevelCatalog.", UnityEditor.MessageType.Info);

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
            bool templateExists = System.IO.File.Exists(TemplatePrefabPath);
            bool isTilemap = templateExists && IsTilemapTemplate(TemplatePrefabPath);

            if (!templateExists || !isTilemap)
            {
                EditorGUILayout.HelpBox("Level_Template.prefab belum menggunakan struktur 2D Tilemap (Grid). Klik tombol di bawah untuk men-generate template Tilemap.", UnityEditor.MessageType.Warning);
                if (GUILayout.Button("Generate Level_Template.prefab (Tilemap)", GUILayout.Height(28)))
                {
                    GenerateDefaultTemplatePrefab();
                }
            }
            else
            {
                if (GUILayout.Button("Force Re-generate Level_Template.prefab (Tilemap)"))
                {
                    GenerateDefaultTemplatePrefab();
                }
            }
        }

        private void CreateLevel()
        {
            EnsureDirectoryExists(PrefabFolder);
            EnsureDirectoryExists(DataFolder);

            // Pastikan template prefab tersedia dan menggunakan struktur 2D Tilemap
            if (!System.IO.File.Exists(TemplatePrefabPath) || !IsTilemapTemplate(TemplatePrefabPath))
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

            GameObject rootGo = new GameObject("Level_Template");
            rootGo.AddComponent<LevelRoot>();

            // 1. Grid
            GameObject gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(rootGo.transform, false);
            gridGo.AddComponent<Grid>();

            int platformLayer = LayerMask.NameToLayer("Platform");
            int boundaryLayer = LayerMask.NameToLayer("Boundary");

            // 2. PlatformTilemap
            GameObject platformTilemapGo = new GameObject("PlatformTilemap");
            platformTilemapGo.transform.SetParent(gridGo.transform, false);
            if (platformLayer != -1) platformTilemapGo.layer = platformLayer;
            platformTilemapGo.AddComponent<UnityEngine.Tilemaps.Tilemap>();
            platformTilemapGo.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            var platTileCol = platformTilemapGo.AddComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
            platTileCol.compositeOperation = Collider2D.CompositeOperation.Merge;
            var platCompCol = platformTilemapGo.AddComponent<CompositeCollider2D>();
            platCompCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var platRb = platformTilemapGo.GetComponent<Rigidbody2D>();
            if (platRb != null) platRb.bodyType = RigidbodyType2D.Static;

            // 3. BoundaryTilemap
            GameObject boundaryTilemapGo = new GameObject("BoundaryTilemap");
            boundaryTilemapGo.transform.SetParent(gridGo.transform, false);
            if (boundaryLayer != -1) boundaryTilemapGo.layer = boundaryLayer;
            boundaryTilemapGo.AddComponent<UnityEngine.Tilemaps.Tilemap>();
            boundaryTilemapGo.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            var boundTileCol = boundaryTilemapGo.AddComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
            boundTileCol.compositeOperation = Collider2D.CompositeOperation.Merge;
            var boundCompCol = boundaryTilemapGo.AddComponent<CompositeCollider2D>();
            boundCompCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var boundRb = boundaryTilemapGo.GetComponent<Rigidbody2D>();
            if (boundRb != null) boundRb.bodyType = RigidbodyType2D.Static;

            // 4. StartPad & LandingZone
            string startPadPrefabPath = "Assets/_Project/Prefabs/LevelElements/StartPad.prefab";
            string landingZonePrefabPath = "Assets/_Project/Prefabs/LevelElements/LandingZone.prefab";

            GameObject sp = null;
            GameObject startPadAsset = AssetDatabase.LoadAssetAtPath<GameObject>(startPadPrefabPath);
            if (startPadAsset != null)
            {
                sp = (GameObject)PrefabUtility.InstantiatePrefab(startPadAsset, rootGo.transform);
                sp.transform.localPosition = new Vector3(-10f, -6f, 0f);
            }

            GameObject lz = null;
            GameObject landingZoneAsset = AssetDatabase.LoadAssetAtPath<GameObject>(landingZonePrefabPath);
            if (landingZoneAsset != null)
            {
                lz = (GameObject)PrefabUtility.InstantiatePrefab(landingZoneAsset, rootGo.transform);
                lz.transform.localPosition = new Vector3(10f, 6f, 0f);
            }

            LevelRoot levelRoot = rootGo.GetComponent<LevelRoot>();
            if (levelRoot != null)
            {
                SerializedObject rootSo = new SerializedObject(levelRoot);
                if (sp != null)
                {
                    rootSo.FindProperty("startPad").objectReferenceValue = sp.GetComponent<StartPad>();
                }
                if (lz != null)
                {
                    rootSo.FindProperty("landingZone").objectReferenceValue = lz.GetComponent<LandingZone>();
                }
                rootSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject templateAsset = PrefabUtility.SaveAsPrefabAsset(rootGo, TemplatePrefabPath);
            DestroyImmediate(rootGo);

            AssetDatabase.SaveAssets();
            Debug.Log($"[LevelTemplateCreator] Template Tilemap berhasil dibuat di: {TemplatePrefabPath}");
            return templateAsset;
        }

        /// <summary>
        /// Memeriksa apakah prefab template sudah memiliki struktur 2D Tilemap (Grid).
        /// </summary>
        public static bool IsTilemapTemplate(string path)
        {
            if (!System.IO.File.Exists(path))
            {
                return false;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                return false;
            }

            Grid grid = prefab.GetComponentInChildren<Grid>(true);
            return grid != null;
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
