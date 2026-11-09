using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Setup
{
    /// <summary>
    /// Utility setup otomatis untuk menambahkan LineRenderer dan SwitchPadWire pada SwitchPad.prefab dan level.
    /// </summary>
    public static class SetupSwitchPadWire
    {
        private const string SwitchPadPrefabPath = "Assets/_Project/Prefabs/LevelElements/SwitchPad.prefab";
        private const string WireMaterialPath = "Assets/_Project/Art/Materials/M_SwitchPadWire.mat";
        private const string Level03PrefabPath = "Assets/_Project/Prefabs/Levels/Level_03.prefab";

        [MenuItem("Tools/Setup/Add Wire to SwitchPad Prefab")]
        public static void SetupWireOnPrefab()
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(SwitchPadPrefabPath);
            try
            {
                Material wireMat = AssetDatabase.LoadAssetAtPath<Material>(WireMaterialPath);

                // Tambahkan LineRenderer jika belum ada
                LineRenderer lr = prefab.GetComponent<LineRenderer>();
                if (lr == null)
                {
                    lr = prefab.AddComponent<LineRenderer>();
                }

                lr.useWorldSpace = true;
                lr.sortingLayerName = "Default";
                lr.sortingOrder = 0; // Di belakang pad (pad order 5) dan di belakang pintu (door order 1)
                lr.startWidth = 0.22f;
                lr.endWidth = 0.22f;
                lr.numCornerVertices = 3;
                lr.numCapVertices = 2;
                lr.textureMode = LineTextureMode.Stretch;
                if (wireMat != null)
                {
                    lr.sharedMaterial = wireMat;
                }

                // Tambahkan SwitchPadWire jika belum ada
                SwitchPadWire wire = prefab.GetComponent<SwitchPadWire>();
                if (wire == null)
                {
                    wire = prefab.AddComponent<SwitchPadWire>();
                }

                SerializedObject wireSo = new SerializedObject(wire);
                wireSo.FindProperty("wireMaterial").objectReferenceValue = wireMat;
                wireSo.FindProperty("wireWidth").floatValue = 0.22f;
                wireSo.FindProperty("outlineThickness").floatValue = 0.25f;
                wireSo.FindProperty("outlineColor").colorValue = new Color32(20, 10, 52, 255);
                wireSo.FindProperty("sortingOrder").intValue = 0;
                wireSo.FindProperty("padAttachOffset").vector2Value = new Vector2(0f, -0.2f);
                wireSo.FindProperty("lockWireAnchorInPlayMode").boolValue = true;
                wireSo.ApplyModifiedProperties();

                EditorUtility.SetDirty(lr);
                EditorUtility.SetDirty(wire);

                PrefabUtility.SaveAsPrefabAsset(prefab, SwitchPadPrefabPath);
                Debug.Log("[SetupSwitchPadWire] Berhasil memasang LineRenderer & SwitchPadWire pada SwitchPad.prefab!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        [MenuItem("Tools/Setup/Configure Level 03 Wire to Door")]
        public static void ConfigureLevel03Wire()
        {
            GameObject level = PrefabUtility.LoadPrefabContents(Level03PrefabPath);
            try
            {
                SwitchPad switchPad = level.GetComponentInChildren<SwitchPad>(true);
                Door door = level.GetComponentInChildren<Door>(true);

                if (switchPad == null || door == null)
                {
                    Debug.LogWarning("[SetupSwitchPadWire] SwitchPad atau Door tidak ditemukan di Level_03!");
                    return;
                }

                SwitchPadWire wire = switchPad.GetComponent<SwitchPadWire>();
                if (wire == null)
                {
                    wire = switchPad.gameObject.AddComponent<SwitchPadWire>();
                }

                SerializedObject wireSo = new SerializedObject(wire);
                wireSo.FindProperty("targetDoor").objectReferenceValue = door;
                wireSo.FindProperty("wireWidth").floatValue = 0.22f;
                
                // Atur waypoint belokan rapi di Level 03
                var waypointsProp = wireSo.FindProperty("waypoints");
                waypointsProp.ClearArray();

                // Hitung posisi relatif SwitchPad ke Door
                Vector3 padPos = switchPad.transform.position;
                Vector3 doorPos = door.transform.position;

                // Offset murni dalam world units (skala 1:1, tidak terdistorsi oleh scale SwitchPad 0.3)
                // Dari pad (0, 0) -> turun ke bawah (0, -1.2) -> geser horizontal ke arah pintu (doorPos.x - padPos.x, -1.2) -> naik/turun ke pintu
                Vector2 wp1 = new Vector2(0f, -1.2f);
                Vector2 wp2 = new Vector2(doorPos.x - padPos.x, -1.2f);

                waypointsProp.InsertArrayElementAtIndex(0);
                waypointsProp.GetArrayElementAtIndex(0).vector2Value = wp1;
                waypointsProp.InsertArrayElementAtIndex(1);
                waypointsProp.GetArrayElementAtIndex(1).vector2Value = wp2;

                wireSo.FindProperty("doorAttachOffset").vector2Value = Vector2.zero;
                wireSo.ApplyModifiedProperties();

                LineRenderer lr = switchPad.GetComponent<LineRenderer>();
                if (lr != null)
                {
                    Color padColor = switchPad.GetCurrentModulateColor();
                    Gradient grad = new Gradient();
                    grad.SetKeys(
                        new GradientColorKey[] { new GradientColorKey(padColor, 0f), new GradientColorKey(padColor, 1f) },
                        new GradientAlphaKey[] { new GradientAlphaKey(padColor.a, 0f), new GradientAlphaKey(padColor.a, 1f) }
                    );
                    lr.colorGradient = grad;
                    lr.startWidth = 0.22f;
                    lr.endWidth = 0.22f;
                    lr.sortingOrder = 0;
                    EditorUtility.SetDirty(lr);
                }

                wire.UpdateWireColor();
                wire.UpdateWireGeometry();

                EditorUtility.SetDirty(wire);
                EditorUtility.SetDirty(switchPad.gameObject);

                PrefabUtility.SaveAsPrefabAsset(level, Level03PrefabPath);
                Debug.Log("[SetupSwitchPadWire] Berhasil mengonfigurasi kabel SwitchPad ke Door di Level_03.prefab!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(level);
            }
        }
    }
}
