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
        [SerializeField] private float thrustForce = 22f;

        /// <summary>Besar kekuatan torsi putaran roket saat berbelok kiri atau kanan.</summary>
        [SerializeField] private float turnTorque = 4.5f;

        [Header("Physics Drag & Limits")]

        /// <summary>Nilai hambatan udara linier pada Rigidbody2D roket.</summary>
        [SerializeField] private float linearDrag = 0.8f;

        /// <summary>Nilai hambatan rotasi pada Rigidbody2D roket.</summary>
        [SerializeField] private float angularDrag = 5.5f;

        /// <summary>Batas kecepatan sudut putaran roket maksimum dalam derajat per detik.</summary>
        [SerializeField] private float maxAngularVelocityDegreesPerSecond = 130f;

        [Header("Spawn")]

        /// <summary>Durasi animasi kemunculan pop roket di Start Pad dalam satuan detik.</summary>
        [SerializeField] private float spawnDurationSeconds = 0.35f;

        [Header("Cargo & Grab")]

        /// <summary>Durasi jeda waktu sebelum Box yang telah dilepas dapat diambil kembali dalam detik.</summary>
        [SerializeField] private float regrabCooldownSeconds = 0.5f;

        /// <summary>Jarak gantung diam antara GrabPoint dan kargo Box dalam satuan meter (world unit).</summary>
        [SerializeField] private float grabJointDistance = 0.8f;

        /// <summary>Tingkat kekakuan osilasi per SpringJoint2D dalam Hertz (frequency).</summary>
        [SerializeField] private float grabJointFrequency = 4.0f;

        /// <summary>Rasio peredaman getaran SpringJoint2D (0 = tanpa redaman, 1 = redaman kritis).</summary>
        [SerializeField] private float grabJointDampingRatio = 0.5f;

        [Header("Win Settle")]

        /// <summary>Durasi peredaman bertahap setelah menang agar roket berhenti lembut dalam satuan detik.</summary>
        [SerializeField] private float winSettleDurationSeconds = 1.0f;

        /// <summary>Jeda waktu setelah roket mendarat dan pemindaian selesai sebelum transisi ke level berikutnya (PRD 3.3).</summary>
        [SerializeField] private float winTransitionDelaySeconds = 1.35f;

        /// <summary>Nilai hambatan linier akhir saat peredaman menang agar roket melambat lembut.</summary>
        [SerializeField] private float winSettleLinearDrag = 3.5f;

        /// <summary>Nilai hambatan sudut akhir saat peredaman menang agar roket berhenti memutar lembut.</summary>
        [SerializeField] private float winSettleAngularDrag = 9.0f;

        /// <summary>
        /// Mendapatkan besar gaya dorong thruster maju.
        /// </summary>
        public float ThrustForce => thrustForce;

        /// <summary>
        /// Mendapatkan besar kekuatan torsi putaran roket.
        /// </summary>
        public float TurnTorque => turnTorque;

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
        /// Mendapatkan durasi animasi kemunculan pop roket di Start Pad.
        /// </summary>
        public float SpawnDurationSeconds => spawnDurationSeconds;

        /// <summary>
        /// Mendapatkan durasi jeda waktu pengambilan kembali Box.
        /// </summary>
        public float RegrabCooldownSeconds => regrabCooldownSeconds;

        /// <summary>
        /// Mendapatkan jarak gantung diam antara GrabPoint dan kargo Box.
        /// </summary>
        public float GrabJointDistance => grabJointDistance;

        /// <summary>
        /// Mendapatkan frekuensi kekakuan osilasi per SpringJoint2D.
        /// </summary>
        public float GrabJointFrequency => grabJointFrequency;

        /// <summary>
        /// Mendapatkan rasio peredaman osilasi SpringJoint2D.
        /// </summary>
        public float GrabJointDampingRatio => grabJointDampingRatio;

        /// <summary>
        /// Mendapatkan durasi peredaman bertahap setelah menang.
        /// </summary>
        public float WinSettleDurationSeconds => winSettleDurationSeconds;

        /// <summary>
        /// Mendapatkan jeda waktu sebelum transisi langsung ke level berikutnya.
        /// </summary>
        public float WinTransitionDelaySeconds => winTransitionDelaySeconds;

        /// <summary>
        /// Mendapatkan nilai hambatan linier akhir saat peredaman menang.
        /// </summary>
        public float WinSettleLinearDrag => winSettleLinearDrag;

        /// <summary>
        /// Mendapatkan nilai hambatan sudut akhir saat peredaman menang.
        /// </summary>
        public float WinSettleAngularDrag => winSettleAngularDrag;
    }
}
