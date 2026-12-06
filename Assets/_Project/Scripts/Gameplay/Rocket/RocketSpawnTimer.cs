using System.Collections;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengelola animasi pop-out juicy (elastic squash & stretch asimetris, stagger kaki thruster,
    /// dan micro tilt-snap) saat roket muncul di Start Pad serta memicu sinyal selesainya spawn.
    /// </summary>
    public class RocketSpawnTimer : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Transform target yang dianimasikan skalanya. Menggunakan transform roket jika tidak diisi.</summary>
        [SerializeField] private Transform visualTransform;

        /// <summary>Transform kaki thruster kiri untuk efek follow-through (stagger).</summary>
        [SerializeField] private Transform leftThrusterTransform;

        /// <summary>Transform kaki thruster kanan untuk efek follow-through (stagger).</summary>
        [SerializeField] private Transform rightThrusterTransform;

        /// <summary>Konfigurasi parameter fisik dan durasi roket.</summary>
        [SerializeField] private RocketConfig config;

        /// <summary>Data sesi aktif untuk menunggu hingga transisi layar (scene/level) selesai sebelum memulai pop-out.</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Event Channels")]

        /// <summary>Event channel pemancar sinyal bahwa animasi kemunculan roket telah selesai.</summary>
        [SerializeField] private VoidEventChannel onRocketSpawnFinishedChannel;

        [Header("Juicy Pop-Out Tuning")]

        /// <summary>Pengali skala horizontal badan saat melenting keluar di Fase 1 (memanjang ramping).</summary>
        [SerializeField] private float popStretchScaleX = 0.78f;

        /// <summary>Pengali skala vertikal badan saat melenting keluar di Fase 1 (memanjang tinggi).</summary>
        [SerializeField] private float popStretchScaleY = 1.24f;

        /// <summary>Pengali skala horizontal badan saat membal mendarat di Fase 2 (squash melebar).</summary>
        [SerializeField] private float popSquashScaleX = 1.15f;

        /// <summary>Pengali skala vertikal badan saat membal mendarat di Fase 2 (squash memendek).</summary>
        [SerializeField] private float popSquashScaleY = 0.86f;

        /// <summary>Sudut ayunan rotasi mikro maksimum (derajat) saat roket pop-out.</summary>
        [SerializeField] private float popTiltAngleDegrees = 6.5f;

        /// <summary>Proporsi jeda keterlambatan munculnya kaki thruster dibanding badan roket (0.14 = 14% durasi).</summary>
        [Range(0f, 0.35f)]
        [SerializeField] private float thrusterStaggerRatio = 0.14f;

        /// <summary>Sudut bukaan maksimum kaki thruster (derajat) saat menyentak keluar.</summary>
        [SerializeField] private float thrusterFlareAngleDegrees = 14f;

        /// <summary>Jarak bukaan horizontal lokal kaki thruster saat menyentak mendarat.</summary>
        [SerializeField] private float thrusterSplayOffset = 0.18f;

        /// <summary>Jeda singkat setelah layar transisi selesai terbuka penuh sebelum pop-out dimulai (detik).</summary>
        [SerializeField] private float postTransitionDelaySeconds = 0.14f;

        /// <summary>Skala target akhir roket.</summary>
        private Vector3 targetScale;

        /// <summary>Rotasi lokal dasar target transform sebelum pop-out.</summary>
        private Quaternion baseRotation;

        /// <summary>Rigidbody2D roket untuk menahan posisi spawn selama menunggu layar transisi selesai.</summary>
        private Rigidbody2D rocketRigidbody;

        /// <summary>Pose dasar kaki thruster kiri.</summary>
        private Vector3 leftThrusterBasePos;
        private Vector3 leftThrusterBaseScale = Vector3.one;
        private Quaternion leftThrusterBaseRot = Quaternion.identity;

        /// <summary>Pose dasar kaki thruster kanan.</summary>
        private Vector3 rightThrusterBasePos;
        private Vector3 rightThrusterBaseScale = Vector3.one;
        private Quaternion rightThrusterBaseRot = Quaternion.identity;

        /// <summary>Apakah proses spawning telah selesai.</summary>
        private bool isSpawnFinished;

        /// <summary>
        /// Transform aktif yang diskalakan.
        /// </summary>
        private Transform TargetTransform => visualTransform != null ? visualTransform : transform;

        /// <summary>
        /// Menginisialisasi referensi thruster dan menyimpan skala target sebelum disembunyikan.
        /// </summary>
        private void Awake()
        {
            rocketRigidbody = GetComponent<Rigidbody2D>();

            if (leftThrusterTransform == null)
            {
                leftThrusterTransform = transform.Find("ThrusterLeft");
            }

            if (rightThrusterTransform == null)
            {
                rightThrusterTransform = transform.Find("ThrusterRight");
            }

            if (leftThrusterTransform != null)
            {
                leftThrusterBasePos = leftThrusterTransform.localPosition;
                leftThrusterBaseScale = leftThrusterTransform.localScale;
                leftThrusterBaseRot = leftThrusterTransform.localRotation;
            }

            if (rightThrusterTransform != null)
            {
                rightThrusterBasePos = rightThrusterTransform.localPosition;
                rightThrusterBaseScale = rightThrusterTransform.localScale;
                rightThrusterBaseRot = rightThrusterTransform.localRotation;
            }

            targetScale = TargetTransform.localScale;
            baseRotation = TargetTransform.localRotation;
            TargetTransform.localScale = Vector3.zero;
        }

        private Coroutine spawnPopCoroutine;

        /// <summary>
        /// Memulai animasi kemunculan roket saat objek aktif.
        /// </summary>
        private void Start()
        {
            spawnPopCoroutine = StartCoroutine(SpawnPopRoutine());
        }

        private void OnDisable()
        {
            if (spawnPopCoroutine != null)
            {
                StopCoroutine(spawnPopCoroutine);
                spawnPopCoroutine = null;
            }
        }

        /// <summary>
        /// Menunggu hingga transisi layar (SceneTransitionScreen / LevelTransitionScreen) selesai bila sedang aktif,
        /// memberi jeda singkat saat layar sudah bersih, lalu menjalankan animasi pop-out 3 fase.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator SpawnPopRoutine()
        {
            Vector3 initialSpawnPos = transform.position;
            Quaternion initialSpawnRot = transform.rotation;

            bool hadActiveTransition = (gameSession != null && gameSession.IsAnyTransitionActive);

            // 1. Tunggu sampai SceneTransitionScreen atau LevelTransitionScreen selesai membuka layar penuh
            while (gameSession != null && gameSession.IsAnyTransitionActive)
            {
                HoldHiddenAtSpawn(initialSpawnPos, initialSpawnRot);
                yield return null;
            }

            // 2. Beri jeda napas singkat setelah tirai transisi benar-benar hilang sebelum roket pop-out
            if (hadActiveTransition && postTransitionDelaySeconds > 0f)
            {
                float delayElapsed = 0f;
                while (delayElapsed < postTransitionDelaySeconds)
                {
                    delayElapsed += Time.deltaTime;
                    HoldHiddenAtSpawn(initialSpawnPos, initialSpawnRot);
                    yield return null;
                }
            }

            float duration = config != null ? Mathf.Max(config.SpawnDurationSeconds, 0.42f) : 0.42f;

            if (duration <= 0f)
            {
                CompleteSpawn();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                ApplyJuicyPopFrame(t);

                yield return null;
            }

            CompleteSpawn();
        }

        /// <summary>
        /// Menahan visual roket pada skala 0 dan mengunci posisi/kecepatan fisika selama menunggu transisi layar selesai.
        /// </summary>
        private void HoldHiddenAtSpawn(Vector3 initialSpawnPos, Quaternion initialSpawnRot)
        {
            TargetTransform.localScale = Vector3.zero;
            transform.SetPositionAndRotation(initialSpawnPos, initialSpawnRot);
            if (rocketRigidbody != null)
            {
                rocketRigidbody.linearVelocity = Vector2.zero;
                rocketRigidbody.angularVelocity = 0f;
            }
        }

        /// <summary>
        /// Menghitung dan menerapkan transformasi skala asimetris, rotasi mikro, serta stagger thruster pada waktu ternormalisasi t.
        /// </summary>
        /// <param name="t">Waktu ternormalisasi (0.0 sampai 1.0).</param>
        private void ApplyJuicyPopFrame(float t)
        {
            EvaluateBodyPopMultipliers(t, out float bodyMultX, out float bodyMultY);

            TargetTransform.localScale = new Vector3(
                targetScale.x * bodyMultX,
                targetScale.y * bodyMultY,
                targetScale.z
            );

            // Micro Tilt-Snap: ayunan rotasi kecil saat melenting keluar yang meredam ke 0 derajat
            float tiltEnvelope = Mathf.Pow(1f - t, 2f) * Mathf.Clamp01(t * 8f);
            float tiltAngle = Mathf.Sin(t * Mathf.PI * 2.5f) * popTiltAngleDegrees * tiltEnvelope;
            TargetTransform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, tiltAngle);

            // Overlapping Action / Stagger pada ThrusterLeft dan ThrusterRight
            ApplyStaggeredThrusterPose(t, bodyMultX, bodyMultY);
        }

        /// <summary>
        /// Mengevaluasi pengali skala X dan Y badan roket pada 3 fase pop-out (Stretch -> Squash -> Settle).
        /// </summary>
        private void EvaluateBodyPopMultipliers(float t, out float multX, out float multY)
        {
            const float phase1End = 0.42f;
            const float phase2End = 0.74f;

            if (t < phase1End)
            {
                // Fase 1: Melenting keluar memanjang vertikal (EaseOutCubic)
                float u = t / phase1End;
                float easeOut = 1f - Mathf.Pow(1f - u, 3f);
                multX = Mathf.LerpUnclamped(0f, popStretchScaleX, easeOut);
                multY = Mathf.LerpUnclamped(0f, popStretchScaleY, easeOut);
            }
            else if (t < phase2End)
            {
                // Fase 2: Membal melebar saat menapak StartPad (Impact Squash)
                float u = (t - phase1End) / (phase2End - phase1End);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                multX = Mathf.LerpUnclamped(popStretchScaleX, popSquashScaleX, smoothU);
                multY = Mathf.LerpUnclamped(popStretchScaleY, popSquashScaleY, smoothU);
            }
            else
            {
                // Fase 3: Pantulan balik halus menuju ukuran normal (1.0, 1.0)
                float u = (t - phase2End) / (1f - phase2End);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                float rebound = Mathf.Sin(u * Mathf.PI) * 0.045f;
                multX = Mathf.LerpUnclamped(popSquashScaleX, 1f, smoothU) - rebound;
                multY = Mathf.LerpUnclamped(popSquashScaleY, 1f, smoothU) + rebound;
            }
        }

        /// <summary>
        /// Menerapkan animasi keterlambatan (stagger), bukaan sudut (flare), dan splay pada kedua kaki thruster.
        /// </summary>
        private void ApplyStaggeredThrusterPose(float t, float bodyMultX, float bodyMultY)
        {
            if (leftThrusterTransform == null && rightThrusterTransform == null)
            {
                return;
            }

            float safeBodyX = Mathf.Max(bodyMultX, 0.08f);
            float safeBodyY = Mathf.Max(bodyMultY, 0.08f);

            float tThruster = Mathf.Clamp01((t - thrusterStaggerRatio) / Mathf.Max(0.01f, 1f - thrusterStaggerRatio));

            float thrusterWorldScaleX;
            float thrusterWorldScaleY;
            float horizontalSplay;
            float verticalSnapOffset;
            float flareAngle;

            if (t < thrusterStaggerRatio)
            {
                // Kaki thruster masih melipat di dekat badan sebelum menyentak keluar
                float preT = t / Mathf.Max(0.001f, thrusterStaggerRatio);
                thrusterWorldScaleX = 0.12f * preT;
                thrusterWorldScaleY = 0.12f * preT;
                horizontalSplay = -0.28f * (1f - preT);
                verticalSnapOffset = 0.24f;
                flareAngle = -thrusterFlareAngleDegrees * 0.6f;
            }
            else if (tThruster < 0.45f)
            {
                // Kaki thruster menyentak keluar dengan overshoot elastis dan sudut membuka (flare)
                float u = tThruster / 0.45f;
                float easeOutBack = 1f + 2.2f * Mathf.Pow(u - 1f, 3f) + 1.2f * Mathf.Pow(u - 1f, 2f);
                thrusterWorldScaleX = Mathf.LerpUnclamped(0.12f, 1.16f, easeOutBack);
                thrusterWorldScaleY = Mathf.LerpUnclamped(0.12f, 1.18f, easeOutBack);
                horizontalSplay = Mathf.LerpUnclamped(-0.10f, thrusterSplayOffset, u);
                verticalSnapOffset = Mathf.LerpUnclamped(0.24f, -0.04f, u);
                flareAngle = Mathf.Sin(u * Mathf.PI) * thrusterFlareAngleDegrees;
            }
            else
            {
                // Kaki thruster ikut menahan beban squash lalu kembali ke pose dasar
                float u = (tThruster - 0.45f) / 0.55f;
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                float squashWave = Mathf.Sin(u * Mathf.PI);
                thrusterWorldScaleX = Mathf.LerpUnclamped(1.16f, 1f, smoothU) + (0.08f * squashWave);
                thrusterWorldScaleY = Mathf.LerpUnclamped(1.18f, 1f, smoothU) - (0.10f * squashWave);
                horizontalSplay = Mathf.LerpUnclamped(thrusterSplayOffset, 0f, smoothU);
                verticalSnapOffset = Mathf.LerpUnclamped(-0.04f, 0f, smoothU);
                flareAngle = Mathf.LerpUnclamped(thrusterFlareAngleDegrees * 0.35f, 0f, smoothU) * (1f - smoothU);
            }

            float relScaleX = thrusterWorldScaleX / safeBodyX;
            float relScaleY = thrusterWorldScaleY / safeBodyY;

            if (leftThrusterTransform != null)
            {
                leftThrusterTransform.localScale = new Vector3(
                    leftThrusterBaseScale.x * relScaleX,
                    leftThrusterBaseScale.y * relScaleY,
                    leftThrusterBaseScale.z
                );
                leftThrusterTransform.localPosition = new Vector3(
                    leftThrusterBasePos.x - horizontalSplay,
                    leftThrusterBasePos.y + verticalSnapOffset,
                    leftThrusterBasePos.z
                );
                leftThrusterTransform.localRotation = leftThrusterBaseRot * Quaternion.Euler(0f, 0f, -flareAngle);
            }

            if (rightThrusterTransform != null)
            {
                rightThrusterTransform.localScale = new Vector3(
                    rightThrusterBaseScale.x * relScaleX,
                    rightThrusterBaseScale.y * relScaleY,
                    rightThrusterBaseScale.z
                );
                rightThrusterTransform.localPosition = new Vector3(
                    rightThrusterBasePos.x + horizontalSplay,
                    rightThrusterBasePos.y + verticalSnapOffset,
                    rightThrusterBasePos.z
                );
                rightThrusterTransform.localRotation = rightThrusterBaseRot * Quaternion.Euler(0f, 0f, flareAngle);
            }
        }

        /// <summary>
        /// Menuntaskan skala serta pose akhir dan menyiarkan event OnRocketSpawnFinished.
        /// </summary>
        private void CompleteSpawn()
        {
            if (isSpawnFinished)
            {
                return;
            }

            isSpawnFinished = true;
            TargetTransform.localScale = targetScale;
            TargetTransform.localRotation = baseRotation;

            if (leftThrusterTransform != null)
            {
                leftThrusterTransform.localScale = leftThrusterBaseScale;
                leftThrusterTransform.localPosition = leftThrusterBasePos;
                leftThrusterTransform.localRotation = leftThrusterBaseRot;
            }

            if (rightThrusterTransform != null)
            {
                rightThrusterTransform.localScale = rightThrusterBaseScale;
                rightThrusterTransform.localPosition = rightThrusterBasePos;
                rightThrusterTransform.localRotation = rightThrusterBaseRot;
            }

            if (onRocketSpawnFinishedChannel != null)
            {
                onRocketSpawnFinishedChannel.RaiseEvent();
            }
        }
    }
}
