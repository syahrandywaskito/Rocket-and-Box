using UnityEditor;
using UnityEngine;
using ProjectRocket.Presentation.UI;

namespace ProjectRocket.Editor.Presentation.UI
{
    [CustomEditor(typeof(ScreenRouter))]
    public class ScreenRouterEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            ScreenRouter router = (ScreenRouter)target;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Editor Screen Switcher", EditorStyles.boldLabel);

            MainMenuEditorScreen current = router.ActiveEditorScreen;

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = current == MainMenuEditorScreen.MainMenu ? new Color(0.4f, 1f, 0.4f) : Color.white;
            if (GUILayout.Button("MainMenu Screen", GUILayout.Height(32)))
            {
                Undo.RecordObject(router, "Switch to MainMenu Screen");
                router.ApplyEditorScreen(MainMenuEditorScreen.MainMenu);
                EditorUtility.SetDirty(router.gameObject);
            }

            GUI.backgroundColor = current == MainMenuEditorScreen.SelectLevel ? new Color(0.4f, 1f, 0.4f) : Color.white;
            if (GUILayout.Button("SelectLevel Screen", GUILayout.Height(32)))
            {
                Undo.RecordObject(router, "Switch to SelectLevel Screen");
                router.ApplyEditorScreen(MainMenuEditorScreen.SelectLevel);
                EditorUtility.SetDirty(router.gameObject);
            }

            EditorGUILayout.EndHorizontal();

            GUI.backgroundColor = Color.white;
            EditorGUILayout.Space(8);

            DrawDefaultInspector();
        }
    }
}
