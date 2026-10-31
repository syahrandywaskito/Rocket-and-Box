using System.Collections.Generic;
using System.Runtime.InteropServices;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Menangani visualisasi efek kehancuran roket bergaya 2D cel-shaded saat Tip menabrak rintangan,
    /// mencakup semburan fireball & asap bertingkat ber-outline, spark berkecepatan tinggi,
    /// lontaran komponen asli thruster & kepingan ber-outline, trauma screen shake, serta haptic feedback WebGL/Mobile.
    /// </summary>
    public class ExplosionEffect : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void WebGL_TriggerExplosionHaptic();
#endif

        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal resmi bahwa roket telah hancur dari GameStateManager.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Visual References")]

        /// <summary>Komponen ParticleSystem utama gumpalan fireball dan asap ledakan roket.</summary>
        [SerializeField] private ParticleSystem explosionParticles;

        /// <summary>Komponen ParticleSystem siluet outline di belakang gumpalan fireball dan asap ledakan.</summary>
        [SerializeField] private ParticleSystem explosionOutlineParticles;

        /// <summary>Komponen ParticleSystem percikan spark lancip berkecepatan tinggi saat ledakan.</summary>
        [SerializeField] private ParticleSystem explosionSparkParticles;

        /// <summary>Komponen ParticleSystem siluet outline di belakang percikan spark ledakan.</summary>
        [SerializeField] private ParticleSystem explosionSparkOutlineParticles;

        /// <summary>GameObject akar hierarki visual roket yang disembunyikan saat meledak.</summary>
        [SerializeField] private GameObject visualRootToHide;

        /// <summary>Daftar SpriteRenderer tambahan yang perlu disembunyikan jika visualRootToHide tidak diisi.</summary>
        [SerializeField] private SpriteRenderer[] renderersToHide;

        /// <summary>Komponen visual roket yang dipaksa ke pose istirahat sebelum skala serpihan ledakan disalin.</summary>
        [SerializeField] private RocketVisual rocketVisual;

        [Header("Outline Tuning")]

        /// <summary>Warna garis tepi siluet luar partikel ledakan (selaras dengan outline #140A34).</summary>
        [SerializeField] private Color32 explosionOutlineColor = new Color32(20, 10, 52, 255);

        /// <summary>Tambahan ketebalan diameter untuk siluet outline gumpalan fireball & asap.</summary>
        [SerializeField] private float smokeOutlineThickness = 0.28f;

        /// <summary>Tambahan ketebalan diameter untuk siluet outline spark ledakan.</summary>
        [SerializeField] private float sparkOutlineThickness = 0.08f;

        [Header("Procedural Debris")]

        /// <summary>Status apakah serpihan puing roket dimunculkan saat meledak.</summary>
        [SerializeField] private bool spawnDebrisPieces = true;

        /// <summary>Jumlah serpihan puing yang dimunculkan saat hancur.</summary>
        [SerializeField] private int debrisPieceCount = 5;

        /// <summary>Besar gaya dorong ledakan yang mementalkan serpihan puing menjauh.</summary>
        [SerializeField] private float explosionImpulseForce = 7.5f;

        /// <summary>Sprite dasar untuk serpihan puing roket.</summary>
        [SerializeField] private Sprite debrisSprite;

        /// <summary>Material URP 2D untuk serpihan puing.</summary>
        [SerializeField] private Material debrisMaterial;

        [Header("Camera Shake & Haptics")]

        /// <summary>Amplitudo guncangan kamera saat roket meledak.</summary>
        [SerializeField] private float crashShakeAmplitude = 0.42f;

        /// <summary>Durasi guncangan kamera saat roket meledak (detik).</summary>
        [SerializeField] private float crashShakeDuration = 0.30f;

        /// <summary>Buffer partikel pra-alokasi untuk menyinkronkan outline asap tanpa alokasi GC.</summary>
        private readonly ParticleSystem.Particle[] smokeBuffer = new ParticleSystem.Particle[48];

        /// <summary>Buffer partikel pra-alokasi untuk menyinkronkan outline spark tanpa alokasi GC.</summary>
        private readonly ParticleSystem.Particle[] sparkBuffer = new ParticleSystem.Particle[32];

        /// <summary>Daftar objek serpihan puing yang sedang aktif agar dapat dibersihkan saat level di-reset.</summary>
        private readonly List<GameObject> activeDebrisObjects = new List<GameObject>(8);

        private void Awake()
        {
            EnsureRenderersToHide();
        }

        /// <summary>
        /// Memastikan seluruh SpriteRenderer roket (termasuk Body, ThrusterLeft, ThrusterRight) terdaftar.
        /// </summary>
        private void EnsureRenderersToHide()
        {
            if (renderersToHide == null || renderersToHide.Length == 0 || ContainsNullOrIncomplete(renderersToHide))
            {
                renderersToHide = GetComponentsInChildren<SpriteRenderer>(true);
            }
        }

        /// <summary>
        /// Memeriksa apakah ada elemen null dalam array renderersToHide.
        /// </summary>
        private bool ContainsNullOrIncomplete(SpriteRenderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0)
            {
                return true;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }

            ResetVisualState();
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            CleanupActiveDebris();
        }

        /// <summary>
        /// Mengembalikan visual roket ke kondisi utuh saat respawn atau inisialisasi level.
        /// </summary>
        public void ResetVisualState()
        {
            EnsureRenderersToHide();
            CleanupActiveDebris();

            if (visualRootToHide != null)
            {
                visualRootToHide.SetActive(true);
            }

            if (renderersToHide != null)
            {
                int count = renderersToHide.Length;
                for (int i = 0; i < count; i++)
                {
                    if (renderersToHide[i] != null)
                    {
                        renderersToHide[i].enabled = true;
                    }
                }
            }

            StopParticlePair(explosionParticles, explosionOutlineParticles);
            StopParticlePair(explosionSparkParticles, explosionSparkOutlineParticles);
        }

        private void StopParticlePair(ParticleSystem primary, ParticleSystem outline)
        {
            if (primary != null && (primary.isPlaying || primary.particleCount > 0))
            {
                primary.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (outline != null && (outline.isPlaying || outline.particleCount > 0))
            {
                outline.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// Menjalankan animasi kehancuran roket saat menerima sinyal roket hancur.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            EnsureRenderersToHide();

            // 1. Picu Haptic Feedback di Mobile (WebGL Android navigator.vibrate & iOS 18+ Taptic Switch) serta Screen Shake
            TriggerMobileHaptics();
            TriggerCameraShake();

            // 2. Lontarkan komponen thruster asli & kepingan hull ber-outline sebelum renderer disembunyikan
            ForceRestVisualPose();

            if (spawnDebrisPieces)
            {
                SpawnDebrisPieces();
            }

            // 3. Sembunyikan badan visual roket
            if (visualRootToHide != null)
            {
                visualRootToHide.SetActive(false);
            }

            if (renderersToHide != null)
            {
                int count = renderersToHide.Length;
                for (int i = 0; i < count; i++)
                {
                    if (renderersToHide[i] != null)
                    {
                        renderersToHide[i].enabled = false;
                    }
                }
            }

            // 4. Semburkan 3-layer partikel ledakan cel-shaded (Core Flash + Cauliflower Fireball/Smoke + High-Speed Sparks)
            EmitStylizedExplosion();
        }

        /// <summary>
        /// Memicu getaran haptic pada perangkat mobile (baik via browser WebGL maupun build mobile native).
        /// </summary>
        private void TriggerMobileHaptics()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                WebGL_TriggerExplosionHaptic();
            }
            catch (System.Exception)
            {
            }
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Memicu guncangan kamera utama saat terjadi benturan ledakan.
        /// </summary>
        private void TriggerCameraShake()
        {
            UnityEngine.Camera mainCam = UnityEngine.Camera.main;
            if (mainCam == null)
            {
                return;
            }

            LevelCameraFitter cameraFitter = mainCam.GetComponent<LevelCameraFitter>();
            if (cameraFitter != null)
            {
                cameraFitter.TriggerScreenShake(crashShakeAmplitude, crashShakeDuration);
            }
        }

        /// <summary>
        /// Memaksa visual roket ke pose istirahat dasar sebelum SpawnDebrisPieces menyalin skala,
        /// sehingga serpihan thruster selalu berukuran normal dan tidak membekukan squash/stretch saat crash.
        /// </summary>
        private void ForceRestVisualPose()
        {
            if (rocketVisual == null)
            {
                rocketVisual = GetComponent<RocketVisual>();
            }

            if (rocketVisual != null)
            {
                rocketVisual.ForceRestPose();
            }
        }

        /// <summary>
        /// Menyemburkan gumpalan fireball/asap bertingkat dan percikan spark lancip dengan siluet outline #140A34.
        /// </summary>
        private void EmitStylizedExplosion()
        {
            Vector3 origin = transform.position + (transform.up * 0.15f);

            if (explosionParticles != null)
            {
                explosionParticles.transform.position = origin;
                if (!explosionParticles.isPlaying)
                {
                    explosionParticles.Play();
                }

                ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
                {
                    applyShapeToPosition = false,
                    startColor = Color.white
                };

                // A. Core Impact Flash (1 bulatan pusat besar singkat untuk efek punch di frame awal)
                emitParams.position = origin;
                emitParams.velocity = Vector3.zero;
                emitParams.startSize = 1.65f;
                emitParams.startLifetime = 0.16f;
                explosionParticles.Emit(emitParams, 1);

                // B. Inner Fireball & Outer Cauliflower Smoke Billows (16 gumpalan bulat asimetris)
                const int puffCount = 16;
                float angleStep = 360f / puffCount;
                float baseOffset = Random.Range(0f, angleStep);

                for (int i = 0; i < puffCount; i++)
                {
                    bool isInnerFireball = (i % 2 == 0);
                    float angleDeg = baseOffset + (i * angleStep) + Random.Range(-11f, 11f);
                    float angleRad = angleDeg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

                    float spawnDist = isInnerFireball ? Random.Range(0.06f, 0.22f) : Random.Range(0.20f, 0.38f);
                    float speed = isInnerFireball ? Random.Range(2.4f, 4.4f) : Random.Range(4.8f, 7.4f);
                    float size = isInnerFireball ? Random.Range(0.95f, 1.35f) : Random.Range(0.58f, 0.92f);
                    float lifetime = isInnerFireball ? Random.Range(0.38f, 0.54f) : Random.Range(0.28f, 0.44f);

                    emitParams.position = new Vector3(
                        origin.x + (dir.x * spawnDist),
                        origin.y + (dir.y * spawnDist),
                        origin.z);
                    emitParams.velocity = new Vector3(dir.x * speed, (dir.y * speed) + 0.35f, 0f);
                    emitParams.startSize = size;
                    emitParams.startLifetime = lifetime;

                    explosionParticles.Emit(emitParams, 1);
                }
            }

            if (explosionSparkParticles != null)
            {
                explosionSparkParticles.transform.position = origin;
                if (!explosionSparkParticles.isPlaying)
                {
                    explosionSparkParticles.Play();
                }

                ParticleSystem.EmitParams sparkParams = new ParticleSystem.EmitParams
                {
                    applyShapeToPosition = false,
                    startColor = Color.white
                };

                // C. High-Velocity Streak Sparks (12 percikan cepat yang menembus keluar awan asap)
                const int sparkCount = 12;
                float sparkAngleStep = 360f / sparkCount;
                float sparkBaseOffset = Random.Range(0f, sparkAngleStep);

                for (int i = 0; i < sparkCount; i++)
                {
                    float angleDeg = sparkBaseOffset + (i * sparkAngleStep) + Random.Range(-9f, 9f);
                    float angleRad = angleDeg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));

                    float speed = (i % 2 == 0) ? Random.Range(7.5f, 10.8f) : Random.Range(5.0f, 7.2f);
                    float size = (i % 2 == 0) ? Random.Range(0.18f, 0.25f) : Random.Range(0.12f, 0.17f);
                    float lifetime = Random.Range(0.22f, 0.34f);

                    sparkParams.position = new Vector3(
                        origin.x + (dir.x * 0.18f),
                        origin.y + (dir.y * 0.18f),
                        origin.z);
                    sparkParams.velocity = new Vector3(dir.x * speed, dir.y * speed, 0f);
                    sparkParams.startSize = size;
                    sparkParams.startLifetime = lifetime;

                    explosionSparkParticles.Emit(sparkParams, 1);
                }
            }

            SyncAllExplosionOutlines();
        }

        private void LateUpdate()
        {
            SyncAllExplosionOutlines();
        }

        /// <summary>
        /// Menyinkronkan partikel siluet outline untuk gumpalan asap dan spark ledakan tanpa alokasi memori.
        /// Otomatis berhenti saat partikel habis sehingga beban CPU = 0 selama bermain normal.
        /// </summary>
        public void SyncAllExplosionOutlines()
        {
            SyncOutlinePair(explosionParticles, explosionOutlineParticles, smokeBuffer, smokeOutlineThickness);
            SyncOutlinePair(explosionSparkParticles, explosionSparkOutlineParticles, sparkBuffer, sparkOutlineThickness);
        }

        private void SyncOutlinePair(
            ParticleSystem sourceSystem,
            ParticleSystem outlineSystem,
            ParticleSystem.Particle[] buffer,
            float thickness)
        {
            if (sourceSystem == null || outlineSystem == null)
            {
                return;
            }

            if (sourceSystem.particleCount == 0)
            {
                if (sourceSystem.isPlaying)
                {
                    sourceSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                if (outlineSystem.isPlaying || outlineSystem.particleCount > 0)
                {
                    outlineSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                return;
            }

            int activeCount = sourceSystem.GetParticles(buffer);
            if (activeCount > 0)
            {
                for (int i = 0; i < activeCount; i++)
                {
                    buffer[i].startColor = explosionOutlineColor;
                    buffer[i].startSize += thickness;
                }

                if (!outlineSystem.isPlaying)
                {
                    outlineSystem.Play();
                }

                outlineSystem.SetParticles(buffer, activeCount);
            }
        }

        /// <summary>
        /// Melontarkan komponen thruster asli yang terlepas saat meledak agar tampak autentik sesuai sprite roket.
        /// </summary>
        private void SpawnDebrisPieces()
        {
            CleanupActiveDebris();

            if (!spawnDebrisPieces || debrisPieceCount <= 0 || renderersToHide == null)
            {
                return;
            }

            // Lontarkan hanya bagian thruster asli roket (ThrusterLeft & ThrusterRight) yang sudah memiliki outline bawaan sprite
            for (int i = 0; i < renderersToHide.Length && activeDebrisObjects.Count < debrisPieceCount; i++)
            {
                SpriteRenderer sourceSr = renderersToHide[i];
                if (sourceSr == null || sourceSr.sprite == null || sourceSr.transform == transform)
                {
                    continue;
                }

                GameObject detachedPart = new GameObject(sourceSr.name + "_Detached");
                detachedPart.transform.SetPositionAndRotation(sourceSr.transform.position, sourceSr.transform.rotation);
                detachedPart.transform.localScale = sourceSr.transform.lossyScale;

                SpriteRenderer sr = detachedPart.AddComponent<SpriteRenderer>();
                sr.sprite = sourceSr.sprite;
                sr.sharedMaterial = sourceSr.sharedMaterial;
                sr.sortingLayerID = sourceSr.sortingLayerID;
                sr.sortingOrder = sourceSr.sortingOrder + 4;

                Rigidbody2D rb = detachedPart.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.2f;

                Vector2 outwardDir = ((Vector2)(sourceSr.transform.position - transform.position)).normalized;
                if (outwardDir.sqrMagnitude < 0.01f)
                {
                    outwardDir = (i % 2 == 0) ? Vector2.left : Vector2.right;
                }

                Vector2 launchDir = (outwardDir + (Vector2.up * Random.Range(0.45f, 0.85f))).normalized;
                rb.AddForce(launchDir * Random.Range(explosionImpulseForce * 0.75f, explosionImpulseForce * 1.15f), ForceMode2D.Impulse);
                rb.AddTorque( -Mathf.Sign(outwardDir.x) * Random.Range(8f, 16f), ForceMode2D.Impulse);

                activeDebrisObjects.Add(detachedPart);
                Destroy(detachedPart, 1.1f);
            }
        }

        private void CleanupActiveDebris()
        {
            for (int i = activeDebrisObjects.Count - 1; i >= 0; i--)
            {
                if (activeDebrisObjects[i] != null)
                {
                    Destroy(activeDebrisObjects[i]);
                }
            }

            activeDebrisObjects.Clear();
        }
    }
}
