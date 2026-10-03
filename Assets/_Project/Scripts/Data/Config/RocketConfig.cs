using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Menyimpan parameter konfigurasi dan tuning fisik roket.
    /// </summary>
    [CreateAssetMenu(fileName = "RocketConfig", menuName = "Project Rocket/Data/Rocket Config")]
    public class RocketConfig : ScriptableObject
    {
        [Header("Thruster")]

        /// <summary>Besar gaya dorong yang dihasilkan oleh setiap thruster dalam satuan Newton.</summary>
        [SerializeField] private float thrustForce = 15f;

        /// <summary>True jika pemetaan tombol thruster dibalik (misal: tombol kiri menyalakan thruster kiri).</summary>
        [SerializeField] private bool invertThrusterMapping = false;

        [Header("Physics Drag & Limits")]

        /// <summary>Nilai hambatan udara linier pada Rigidbody2D roket.</summary>
        [SerializeField] private float linearDrag = 0.5f;

        /// <summary>Nilai hambatan rotasi pada Rigidbody2D roket.</summary>
        [SerializeField] private float angularDrag = 1.5f;

        /// <summary>Batas kecepatan sudut putaran roket maksimum dalam derajat per detik.</summary>
        [SerializeField] private float maxAngularVelocityDegreesPerSecond = 180f;

        [Header("Cargo & Grab")]

        /// <summary>Durasi jeda waktu sebelum Box yang telah dilepas dapat diambil kembali dalam detik.</summary>
        [SerializeField] private float regrabCooldownSeconds = 0.5f;

        /// <summary>
        /// Mendapatkan besar gaya dorong thruster.
        /// </summary>
        public float ThrustForce => thrustForce;

        /// <summary>
        /// Mendapatkan status apakah pemetaan thruster dibalik.
        /// </summary>
        public bool InvertThrusterMapping => invertThrusterMapping;

        /// <summary>
        /// Mendapatkan nilai hambatan linier roket.
        /// </summary>
        public float LinearDrag => linearDrag;

        /// <summary>
        /// Mendapatkan nilai hambatan rotasi roket.
        /// </summary>
        public float AngularDrag => angularDrag;

        /// <summary>
        /// Mendapatkan batas kecepatan rotasi maksimum roket.
        /// </summary>
        public float MaxAngularVelocityDegreesPerSecond => maxAngularVelocityDegreesPerSecond;

        /// <summary>
        /// Mendapatkan durasi jeda waktu pengambilan kembali Box.
        /// </summary>
        public float RegrabCooldownSeconds => regrabCooldownSeconds;
    }
}
