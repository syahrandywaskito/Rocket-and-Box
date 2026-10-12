using ProjectRocket.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor
{
    /// <summary>
    /// Menyediakan visualisasi dan kalkulasi Control Safe Zone di Scene view (ARCHITECTURE 7.5, PRD 7.5 & 9.1).
    /// Safe Zone: Kiri-bawah (~6.4 x 6.3 unit untuk Thrust) dan Kanan-bawah (~9.6 x 6.3 unit untuk Turn).
    /// </summary>
    public static class ControlSafeZoneGizmo
    {
        private static LevelFrameConfig cachedConfig;

        /// <summary>
        /// Mengambil referensi LevelFrameConfig aktif dari database asset.
        /// </summary>
        /// <returns>Asset LevelFrameConfig jika tersedia.</returns>
        public static LevelFrameConfig GetFrameConfig()
        {
            if (cachedConfig != null)
            {
                return cachedConfig;
            }

            string[] guids = AssetDatabase.FindAssets("t:LevelFrameConfig");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                cachedConfig = AssetDatabase.LoadAssetAtPath<LevelFrameConfig>(path);
            }

            return cachedConfig;
        }

        /// <summary>
        /// Menghitung Rect dunia untuk Control Safe Zone tombol Thrust (kiri-bawah).
        /// </summary>
        /// <param name="config">Konfigurasi LevelFrameConfig.</param>
        /// <returns>Rect batas area Safe Zone Thrust.</returns>
        public static Rect GetThrustSafeZoneRect(LevelFrameConfig config = null)
        {
            LevelFrameConfig cfg = config ?? GetFrameConfig();
            float halfWidth = cfg != null ? cfg.HalfWidth : 16f;
            float halfHeight = cfg != null ? cfg.HalfHeight : 9f;
            Vector2 size = cfg != null ? cfg.SafeZoneThrustSize : new Vector2(6.4f, 6.3f);

            return new Rect(-halfWidth, -halfHeight, size.x, size.y);
        }

        /// <summary>
        /// Menghitung Rect dunia untuk Control Safe Zone tombol Belok/Turn (kanan-bawah).
        /// </summary>
        /// <param name="config">Konfigurasi LevelFrameConfig.</param>
        /// <returns>Rect batas area Safe Zone Turn.</returns>
        public static Rect GetTurnSafeZoneRect(LevelFrameConfig config = null)
        {
            LevelFrameConfig cfg = config ?? GetFrameConfig();
            float halfWidth = cfg != null ? cfg.HalfWidth : 16f;
            float halfHeight = cfg != null ? cfg.HalfHeight : 9f;
            Vector2 size = cfg != null ? cfg.SafeZoneTurnSize : new Vector2(9.6f, 6.3f);

            return new Rect(halfWidth - size.x, -halfHeight, size.x, size.y);
        }

        /// <summary>
        /// Memeriksa apakah suatu posisi atau bounds objek berada di dalam salah satu Control Safe Zone.
        /// </summary>
        /// <param name="bounds">Bounds objek yang diuji.</param>
        /// <param name="zoneName">Nama zona yang tumpang tindih (jika ada).</param>
        /// <returns>True jika objek tumpang tindih dengan area safe zone tombol sentuh.</returns>
        public static bool OverlapsSafeZone(Bounds bounds, out string zoneName)
        {
            Rect thrustRect = GetThrustSafeZoneRect();
            Rect turnRect = GetTurnSafeZoneRect();

            Rect objRect = new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);

            if (thrustRect.Overlaps(objRect))
            {
                zoneName = "Thrust Safe Zone (Kiri-Bawah)";
                return true;
            }

            if (turnRect.Overlaps(objRect))
            {
                zoneName = "Turn Safe Zone (Kanan-Bawah)";
                return true;
            }

            zoneName = string.Empty;
            return false;
        }

        /// <summary>
        /// Menggambar visualisasi kedua Safe Zone di Scene view dengan outline dan label.
        /// </summary>
        public static void DrawSafeZones()
        {
            Rect thrustRect = GetThrustSafeZoneRect();
            Rect turnRect = GetTurnSafeZoneRect();

            Color fillColor = new Color(1f, 0.35f, 0.1f, 0.12f);
            Color outlineColor = new Color(1f, 0.35f, 0.1f, 0.7f);

            Handles.DrawSolidRectangleWithOutline(thrustRect, fillColor, outlineColor);
            Handles.DrawSolidRectangleWithOutline(turnRect, fillColor, outlineColor);

            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = new Color(1f, 0.5f, 0.2f, 0.85f);
            labelStyle.fontSize = 10;
            labelStyle.fontStyle = FontStyle.Bold;

            Handles.Label(thrustRect.center, "Safe Zone (Thrust)", labelStyle);
            Handles.Label(turnRect.center, "Safe Zone (Turn)", labelStyle);
        }
    }
}
