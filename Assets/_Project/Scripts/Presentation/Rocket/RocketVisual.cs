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

        /// <summary>Data sesi aktif untuk membaca apakah layar transisi masih berjalan sebelum memicu debu spawn.</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Visual Targets")]

        /// <summary>SpriteRenderer badan roket utama.</summary>
        [SerializeField] private SpriteRenderer bodyRenderer;

        /// <summary>SpriteRenderer thruster sisi kiri.</summary>
        [SerializeField] private SpriteRenderer leftThrusterRenderer;

        /// <summary>SpriteRenderer thruster sisi kanan.</summary>
        [SerializeField] private SpriteRenderer rightThrusterRenderer;

        /// <summary>Efek kepulan debu pendaratan pada kaki thruster.</summary>
        [SerializeField] private LandingDustEffect landingDustEffect;

        /// <summary>ParticleSystem semburan spark radial saat roket pop-out di awal level.</summary>
        [SerializeField] private ParticleSystem spawnSparkParticle;

        /// <summary>ParticleSystem siluet outline di belakang semburan spark pop-out.</summary>
        [SerializeField] private ParticleSystem spawnSparkOutlineParticle;

        /// <summary>Warna garis tepi siluet luar partikel spark (selaras dengan outline #140A34).</summary>
        [SerializeField] private Color32 spawnSparkOutlineColor = new Color32(20, 10, 52, 255);

        /// <summary>Tambahan diameter ukuran partikel outline spark.</summary>
        [SerializeField] private float spawnSparkOutlineThickness = 0.065f;

        /// <summary>Buffer partikel pra-alokasi untuk menyinkronkan outline spark tanpa alokasi GC.</summary>
        private readonly ParticleSystem.Particle[] sparkParticleBuffer = new ParticleSystem.Particle[32];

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
        [SerializeField] private Vector3 defaultBaseScale = new Vector3(0.35f, 0.35f, 0.35f);

        [Header("Landing Squish & Jiggle Tuning")]

        /// <summary>Penyusutan vertikal maksimum badan roket saat mendarat bertumpu pada thruster (halus, ~10%).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float landingBodyVerticalSquash = 0.10f;

        /// <summary>Pelebaran horizontal badan roket saat mendarat untuk menjaga volume (~7.5%).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float landingBodyHorizontalExpand = 0.075f;

        /// <summary>Penyusutan vertikal maksimum thruster saat menahan beban pendaratan (~8%).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float landingThrusterVerticalSquash = 0.08f;

        /// <summary>Pelebaran horizontal maksimum thruster saat menahan beban pendaratan (~6%).</summary>
        [Range(0f, 0.3f)]
        [SerializeField] private float landingThrusterHorizontalExpand = 0.06f;

        /// <summary>Jarak gerak turun badan roket di antara kedua kaki thruster saat mendarat (efek suspensi halus).</summary>
        [SerializeField] private float landingBodyDipOffset = 0.03f;

        /// <summary>Jarak bukaan kaki thruster ke arah luar (splay X) saat menahan hentakan mendarat.</summary>
        [SerializeField] private float landingThrusterSplayOffset = 0.025f;

        /// <summary>Frekuensi pegas saat mendarat (rad/detik) - satu kali squish + kembali halus.</summary>
        [SerializeField] private float landingJiggleFrequency = 14f;

        /// <summary>Koefisien redaman pegas tinggi agar hanya terjadi satu siklus squish tanpa bergetar terus.</summary>
        [SerializeField] private float landingJiggleDamping = 9.0f;

        /// <summary>Durasi maksimum efek squish pendaratan (detik).</summary>
        [SerializeField] private float landingJiggleDuration = 0.38f;

        /// <summary>Kecepatan benturan minimum untuk memicu efek squish pendaratan.</summary>
        [SerializeField] private float minLandingImpactSpeed = 0.5f;

        /// <summary>Kecepatan benturan yang menghasilkan efek squish pendaratan penuh (100%).</summary>
        [SerializeField] private float maxLandingImpactSpeed = 4.5f;

        /// <summary>Skala intensitas minimum saat mendarat pelan.</summary>
        [Range(0.2f, 1f)]
        [SerializeField] private float minLandingSquishRatio = 0.45f;

        /// <summary>Waktu minimum roket harus mengudara (lepas dari tanah) sebelum pendaratan berikutnya bisa memicu squish lagi.</summary>
        [SerializeField] private float minAirborneTimeForLanding = 0.18f;

        /// <summary>Status apakah masukan tombol dorong roket saat ini sedang aktif.</summary>
        private bool isThrusting;

        /// <summary>Status apakah kendali pemain sedang diizinkan berdasarkan status permainan aktif.</summary>
        private bool isControlEnabled;

        /// <summary>Status apakah roket sedang berada dalam fase boleh menampilkan jiggle pendaratan (Playing atau Won).</summary>
        private bool canTriggerLandingJiggle;

        /// <summary>Intensitas deformasi squish dorongan saat ini (0.0 sampai 1.0).</summary>
        private float currentSquishIntensity;

        /// <summary>Menandai apakah visual saat ini sedang dalam keadaan terdeformasi (squish/jiggle).</summary>
        private bool isDeformed;

        // State animasi pegas jiggle pendaratan (hanya sekali per pendaratan dari udara)
        private bool isLandingJiggling;
        private float landingJiggleElapsed;
        private float landingJiggleAmplitude;
        private bool isGroundedOnThruster = true;
        private float lastThrusterGroundedTime;
        private float peakAirborneY;

        private bool isLeftThrusterGrounded = true;
        private float lastLeftThrusterGroundedTime;
        private float leftPeakAirborneY;

        private bool isRightThrusterGrounded = true;
        private float lastRightThrusterGroundedTime;
        private float rightPeakAirborneY;

        // Data cache transform, collider, dan base pose
        private Transform bodyTransform;
        private Vector3 bodyBasePosition;
        private Vector3 bodyBaseScale;

        private Transform leftThrusterTransform;
        private Vector3 leftThrusterBasePosition;
        private Vector3 leftThrusterBaseScale;
        private Collider2D leftThrusterCollider;

        private Transform rightThrusterTransform;
        private Vector3 rightThrusterBasePosition;
        private Vector3 rightThrusterBaseScale;
        private Collider2D rightThrusterCollider;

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

            if (landingDustEffect == null)
            {
                landingDustEffect = GetComponent<LandingDustEffect>();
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
                leftThrusterCollider = leftThrusterTransform.GetComponent<Collider2D>();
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
                rightThrusterCollider = rightThrusterTransform.GetComponent<Collider2D>();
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

        private Coroutine spawnDustCoroutine;

        private void Start()
        {
            if (landingDustEffect != null || spawnSparkParticle != null)
            {
                spawnDustCoroutine = StartCoroutine(SpawnLandingDustRoutine());
            }
        }

        /// <summary>
        /// Memicu semburan spark radial saat pop-out dimulai (Wave 1) serta kepulan debu + spark aksen
        /// di StartPad tepat saat fase squash pop-out roket menapak landasan (Wave 2) setelah layar transisi terbuka penuh.
        /// </summary>
        private System.Collections.IEnumerator SpawnLandingDustRoutine()
        {
            bool hadActiveTransition = (gameSession != null && gameSession.IsAnyTransitionActive);

            while (gameSession != null && gameSession.IsAnyTransitionActive)
            {
                yield return null;
            }

            if (hadActiveTransition)
            {
                float wait1 = 0f;
                while (wait1 < 0.14f)
                {
                    wait1 += Time.deltaTime;
                    yield return null;
                }
            }

            // Semburkan 1 kali spark melingkar luas mengelilingi samping badan roket saat pop-out dimulai
            EmitSpawnSparkBurst();

            float wait2 = 0f;
            while (wait2 < 0.18f)
            {
                wait2 += Time.deltaTime;
                yield return null;
            }

            // Kepulan debu StartPad saat kaki roket menapak (squash)
            if (landingDustEffect != null && !isControlEnabled)
            {
                landingDustEffect.PlayLandingDust(true, true, 2.2f, 2.0f, transform.up);
            }
        }

        /// <summary>
        /// Menyemburkan satu kali partikel spark kecil lancip melingkar luas di samping keliling badan roket saat pop-out.
        /// </summary>
        private void EmitSpawnSparkBurst()
        {
            if (spawnSparkParticle == null)
            {
                return;
            }

            if (!spawnSparkParticle.isPlaying)
            {
                spawnSparkParticle.Play();
            }

            Vector3 center = transform.position;
            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                startColor = Color.white
            };

            const int radialCount = 14;
            float angleStep = 360f / radialCount;
            float baseAngleOffset = Random.Range(0f, angleStep);

            for (int i = 0; i < radialCount; i++)
            {
                bool isPrimaryRay = (i % 2 == 0);
                float angleDeg = baseAngleOffset + (i * angleStep) + Random.Range(-6f, 6f);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

                // Mulai dari cincin luar di samping body roket dan meluncur halus melingkar
                float radiusX = isPrimaryRay ? Random.Range(0.46f, 0.60f) : Random.Range(0.36f, 0.48f);
                float radiusY = isPrimaryRay ? Random.Range(0.42f, 0.54f) : Random.Range(0.32f, 0.44f);
                float speed = isPrimaryRay ? Random.Range(4.0f, 5.2f) : Random.Range(2.8f, 3.8f);
                float size = isPrimaryRay ? Random.Range(0.14f, 0.18f) : Random.Range(0.09f, 0.13f);
                float lifetime = isPrimaryRay ? Random.Range(0.32f, 0.40f) : Random.Range(0.25f, 0.32f);

                emitParams.position = new Vector3(
                    center.x + (dir.x * radiusX),
                    center.y + (dir.y * radiusY) + 0.14f,
                    center.z);
                emitParams.velocity = new Vector3(dir.x * speed, dir.y * speed, 0f);
                emitParams.startSize = size;
                emitParams.startLifetime = lifetime;

                spawnSparkParticle.Emit(emitParams, 1);
            }

            SyncSpawnSparkOutline();
        }

        private void LateUpdate()
        {
            SyncSpawnSparkOutline();
        }

        /// <summary>
        /// Menyinkronkan partikel siluet outline terhadap partikel spark pop-out tanpa alokasi memori.
        /// Otomatis berhenti saat partikel habis sehingga beban CPU = 0 selama bermain.
        /// </summary>
        public void SyncSpawnSparkOutline()
        {
            if (spawnSparkParticle == null || spawnSparkOutlineParticle == null)
            {
                return;
            }

            if (spawnSparkParticle.particleCount == 0)
            {
                if (spawnSparkParticle.isPlaying)
                {
                    spawnSparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                if (spawnSparkOutlineParticle.isPlaying || spawnSparkOutlineParticle.particleCount > 0)
                {
                    spawnSparkOutlineParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                return;
            }

            int activeCount = spawnSparkParticle.GetParticles(sparkParticleBuffer);
            if (activeCount > 0)
            {
                for (int i = 0; i < activeCount; i++)
                {
                    sparkParticleBuffer[i].startColor = spawnSparkOutlineColor;
                    sparkParticleBuffer[i].startSize += spawnSparkOutlineThickness;
                }

                if (!spawnSparkOutlineParticle.isPlaying)
                {
                    spawnSparkOutlineParticle.Play();
                }

                spawnSparkOutlineParticle.SetParticles(sparkParticleBuffer, activeCount);
            }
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
            canTriggerLandingJiggle = false;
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
            canTriggerLandingJiggle = (newState == GameState.Playing || newState == GameState.Won);

            if (isControlEnabled)
            {
                // Saat awal masuk Playing di StartPad, roket sudah menapak sehingga tidak dianggap baru jatuh dari udara
                float now = Time.time;
                float currentY = transform.position.y;
                isGroundedOnThruster = true;
                lastThrusterGroundedTime = now;
                peakAirborneY = currentY;

                isLeftThrusterGrounded = true;
                lastLeftThrusterGroundedTime = now;
                leftPeakAirborneY = currentY;

                isRightThrusterGrounded = true;
                lastRightThrusterGroundedTime = now;
                rightPeakAirborneY = currentY;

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
        /// Memeriksa apakah kontak tabrakan melibatkan collider kaki thruster dengan tumpuan dari bawah,
        /// sekaligus mengidentifikasi secara spesifik hanya kaki thruster yang benar-benar menyentuh permukaan tanah.
        /// </summary>
        private bool HasThrusterSupportContact(
            Collision2D collision,
            out float bestUpwardDot,
            out bool leftContact,
            out bool rightContact,
            out Vector2 bestNormal)
        {
            bestUpwardDot = -1f;
            leftContact = false;
            rightContact = false;
            bestNormal = transform.up;

            if (collision == null || collision.contactCount == 0)
            {
                return false;
            }

            int contactCount = collision.contactCount;
            for (int i = 0; i < contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                float upwardAlignment = Vector2.Dot(contact.normal, transform.up);
                if (upwardAlignment < 0.25f)
                {
                    continue;
                }

                if (upwardAlignment > bestUpwardDot)
                {
                    bestUpwardDot = upwardAlignment;
                    bestNormal = contact.normal;
                }

                if (contact.otherCollider != null)
                {
                    if (contact.otherCollider == leftThrusterCollider)
                    {
                        leftContact = true;
                    }
                    else if (contact.otherCollider == rightThrusterCollider)
                    {
                        rightContact = true;
                    }
                }
                else if (collision.otherCollider != null)
                {
                    if (collision.otherCollider == leftThrusterCollider)
                    {
                        leftContact = true;
                    }
                    else if (collision.otherCollider == rightThrusterCollider)
                    {
                        rightContact = true;
                    }
                }
            }

            return (leftContact || rightContact) && bestUpwardDot >= 0.25f;
        }

        /// <summary>
        /// Mendeteksi benturan fisik saat roket mendarat dari udara bertumpu pada thruster.
        /// Hanya memicu debu pada kaki thruster (kiri atau kanan) yang benar-benar menyentuh tanah.
        /// </summary>
        /// <param name="collision">Informasi tabrakan fisika 2D.</param>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            ProcessThrusterCollision(collision, true);
        }

        /// <summary>
        /// Memperbarui waktu terakhir masing-masing thruster menapak tanah dan mendeteksi jika kaki thruster kedua
        /// baru menyusul menyentuh permukaan tanah yang sama.
        /// </summary>
        /// <param name="collision">Informasi kontak fisika 2D yang sedang berlangsung.</param>
        private void OnCollisionStay2D(Collision2D collision)
        {
            ProcessThrusterCollision(collision, false);
        }

        /// <summary>
        /// Memproses kontak pendaratan per kaki thruster untuk memicu jiggle dan partikel debu secara independen.
        /// </summary>
        /// <param name="collision">Data kontak tabrakan 2D.</param>
        /// <param name="isEnterEvent">True jika dipanggil dari OnCollisionEnter2D.</param>
        private void ProcessThrusterCollision(Collision2D collision, bool isEnterEvent)
        {
            if (!HasThrusterSupportContact(collision, out _, out bool leftContact, out bool rightContact, out Vector2 groundNormal))
            {
                return;
            }

            float now = Time.time;
            float currentY = transform.position.y;
            float impactSpeed = collision.relativeVelocity.magnitude;

            bool wasAnyAirborneLongEnough = !isGroundedOnThruster &&
                                            ((now - lastThrusterGroundedTime) >= minAirborneTimeForLanding);

            bool leftJustLanded = leftContact &&
                                  !isLeftThrusterGrounded &&
                                  ((now - lastLeftThrusterGroundedTime) >= minAirborneTimeForLanding);

            bool rightJustLanded = rightContact &&
                                   !isRightThrusterGrounded &&
                                   ((now - lastRightThrusterGroundedTime) >= minAirborneTimeForLanding);

            float leftFallHeight = Mathf.Max(0f, leftPeakAirborneY - currentY);
            float rightFallHeight = Mathf.Max(0f, rightPeakAirborneY - currentY);

            isGroundedOnThruster = true;
            lastThrusterGroundedTime = now;
            peakAirborneY = currentY;

            if (leftContact)
            {
                isLeftThrusterGrounded = true;
                lastLeftThrusterGroundedTime = now;
                leftPeakAirborneY = currentY;
            }

            if (rightContact)
            {
                isRightThrusterGrounded = true;
                lastRightThrusterGroundedTime = now;
                rightPeakAirborneY = currentY;
            }

            if (!canTriggerLandingJiggle)
            {
                return;
            }

            // Picu single-cycle squish jiggle sekali saat pertama kali salah satu thruster mendarat
            if (isEnterEvent && wasAnyAirborneLongEnough && !isLandingJiggling && impactSpeed >= minLandingImpactSpeed)
            {
                float normalizedImpact = Mathf.InverseLerp(minLandingImpactSpeed, maxLandingImpactSpeed, impactSpeed);
                float targetAmplitude = Mathf.Lerp(minLandingSquishRatio, 1f, normalizedImpact);
                TriggerLandingJiggle(targetAmplitude);
            }

            // Picu partikel debu HANYA pada thruster (kiri atau kanan) yang benar-benar baru menyentuh tanah
            if (landingDustEffect != null && (leftJustLanded || rightJustLanded))
            {
                float fallHeight = 0f;
                if (leftJustLanded && rightJustLanded)
                {
                    fallHeight = Mathf.Max(leftFallHeight, rightFallHeight);
                }
                else if (leftJustLanded)
                {
                    fallHeight = leftFallHeight;
                }
                else
                {
                    fallHeight = rightFallHeight;
                }

                if (impactSpeed >= minLandingImpactSpeed || fallHeight >= 0.15f)
                {
                    landingDustEffect.PlayLandingDust(leftJustLanded, rightJustLanded, fallHeight, impactSpeed, groundNormal);
                }
            }
        }

        /// <summary>
        /// Memulai satu siklus animasi squish pendaratan.
        /// </summary>
        /// <param name="amplitude">Amplitudo kekuatan squish (0.0 sampai 1.0).</param>
        public void TriggerLandingJiggle(float amplitude)
        {
            isLandingJiggling = true;
            landingJiggleElapsed = 0f;
            landingJiggleAmplitude = Mathf.Clamp01(amplitude);
        }

        /// <summary>
        /// Mengembalikan seluruh visual ke kondisi awal tanpa deformasi.
        /// </summary>
        public void ResetVisualState()
        {
            float now = Time.time;
            float currentY = transform.position.y;

            currentSquishIntensity = 0f;
            isThrusting = false;
            isLandingJiggling = false;
            landingJiggleElapsed = 0f;
            landingJiggleAmplitude = 0f;

            isGroundedOnThruster = true;
            lastThrusterGroundedTime = now;
            peakAirborneY = currentY;

            isLeftThrusterGrounded = true;
            lastLeftThrusterGroundedTime = now;
            leftPeakAirborneY = currentY;

            isRightThrusterGrounded = true;
            lastRightThrusterGroundedTime = now;
            rightPeakAirborneY = currentY;

            if (isDeformed)
            {
                RestoreBasePose();
                isDeformed = false;
            }
        }

        private void Update()
        {
            float now = Time.time;
            float currentY = transform.position.y;

            // Jika tidak ada kontak thruster selama beberapa frame fisika (misal sedang terbang), tandai sudah mengudara
            if (isGroundedOnThruster && (now - lastThrusterGroundedTime) > 0.08f)
            {
                isGroundedOnThruster = false;
                peakAirborneY = currentY;
            }

            if (isLeftThrusterGrounded && (now - lastLeftThrusterGroundedTime) > 0.08f)
            {
                isLeftThrusterGrounded = false;
                leftPeakAirborneY = currentY;
            }

            if (isRightThrusterGrounded && (now - lastRightThrusterGroundedTime) > 0.08f)
            {
                isRightThrusterGrounded = false;
                rightPeakAirborneY = currentY;
            }

            // Lacak titik tertinggi selama masing-masing thruster mengudara untuk mengukur ketinggian jatuh
            if (!isGroundedOnThruster && currentY > peakAirborneY)
            {
                peakAirborneY = currentY;
            }

            if (!isLeftThrusterGrounded && currentY > leftPeakAirborneY)
            {
                leftPeakAirborneY = currentY;
            }

            if (!isRightThrusterGrounded && currentY > rightPeakAirborneY)
            {
                rightPeakAirborneY = currentY;
            }

            // Validasi skala dasar jika sempat tertangkap 0 sebelum fase spawn selesai
            ValidateBaseScales();

            float targetIntensity = (isThrusting && isControlEnabled) ? 1f : 0f;
            float speed = (targetIntensity > currentSquishIntensity) ? squishSpeed : releaseSpeed;

            currentSquishIntensity = Mathf.MoveTowards(currentSquishIntensity, targetIntensity, speed * Time.deltaTime);

            // Hitung gelombang squish pendaratan sekali jalan
            float landingWave = 0f;
            if (isLandingJiggling)
            {
                landingJiggleElapsed += Time.deltaTime;
                if (landingJiggleElapsed >= landingJiggleDuration)
                {
                    isLandingJiggling = false;
                    landingJiggleElapsed = 0f;
                    landingJiggleAmplitude = 0f;
                }
                else
                {
                    float decay = Mathf.Exp(-landingJiggleDamping * landingJiggleElapsed);
                    const float peakBoost = 1.45f;
                    landingWave = Mathf.Sin(landingJiggleElapsed * landingJiggleFrequency) * decay * landingJiggleAmplitude * peakBoost;
                }
            }

            ApplyDeformation(currentSquishIntensity, landingWave);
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
        /// Menerapkan kombinasi deformasi skala dorongan (thrust stretch) dan pendaratan (landing squash)
        /// pada Body serta kedua Thruster.
        /// </summary>
        /// <param name="thrustIntensity">Nilai intensitas dorongan aktif (0.0 sampai 1.0).</param>
        /// <param name="landingWave">Nilai simpangan pegas pendaratan (+ = squash turun, - = rebound naik).</param>
        private void ApplyDeformation(float thrustIntensity, float landingWave)
        {
            if (!isInitialized)
            {
                InitializeVisualTargets();
            }

            bool hasThrust = thrustIntensity > 0.0001f;
            bool hasLanding = Mathf.Abs(landingWave) > 0.0005f;

            // Jika sedang idle penuh (tidak thrust dan tidak jiggle mendarat), pulihkan pose dasar
            if (!hasThrust && !hasLanding)
            {
                if (isDeformed)
                {
                    RestoreBasePose();
                    isDeformed = false;
                }
                return;
            }

            isDeformed = true;

            // 1. Komponen getaran dorongan mesin (aktif saat thrusting)
            float bodyPulse = hasThrust ? Mathf.Sin(Time.time * bodyPulseFrequency) * bodyPulseAmplitude * thrustIntensity : 0f;
            float thrusterPulse = hasThrust ? Mathf.Sin(Time.time * thrusterPulseFrequency) * thrusterPulseAmplitude * thrustIntensity : 0f;

            // 2. Kombinasi pengali skala untuk Body (Thrust = memanjang vertikal, Landing = memendek vertikal & melebar horizontal)
            float bodyScaleMultiplierY = 1f
                + (bodyVerticalStretch * thrustIntensity) + bodyPulse
                - (landingBodyVerticalSquash * landingWave);

            float bodyScaleMultiplierX = 1f
                - (bodyHorizontalSquash * thrustIntensity) - (bodyPulse * 0.5f)
                + (landingBodyHorizontalExpand * landingWave);

            // 3. Kombinasi pengali skala untuk Thruster
            float thrusterScaleMultiplierY = 1f
                + (thrusterVerticalStretch * thrustIntensity) + thrusterPulse
                - (landingThrusterVerticalSquash * landingWave);

            float thrusterScaleMultiplierX = 1f
                - (thrusterHorizontalSquash * thrustIntensity) - (thrusterPulse * 0.5f)
                + (landingThrusterHorizontalExpand * landingWave);

            bodyScaleMultiplierX = Mathf.Max(bodyScaleMultiplierX, 0.2f);
            bodyScaleMultiplierY = Mathf.Max(bodyScaleMultiplierY, 0.2f);

            // Offset dorongan mesin & kompensasi tumpuan bawah kaki thruster agar tidak terangkat dari tanah saat squash
            float pushOffsetY = (thrusterPushOffset * thrustIntensity) + (thrusterPulse * 0.35f);
            const float thrusterHalfHeight = 1.0f;
            float footAnchorCompensationY = -thrusterHalfHeight * (1f - thrusterScaleMultiplierY) - (landingBodyDipOffset * landingWave);
            float splayOffsetX = landingThrusterSplayOffset * landingWave;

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

                // Karena thruster adalah child dari root, kompensasi skala & posisi lokal thruster
                // agar alas bawah collider thruster tetap menempel di tanah dan tidak memicu OnCollisionEnter2D berulang
                float thrusterRelScaleX = thrusterScaleMultiplierX / bodyScaleMultiplierX;
                float thrusterRelScaleY = thrusterScaleMultiplierY / bodyScaleMultiplierY;

                if (leftThrusterTransform != null)
                {
                    Vector3 validLeftScale = (leftThrusterBaseScale.x >= 0.1f) ? leftThrusterBaseScale : Vector3.one;
                    leftThrusterTransform.localScale = new Vector3(
                        validLeftScale.x * thrusterRelScaleX,
                        validLeftScale.y * thrusterRelScaleY,
                        validLeftScale.z
                    );

                    float compensatedX = (leftThrusterBasePosition.x - splayOffsetX) / bodyScaleMultiplierX;
                    float compensatedY = (leftThrusterBasePosition.y + pushOffsetY + footAnchorCompensationY) / bodyScaleMultiplierY;
                    leftThrusterTransform.localPosition = new Vector3(compensatedX, compensatedY, leftThrusterBasePosition.z);
                }

                if (rightThrusterTransform != null)
                {
                    Vector3 validRightScale = (rightThrusterBaseScale.x >= 0.1f) ? rightThrusterBaseScale : Vector3.one;
                    rightThrusterTransform.localScale = new Vector3(
                        validRightScale.x * thrusterRelScaleX,
                        validRightScale.y * thrusterRelScaleY,
                        validRightScale.z
                    );

                    float compensatedX = (rightThrusterBasePosition.x + splayOffsetX) / bodyScaleMultiplierX;
                    float compensatedY = (rightThrusterBasePosition.y + pushOffsetY + footAnchorCompensationY) / bodyScaleMultiplierY;
                    rightThrusterTransform.localPosition = new Vector3(compensatedX, compensatedY, rightThrusterBasePosition.z);
                }
            }
            else
            {
                if (bodyTransform != null)
                {
                    bodyTransform.localScale = new Vector3(
                        validBaseScale.x * bodyScaleMultiplierX,
                        validBaseScale.y * bodyScaleMultiplierY,
                        validBaseScale.z
                    );
                    bodyTransform.localPosition = bodyBasePosition + new Vector3(0f, (pushOffsetY * 0.5f) - (landingBodyDipOffset * landingWave), 0f);
                }

                if (leftThrusterTransform != null)
                {
                    Vector3 validLeftScale = (leftThrusterBaseScale.x >= 0.1f) ? leftThrusterBaseScale : Vector3.one;
                    leftThrusterTransform.localScale = new Vector3(
                        validLeftScale.x * thrusterScaleMultiplierX,
                        validLeftScale.y * thrusterScaleMultiplierY,
                        validLeftScale.z
                    );
                    leftThrusterTransform.localPosition = leftThrusterBasePosition + new Vector3(-splayOffsetX, pushOffsetY + footAnchorCompensationY, 0f);
                }

                if (rightThrusterTransform != null)
                {
                    Vector3 validRightScale = (rightThrusterBaseScale.x >= 0.1f) ? rightThrusterBaseScale : Vector3.one;
                    rightThrusterTransform.localScale = new Vector3(
                        validRightScale.x * thrusterScaleMultiplierX,
                        validRightScale.y * thrusterScaleMultiplierY,
                        validRightScale.z
                    );
                    rightThrusterTransform.localPosition = rightThrusterBasePosition + new Vector3(splayOffsetX, pushOffsetY + footAnchorCompensationY, 0f);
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

        /// <summary>
        /// Memaksa seluruh visual roket kembali ke pose istirahat dasar seketika.
        /// Dipanggil oleh ExplosionEffect sebelum serpihan ledakan menyalin skala,
        /// agar serpihan tidak membekukan nilai squash/stretch yang sedang aktif saat roket hancur.
        /// </summary>
        public void ForceRestPose()
        {
            currentSquishIntensity = 0f;
            isLandingJiggling = false;
            landingJiggleElapsed = 0f;
            landingJiggleAmplitude = 0f;
            isDeformed = false;
            RestoreBasePose();
        }
    }
}
