using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Menerapkan torsi rotasi ke kiri atau kanan pada Rigidbody2D roket dan membatasi batas kecepatan sudut maksimum.
    /// </summary>
    public class RocketTurnMotor : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang menerima torsi putaran.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Konfigurasi parameter fisik roket termasuk kekuatan torsi dan batas kecepatan sudut.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel pendengar sinyal masukan input kendali roket.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Event channel pemantau status permainan untuk menonaktifkan kemudi saat bukan Playing.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Nilai arah putaran saat ini (+1.0 untuk belok kiri, -1.0 untuk belok kanan, 0.0 netral).</summary>
        private float currentTurnDirection;

        /// <summary>Status apakah kendali kemudi diizinkan berdasarkan status GameState.</summary>
        private bool isControlEnabled = true;

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised += HandleControlInputChanged;
            }

            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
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

            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }
        }

        /// <summary>
        /// Menangani perubahan status GameState untuk mematikan kemudi jika bukan Playing.
        /// </summary>
        /// <param name="newState">Status GameState baru.</param>
        private void HandleGameStateChanged(GameState newState)
        {
            isControlEnabled = newState == GameState.Playing;
            if (!isControlEnabled)
            {
                currentTurnDirection = 0f;
            }
        }

        /// <summary>
        /// Menginisialisasi parameter redaman sudut Rigidbody2D saat awal eksekusi.
        /// </summary>
        private void Start()
        {
            ApplyInitialConfiguration();
        }

        /// <summary>
        /// Mengatur nilai hambatan sudut pada Rigidbody2D dari konfigurasi.
        /// </summary>
        private void ApplyInitialConfiguration()
        {
            if (rocketBody == null || config == null)
            {
                return;
            }

            rocketBody.angularDamping = config.AngularDrag;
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
        /// Mengatur status masukan putaran secara langsung (bisa dipanggil via test atau modul lain).
        /// </summary>
        /// <param name="input">Struct RocketControlInput terbaru.</param>
        public void SetControlInput(RocketControlInput input)
        {
            currentTurnDirection = isControlEnabled ? input.TurnDirection : 0f;
        }

        /// <summary>
        /// Menjalankan kalkulasi torsi putaran dan pembatasan kecepatan sudut pada setiap langkah fisika.
        /// </summary>
        private void FixedUpdate()
        {
            if (rocketBody == null || config == null)
            {
                return;
            }

            ApplyTurnTorque();
            ClampAngularVelocity();
        }

        /// <summary>
        /// Menerapkan torsi putaran ke badan roket jika tombol belok sedang ditekan.
        /// </summary>
        private void ApplyTurnTorque()
        {
            if (Mathf.Abs(currentTurnDirection) > 0.001f)
            {
                rocketBody.AddTorque(currentTurnDirection * config.TurnTorque);
            }
        }

        /// <summary>
        /// Membatasi kecepatan sudut putaran roket agar tidak melampaui batas toleransi maksimum.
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
    }
}
