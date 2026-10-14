using ProjectRocket.App;
using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Editor.Tools
{
    /// <summary>
    /// Tool editor untuk memasang tiga tombol kontrol sentuh (Thrust, Belok Kiri, Belok Kanan) ke UICanvas di Game.unity
    /// lengkap dengan referensi event channel (PRD 9.1). Aman dijalankan berulang (idempoten).
    /// </summary>
    public static class TouchControlsSetupTool
    {
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string CanvasName = "UICanvas";
        private const string RootName = "TouchControls";

        [MenuItem("Tools/Project Rocket/Setup Touch Controls (Game Scene)", priority = 41)]
        public static void SetupTouchControls()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            }

            Canvas canvas = FindCanvas();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Touch Controls", $"'{CanvasName}' tidak ditemukan di Game.unity.", "OK");
                return;
            }

            // Ambil channel dari komponen yang sudah ada di scene agar referensi pasti benar.
            InputReader inputReader = Object.FindAnyObjectByType<InputReader>();
            ControlSchemeDetector detector = Object.FindAnyObjectByType<ControlSchemeDetector>();
            RocketControlInputEventChannel touchChannel = ReadRef<RocketControlInputEventChannel>(inputReader, "touchInputChannel");
            ControlSchemeEventChannel schemeChannel = ReadRef<ControlSchemeEventChannel>(detector, "controlSchemeChangedChannel");

            if (touchChannel == null || schemeChannel == null)
            {
                EditorUtility.DisplayDialog("Touch Controls",
                    "Channel belum lengkap: pastikan InputReader.touchInputChannel dan ControlSchemeDetector.controlSchemeChangedChannel terisi di Game.unity.", "OK");
                return;
            }

            Transform old = canvas.transform.Find(RootName);
            if (old != null)
            {
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            // Root (selalu aktif, memegang TouchButtonsUI) -> SafeArea (di-toggle) -> 3 tombol.
            GameObject root = CreateRect(RootName, canvas.transform);
            Stretch(root.GetComponent<RectTransform>());

            GameObject safeArea = CreateRect("SafeArea", root.transform);
            Stretch(safeArea.GetComponent<RectTransform>());

            VirtualTouchButton thrust = CreateButton("ThrustButton", "THRUST", safeArea.transform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(220f, 220f));
            VirtualTouchButton left = CreateButton("TurnLeftButton", "<", safeArea.transform, new Vector2(1f, 0f), new Vector2(-260f, 40f), new Vector2(180f, 180f));
            VirtualTouchButton right = CreateButton("TurnRightButton", ">", safeArea.transform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(180f, 180f));

            TouchButtonsUI ui = root.AddComponent<TouchButtonsUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("onTouchInputChangedChannel").objectReferenceValue = touchChannel;
            so.FindProperty("onControlSchemeChangedChannel").objectReferenceValue = schemeChannel;
            so.FindProperty("thrustButton").objectReferenceValue = thrust;
            so.FindProperty("turnLeftButton").objectReferenceValue = left;
            so.FindProperty("turnRightButton").objectReferenceValue = right;
            so.FindProperty("safeAreaRect").objectReferenceValue = safeArea.GetComponent<RectTransform>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Taruh tepat setelah HudScreen agar di bawah popup / transisi.
            Transform hud = canvas.transform.Find("HudScreen");
            root.transform.SetSiblingIndex(hud != null ? hud.GetSiblingIndex() + 1 : 0);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("[TouchControlsSetupTool] TouchControls terpasang di UICanvas. Tes: set ControlSchemeDetector ke ForceTouch.");
        }

        private static Canvas FindCanvas()
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.name == CanvasName)
                {
                    return c;
                }
            }
            return null;
        }

        private static T ReadRef<T>(Object owner, string field) where T : Object
        {
            if (owner == null)
            {
                return null;
            }
            SerializedProperty p = new SerializedObject(owner).FindProperty(field);
            return p != null ? p.objectReferenceValue as T : null;
        }

        private static GameObject CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static VirtualTouchButton CreateButton(string name, string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateRect(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            img.color = new Color(1f, 1f, 1f, 0.35f);
            img.raycastTarget = true;

            VirtualTouchButton btn = go.AddComponent<VirtualTouchButton>();
            SerializedObject bso = new SerializedObject(btn);
            bso.FindProperty("buttonImage").objectReferenceValue = img;
            bso.ApplyModifiedPropertiesWithoutUndo();

            GameObject textGo = CreateRect("Label", go.transform);
            Stretch(textGo.GetComponent<RectTransform>());
            TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = label.Length > 1 ? 32f : 72f;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            return btn;
        }
    }
}
