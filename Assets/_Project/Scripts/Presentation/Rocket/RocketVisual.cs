using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Mengatur visual badan dan thruster roket, termasuk efek squish & stretch prosedural
    /// serta dorongan vertikal ke atas saat tombol dorong (Thrust) aktif.
    /// </summary>
    public class RocketVisual : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel pendengar masukan kendali input roket untuk membaca status tombol Thrust.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Event channel pendengar status permainan untuk menonaktifkan squish saat bukan fase bermain.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel pendengar sinyal roket hancur untuk mereset visual roket seketika.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Visual Targets")]

        /// <summary>SpriteRenderer badan roket utama.</summary>
        [SerializeField] private SpriteRenderer bodyRenderer;

        /// <summary>SpriteRenderer thruster sisi kiri.</summary>
        [SerializeField] private SpriteRenderer leftThrusterRenderer;

        /// <summary>SpriteRenderer thruster sisi kanan.</summary>
        [SerializeField] private SpriteRenderer rightThrusterRenderer;

        [Header("Body Squish Tuning")]

        /// <summary>Peregangan vertikal maksimum pada badan roket (0.05 = +5%, tidak terlalu panjang).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float bodyVerticalStretch = 0.05f;

        /// <summary>Penyusutan horizontal badan roket untuk menjaga volume (0.035 = -3.5%).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float bodyHorizontalSquash = 0.035f;

        /// <summary>Frekuensi getaran denyut mikro badan roket (Hz).</summary>
        [SerializeField] private float bodyPulseFrequency = 18f;

        /// <summary>Amplitudo denyut getaran badan roket saat dorongan aktif.</summary>
        [SerializeField] private float bodyPulseAmplitude = 0.025f;

        [Header("Thruster Squish Tuning (Propeller)")]

        /// <summary>Peregangan vertikal nozzle thruster pendorong (+10%).</summary>
        [Range(0f, 0.4f)]
        [SerializeField] private float thrusterVerticalStretch = 0.10f;

        /// <summary>Penyusutan horizontal nozzle thruster pendorong (-6%).</summary>
        [Range(0f, 0.4f)]
        [SerializeField] private float thrusterHorizontalSquash = 0.06f;

        /// <summary>Frekuensi getaran pendorong thruster (Hz) - jauh lebih cepat dan sering dibanding badan.</summary>
        [SerializeField] private float thrusterPulseFrequency = 34f;

        /// <summary>Amplitudo hentakan getaran thruster untuk impact yang lebih terasa.</summary>
        [SerializeField] private float thrusterPulseAmplitude = 0.045f;

        /// <summary>Jarak dorongan lokal ke atas (posisi Y) saat dorongan aktif untuk efek mendorong ke atas.</summary>
        [SerializeField] private float thrusterPushOffset = 0.06f;

        [Header("Dynamic Response")]

        /// <summary>Kecepatan respon transisi squish saat mulai menekan tombol dorong (impact punchy).</summary>
        [SerializeField] private float squishSpeed = 28f;

        /// <summary>Kecepatan kembali ke bentuk semula saat melepas tombol dorong.</summary>
        [SerializeField] private float releaseSpeed = 18f;

        /// <summary>Skala cadangan jika transform tertangkap saat bernilai 0 di awal spawn.</summary>
        [SerializeField] private Vector3 defaultBaseScale = new Vector3(0.4f, 0.4f, 0.4f);

        /// <summary>Status apakah masukan tombol dorong roket saat ini sedang aktif.</summary>
        private bool isThrusting;

        /// <summary>Status apakah kendali pemain sedang diizinkan berdasarkan status permainan aktif.</summary>
        private bool isControlEnabled;

        /// <summary>Intensitas deformasi squish saat ini (0.0 sampai 1.0).</summary>
        private float currentSquishIntensity;

        /// <summary>Menandai apakah visual saat ini sedang dalam keadaan terdeformasi (squish).</summary>
        private bool isDeformed;

        // Data cache transform dan base pose
        private Transform bodyTransform;
        private Vector3 bodyBasePosition;
        private Vector3 bodyBaseScale;

        private Transform leftThrusterTransform;
        private Vector3 leftThrusterBasePosition;
        private Vector3 leftThrusterBaseScale;

        private Transform rightThrusterTransform;
        private Vector3 rightThrusterBasePosition;
        private Vector3 rightThrusterBaseScale;

        private bool isInitialized;

        private void Awake()
        {
            InitializeVisualTargets();
        }

        /// <summary>
        /// Menginisialisasi referensi visual dan menyimpan posisi serta skala dasar (rest pose).
        /// </summary>
        private void InitializeVisualTargets()
        {
            if (isInitialized)
            {
                return;
            }

            // Auto-detect renderer jika belum dihubungkan di Inspector
            if (bodyRenderer == null)
            {
                Transform bodyChild = transform.Find("Body");
                if (bodyChild != null)
                {
                    bodyRenderer = bodyChild.GetComponent<SpriteRenderer>();
                }
                else
                {
                    bodyRenderer = GetComponent<SpriteRenderer>();
                }
            }

            if (leftThrusterRenderer == null)
            {
                Transform tLeft = transform.Find("ThrusterLeft");
                if (tLeft != null)
                {
                    leftThrusterRenderer = tLeft.GetComponent<SpriteRenderer>();
                }
            }

            if (rightThrusterRenderer == null)
            {
                Transform tRight = transform.Find("ThrusterRight");
                if (tRight != null)
                {
                    rightThrusterRenderer = tRight.GetComponent<SpriteRenderer>();
                }
            }

            // Cache transform dan rest pose awal
            if (bodyRenderer != null)
            {
                bodyTransform = bodyRenderer.transform;
                bodyBasePosition = bodyTransform.localPosition;

                // Hanya simpan jika skala normal (bukan 0 atau transisi spawn kecil)
                if (bodyTransform.localScale.x >= 0.1f)
                {
                    bodyBaseScale = bodyTransform.localScale;
                }
                else
                {
                    bodyBaseScale = defaultBaseScale;
                }
            }

            if (leftThrusterRenderer != null)
            {
                leftThrusterTransform = leftThrusterRenderer.transform;
                leftThrusterBasePosition = leftThrusterTransform.localPosition;
                if (leftThrusterTransform.localScale.x >= 0.1f)
                {
                    leftThrusterBaseScale = leftThrusterTransform.localScale;
                }
                else
                {
                    leftThrusterBaseScale = Vector3.one;
                }
            }

            if (rightThrusterRenderer != null)
            {
                rightThrusterTransform = rightThrusterRenderer.transform;
                rightThrusterBasePosition = rightThrusterTransform.localPosition;
                if (rightThrusterTransform.localScale.x >= 0.1f)
                {
                    rightThrusterBaseScale = rightThrusterTransform.localScale;
                }
                else
                {
                    rightThrusterBaseScale = Vector3.one;
                }
            }

            isInitialized = true;
        }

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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }

            ResetVisualState();
        }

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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            ResetVisualState();
        }

        /// <summary>
        /// Menangani sinyal roket hancur untuk menghentikan efek dorongan dan mengembalikan pose visual seketika.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            isThrusting = false;
            ResetVisualState();
        }

        /// <summary>
        /// Menangkap perubahan input kontrol roket.
        /// </summary>
        private void HandleControlInputChanged(RocketControlInput input)
        {
            isThrusting = isControlEnabled && input.Thrust;
        }

        /// <summary>
        /// Menangkap perubahan status alur permainan.
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            isControlEnabled = newState == GameState.Playing;
            if (isControlEnabled)
            {
                // Saat masuk Playing, animasi spawn sudah selesai penuh, pastikan base scale akurat
                if (bodyTransform != null && bodyTransform.localScale.x >= 0.1f && !isDeformed)
                {
                    bodyBaseScale = bodyTransform.localScale;
                }
            }
            else
            {
                isThrusting = false;
            }
        }

        /// <summary>
        /// Mengembalikan seluruh visual ke kondisi awal tanpa deformasi.
        /// </summary>
        public void ResetVisualState()
        {
            currentSquishIntensity = 0f;
            isThrusting = false;

            if (isDeformed)
            {
                RestoreBasePose();
                isDeformed = false;
            }
        }

        private void Update()
        {
            // Validasi skala dasar jika sempat tertangkap 0 sebelum fase spawn selesai
            ValidateBaseScales();

            float targetIntensity = (isThrusting && isControlEnabled) ? 1f : 0f;
            float speed = (targetIntensity > currentSquishIntensity) ? squishSpeed : releaseSpeed;

            currentSquishIntensity = Mathf.MoveTowards(currentSquishIntensity, targetIntensity, speed * Time.deltaTime);

            ApplySquish(currentSquishIntensity);
        }

        /// <summary>
        /// Memastikan base scale tidak bernilai 0 setelah animasi spawn roket selesai.
        /// </summary>
        private void ValidateBaseScales()
        {
            // Jangan perbarui base scale jika visual sedang terdeformasi atau selama fase spawn
            if (isDeformed || !isControlEnabled)
            {
                return;
            }

            if (bodyTransform != null && (bodyBaseScale == Vector3.zero || bodyBaseScale.x < 0.1f))
            {
                if (bodyTransform.localScale.x >= 0.1f)
                {
                    bodyBaseScale = bodyTransform.localScale;
                }
                else
                {
                    bodyBaseScale = defaultBaseScale;
                }
            }

            if (leftThrusterTransform != null && (leftThrusterBaseScale == Vector3.zero || leftThrusterBaseScale.x < 0.1f))
            {
                leftThrusterBaseScale = (leftThrusterTransform.localScale.x >= 0.1f) ? leftThrusterTransform.localScale : Vector3.one;
            }

            if (rightThrusterTransform != null && (rightThrusterBaseScale == Vector3.zero || rightThrusterBaseScale.x < 0.1f))
            {
                rightThrusterBaseScale = (rightThrusterTransform.localScale.x >= 0.1f) ? rightThrusterTransform.localScale : Vector3.one;
            }
        }

        /// <summary>
        /// Menerapkan deformasi skala (squash & stretch) dan offset dorongan ke atas pada Body dan kedua Thruster.
        /// </summary>
        /// <param name="intensity">Nilai intensitas dorongan (0.0 sampai 1.0).</param>
        private void ApplySquish(float intensity)
        {
            if (!isInitialized)
            {
                InitializeVisualTargets();
            }

            // Jika tidak ada intensitas dorongan (idle), pastikan posisi kembali normal dan jangan timpa transform setiap frame
            if (intensity <= 0.0001f)
            {
                if (isDeformed)
                {
                    RestoreBasePose();
                    isDeformed = false;
                }
                return;
            }

            isDeformed = true;

            // Hitung getaran denyut mikro mesin terpisah untuk Body dan Thruster
            float bodyPulse = Mathf.Sin(Time.time * bodyPulseFrequency) * bodyPulseAmplitude * intensity;
            float thrusterPulse = Mathf.Sin(Time.time * thrusterPulseFrequency) * thrusterPulseAmplitude * intensity;

            // Multiplier untuk Body (lebih pendek, tidak terlalu panjang)
            float bodyScaleMultiplierY = 1f + (bodyVerticalStretch * intensity) + bodyPulse;
            float bodyScaleMultiplierX = 1f - (bodyHorizontalSquash * intensity) - (bodyPulse * 0.5f);

            // Multiplier untuk Thruster (sebagai pendorong: frekuensi tinggi, denyut lebih cepat & bertenaga)
            float thrusterScaleMultiplierY = 1f + (thrusterVerticalStretch * intensity) + thrusterPulse;
            float thrusterScaleMultiplierX = 1f - (thrusterHorizontalSquash * intensity) - (thrusterPulse * 0.5f);

            float pushOffsetY = (thrusterPushOffset * intensity) + (thrusterPulse * 0.35f);

            Vector3 validBaseScale = (bodyBaseScale.x >= 0.1f) ? bodyBaseScale : defaultBaseScale;

            bool isBodyOnRoot = (bodyTransform != null && bodyTransform == transform);

            if (isBodyOnRoot)
            {
                // Root merepresentasikan visual badan
                bodyTransform.localScale = new Vector3(
                    validBaseScale.x * bodyScaleMultiplierX,
                    validBaseScale.y * bodyScaleMultiplierY,
                    validBaseScale.z
                );

                // Karena thruster adalah child dari root, sesuaikan skala lokal thruster
                // agar world-space scale thruster mencerminkan frekuensi dan deformasi thruster sendiri
                float thrusterRelScaleX = thrusterScaleMultiplierX / Mathf.Max(bodyScaleMultiplierX, 0.01f);
                float thrusterRelScaleY = thrusterScaleMultiplierY / Mathf.Max(bodyScaleMultiplierY, 0.01f);

                if (leftThrusterTransform != null)
                {
                    Vector3 validLeftScale = (leftThrusterBaseScale.x >= 0.1f) ? leftThrusterBaseScale : Vector3.one;
                    leftThrusterTransform.localScale = new Vector3(
                        validLeftScale.x * thrusterRelScaleX,
                        validLeftScale.y * thrusterRelScaleY,
                        validLeftScale.z
                    );
                    leftThrusterTransform.localPosition = leftThrusterBasePosition + new Vector3(0f, pushOffsetY, 0f);
                }

                if (rightThrusterTransform != null)
                {
                    Vector3 validRightScale = (rightThrusterBaseScale.x >= 0.1f) ? rightThrusterBaseScale : Vector3.one;
                    rightThrusterTransform.localScale = new Vector3(
                        validRightScale.x * thrusterRelScaleX,
                        validRightScale.y * thrusterRelScaleY,
                        validRightScale.z
                    );
                    rightThrusterTransform.localPosition = rightThrusterBasePosition + new Vector3(0f, pushOffsetY, 0f);
                }
            }
            else
            {
                // Jika bodyRenderer berada di child terpisah:
                if (bodyTransform != null)
                {
                    bodyTransform.localScale = new Vector3(
                        validBaseScale.x * bodyScaleMultiplierX,
                        validBaseScale.y * bodyScaleMultiplierY,
                        validBaseScale.z
                    );
                    bodyTransform.localPosition = bodyBasePosition + new Vector3(0f, pushOffsetY * 0.5f, 0f);
                }

                if (leftThrusterTransform != null)
                {
                    Vector3 validLeftScale = (leftThrusterBaseScale.x >= 0.1f) ? leftThrusterBaseScale : Vector3.one;
                    leftThrusterTransform.localScale = new Vector3(
                        validLeftScale.x * thrusterScaleMultiplierX,
                        validLeftScale.y * thrusterScaleMultiplierY,
                        validLeftScale.z
                    );
                    leftThrusterTransform.localPosition = leftThrusterBasePosition + new Vector3(0f, pushOffsetY, 0f);
                }

                if (rightThrusterTransform != null)
                {
                    Vector3 validRightScale = (rightThrusterBaseScale.x >= 0.1f) ? rightThrusterBaseScale : Vector3.one;
                    rightThrusterTransform.localScale = new Vector3(
                        validRightScale.x * thrusterScaleMultiplierX,
                        validRightScale.y * thrusterScaleMultiplierY,
                        validRightScale.z
                    );
                    rightThrusterTransform.localPosition = rightThrusterBasePosition + new Vector3(0f, pushOffsetY, 0f);
                }
            }
        }

        /// <summary>
        /// Mengembalikan seluruh transform ke pose istirahat dasar tanpa mengubah skala root jika root sedang dipop.
        /// </summary>
        private void RestoreBasePose()
        {
            Vector3 validBaseScale = (bodyBaseScale.x >= 0.1f) ? bodyBaseScale : defaultBaseScale;

            if (bodyTransform != null)
            {
                bodyTransform.localScale = validBaseScale;
                if (bodyTransform != transform)
                {
                    bodyTransform.localPosition = bodyBasePosition;
                }
            }

            if (leftThrusterTransform != null)
            {
                Vector3 validLeftScale = (leftThrusterBaseScale.x >= 0.1f) ? leftThrusterBaseScale : Vector3.one;
                leftThrusterTransform.localScale = validLeftScale;
                leftThrusterTransform.localPosition = leftThrusterBasePosition;
            }

            if (rightThrusterTransform != null)
            {
                Vector3 validRightScale = (rightThrusterBaseScale.x >= 0.1f) ? rightThrusterBaseScale : Vector3.one;
                rightThrusterTransform.localScale = validRightScale;
                rightThrusterTransform.localPosition = rightThrusterBasePosition;
            }
        }
    }
}
