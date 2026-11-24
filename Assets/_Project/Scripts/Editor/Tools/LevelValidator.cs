using System.Collections.Generic;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Tool validasi level untuk memeriksa kesesuaian prefab level dengan aturan PRD & ARCHITECTURE (ARCHITECTURE 7.5, PRD 7.5 & 9.1).
    /// </summary>
    public class LevelValidator : EditorWindow
    {
        public enum MessageType
        {
            Info,
            Warning,
            Error
        }

        public struct ValidationEntry
        {
            public MessageType Type;
            public string Message;
            public Object Target;

            public ValidationEntry(MessageType type, string message, Object target = null)
            {
                Type = type;
                Message = message;
                Target = target;
            }
        }

        private GameObject targetPrefab;
        private List<ValidationEntry> results = new List<ValidationEntry>();
        private Vector2 scrollPos;

        [MenuItem("Tools/Project Rocket/Level Validator", false, 10)]
        public static void OpenWindow()
        {
            GetWindow<LevelValidator>("Level Validator");
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Level Prefab Validator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Memeriksa kelengkapan LevelRoot, struktur 2D Tilemap (Grid, PlatformTilemap, BoundaryTilemap), StartPad, LandingZone (child LandingArea), batas Level Frame, Control Safe Zone, dan relasi Box/Pad/Pintu.", UnityEditor.MessageType.Info);

            EditorGUILayout.Space(6);
            targetPrefab = (GameObject)EditorGUILayout.ObjectField("Level Prefab", targetPrefab, typeof(GameObject), false);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Validate Selected Prefab", GUILayout.Height(28)))
            {
                if (targetPrefab != null)
                {
                    results = ValidateLevel(targetPrefab);
                }
                else
                {
                    results = new List<ValidationEntry> { new ValidationEntry(MessageType.Error, "Pilih prefab level terlebih dahulu.") };
                }
            }

            if (GUILayout.Button("Validate All in Catalog", GUILayout.Height(28)))
            {
                ValidateAllInCatalog();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField($"Hasil Validasi ({results.Count} catatan):", EditorStyles.boldLabel);

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            foreach (var entry in results)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                
                Color iconColor = entry.Type == MessageType.Error ? Color.red : (entry.Type == MessageType.Warning ? Color.yellow : Color.green);
                GUI.color = iconColor;
                GUILayout.Label(entry.Type == MessageType.Error ? "✖ [ERROR]" : (entry.Type == MessageType.Warning ? "⚠ [WARN]" : "✔ [PASS]"), GUILayout.Width(75));
                GUI.color = Color.white;

                EditorGUILayout.LabelField(entry.Message, EditorStyles.wordWrappedLabel);

                if (entry.Target != null)
                {
                    if (GUILayout.Button("Ping", GUILayout.Width(50)))
                    {
                        EditorGUIUtility.PingObject(entry.Target);
                    }
                }

                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Melakukan validasi menyeluruh pada satu GameObject prefab level.
        /// </summary>
        /// <param name="levelGo">GameObject akar level yang diuji.</param>
        /// <returns>Daftar pesan hasil validasi.</returns>
        public static List<ValidationEntry> ValidateLevel(GameObject levelGo)
        {
            var list = new List<ValidationEntry>();
            if (levelGo == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Objek level bernilai null."));
                return list;
            }

            // 1. Periksa LevelRoot
            LevelRoot root = levelGo.GetComponent<LevelRoot>();
            if (root == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Akar level tidak memiliki komponen LevelRoot.", levelGo));
            }
            else
            {
                list.Add(new ValidationEntry(MessageType.Info, "Komponen LevelRoot ditemukan.", root));
            }

            // 2. Periksa Struktur 2D Tilemap & Deteksi Alur Lama (PRD v0.24, ARCHITECTURE 7.1 & 7.4)
            ValidateTilemapStructure(levelGo, list);

            // 3. Periksa StartPad
            StartPad[] startPads = levelGo.GetComponentsInChildren<StartPad>(true);
            if (startPads.Length == 0)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Level tidak memiliki StartPad.", levelGo));
            }
            else if (startPads.Length > 1)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"Level memiliki {startPads.Length} StartPad (harus tepat 1).", startPads[0]));
            }
            else
            {
                list.Add(new ValidationEntry(MessageType.Info, "Tepat 1 StartPad ditemukan.", startPads[0]));
            }

            // 3. Periksa LandingZone & LandingArea
            LandingZone[] landingZones = levelGo.GetComponentsInChildren<LandingZone>(true);
            if (landingZones.Length == 0)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Level tidak memiliki LandingZone.", levelGo));
            }
            else if (landingZones.Length > 1)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"Level memiliki {landingZones.Length} LandingZone (harus tepat 1).", landingZones[0]));
            }
            else
            {
                LandingZone zone = landingZones[0];
                list.Add(new ValidationEntry(MessageType.Info, "Tepat 1 LandingZone ditemukan.", zone));

                LandingArea area = zone.GetComponentInChildren<LandingArea>(true);
                if (area == null)
                {
                    list.Add(new ValidationEntry(MessageType.Error, "LandingZone tidak memiliki child LandingArea (trigger pendaratan).", zone));
                }
                else
                {
                    Collider2D areaCol = area.GetComponent<Collider2D>();
                    if (areaCol == null || !areaCol.isTrigger)
                    {
                        list.Add(new ValidationEntry(MessageType.Error, "LandingArea harus memiliki Collider2D dengan isTrigger = true.", area));
                    }
                    else
                    {
                        list.Add(new ValidationEntry(MessageType.Info, "LandingArea memiliki trigger collider yang sah.", area));
                    }
                }
            }

            // 4. Periksa Batas Level Frame (32 x 18 unit)
            float halfWidth = 16f;
            float halfHeight = 9f;
            LevelFrameConfig frameConfig = ControlSafeZoneGizmo.GetFrameConfig();
            if (frameConfig != null)
            {
                halfWidth = frameConfig.HalfWidth;
                halfHeight = frameConfig.HalfHeight;
            }

            Collider2D[] allColliders = levelGo.GetComponentsInChildren<Collider2D>(true);
            foreach (var col in allColliders)
            {
                Bounds b = col.bounds;
                if (b.min.x < -halfWidth - 0.5f || b.max.x > halfWidth + 0.5f ||
                    b.min.y < -halfHeight - 0.5f || b.max.y > halfHeight + 0.5f)
                {
                    list.Add(new ValidationEntry(MessageType.Warning, $"Collider '{col.name}' berada di luar Level Frame ({halfWidth * 2}x{halfHeight * 2}).", col));
                }
            }

            // 5. Periksa Tumpang Tindih dengan Control Safe Zone (PRD 9.1)
            if (startPads.Length == 1)
            {
                CheckSafeZoneOverlap(startPads[0].GetComponentInChildren<Collider2D>(), "StartPad", list);
            }
            if (landingZones.Length == 1)
            {
                CheckSafeZoneOverlap(landingZones[0].GetComponentInChildren<Collider2D>(), "LandingZone", list);
            }

            // 6. Periksa Elemen Puzzle: Box, BoxSpawnPad, SwitchPad, Door
            Box[] boxes = levelGo.GetComponentsInChildren<Box>(true);
            BoxSpawnPad[] spawnPads = levelGo.GetComponentsInChildren<BoxSpawnPad>(true);
            SwitchPad[] switchPads = levelGo.GetComponentsInChildren<SwitchPad>(true);
            Door[] doors = levelGo.GetComponentsInChildren<Door>(true);

            foreach (var box in boxes)
            {
                CheckSafeZoneOverlap(box.GetComponentInChildren<Collider2D>(), $"Box ({box.name})", list);
                BoxColorDefinition color = box.ColorDefinition;
                if (color == null)
                {
                    list.Add(new ValidationEntry(MessageType.Error, $"Box '{box.name}' tidak memiliki BoxColorDefinition.", box));
                    continue;
                }

                bool hasMatchingSpawnPad = false;
                foreach (var sp in spawnPads)
                {
                    if (sp.AcceptedColorType == color.ColorType || sp.AcceptedColorType == BoxColorType.Any)
                    {
                        hasMatchingSpawnPad = true;
                        break;
                    }
                }
                if (!hasMatchingSpawnPad)
                {
                    list.Add(new ValidationEntry(MessageType.Warning, $"Box '{box.name}' (Warna: {color.ColorName}) tidak memiliki BoxSpawnPad dengan warna sama.", box));
                }

                bool hasMatchingSwitch = false;
                foreach (var sp in switchPads)
                {
                    if (sp.AcceptedColorType == color.ColorType || sp.AcceptedColorType == BoxColorType.Any)
                    {
                        hasMatchingSwitch = true;
                        break;
                    }
                }
                if (!hasMatchingSwitch)
                {
                    list.Add(new ValidationEntry(MessageType.Warning, $"Box '{box.name}' (Warna: {color.ColorName}) tidak memiliki SwitchPad dengan warna sama.", box));
                }
            }

            foreach (var door in doors)
            {
                CheckSafeZoneOverlap(door.GetComponentInChildren<Collider2D>(), $"Door ({door.name})", list);
            }

            if (list.Count == 0 || !list.Exists(e => e.Type == MessageType.Error))
            {
                list.Add(new ValidationEntry(MessageType.Info, "Level lulus seluruh validasi utama!"));
            }

            return list;
        }

        /// <summary>
        /// Memeriksa kesesuaian struktur arsitektur 2D Tilemap (Grid, PlatformTilemap, BoundaryTilemap) sesuai PRD v0.24 & ARCHITECTURE 7.1, 7.4.
        /// </summary>
        private static void ValidateTilemapStructure(GameObject levelGo, List<ValidationEntry> list)
        {
            // A. Deteksi alur lama (Legacy)
            // 1. SpriteShape (jika package ada)
            System.Type spriteShapeType = System.Type.GetType("UnityEngine.U2D.SpriteShapeRenderer, Unity.2D.SpriteShape.Runtime");
            if (spriteShapeType != null)
            {
                Component spriteShape = levelGo.GetComponentInChildren(spriteShapeType);
                if (spriteShape != null)
                {
                    list.Add(new ValidationEntry(MessageType.Warning, $"Level masih memuat objek alur lama SpriteShape ('{spriteShape.gameObject.name}'). Migrasikan ke 2D Tilemap sesuai PRD v0.24 & ARCHITECTURE 7.1.", spriteShape));
                }
            }

            // 2. LevelArt (1280x720 / PPU 40)
            Transform levelArtChild = levelGo.transform.Find("LevelArt");
            if (levelArtChild != null)
            {
                list.Add(new ValidationEntry(MessageType.Warning, "Level masih memuat child 'LevelArt' (alur lama gambar penuh 1280x720 PPU 40). Migrasikan ke Unity 2D Tilemap.", levelArtChild));
            }

            // B. Deteksi Grid
            Grid grid = levelGo.GetComponentInChildren<Grid>(true);
            if (grid == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Level tidak memiliki komponen Grid untuk Unity 2D Tilemap (wajib ada untuk PlatformTilemap & BoundaryTilemap).", levelGo));
                return;
            }

            list.Add(new ValidationEntry(MessageType.Info, "Komponen Grid untuk 2D Tilemap ditemukan.", grid));

            // C. Periksa PlatformTilemap
            int platformLayer = LayerMask.NameToLayer("Platform");
            Transform platformTransform = null;
            Tilemap[] tilemaps = levelGo.GetComponentsInChildren<Tilemap>(true);
            foreach (var tm in tilemaps)
            {
                if (tm.gameObject.name.Contains("Platform") || (platformLayer != -1 && tm.gameObject.layer == platformLayer))
                {
                    platformTransform = tm.transform;
                    break;
                }
            }

            if (platformTransform == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Objek 'PlatformTilemap' tidak ditemukan di dalam Grid level.", grid));
            }
            else
            {
                ValidateTilemapLayer(platformTransform.gameObject, "Platform", platformLayer, list);
            }

            // D. Periksa BoundaryTilemap
            int boundaryLayer = LayerMask.NameToLayer("Boundary");
            Transform boundaryTransform = null;
            foreach (var tm in tilemaps)
            {
                if (tm.gameObject.name.Contains("Boundary") || (boundaryLayer != -1 && tm.gameObject.layer == boundaryLayer))
                {
                    boundaryTransform = tm.transform;
                    break;
                }
            }

            if (boundaryTransform == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, "Objek 'BoundaryTilemap' tidak ditemukan di dalam Grid level.", grid));
            }
            else
            {
                ValidateTilemapLayer(boundaryTransform.gameObject, "Boundary", boundaryLayer, list);
            }
        }

        private static void ValidateTilemapLayer(GameObject tmGo, string expectedName, int expectedLayer, List<ValidationEntry> list)
        {
            // 1. Layer check
            if (expectedLayer != -1 && tmGo.layer != expectedLayer)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"Layer '{tmGo.name}' adalah '{LayerMask.LayerToName(tmGo.layer)}', harus '{expectedName}'.", tmGo));
            }
            else
            {
                list.Add(new ValidationEntry(MessageType.Info, $"Layer '{tmGo.name}' sah ({expectedName}).", tmGo));
            }

            // 2. Tilemap & TilemapRenderer
            Tilemap tilemap = tmGo.GetComponent<Tilemap>();
            TilemapRenderer tmRenderer = tmGo.GetComponent<TilemapRenderer>();
            if (tilemap == null || tmRenderer == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"'{tmGo.name}' harus memiliki komponen Tilemap dan TilemapRenderer.", tmGo));
            }

            // 3. TilemapCollider2D
            TilemapCollider2D tmCol = tmGo.GetComponent<TilemapCollider2D>();
            if (tmCol == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"'{tmGo.name}' harus memiliki TilemapCollider2D.", tmGo));
            }
            else if (tmCol.compositeOperation != Collider2D.CompositeOperation.Merge)
            {
                list.Add(new ValidationEntry(MessageType.Warning, $"TilemapCollider2D pada '{tmGo.name}' disarankan menggunakan compositeOperation = Merge.", tmCol));
            }

            // 4. CompositeCollider2D
            CompositeCollider2D compCol = tmGo.GetComponent<CompositeCollider2D>();
            if (compCol == null)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"'{tmGo.name}' harus memiliki CompositeCollider2D untuk menyatukan geometri collision.", tmGo));
            }
            else if (compCol.geometryType != CompositeCollider2D.GeometryType.Polygons)
            {
                list.Add(new ValidationEntry(MessageType.Warning, $"CompositeCollider2D pada '{tmGo.name}' disarankan menggunakan GeometryType Polygons.", compCol));
            }

            // 5. Rigidbody2D Static
            Rigidbody2D rb = tmGo.GetComponent<Rigidbody2D>();
            if (rb == null || rb.bodyType != RigidbodyType2D.Static)
            {
                list.Add(new ValidationEntry(MessageType.Error, $"Rigidbody2D pada '{tmGo.name}' harus Static.", tmGo));
            }
        }

        private static void CheckSafeZoneOverlap(Collider2D col, string label, List<ValidationEntry> list)
        {
            if (col == null) return;
            if (ControlSafeZoneGizmo.OverlapsSafeZone(col.bounds, out string zoneName))
            {
                list.Add(new ValidationEntry(MessageType.Warning, $"Elemen penting '{label}' tumpang tindih dengan {zoneName}. Harap jauhkan dari tombol sentuh.", col));
            }
        }

        private void ValidateAllInCatalog()
        {
            results.Clear();
            string[] guids = AssetDatabase.FindAssets("t:LevelCatalog");
            if (guids == null || guids.Length == 0)
            {
                results.Add(new ValidationEntry(MessageType.Error, "LevelCatalog.asset tidak ditemukan."));
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(path);
            if (catalog == null || catalog.TotalLevels == 0)
            {
                results.Add(new ValidationEntry(MessageType.Warning, "LevelCatalog kosong."));
                return;
            }

            for (int i = 0; i < catalog.TotalLevels; i++)
            {
                LevelData data = catalog.GetLevelData(i);
                if (data == null) continue;

                results.Add(new ValidationEntry(MessageType.Info, $"=== Validasi Level {data.LevelNumber}: {data.LevelDisplayName} ===", data));
                if (data.LevelPrefab == null)
                {
                    results.Add(new ValidationEntry(MessageType.Error, $"Level {data.LevelNumber} tidak memiliki LevelPrefab.", data));
                }
                else
                {
                    results.AddRange(ValidateLevel(data.LevelPrefab));
                }
            }
        }
    }
}
