using UnityEngine;

namespace ProjectRocket.Presentation.Visual
{
    /// <summary>
    /// Menampilkan efek partikel kepulan debu (landing dust) flat cel-shaded ber-outline
    /// saat kargo Box membentur tanah/permukaan, serupa dengan efek pendaratan Rocket.
    /// </summary>
    public class BoxLandingDustEffect : MonoBehaviour
    {
        [Header("Particle Systems")]

        [Tooltip("ParticleSystem debu utama (sortingOrder = -1).")]
        [SerializeField] private ParticleSystem dustParticle;

        [Tooltip("ParticleSystem siluet outline debu (#140A34, sortingOrder = -2).")]
        [SerializeField] private ParticleSystem dustOutlineParticle;

        [Header("Collision & Impact Tuning")]

        [Tooltip("Kecepatan benturan minimum untuk memicu kepulan debu (unit/detik).")]
        [SerializeField] private float minImpactSpeed = 0.5f;

        [Tooltip("Kecepatan benturan maksimum untuk kepulan debu 100% (unit/detik).")]
        [SerializeField] private float maxImpactSpeed = 4.5f;

        [Tooltip("Jeda waktu minimum antar pemicuan partikel benturan (detik).")]
        [SerializeField] private float impactCooldown = 0.12f;

        [Tooltip("Batas minimum dot product normal terhadap vektor ke atas dunia untuk validasi tanah.")]
        [SerializeField] private float minGroundUpwardDot = 0.25f;

        [Header("Particle Tuning")]

        [Tooltip("Kecepatan semburan debu minimum saat benturan pelan (unit/detik).")]
        [SerializeField] private float minDustSpeed = 0.85f;

        [Tooltip("Kecepatan semburan debu maksimum saat benturan keras (unit/detik).")]
        [SerializeField] private float maxDustSpeed = 3.20f;

        [Tooltip("Jumlah partikel debu per sisi (kiri/kanan) saat benturan pelan.")]
        [SerializeField] private int minParticlesPerSide = 3;

        [Tooltip("Jumlah partikel debu per sisi (kiri/kanan) saat benturan keras.")]
        [SerializeField] private int maxParticlesPerSide = 8;

        [Tooltip("Ukuran diameter butiran debu minimum (unit dunia).")]
        [SerializeField] private float minDustSize = 0.18f;

        [Tooltip("Ukuran diameter butiran debu maksimum (unit dunia).")]
        [SerializeField] private float maxDustSize = 0.38f;

        [Tooltip("Umur butiran partikel debu minimum (detik).")]
        [SerializeField] private float minDustLifetime = 0.22f;

        [Tooltip("Umur butiran partikel debu maksimum (detik).")]
        [SerializeField] private float maxDustLifetime = 0.40f;

        [Header("Outline Tuning")]

        [Tooltip("Warna siluet garis tepi partikel debu (identik dengan tema #140A34).")]
        [SerializeField] private Color32 dustOutlineColor = new Color32(20, 10, 52, 255);

        [Tooltip("Ketebalan tambahan outline partikel dalam satuan dunia.")]
        [SerializeField] private float dustOutlineThickness = 0.09f;

        private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[64];
        private float lastImpactTime = -10f;

        public ParticleSystem DustParticle => dustParticle;
        public ParticleSystem DustOutlineParticle => dustOutlineParticle;
        public float MinImpactSpeed => minImpactSpeed;

        private void Awake()
        {
            FindReferences();
        }

        private void OnValidate()
        {
            FindReferences();
        }

        private void LateUpdate()
        {
            SyncDustOutline();
        }

        private void OnDisable()
        {
            ClearAllDust();
        }

        /// <summary>
        /// Mencari referensi ParticleSystem debu pada child jika belum diatur di Inspector.
        /// </summary>
        public void FindReferences()
        {
            if (dustParticle == null)
            {
                var dustTr = transform.Find("LandingDust");
                if (dustTr != null)
                {
                    dustParticle = dustTr.GetComponent<ParticleSystem>();
                }
            }

            if (dustOutlineParticle == null)
            {
                var outlineTr = transform.Find("LandingDustOutline");
                if (outlineTr != null)
                {
                    dustOutlineParticle = outlineTr.GetComponent<ParticleSystem>();
                }
            }
        }

        /// <summary>
        /// Mengatur referensi ParticleSystem secara eksplisit (misal dari script/test).
        /// </summary>
        public void SetParticleSystems(ParticleSystem mainParticle, ParticleSystem outlineParticle)
        {
            dustParticle = mainParticle;
            dustOutlineParticle = outlineParticle;
        }

        /// <summary>
        /// Mendeteksi benturan fisik saat Box menyentuh tanah/platform.
        /// </summary>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Time.time < lastImpactTime + impactCooldown)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minImpactSpeed)
            {
                return;
            }

            if (!FindBestGroundContact(collision, out Vector2 contactPoint, out Vector2 groundNormal))
            {
                return;
            }

            PlayLandingDust(contactPoint, groundNormal, impactSpeed);
        }

        /// <summary>
        /// Mencari kontak dengan orientasi ke atas terbaik yang menandakan permukaan lantai/tanah.
        /// </summary>
        private bool FindBestGroundContact(Collision2D collision, out Vector2 contactPoint, out Vector2 groundNormal)
        {
            contactPoint = Vector2.zero;
            groundNormal = Vector2.up;

            int contactCount = collision.contactCount;
            if (contactCount == 0)
            {
                return false;
            }

            float bestUpwardDot = -1f;
            bool foundGround = false;

            for (int i = 0; i < contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                float upwardDot = Vector2.Dot(contact.normal, Vector2.up);
                if (upwardDot >= minGroundUpwardDot && upwardDot > bestUpwardDot)
                {
                    bestUpwardDot = upwardDot;
                    contactPoint = contact.point;
                    groundNormal = contact.normal;
                    foundGround = true;
                }
            }

            return foundGround;
        }

        /// <summary>
        /// Memicu semburan partikel debu cel-shaded menyamping ke kiri dan ke kanan sepanjang permukaan tanah.
        /// </summary>
        /// <param name="contactPoint">Titik benturan di dunia.</param>
        /// <param name="groundNormal">Vektor normal permukaan yang dibentur.</param>
        /// <param name="impactSpeed">Kecepatan benturan (unit/detik).</param>
        public void PlayLandingDust(Vector2 contactPoint, Vector2 groundNormal, float impactSpeed)
        {
            if (dustParticle == null)
            {
                return;
            }

            lastImpactTime = Time.time;

            float intensity = Mathf.Clamp01(Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, impactSpeed));
            Vector2 validNormal = groundNormal.sqrMagnitude > 0.01f ? groundNormal.normalized : Vector2.up;
            Vector2 groundTangent = new Vector2(validNormal.y, -validNormal.x);

            if (!dustParticle.isPlaying)
            {
                dustParticle.Play();
            }

            int countPerSide = Mathf.RoundToInt(Mathf.Lerp(minParticlesPerSide, maxParticlesPerSide, intensity));
            float baseSpeed = Mathf.Lerp(minDustSpeed, maxDustSpeed, intensity);
            float baseSize = Mathf.Lerp(minDustSize, maxDustSize, intensity);
            float baseLifetime = Mathf.Lerp(minDustLifetime, maxDustLifetime, intensity);

            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                startColor = Color.white
            };

            // Semburkan ke arah kiri (-1) dan kanan (+1)
            EmitDustSide(contactPoint, groundTangent, validNormal, -1f, countPerSide, baseSpeed, baseSize, baseLifetime, ref emitParams);
            EmitDustSide(contactPoint, groundTangent, validNormal, 1f, countPerSide, baseSpeed, baseSize, baseLifetime, ref emitParams);

            SyncDustOutline();
        }

        private void EmitDustSide(
            Vector2 origin,
            Vector2 groundTangent,
            Vector2 groundNormal,
            float sideSign,
            int count,
            float baseSpeed,
            float baseSize,
            float baseLifetime,
            ref ParticleSystem.EmitParams emitParams)
        {
            float zPos = dustParticle.transform.position.z;

            for (int i = 0; i < count; i++)
            {
                float t = (count > 1) ? ((float)i / (count - 1)) : 0.5f;

                float speedFraction = Mathf.Lerp(0.35f, 1.15f, t) * Random.Range(0.85f, 1.12f);
                float loftAngleDeg = Mathf.Lerp(22f, 4f, t) * Random.Range(0.85f, 1.15f);
                float sizeVariation = Mathf.Lerp(0.70f, 1.05f, t) * Random.Range(0.90f, 1.10f);
                float lifetimeFactor = Mathf.Lerp(0.45f, 1.10f, t) * Random.Range(0.90f, 1.10f);

                float particleSpeed = baseSpeed * speedFraction;
                float loftAngleRad = loftAngleDeg * Mathf.Deg2Rad;
                Vector2 burstDir = (groundTangent * (sideSign * Mathf.Cos(loftAngleRad))) +
                                   (groundNormal * Mathf.Sin(loftAngleRad));

                float horizontalOffset = sideSign * Mathf.Lerp(0.02f, 0.14f, t);
                float verticalOffset = Random.Range(0.01f, 0.04f);
                Vector2 spawnPos2D = origin + (groundTangent * horizontalOffset) + (groundNormal * verticalOffset);

                emitParams.position = new Vector3(spawnPos2D.x, spawnPos2D.y, zPos);
                emitParams.velocity = new Vector3(burstDir.x * particleSpeed, burstDir.y * particleSpeed, 0f);
                emitParams.startSize = baseSize * sizeVariation;
                emitParams.startLifetime = baseLifetime * lifetimeFactor;

                dustParticle.Emit(emitParams, 1);
            }
        }

        /// <summary>
        /// Menyinkronkan siluet outline terhadap partikel debu utama tanpa alokasi GC di LateUpdate.
        /// </summary>
        public void SyncDustOutline()
        {
            if (dustParticle == null || dustOutlineParticle == null)
            {
                return;
            }

            if (dustParticle.particleCount == 0)
            {
                if (dustParticle.isPlaying)
                {
                    dustParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                if (dustOutlineParticle.isPlaying || dustOutlineParticle.particleCount > 0)
                {
                    dustOutlineParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                return;
            }

            int activeCount = dustParticle.GetParticles(particleBuffer);
            if (activeCount > 0)
            {
                for (int i = 0; i < activeCount; i++)
                {
                    particleBuffer[i].startColor = dustOutlineColor;
                    particleBuffer[i].startSize += dustOutlineThickness;
                }

                if (!dustOutlineParticle.isPlaying)
                {
                    dustOutlineParticle.Play();
                }

                dustOutlineParticle.SetParticles(particleBuffer, activeCount);
            }
            else if (dustOutlineParticle.isPlaying || dustOutlineParticle.particleCount > 0)
            {
                dustOutlineParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// Membersihkan seluruh partikel debu seketika.
        /// </summary>
        public void ClearAllDust()
        {
            if (dustParticle != null)
            {
                dustParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (dustOutlineParticle != null)
            {
                dustOutlineParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
