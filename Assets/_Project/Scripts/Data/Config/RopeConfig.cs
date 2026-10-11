using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Konfigurasi parameter visual dan simulasi tali kargo Box (PRD A-41, A-42, ARCHITECTURE 7.4).
    /// </summary>
    [CreateAssetMenu(fileName = "RopeConfig", menuName = "Rocket/Config/Rope Config")]
    public class RopeConfig : ScriptableObject
    {
        [Header("Verlet Simulation")]

        /// <summary>Jumlah titik diskrit pada simulasi tali (awal 8, ringan untuk WebGL).</summary>
        [Tooltip("Jumlah titik diskrit pada simulasi tali.")]
        [SerializeField] private int pointCount = 8;

        /// <summary>Jumlah iterasi penyelesaian constraint jarak per frame (awal 3).</summary>
        [Tooltip("Jumlah iterasi penyelesaian constraint jarak.")]
        [SerializeField] private int iterationCount = 3;

        /// <summary>Faktor pengali kelonggaran panjang tali terhadap jarak aktual ujung roket-Box (awal 1.05).</summary>
        [Tooltip("Faktor kendur tali terhadap jarak roket-Box.")]
        [SerializeField] private float slackFactor = 1.05f;

        /// <summary>Besar percepatan gravitasi pada tali (arah ke bawah).</summary>
        [Tooltip("Besar percepatan gravitasi tali.")]
        [SerializeField] private float gravity = 9.81f;

        /// <summary>Koefisien redaman inersia per frame (0.0 sampai 1.0, awal 0.95).</summary>
        [Tooltip("Koefisien redaman kecepatan.")]
        [SerializeField] private float damping = 0.95f;

        [Header("Appearance")]

        /// <summary>Lebar garis tali LineRenderer dalam satuan unit (awal 0.08 unit / ~3 px di 720p).</summary>
        [Tooltip("Lebar garis tali.")]
        [SerializeField] private float width = 0.08f;

        /// <summary>Warna tali yang digambar LineRenderer.</summary>
        [Tooltip("Warna visual tali.")]
        [SerializeField] private Color ropeColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        /// <summary>Offset lokal posisi ujung tali di roket terhadap GrabPoint.</summary>
        [Tooltip("Offset lokal ujung tali di roket terhadap Grab Point.")]
        [SerializeField] private Vector2 localRocketOffset = Vector2.zero;

        [Header("Retraction Animation")]

        /// <summary>Durasi animasi tarik kembali saat kargo dilepas dalam detik (awal 0.15 detik).</summary>
        [Tooltip("Durasi animasi tarik saat kargo lepas.")]
        [SerializeField] private float retractDurationSeconds = 0.15f;

        /// <summary>Mendapatkan jumlah titik partikel tali.</summary>
        public int PointCount => Mathf.Max(2, pointCount);

        /// <summary>Mendapatkan jumlah iterasi constraint.</summary>
        public int IterationCount => Mathf.Max(1, iterationCount);

        /// <summary>Mendapatkan faktor kendur tali.</summary>
        public float SlackFactor => Mathf.Max(1.0f, slackFactor);

        /// <summary>Mendapatkan percepatan gravitasi tali.</summary>
        public float Gravity => gravity;

        /// <summary>Mendapatkan redaman inersia tali.</summary>
        public float Damping => Mathf.Clamp01(damping);

        /// <summary>Mendapatkan lebar visual tali.</summary>
        public float Width => Mathf.Max(0.01f, width);

        /// <summary>Mendapatkan warna visual tali.</summary>
        public Color RopeColor => ropeColor;

        /// <summary>Mendapatkan offset lokal ujung tali di roket.</summary>
        public Vector2 LocalRocketOffset => localRocketOffset;

        /// <summary>Mendapatkan durasi animasi penarikan saat lepas.</summary>
        public float RetractDurationSeconds => Mathf.Max(0.01f, retractDurationSeconds);
    }
}
