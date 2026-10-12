using System.Collections.Generic;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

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
            EditorGUILayout.HelpBox("Memeriksa kelengkapan LevelRoot, StartPad, LandingZone (child LandingArea), batas Level Frame, Control Safe Zone, dan relasi Box/Pad/Pintu.", UnityEditor.MessageType.Info);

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

            // 2. Periksa StartPad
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

            // 6. Periksa Elemen Puzzle: Box, HomePad, SwitchPad, Door
            Box[] boxes = levelGo.GetComponentsInChildren<Box>(true);
            HomePad[] homePads = levelGo.GetComponentsInChildren<HomePad>(true);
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

                bool hasMatchingHome = false;
                foreach (var hp in homePads)
                {
                    if (hp.AcceptedColor == color) { hasMatchingHome = true; break; }
                }
                if (!hasMatchingHome)
                {
                    list.Add(new ValidationEntry(MessageType.Warning, $"Box '{box.name}' (Warna: {color.ColorName}) tidak memiliki HomePad dengan warna sama.", box));
                }

                bool hasMatchingSwitch = false;
                foreach (var sp in switchPads)
                {
                    if (sp.AcceptedColor == color) { hasMatchingSwitch = true; break; }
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
