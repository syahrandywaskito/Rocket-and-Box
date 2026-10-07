using ProjectRocket.App;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectRocket.Editor.Setup
{
    /// <summary>
    /// Otomatisasi setup Unity Editor untuk mengonfigurasi LandingArea pada prefab LandingZone
    /// serta ControlSchemeDetector pada scene yang sedang aktif.
    /// </summary>
    public static class SetupLandingAreaAndControlScheme
    {
        private const string EventChannelPath = "Assets/_Project/Data/EventChannels/EC_ControlSchemeChanged.asset";
        private const string LandingZonePrefabPath = "Assets/_Project/Prefabs/LevelElements/LandingZone.prefab";
        private const string OnLandingZoneReachedChannelPath = "Assets/_Project/Data/EventChannels/OnLandingZoneReached.asset";

        [MenuItem("Project Rocket/Setup/Apply LandingZone & ControlScheme Setup")]
        public static void ExecuteSetup()
        {
            Debug.Log("[Setup] Memulai konfigurasi otomatis LandingZone & ControlScheme...");

            ControlSchemeEventChannel schemeChannel = EnsureControlSchemeEventChannel();
            SetupLandingZonePrefab();
            SetupActiveScene(schemeChannel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Setup] Sukses! Seluruh konfigurasi LandingZone dan ControlScheme telah terpasang.");
        }

        private static ControlSchemeEventChannel EnsureControlSchemeEventChannel()
        {
            ControlSchemeEventChannel channel = AssetDatabase.LoadAssetAtPath<ControlSchemeEventChannel>(EventChannelPath);
            if (channel == null)
            {
                channel = ScriptableObject.CreateInstance<ControlSchemeEventChannel>();
                AssetDatabase.CreateAsset(channel, EventChannelPath);
                Debug.Log($"[Setup] Dibuat asset event channel baru: {EventChannelPath}");
            }
            return channel;
        }

        private static void SetupLandingZonePrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(LandingZonePrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[Setup] Gagal memuat prefab di: {LandingZonePrefabPath}");
                return;
            }

            try
            {
                LandingZone landingZone = prefabRoot.GetComponent<LandingZone>();
                Transform childAreaTransform = prefabRoot.transform.Find("LandingArea");
                GameObject landingAreaGo;

                if (childAreaTransform != null)
                {
                    landingAreaGo = childAreaTransform.gameObject;
                }
                else
                {
                    landingAreaGo = new GameObject("LandingArea");
                    landingAreaGo.transform.SetParent(prefabRoot.transform, false);
                    landingAreaGo.transform.localPosition = Vector3.zero;
                    landingAreaGo.transform.localRotation = Quaternion.identity;
                    landingAreaGo.transform.localScale = Vector3.one;
                }

                // LandingArea harus berada di layer LandingZone (Safe Zone), bukan layer Default (0)
                landingAreaGo.layer = prefabRoot.layer;

                // Setup BoxCollider2D trigger di atas permukaan platform
                BoxCollider2D triggerCol = landingAreaGo.GetComponent<BoxCollider2D>();
                if (triggerCol == null)
                {
                    triggerCol = landingAreaGo.AddComponent<BoxCollider2D>();
                }
                triggerCol.isTrigger = true;
                // Platform tebal local 1 (skala y = 0.4), permukaan atas y = 0.5.
                // Area tinggi 1 unit world (2.5 local y). Center y = 0.5 + 1.25 = 1.75.
                triggerCol.size = new Vector2(1f, 2.5f);
                triggerCol.offset = new Vector2(0f, 1.75f);

                // Setup LandingArea component
                LandingArea landingArea = landingAreaGo.GetComponent<LandingArea>();
                if (landingArea == null)
                {
                    landingArea = landingAreaGo.AddComponent<LandingArea>();
                }

                SerializedObject areaSo = new SerializedObject(landingArea);
                SerializedProperty channelProp = areaSo.FindProperty("onLandingZoneReachedChannel");
                SerializedProperty layersProp = areaSo.FindProperty("rocketBodyLayers");

                VoidEventChannel winChannel = AssetDatabase.LoadAssetAtPath<VoidEventChannel>(OnLandingZoneReachedChannelPath);
                if (channelProp != null && winChannel != null)
                {
                    channelProp.objectReferenceValue = winChannel;
                }

                // Ambil layer mask roket dari LandingZone jika ada
                if (landingZone != null)
                {
                    SerializedObject lzSo = new SerializedObject(landingZone);
                    SerializedProperty lzLayers = lzSo.FindProperty("rocketBodyLayers");
                    if (layersProp != null && lzLayers != null)
                    {
                        layersProp.intValue = lzLayers.intValue;
                    }
                    SerializedProperty lzAreaProp = lzSo.FindProperty("landingArea");
                    if (lzAreaProp != null)
                    {
                        lzAreaProp.objectReferenceValue = landingArea;
                    }
                    lzSo.ApplyModifiedProperties();
                }

                areaSo.ApplyModifiedProperties();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, LandingZonePrefabPath);
                Debug.Log($"[Setup] Berhasil memperbarui prefab: {LandingZonePrefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void SetupActiveScene(ControlSchemeEventChannel schemeChannel)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            InputReader inputReader = Object.FindAnyObjectByType<InputReader>();
            if (inputReader == null)
            {
                Debug.LogWarning("[Setup] InputReader tidak ditemukan di scene saat ini.");
                return;
            }

            ControlSchemeDetector detector = inputReader.GetComponent<ControlSchemeDetector>();
            if (detector == null)
            {
                detector = inputReader.gameObject.AddComponent<ControlSchemeDetector>();
            }

            SerializedObject detectorSo = new SerializedObject(detector);
            SerializedProperty channelProp = detectorSo.FindProperty("controlSchemeChangedChannel");
            SerializedProperty readerProp = detectorSo.FindProperty("inputReader");

            if (channelProp != null)
            {
                channelProp.objectReferenceValue = schemeChannel;
            }
            if (readerProp != null)
            {
                readerProp.objectReferenceValue = inputReader;
            }

            detectorSo.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log($"[Setup] Berhasil memasang ControlSchemeDetector pada InputReader di scene: {activeScene.name}");
        }
    }
}
