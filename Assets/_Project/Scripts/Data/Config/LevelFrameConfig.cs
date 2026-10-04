using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan konfigurasi dimensi acuan Level Frame (32 x 18 unit, 1280 x 720 px) untuk kamera, gizmo editor, dan validator.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelFrameConfig", menuName = "Project Rocket/Data/Level Frame Config")]
    public class LevelFrameConfig : ScriptableObject
    {
        [Header("Frame Dimensions (World Units)")]

        /// <summary>Lebar total frame level dalam satuan world unit (referensi 32 unit).</summary>
        [SerializeField] private float frameWidth = 32f;

        /// <summary>Tinggi total frame level dalam satuan world unit (referensi 18 unit).</summary>
        [SerializeField] private float frameHeight = 18f;

        /// <summary>Kerapatan piksel per unit referensi (1280px / 32 unit = 40 PPU).</summary>
        [SerializeField] private float pixelsPerUnit = 40f;

        [Header("Reference Screen Resolution")]

        /// <summary>Resolusi piksel referensi layar standar 16:9 (1280 x 720 px).</summary>
        [SerializeField] private Vector2Int referenceResolution = new Vector2Int(1280, 720);

        [Header("Control Safe Zones (World Units)")]

        /// <summary>Ukuran area aman tombol dorong (Thrust) di pojok kiri bawah (lebar x tinggi unit).</summary>
        [SerializeField] private Vector2 safeZoneThrustSize = new Vector2(6.4f, 6.3f);

        /// <summary>Ukuran area aman tombol belok di pojok kanan bawah (lebar x tinggi unit).</summary>
        [SerializeField] private Vector2 safeZoneTurnSize = new Vector2(9.6f, 6.3f);

        /// <summary>
        /// Mendapatkan lebar total frame dalam satuan world unit.
        /// </summary>
        public float FrameWidth => frameWidth;

        /// <summary>
        /// Mendapatkan tinggi total frame dalam satuan world unit.
        /// </summary>
        public float FrameHeight => frameHeight;

        /// <summary>
        /// Mendapatkan setengah lebar frame (jarak dari titik pusat 0 ke sisi horizontal).
        /// </summary>
        public float HalfWidth => frameWidth * 0.5f;

        /// <summary>
        /// Mendapatkan setengah tinggi frame (jarak dari titik pusat 0 ke sisi vertikal / default Orthographic Size).
        /// </summary>
        public float HalfHeight => frameHeight * 0.5f;

        /// <summary>
        /// Mendapatkan rasio aspek frame (lebar dibagi tinggi, acuan 16:9 = ~1.777f).
        /// </summary>
        public float AspectRatio => frameHeight > 0f ? frameWidth / frameHeight : (16f / 9f);

        /// <summary>
        /// Mendapatkan kerapatan piksel per world unit.
        /// </summary>
        public float PixelsPerUnit => pixelsPerUnit;

        /// <summary>
        /// Mendapatkan resolusi piksel acuan frame (1280 x 720).
        /// </summary>
        public Vector2Int ReferenceResolution => referenceResolution;

        /// <summary>
        /// Mendapatkan ukuran area aman tombol dorong di pojok kiri bawah.
        /// </summary>
        public Vector2 SafeZoneThrustSize => safeZoneThrustSize;

        /// <summary>
        /// Mendapatkan ukuran area aman tombol belok di pojok kanan bawah.
        /// </summary>
        public Vector2 SafeZoneTurnSize => safeZoneTurnSize;

        /// <summary>
        /// Menghasilkan bounding box kotak frame yang berpusat tepat di koordinat (0, 0, 0).
        /// </summary>
        public Bounds FrameBounds => new Bounds(Vector3.zero, new Vector3(frameWidth, frameHeight, 0f));
    }
}
