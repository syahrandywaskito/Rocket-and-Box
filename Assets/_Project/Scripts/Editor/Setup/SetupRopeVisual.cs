using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using ProjectRocket.Presentation.Visual;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Setup
{
    /// <summary>
    /// Alat otomatisasi satu klik untuk membuat asset ScriptableObject tali dan mengonfigurasi komponen RopeVisual pada prefab Rocket.
    /// Menu: Tools/Rocket/Setup/Setup Rope Assets and Prefab
    /// </summary>
    public static class SetupRopeVisual
    {
        private const string EventChannelsPath = "Assets/_Project/Data/EventChannels";
        private const string ConfigPath = "Assets/_Project/Data/Config";
        private const string RocketPrefabPath = "Assets/_Project/Prefabs/Rocket/Rocket.prefab";

        [MenuItem("Tools/Rocket/Setup/Setup Rope Assets and Prefab", false, 50)]
        public static void ExecuteSetup()
        {
            // 1. Buat / Muat Asset OnBoxGrabbed
            string onBoxGrabbedPath = $"{EventChannelsPath}/OnBoxGrabbed.asset";
            RopeAnchorsEventChannel onBoxGrabbedChannel = AssetDatabase.LoadAssetAtPath<RopeAnchorsEventChannel>(onBoxGrabbedPath);
            if (onBoxGrabbedChannel == null)
            {
                onBoxGrabbedChannel = ScriptableObject.CreateInstance<RopeAnchorsEventChannel>();
                AssetDatabase.CreateAsset(onBoxGrabbedChannel, onBoxGrabbedPath);
                Debug.Log($"[SetupRopeVisual] Dibuat asset: {onBoxGrabbedPath}");
            }

            // 2. Buat / Muat Asset OnBoxReleased
            string onBoxReleasedPath = $"{EventChannelsPath}/OnBoxReleased.asset";
            VoidEventChannel onBoxReleasedChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>(onBoxReleasedPath);
            if (onBoxReleasedChannel == null)
            {
                onBoxReleasedChannel = ScriptableObject.CreateInstance<VoidEventChannel>();
                AssetDatabase.CreateAsset(onBoxReleasedChannel, onBoxReleasedPath);
                Debug.Log($"[SetupRopeVisual] Dibuat asset: {onBoxReleasedPath}");
            }

            // 3. Buat / Muat Asset RopeConfig
            string ropeConfigPath = $"{ConfigPath}/RopeConfig.asset";
            RopeConfig ropeConfig = AssetDatabase.LoadAssetAtPath<RopeConfig>(ropeConfigPath);
            if (ropeConfig == null)
            {
                ropeConfig = ScriptableObject.CreateInstance<RopeConfig>();
                AssetDatabase.CreateAsset(ropeConfig, ropeConfigPath);
                Debug.Log($"[SetupRopeVisual] Dibuat asset: {ropeConfigPath}");
            }

            AssetDatabase.SaveAssets();

            // 4. Konfigurasi Rocket.prefab
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(RocketPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[SetupRopeVisual] Gagal memuat prefab dari: {RocketPrefabPath}");
                return;
            }

            try
            {
                // Sambungkan channel ke BoxAttachment
                BoxAttachment boxAttachment = prefabRoot.GetComponentInChildren<BoxAttachment>(true);
                if (boxAttachment != null)
                {
                    SerializedObject soAttachment = new SerializedObject(boxAttachment);
                    soAttachment.FindProperty("onBoxGrabbedChannel").objectReferenceValue = onBoxGrabbedChannel;
                    soAttachment.FindProperty("onBoxReleasedChannel").objectReferenceValue = onBoxReleasedChannel;
                    soAttachment.ApplyModifiedProperties();
                    Debug.Log("[SetupRopeVisual] Channel berhasil disambungkan ke BoxAttachment di Rocket.prefab.");
                }

                // Cari atau buat child GameObject RopeVisual
                Transform ropeChild = prefabRoot.transform.Find("RopeVisual");
                if (ropeChild == null)
                {
                    GameObject ropeGo = new GameObject("RopeVisual");
                    ropeGo.transform.SetParent(prefabRoot.transform, false);
                    ropeChild = ropeGo.transform;
                }

                LineRenderer lineRenderer = ropeChild.GetComponent<LineRenderer>();
                if (lineRenderer == null)
                {
                    lineRenderer = ropeChild.gameObject.AddComponent<LineRenderer>();
                }

                // Konfigurasi material sprite unlit default untuk LineRenderer
                Material lineMat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
                if (lineMat == null)
                {
                    lineMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                }
                if (lineMat != null)
                {
                    lineRenderer.sharedMaterial = lineMat;
                }

                lineRenderer.useWorldSpace = true;
                lineRenderer.alignment = LineAlignment.TransformZ;
                lineRenderer.sortingOrder = 5;

                RopeVisual ropeVisual = ropeChild.GetComponent<RopeVisual>();
                if (ropeVisual == null)
                {
                    ropeVisual = ropeChild.gameObject.AddComponent<RopeVisual>();
                }

                SerializedObject soRope = new SerializedObject(ropeVisual);
                soRope.FindProperty("config").objectReferenceValue = ropeConfig;
                soRope.FindProperty("onBoxGrabbedChannel").objectReferenceValue = onBoxGrabbedChannel;
                soRope.FindProperty("onBoxReleasedChannel").objectReferenceValue = onBoxReleasedChannel;
                soRope.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, RocketPrefabPath);
                Debug.Log($"[SetupRopeVisual] Komponen RopeVisual berhasil dikonfigurasi pada: {RocketPrefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SetupRopeVisual] SETUP SELESAI!");
        }
    }
}
