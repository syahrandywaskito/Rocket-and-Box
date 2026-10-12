using ProjectRocket.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectRocket.Editor
{
    /// <summary>
    /// Menggambar gizmo visual untuk komponen LandingArea di Scene view (ARCHITECTURE 7.5, PRD 3.3).
    /// Membantu developer melihat trigger area pendaratan yang tidak digambar pada art level.
    /// </summary>
    public static class LandingAreaGizmo
    {
        /// <summary>
        /// Menggambar kotak trigger pendaratan dan label keterangan saat objek terlihat di Scene view.
        /// </summary>
        /// <param name="landingArea">Komponen LandingArea yang sedang diperiksa.</param>
        /// <param name="gizmoType">Tipe seleksi gizmo di Editor.</param>
        [DrawGizmo(GizmoType.InSelectionHierarchy | GizmoType.NotInSelectionHierarchy | GizmoType.Pickable)]
        public static void DrawLandingArea(LandingArea landingArea, GizmoType gizmoType)
        {
            if (landingArea == null)
            {
                return;
            }

            Collider2D collider = landingArea.GetComponent<Collider2D>();
            if (collider == null)
            {
                return;
            }

            Bounds bounds = collider.bounds;
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;

            // 1. Gambar kotak semi-transparan hijau cerah
            Color fillColor = new Color(0.1f, 0.9f, 0.3f, 0.15f);
            Color outlineColor = new Color(0.1f, 0.9f, 0.3f, 0.85f);

            Handles.DrawSolidRectangleWithOutline(
                new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y),
                fillColor,
                outlineColor
            );

            // 2. Gambar label informasi di atas area
            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = new Color(0.2f, 1f, 0.4f, 0.95f);
            labelStyle.fontSize = 10;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.alignment = TextAnchor.MiddleCenter;

            Vector3 labelPosition = new Vector3(center.x, center.y + size.y * 0.5f + 0.3f, center.z);
            Handles.Label(labelPosition, "Landing Area (Hold 0.2s)", labelStyle);
        }
    }
}
