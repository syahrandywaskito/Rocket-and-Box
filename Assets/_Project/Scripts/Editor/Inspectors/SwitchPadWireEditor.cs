using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor.Inspectors
{
    /// <summary>
    /// Custom Editor untuk SwitchPadWire yang menyediakan handle interaktif di Scene View
    /// untuk menggeser waypoints dan titik attach langsung dengan mouse, serta tombol helper di Inspector.
    /// </summary>
    [CustomEditor(typeof(SwitchPadWire))]
    public class SwitchPadWireEditor : UnityEditor.Editor
    {
        private SwitchPadWire wire;

        private void OnEnable()
        {
            wire = (SwitchPadWire)target;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Door Attachment (Y Axis Adjuster)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            float newDoorY = EditorGUILayout.FloatField("Door Offset Y", wire.DoorOffsetY);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(wire, "Adjust Door Offset Y");
                wire.DoorOffsetY = newDoorY;
                EditorUtility.SetDirty(wire);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Y = 0 (Center)"))
            {
                Undo.RecordObject(wire, "Reset Door Offset Y");
                wire.DoorOffsetY = 0f;
                EditorUtility.SetDirty(wire);
            }
            if (GUILayout.Button("Y +0.25"))
            {
                Undo.RecordObject(wire, "Nudge Door Offset Y Up");
                wire.DoorOffsetY += 0.25f;
                EditorUtility.SetDirty(wire);
            }
            if (GUILayout.Button("Y -0.25"))
            {
                Undo.RecordObject(wire, "Nudge Door Offset Y Down");
                wire.DoorOffsetY -= 0.25f;
                EditorUtility.SetDirty(wire);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField($"Manual Waypoints ({wire.Waypoints.Count} points)", EditorStyles.boldLabel);

            // Daftar waypoint individual dengan tombol Hapus dan Tambah
            for (int i = 0; i < wire.Waypoints.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Pt {i + 1}", GUILayout.Width(35));
                
                EditorGUI.BeginChangeCheck();
                Vector2 pt = EditorGUILayout.Vector2Field("", wire.Waypoints[i]);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(wire, $"Change Waypoint {i + 1}");
                    wire.Waypoints[i] = pt;
                    wire.UpdateWireGeometry();
                    EditorUtility.SetDirty(wire);
                }

                // Tombol Sisip Waypoint setelah titik ini
                if (GUILayout.Button("+", GUILayout.Width(25)))
                {
                    Undo.RecordObject(wire, $"Insert Waypoint After {i + 1}");
                    Vector2 nextPos = (i + 1 < wire.Waypoints.Count) 
                        ? (wire.Waypoints[i] + wire.Waypoints[i + 1]) * 0.5f 
                        : wire.Waypoints[i] + new Vector2(0.5f, 0f);
                    wire.InsertWaypoint(i + 1, nextPos);
                    EditorUtility.SetDirty(wire);
                    break;
                }

                // Tombol Hapus Waypoint ini
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f, 1f);
                if (GUILayout.Button("X", GUILayout.Width(25)))
                {
                    Undo.RecordObject(wire, $"Remove Waypoint {i + 1}");
                    wire.RemoveWaypoint(i);
                    EditorUtility.SetDirty(wire);
                    GUI.backgroundColor = Color.white;
                    break;
                }
                GUI.backgroundColor = Color.white;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Add Waypoint at End"))
            {
                Undo.RecordObject(wire, "Add Waypoint");
                Vector2 newPt = wire.Waypoints.Count > 0 
                    ? wire.Waypoints[wire.Waypoints.Count - 1] + new Vector2(0.5f, 0f)
                    : new Vector2(0f, -1f);
                wire.AddWaypoint(newPt);
                EditorUtility.SetDirty(wire);
            }

            if (GUILayout.Button("+ Add Waypoint Near Door"))
            {
                Undo.RecordObject(wire, "Add Waypoint Near Door");
                Vector3 doorPos = wire.GetDoorAttachWorldPosition();
                Vector3 padPos = wire.GetPadBaseWorldPosition();
                Vector2 nearDoorOffset = new Vector2(doorPos.x - padPos.x, (doorPos.y - padPos.y) * 0.5f);
                wire.AddWaypoint(nearDoorOffset);
                EditorUtility.SetDirty(wire);
            }
            EditorGUILayout.EndHorizontal();

            if (wire.Waypoints.Count > 0 && GUILayout.Button("Clear All Waypoints"))
            {
                if (EditorUtility.DisplayDialog("Clear Waypoints", "Yakin ingin menghapus seluruh waypoint belokan?", "Ya", "Batal"))
                {
                    Undo.RecordObject(wire, "Clear Waypoints");
                    wire.ClearWaypoints();
                    EditorUtility.SetDirty(wire);
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Wire Utilities", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Find Matching Door"))
            {
                Undo.RecordObject(wire, "Find Matching Door");
                wire.FindMatchingDoor();
                wire.UpdateWireGeometry();
                EditorUtility.SetDirty(wire);
            }

            if (GUILayout.Button("Refresh Color & Geometry"))
            {
                Undo.RecordObject(wire, "Refresh Wire");
                wire.UpdateWireColor();
                wire.UpdateWireGeometry();
                EditorUtility.SetDirty(wire);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void OnSceneGUI()
        {
            if (wire == null) return;

            // 1. Handle interaktif untuk titik tempel Door (skala 1:1 murni world unit)
            Vector3 doorEndPos = wire.GetDoorAttachWorldPosition();
            EditorGUI.BeginChangeCheck();
            Handles.color = Color.green;
            Vector3 newDoorEndPos = Handles.PositionHandle(doorEndPos, Quaternion.identity);
            Handles.Label(doorEndPos + Vector3.up * 0.2f, $"Door Point (Y: {wire.DoorOffsetY:F2})");

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(wire, "Move Door Attach Point");
                Vector3 basePos = wire.GetDoorBaseWorldPosition();
                wire.DoorAttachOffset = new Vector2(newDoorEndPos.x - basePos.x, newDoorEndPos.y - basePos.y);
                EditorUtility.SetDirty(wire);
            }

            // 2. Handle interaktif untuk titik tempel SwitchPad
            Vector3 padStartPos = wire.GetPadAttachWorldPosition();
            EditorGUI.BeginChangeCheck();
            Handles.color = new Color(1f, 0.5f, 0f, 1f); // Orange
            Vector3 newPadStartPos = Handles.PositionHandle(padStartPos, Quaternion.identity);
            Handles.Label(padStartPos + Vector3.down * 0.2f, "Pad Start Point");

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(wire, "Move Pad Attach Point");
                Vector3 padBase = wire.GetPadBaseWorldPosition();
                wire.PadAttachOffset = new Vector2(newPadStartPos.x - padBase.x, newPadStartPos.y - padBase.y);
                EditorUtility.SetDirty(wire);
            }

            // 3. Handle untuk setiap waypoint di Scene View (skala 1:1 murni world unit, tidak terdistorsi localScale)
            for (int i = 0; i < wire.Waypoints.Count; i++)
            {
                Vector3 worldPt = wire.GetWaypointWorldPosition(i);

                EditorGUI.BeginChangeCheck();
                Handles.color = Color.cyan;
                Vector3 newWorldPt = Handles.PositionHandle(worldPt, Quaternion.identity);

                Handles.Label(worldPt + Vector3.up * 0.18f, $"Waypoint {i + 1}\n({wire.Waypoints[i].x:F2}, {wire.Waypoints[i].y:F2})");

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(wire, $"Move Waypoint {i + 1}");
                    wire.SetWaypointWorldPosition(i, newWorldPt);
                    EditorUtility.SetDirty(wire);
                }
            }
        }
    }
}
