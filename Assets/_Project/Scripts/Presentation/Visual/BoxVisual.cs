using ProjectRocket.Core;
using ProjectRocket.Data;
using ProjectRocket.Presentation.Puzzle;
using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Visual untuk entitas Box: menerapkan modulasi warna dari BoxColorDefinition, menampilkan simbol pembeda,
    /// serta memberi respon visual kecil (misal sedikit scale pop) saat kargo diangkut/dilepas (PRD 10.2).
    /// </summary>
    [ExecuteAlways]
    public class BoxVisual : MonoBehaviour
    {
        [Header("Renderers")]

        [SerializeField] private SpriteRenderer baseRenderer;
        [SerializeField] private SpriteRenderer symbolRenderer;

        [Header("Visual Set")]

        [SerializeField] private BoxColorVisualSet visualSet;

        [Header("Spawn Pop-out Tuning")]
        [Tooltip("Durasi animasi elastis pop-out saat kargo Box muncul (detik).")]
        [SerializeField] private float popDurationSeconds = 0.45f;

        [Tooltip("Skala peregangan awal vertikal (memanjang tinggi/ramping).")]
        [SerializeField] private float stretchScaleY = 1.30f;

        [Tooltip("Skala penyusutan awal horizontal.")]
        [SerializeField] private float stretchScaleX = 0.72f;

        [Tooltip("Skala bantingan squash melebar saat mendarat.")]
        [SerializeField] private float squashScaleX = 1.25f;

        [Tooltip("Skala bantingan squash memendek vertikal saat mendarat.")]
        [SerializeField] private float squashScaleY = 0.78f;

        [Tooltip("Rentang sudut tilt acak saat melenting keluar (derajat).")]
        [SerializeField] private float maxRandomTiltAngle = 14f;

        [Tooltip("Rentang offset dorongan horizontal acak saat pop-out (unit).")]
        [SerializeField] private float maxRandomHorizontalOffset = 0.12f;

        [Tooltip("Data sesi aktif untuk mendeteksi status transisi layar (Scene/Level transition).")]
        [SerializeField] private GameSession gameSession;

        [Tooltip("Jeda tambahan setelah tirai transisi terbuka penuh sebelum Box pop-out (detik).")]
        [SerializeField] private float postTransitionDelaySeconds = 0.12f;

        [Tooltip("Efek partikel spark runcing saat pop-out.")]
        [SerializeField] private ParticleSystem spawnSparkParticle;

        [Tooltip("Efek siluet outline spark partikel (#140A34).")]
        [SerializeField] private ParticleSystem spawnSparkOutlineParticle;

        [Tooltip("Warna siluet outline partikel spark.")]
        [SerializeField] private Color32 sparkOutlineColor = new Color32(20, 10, 52, 255);

        [Tooltip("Ketebalan ekstra ukuran partikel outline spark.")]
        [SerializeField] private float sparkOutlineThickness = 0.08f;

        private readonly ParticleSystem.Particle[] sparkParticleBuffer = new ParticleSystem.Particle[32];

        private IBoxStateProvider stateProvider;
        private IPuzzleColorEntity colorEntity;
        private Vector3 initialScale;
        private Vector3 initialLocalPosition;
        private Quaternion initialLocalRotation;
        private Coroutine spawnPopCoroutine;
        private Rigidbody2D boxRigidbody;

        private void Awake()
        {
            initialScale = transform.localScale;
            initialLocalPosition = transform.localPosition;
            initialLocalRotation = transform.localRotation;
            FindReferences();
            ApplyVisual();
        }

        private void OnEnable()
        {
            FindReferences();
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged += HandleCarriedStateChanged;
                stateProvider.OnBoxSpawned += TriggerSpawnPop;
            }

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged += ApplyVisual;
            }

            ApplyVisual();
        }

        private void OnDisable()
        {
            if (stateProvider != null)
            {
                stateProvider.OnCarriedStateChanged -= HandleCarriedStateChanged;
                stateProvider.OnBoxSpawned -= TriggerSpawnPop;
            }

            if (colorEntity != null)
            {
                colorEntity.OnColorChanged -= ApplyVisual;
            }

            if (spawnPopCoroutine != null)
            {
                StopCoroutine(spawnPopCoroutine);
                spawnPopCoroutine = null;
                ResetPose();
            }
        }

        private void LateUpdate()
        {
            SyncSpawnSparkOutline();
        }

        private void OnValidate()
        {
            FindReferences();
            ApplyVisual();
        }

        private void FindReferences()
        {
            if (baseRenderer == null)
            {
                baseRenderer = GetComponent<SpriteRenderer>();
            }

            if (symbolRenderer == null)
            {
                var symbolTransform = transform.Find("BoxSymbol");
                if (symbolTransform != null)
                {
                    symbolRenderer = symbolTransform.GetComponent<SpriteRenderer>();
                }
            }

            if (boxRigidbody == null)
            {
                boxRigidbody = GetComponent<Rigidbody2D>();
            }

            if (spawnSparkParticle == null)
            {
                var sparkTr = transform.Find("SpawnSpark");
                if (sparkTr != null)
                {
                    spawnSparkParticle = sparkTr.GetComponent<ParticleSystem>();
                }
            }

            if (spawnSparkOutlineParticle == null)
            {
                var sparkOutTr = transform.Find("SpawnSparkOutline");
                if (sparkOutTr != null)
                {
                    spawnSparkOutlineParticle = sparkOutTr.GetComponent<ParticleSystem>();
                }
            }

            if (colorEntity == null)
            {
                colorEntity = GetComponent<IPuzzleColorEntity>();
                if (colorEntity == null)
                {
                    colorEntity = GetComponentInParent<IPuzzleColorEntity>();
                }
            }

            if (stateProvider == null)
            {
                stateProvider = GetComponentInParent<IBoxStateProvider>();
            }
        }

        /// <summary>
        /// Memicu animasi elastis pop-out saat kargo Box muncul di level.
        /// </summary>
        public void TriggerSpawnPop()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (spawnPopCoroutine != null)
            {
                StopCoroutine(spawnPopCoroutine);
            }

            spawnPopCoroutine = StartCoroutine(SpawnPopRoutine());
        }

        private System.Collections.IEnumerator SpawnPopRoutine()
        {
            bool hadActiveTransition = (gameSession != null && gameSession.IsAnyTransitionActive);

            // 1. Tunggu hingga layar transisi (SceneTransitionScreen / LevelTransitionScreen) selesai membuka
            while (gameSession != null && gameSession.IsAnyTransitionActive)
            {
                transform.localScale = Vector3.zero;
                yield return null;
            }

            // 2. Beri jeda singkat setelah tirai transisi selesai terbuka sebelum pop-out dimulai
            if (hadActiveTransition && postTransitionDelaySeconds > 0f)
            {
                float delayElapsed = 0f;
                while (delayElapsed < postTransitionDelaySeconds)
                {
                    delayElapsed += Time.deltaTime;
                    transform.localScale = Vector3.zero;
                    yield return null;
                }
            }

            // Ambil sedikit variasi acak agar setiap Box memiliki nuansa popping organik yang berbeda
            float randomTilt = Random.Range(-maxRandomTiltAngle, maxRandomTiltAngle);
            float randomXOffset = Random.Range(-maxRandomHorizontalOffset, maxRandomHorizontalOffset);
            float randomDurationOffset = Random.Range(-0.04f, 0.05f);
            float totalDuration = Mathf.Max(0.25f, popDurationSeconds + randomDurationOffset);

            EmitSpawnSparkBurst();

            float elapsed = 0f;
            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / totalDuration);

                EvaluatePopMultipliers(t, out float multX, out float multY);

                // Skala elastis squash & stretch
                transform.localScale = new Vector3(
                    initialScale.x * multX,
                    initialScale.y * multY,
                    initialScale.z
                );

                // Tilt rotasi organik melenting acak dan meredam ke 0
                float tiltEnvelope = Mathf.Pow(1f - t, 2f) * Mathf.Clamp01(t * 7f);
                float currentTilt = Mathf.Sin(t * Mathf.PI * 2.2f) * randomTilt * tiltEnvelope;
                transform.localRotation = initialLocalRotation * Quaternion.Euler(0f, 0f, currentTilt);

                // Offset mikro horizontal melenting
                float horizOffset = Mathf.Sin(t * Mathf.PI) * randomXOffset * Mathf.Pow(1f - t, 1.5f);
                transform.localPosition = new Vector3(
                    initialLocalPosition.x + horizOffset,
                    initialLocalPosition.y,
                    initialLocalPosition.z
                );

                yield return null;
            }

            ResetPose();
            spawnPopCoroutine = null;
        }

        private void EvaluatePopMultipliers(float t, out float multX, out float multY)
        {
            const float phase1End = 0.40f;
            const float phase2End = 0.72f;

            if (t < phase1End)
            {
                // Fase 1: Melenting keluar memanjang ramping ke atas (EaseOutCubic)
                float u = t / phase1End;
                float easeOut = 1f - Mathf.Pow(1f - u, 3f);
                multX = Mathf.LerpUnclamped(0f, stretchScaleX, easeOut);
                multY = Mathf.LerpUnclamped(0f, stretchScaleY, easeOut);
            }
            else if (t < phase2End)
            {
                // Fase 2: Bantingan squash elastis melebar menapak pad
                float u = (t - phase1End) / (phase2End - phase1End);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                multX = Mathf.LerpUnclamped(stretchScaleX, squashScaleX, smoothU);
                multY = Mathf.LerpUnclamped(stretchScaleY, squashScaleY, smoothU);
            }
            else
            {
                // Fase 3: Pantulan balik halus dan settle ke ukuran normal
                float u = (t - phase2End) / (1f - phase2End);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                float wobble = Mathf.Sin(u * Mathf.PI * 1.5f) * 0.05f * (1f - u);
                multX = Mathf.LerpUnclamped(squashScaleX, 1f, smoothU) + wobble;
                multY = Mathf.LerpUnclamped(squashScaleY, 1f, smoothU) - wobble;
            }
        }

        private void ResetPose()
        {
            transform.localScale = initialScale;
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
        }

        /// <summary>
        /// Menyemburkan letupan partikel spark bintang kecil di sekeliling Box saat pop-out.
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

            const int radialCount = 10;
            float angleStep = 360f / radialCount;
            float baseAngleOffset = Random.Range(0f, angleStep);

            for (int i = 0; i < radialCount; i++)
            {
                bool isPrimaryRay = (i % 2 == 0);
                float angleDeg = baseAngleOffset + (i * angleStep) + Random.Range(-8f, 8f);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

                float radius = isPrimaryRay ? Random.Range(0.24f, 0.36f) : Random.Range(0.18f, 0.28f);
                float speed = isPrimaryRay ? Random.Range(2.8f, 4.0f) : Random.Range(1.8f, 2.8f);
                float size = isPrimaryRay ? Random.Range(0.10f, 0.14f) : Random.Range(0.07f, 0.10f);
                float lifetime = isPrimaryRay ? Random.Range(0.24f, 0.32f) : Random.Range(0.18f, 0.25f);

                emitParams.position = new Vector3(
                    center.x + (dir.x * radius),
                    center.y + (dir.y * radius),
                    center.z
                );
                emitParams.velocity = new Vector3(dir.x * speed, dir.y * speed, 0f);
                emitParams.startSize = size;
                emitParams.startLifetime = lifetime;

                spawnSparkParticle.Emit(emitParams, 1);
            }

            SyncSpawnSparkOutline();
        }

        /// <summary>
        /// Menyinkronkan siluet partikel outline terhadap spark utama tanpa alokasi GC di LateUpdate.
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
                    sparkParticleBuffer[i].startColor = sparkOutlineColor;
                    sparkParticleBuffer[i].startSize += sparkOutlineThickness;
                }

                if (!spawnSparkOutlineParticle.isPlaying)
                {
                    spawnSparkOutlineParticle.Play();
                }

                spawnSparkOutlineParticle.SetParticles(sparkParticleBuffer, activeCount);
            }
            else if (spawnSparkOutlineParticle.isPlaying || spawnSparkOutlineParticle.particleCount > 0)
            {
                spawnSparkOutlineParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// Mengatur visual set secara runtime.
        /// </summary>
        public void SetVisualSet(BoxColorVisualSet set)
        {
            visualSet = set;
            ApplyVisual();
        }

        public void ApplyVisual()
        {
            FindReferences();

            if (colorEntity != null)
            {
                Color color = colorEntity.GetCurrentModulateColor();
                Sprite symbol = colorEntity.GetCurrentSymbolSprite();

                if (baseRenderer != null)
                {
                    baseRenderer.color = color;
                }

                if (symbolRenderer != null)
                {
                    symbolRenderer.sprite = symbol;
                    symbolRenderer.enabled = symbol != null;
                }
            }

            if (visualSet != null && visualSet.BoxSprite != null && baseRenderer != null)
            {
                baseRenderer.sprite = visualSet.BoxSprite;
            }
        }

        private void HandleCarriedStateChanged(bool isCarried)
        {
            // Respon skala halus relatif terhadap ukuran dasar saat kargo diangkat/dilepas (PRD 10.2)
            transform.localScale = isCarried ? initialScale * 1.08f : initialScale;
        }
    }
}
