using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor
{
    /// <summary>
    /// Menggambar visualisasi gizmo Level Frame (32 x 18 unit) dan Control Safe Zone di Scene view (termasuk Prefab Mode).
    /// </summary>
    public static class LevelFrameGizmo
    {
        /// <summary>Cache asset konfigurasi frame untuk menghindari pencarian berulang pada setiap render gizmo.</summary>
        private static LevelFrameConfig cachedConfig;

        /// <summary>
        /// Menggambar garis kotak frame dan area aman tombol sentuh saat LevelRoot aktif di Scene view atau Prefab Mode.
        /// </summary>
        /// <param name="levelRoot">Komponen LevelRoot target di scene atau prefab.</param>
        /// <param name="gizmoType">Tipe seleksi gizmo di Editor.</param>
        [DrawGizmo(GizmoType.InSelectionHierarchy | GizmoType.NotInSelectionHierarchy | GizmoType.Pickable)]
        public static void DrawLevelFrame(LevelRoot levelRoot, GizmoType gizmoType)
        {
            if (levelRoot == null)
            {
                return;
            }

            LevelFrameConfig config = GetFrameConfig();
            float halfWidth = config != null ? config.HalfWidth : 16f;
            float halfHeight = config != null ? config.HalfHeight : 9f;
            float totalWidth = halfWidth * 2f;
            float totalHeight = halfHeight * 2f;

            Vector3 center = Vector3.zero;

            // 1. Gambar kotak terluar Level Frame (Cyan)
            Gizmos.color = new Color(0f, 1f, 1f, 0.85f);
            Gizmos.DrawWireCube(center, new Vector3(totalWidth, totalHeight, 0.05f));

            // 2. Gambar garis silang titik pusat (0,0) (Abu-abu halus)
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawLine(new Vector3(-halfWidth, 0f, 0f), new Vector3(halfWidth, 0f, 0f));
            Gizmos.DrawLine(new Vector3(0f, -halfHeight, 0f), new Vector3(0f, halfHeight, 0f));

            // 3. Gambar Control Safe Zone (PRD 7.5 & 9.1: Kiri-bawah ~6.4 x 6.3 unit, Kanan-bawah ~9.6 x 6.3 unit)
            Vector2 safeZoneThrust = config != null ? config.SafeZoneThrustSize : new Vector2(6.4f, 6.3f);
            Vector2 safeZoneTurn = config != null ? config.SafeZoneTurnSize : new Vector2(9.6f, 6.3f);

            // Safe Zone Kiri-Bawah (Thrust)
            Vector3 thrustCenter = new Vector3(-halfWidth + (safeZoneThrust.x * 0.5f), -halfHeight + (safeZoneThrust.y * 0.5f), 0f);
            DrawSafeZone(thrustCenter, safeZoneThrust, "Safe Zone (Thrust)");

            // Safe Zone Kanan-Bawah (Turn)
            Vector3 turnCenter = new Vector3(halfWidth - (safeZoneTurn.x * 0.5f), -halfHeight + (safeZoneTurn.y * 0.5f), 0f);
            DrawSafeZone(turnCenter, safeZoneTurn, "Safe Zone (Turn)");

            // Label Informasi di Pojok Kiri Atas Frame
            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = new Color(0f, 1f, 1f, 0.9f);
            labelStyle.fontSize = 11;
            labelStyle.fontStyle = FontStyle.Bold;

            Handles.Label(new Vector3(-halfWidth + 0.5f, halfHeight - 0.5f, 0f), $"Level Frame: {totalWidth:F0} x {totalHeight:F0} Units (1280x720)", labelStyle);
        }

        /// <summary>
        /// Menggambar satu area kotak Safe Zone dengan warna transparan peringatan dan garis batas.
        /// </summary>
        /// <param name="zoneCenter">Pusat kotak safe zone.</param>
        /// <param name="zoneSize">Dimensi lebar dan tinggi safe zone.</param>
        /// <param name="label">Teks keterangan safe zone.</param>
        private static void DrawSafeZone(Vector3 zoneCenter, Vector2 zoneSize, string label)
        {
            // Kotak terisi semi-transparan (Merah/Oranye lembut)
            Handles.color = new Color(1f, 0.35f, 0.1f, 0.12f);
            Handles.DrawSolidRectangleWithOutline(
                new Rect(zoneCenter.x - (zoneSize.x * 0.5f), zoneCenter.y - (zoneSize.y * 0.5f), zoneSize.x, zoneSize.y),
                new Color(1f, 0.35f, 0.1f, 0.12f),
                new Color(1f, 0.35f, 0.1f, 0.6f)
            );

            // Label keterangan
            GUIStyle zoneLabelStyle = new GUIStyle();
            zoneLabelStyle.normal.textColor = new Color(1f, 0.5f, 0.2f, 0.8f);
            zoneLabelStyle.fontSize = 10;
            Handles.Label(zoneCenter, label, zoneLabelStyle);
        }

        /// <summary>
        /// Mengambil atau mencari asset LevelFrameConfig di database asset.
        /// </summary>
        /// <returns>Instance LevelFrameConfig jika ditemukan.</returns>
        private static LevelFrameConfig GetFrameConfig()
        {
            if (cachedConfig != null)
            {
                return cachedConfig;
            }

            string[] guids = AssetDatabase.FindAssets("t:LevelFrameConfig");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                cachedConfig = AssetDatabase.LoadAssetAtPath<LevelFrameConfig>(path);
            }

            return cachedConfig;
        }
    }
}
