using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Menerapkan gaya dorong maju murni di pusat massa ke arah hadap roket saat tombol Thrust ditekan.
    /// </summary>
    public class RocketThrustMotor : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang menerima gaya dorong maju.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Konfigurasi parameter fisik roket termasuk besaran gaya dorong.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel pendengar sinyal masukan input kendali roket.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Status apakah gaya dorong sedang aktif pada langkah fisika saat ini.</summary>
        private bool isThrusting;

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised += HandleControlInputChanged;
            }
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised -= HandleControlInputChanged;
            }
        }

        /// <summary>
        /// Menginisialisasi parameter redaman linier Rigidbody2D saat awal eksekusi.
        /// </summary>
        private void Start()
        {
            ApplyInitialConfiguration();
        }

        /// <summary>
        /// Mengatur nilai hambatan linier pada Rigidbody2D dari konfigurasi.
        /// </summary>
        private void ApplyInitialConfiguration()
        {
            if (rocketBody == null || config == null)
            {
                return;
            }

            rocketBody.linearDamping = config.LinearDrag;
        }

        /// <summary>
        /// Menerima pembaruan data kendali roket dari event channel.
        /// </summary>
        /// <param name="input">Struct RocketControlInput terbaru.</param>
        private void HandleControlInputChanged(RocketControlInput input)
        {
            SetControlInput(input);
        }

        /// <summary>
        /// Mengatur status kendali dorong secara langsung (bisa dipanggil via test atau modul lain).
        /// </summary>
        /// <param name="input">Struct RocketControlInput terbaru.</param>
        public void SetControlInput(RocketControlInput input)
        {
            isThrusting = input.Thrust;
        }

        /// <summary>
        /// Menjalankan kalkulasi dorongan gaya fisika pada setiap interval langkah fisika.
        /// </summary>
        private void FixedUpdate()
        {
            if (isThrusting && rocketBody != null && config != null)
            {
                ApplyThrust();
            }
        }

        /// <summary>
        /// Menerapkan gaya dorong searah sumbu atas roket di pusat massa tanpa menimbulkan torsi.
        /// </summary>
        private void ApplyThrust()
        {
            Vector2 thrustDirection = rocketBody.transform.up;
            rocketBody.AddForce(thrustDirection * config.ThrustForce);
        }
    }
}
