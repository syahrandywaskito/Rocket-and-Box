using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Menerapkan gaya dorong thruster kiri dan kanan ke Rigidbody2D roket pada setiap langkah fisika.
    /// </summary>
    public class RocketMotor : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang menerima gaya dorong fisik.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Titik posisi penerapan gaya thruster sisi kiri.</summary>
        [SerializeField] private Transform leftThrusterPoint;

        /// <summary>Titik posisi penerapan gaya thruster sisi kanan.</summary>
        [SerializeField] private Transform rightThrusterPoint;

        /// <summary>Parameter tuning dan konfigurasi fisik roket.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel pendengar masukan tombol kemudi dari sistem input.</summary>
        [SerializeField] private MovementInputEventChannel movementInputChannel;

        /// <summary>Status penekanan tombol kiri pada langkah fisika saat ini.</summary>
        private bool isLeftPressed;

        /// <summary>Status penekanan tombol kanan pada langkah fisika saat ini.</summary>
        private bool isRightPressed;

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (movementInputChannel != null)
            {
                movementInputChannel.OnEventRaised += HandleMovementInputChanged;
            }
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (movementInputChannel != null)
            {
                movementInputChannel.OnEventRaised -= HandleMovementInputChanged;
            }
        }

        /// <summary>
        /// Menginisialisasi parameter Rigidbody2D roket berdasarkan konfigurasi.
        /// </summary>
        private void Start()
        {
            ApplyInitialBodyConfiguration();
        }

        /// <summary>
        /// Mengatur nilai hambatan drag linier dan rotasi ke Rigidbody2D.
        /// </summary>
        private void ApplyInitialBodyConfiguration()
        {
            if (rocketBody == null || config == null)
            {
                return;
            }

            rocketBody.linearDamping = config.LinearDrag;
            rocketBody.angularDamping = config.AngularDrag;
        }

        /// <summary>
        /// Menerima pembaruan status masukan input dari event channel.
        /// </summary>
        /// <param name="input">Struct data masukan input kemudi.</param>
        private void HandleMovementInputChanged(MovementInput input)
        {
            isLeftPressed = input.Left;
            isRightPressed = input.Right;
        }

        /// <summary>
        /// Menjalankan kalkulasi dorongan gaya fisika pada setiap interval langkah fisika.
        /// </summary>
        private void FixedUpdate()
        {
            if (rocketBody == null || config == null)
            {
                return;
            }

            ProcessThrusterForces();
            ClampAngularVelocity();
        }

        /// <summary>
        /// Memproses dorongan thruster berdasarkan tombol yang sedang aktif.
        /// </summary>
        private void ProcessThrusterForces()
        {
            if (isLeftPressed)
            {
                ApplyThrusterForce(ResolveThrusterPoint(isLeftButton: true));
            }

            if (isRightPressed)
            {
                ApplyThrusterForce(ResolveThrusterPoint(isLeftButton: false));
            }
        }

        /// <summary>
        /// Menerapkan satu gaya dorong vektor ke arah atas badan roket pada titik transform tertentu.
        /// </summary>
        /// <param name="thrusterPoint">Transform titik tumpu gaya dorong.</param>
        private void ApplyThrusterForce(Transform thrusterPoint)
        {
            if (thrusterPoint == null)
            {
                return;
            }

            Vector2 thrustDirection = rocketBody.transform.up;
            Vector2 forceVector = thrustDirection * config.ThrustForce;
            rocketBody.AddForceAtPosition(forceVector, thrusterPoint.position);
        }

        /// <summary>
        /// Membatasi kecepatan rotasi sudut roket agar tidak melebihi batas konfigurasi maksimum.
        /// </summary>
        private void ClampAngularVelocity()
        {
            float maxAngularVelocity = config.MaxAngularVelocityDegreesPerSecond;
            float currentAngularVelocity = rocketBody.angularVelocity;

            if (Mathf.Abs(currentAngularVelocity) > maxAngularVelocity)
            {
                rocketBody.angularVelocity = Mathf.Sign(currentAngularVelocity) * maxAngularVelocity;
            }
        }

        /// <summary>
        /// Menentukan titik transform thruster yang tepat dengan memperhitungkan opsi pembalikan kontrol.
        /// </summary>
        /// <param name="isLeftButton">True jika tombol masukan adalah tombol kiri.</param>
        /// <returns>Transform titik gaya thruster yang aktif.</returns>
        private Transform ResolveThrusterPoint(bool isLeftButton)
        {
            bool useLeftThruster = isLeftButton == config.InvertThrusterMapping;
            return useLeftThruster ? leftThrusterPoint : rightThrusterPoint;
        }
    }
}
