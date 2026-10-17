using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Menampilkan efek kepulan debu (dust) bergaya flat cel-shaded ber-outline saat roket mendarat
    /// bertumpu pada thruster, dengan kecepatan dan ukuran semburan dinamis berdasarkan ketinggian jatuh.
    /// </summary>
    public class LandingDustEffect : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel pendengar sinyal roket hancur untuk membersihkan partikel debu seketika.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Dust Particle Systems")]

        /// <summary>ParticleSystem debu utama pada kaki thruster kiri (sortingOrder = -1).</summary>
        [SerializeField] private ParticleSystem leftDustParticle;

        /// <summary>ParticleSystem siluet outline debu pada kaki thruster kiri (sortingOrder = -2).</summary>
        [SerializeField] private ParticleSystem leftDustOutlineParticle;

        /// <summary>ParticleSystem debu utama pada kaki thruster kanan (sortingOrder = -1).</summary>
        [SerializeField] private ParticleSystem rightDustParticle;

        /// <summary>ParticleSystem siluet outline debu pada kaki thruster kanan (sortingOrder = -2).</summary>
        [SerializeField] private ParticleSystem rightDustOutlineParticle;

        [Header("Fall Height & Dynamic Speed Tuning")]

        /// <summary>Ketinggian jatuh minimum (unit dunia) yang mulai memicu kepulan debu pendaratan.</summary>
        [SerializeField] private float minFallHeight = 0.15f;

        /// <summary>Ketinggian jatuh (unit dunia) yang menghasilkan kecepatan dan kepulan debu maksimum (100%).</summary>
        [SerializeField] private float maxFallHeight = 7.5f;

        /// <summary>Kecepatan benturan minimum sebagai cadangan perhitungan intensitas jatuh.</summary>
        [SerializeField] private float minImpactSpeed = 0.5f;

        /// <summary>Kecepatan benturan maksimum sebagai cadangan perhitungan intensitas jatuh (100%).</summary>
        [SerializeField] private float maxImpactSpeed = 5.5f;

        /// <summary>Kecepatan semburan debu menyamping minimum saat jatuh dari tempat rendah (unit/detik).</summary>
        [SerializeField] private float minDustSpeed = 0.95f;

        /// <summary>Kecepatan semburan debu menyamping maksimum saat jatuh dari tempat tinggi (unit/detik).</summary>
        [SerializeField] private float maxDustSpeed = 3.85f;

        /// <summary>Jumlah butiran partikel debu per kaki thruster saat jatuh rendah.</summary>
        [SerializeField] private int minParticlesPerFoot = 6;

        /// <summary>Jumlah butiran partikel debu per kaki thruster saat jatuh tinggi.</summary>
        [SerializeField] private int maxParticlesPerFoot = 14;

        /// <summary>Ukuran dasar butiran partikel debu saat jatuh rendah (unit dunia).</summary>
        [SerializeField] private float minDustSize = 0.24f;

        /// <summary>Ukuran dasar butiran partikel debu saat jatuh tinggi (unit dunia).</summary>
        [SerializeField] private float maxDustSize = 0.48f;

        /// <summary>Umur minimum partikel debu (detik).</summary>
        [SerializeField] private float minDustLifetime = 0.26f;

        /// <summary>Umur maksimum partikel debu saat jatuh dari tempat tinggi (detik).</summary>
        [SerializeField] private float maxDustLifetime = 0.46f;

        [Header("Outline Tuning")]

        /// <summary>Warna garis tepi siluet luar partikel debu (selaras dengan outline roket #140A34).</summary>
        [SerializeField] private Color32 dustOutlineColor = new Color32(20, 10, 52, 255);

        /// <summary>Tambahan diameter ukuran partikel outline dalam satuan dunia agar membentuk siluet tepi menyatu.</summary>
        [SerializeField] private float dustOutlineThickness = 0.11f;

        /// <summary>Buffer partikel pra-alokasi untuk menyalin state partikel debu ke outline tanpa alokasi GC per frame.</summary>
        private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[64];

        /// <summary>
        /// Mendaftarkan pendengar event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }
        }

        /// <summary>
        /// Melepaskan pendengar event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            ClearAllDust();
        }

        /// <summary>
        /// Menghentikan dan membersihkan seluruh partikel debu saat roket hancur.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            ClearAllDust();
        }

        /// <summary>
        /// Membersihkan seluruh partikel debu utama dan outline.
        /// </summary>
        public void ClearAllDust()
        {
            StopAndClearSystem(leftDustParticle);
            StopAndClearSystem(leftDustOutlineParticle);
            StopAndClearSystem(rightDustParticle);
            StopAndClearSystem(rightDustOutlineParticle);
        }

        /// <summary>
        /// Memicu semburan partikel debu pendaratan pada kaki thruster yang menyentuh tanah,
        /// dengan kecepatan dan skala yang dihitung secara dinamis dari ketinggian jatuh.
        /// </summary>
        /// <param name="leftContact">True jika kaki thruster kiri menyentuh tanah.</param>
        /// <param name="rightContact">True jika kaki thruster kanan menyentuh tanah.</param>
        /// <param name="fallHeight">Selisih ketinggian jatuh dari titik tertinggi di udara ke titik mendarat (unit dunia).</param>
        /// <param name="impactSpeed">Kecepatan relatif saat benturan mendarat (unit/detik).</param>
        /// <param name="groundNormal">Vektor normal permukaan tanah tempat mendarat.</param>
        public void PlayLandingDust(bool leftContact, bool rightContact, float fallHeight, float impactSpeed, Vector2 groundNormal)
        {
            float heightRatio = Mathf.InverseLerp(minFallHeight, maxFallHeight, fallHeight);
            float speedRatio = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, impactSpeed);

            // Utamakan ketinggian jatuh sesuai desain, dengan kecepatan benturan sebagai batas bawah
            float fallIntensity = Mathf.Clamp01(Mathf.Max(heightRatio, speedRatio * 0.75f));

            Vector2 validNormal = groundNormal.sqrMagnitude > 0.01f ? groundNormal.normalized : (Vector2)transform.up;
            Vector2 groundTangent = new Vector2(validNormal.y, -validNormal.x);

            if (leftContact && leftDustParticle != null)
            {
                EmitHeavyDustBurst(leftDustParticle, groundTangent, validNormal, fallIntensity, -1f);
            }

            if (rightContact && rightDustParticle != null)
            {
                EmitHeavyDustBurst(rightDustParticle, groundTangent, validNormal, fallIntensity, 1f);
            }

            SyncAllDustOutlines();
        }

        /// <summary>
        /// Menyemburkan butiran partikel debu menyamping di sepanjang permukaan tanah seperti benda berat jatuh.
        /// </summary>
        /// <param name="dustSystem">ParticleSystem kaki thruster yang menyemburkan debu.</param>
        /// <param name="groundTangent">Vektor arah sejajar permukaan tanah (kiri ke kanan).</param>
        /// <param name="groundNormal">Vektor arah tegak lurus permukaan tanah (ke atas).</param>
        /// <param name="fallIntensity">Intensitas jatuh ternormalisasi (0.0 sampai 1.0).</param>
        /// <param name="outwardDirection">Arah luar kaki thruster (-1 untuk kaki kiri, +1 untuk kaki kanan).</param>
        private void EmitHeavyDustBurst(
            ParticleSystem dustSystem,
            Vector2 groundTangent,
            Vector2 groundNormal,
            float fallIntensity,
            float outwardDirection)
        {
            int count = Mathf.RoundToInt(Mathf.Lerp(minParticlesPerFoot, maxParticlesPerFoot, fallIntensity));
            float baseSpeed = Mathf.Lerp(minDustSpeed, maxDustSpeed, fallIntensity);
            float baseSize = Mathf.Lerp(minDustSize, maxDustSize, fallIntensity);
            float baseLifetime = Mathf.Lerp(minDustLifetime, maxDustLifetime, fallIntensity);

            if (!dustSystem.isPlaying)
            {
                dustSystem.Play();
            }

            Vector3 origin = dustSystem.transform.position;
            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                startColor = Color.white
            };

            for (int i = 0; i < count; i++)
            {
                // Sebagian besar kepulan (80%+) menyembur ke arah luar kaki thruster, sisanya kepulan kecil ke dalam
                bool isInwardPuff = (i == 0) || (count >= 9 && i == 1);
                float sideSign = isInwardPuff ? -outwardDirection : outwardDirection;

                float t = (count > 1) ? ((float)i / (count - 1)) : 0.5f;

                float speedFraction;
                float loftAngleDeg;
                float sizeVariation;
                float lifetimeFactor;

                if (isInwardPuff)
                {
                    speedFraction = Random.Range(0.22f, 0.42f);
                    loftAngleDeg = Random.Range(6f, 18f);
                    sizeVariation = Random.Range(0.55f, 0.72f);
                    lifetimeFactor = Random.Range(0.45f, 0.65f);
                }
                else
                {
                    // Semakin besar t (ujung luar semburan), semakin cepat melesat menyusur permukaan tanah
                    speedFraction = Mathf.Lerp(0.32f, 1.20f, t) * Random.Range(0.88f, 1.10f);
                    loftAngleDeg = Mathf.Lerp(22f, 3f, t) * Random.Range(0.85f, 1.15f);
                    sizeVariation = Mathf.Lerp(0.68f, 1.08f, t) * Random.Range(0.90f, 1.08f);

                    // Stratifikasi umur agar gradasi warna abu-abu flat cel-shaded (#D8D6DF, #9E9AA8, #686473) tampil berlapis
                    lifetimeFactor = Mathf.Lerp(0.42f, 1.12f, t) * Random.Range(0.90f, 1.08f);
                }

                float particleSpeed = baseSpeed * speedFraction;
                float loftAngleRad = loftAngleDeg * Mathf.Deg2Rad;
                Vector2 burstDir = (groundTangent * (sideSign * Mathf.Cos(loftAngleRad))) +
                                   (groundNormal * Mathf.Sin(loftAngleRad));

                // Sebar posisi awal tepat di alas kaki thruster di atas permukaan tanah
                float horizontalOffset = sideSign * Mathf.Lerp(0.02f, 0.16f, t);
                float verticalOffset = Random.Range(0.01f, 0.05f);
                Vector2 spawnPos2D = (Vector2)origin + (groundTangent * horizontalOffset) + (groundNormal * verticalOffset);

                emitParams.position = new Vector3(spawnPos2D.x, spawnPos2D.y, origin.z);
                emitParams.velocity = new Vector3(burstDir.x * particleSpeed, burstDir.y * particleSpeed, 0f);
                emitParams.startSize = baseSize * sizeVariation;
                emitParams.startLifetime = baseLifetime * lifetimeFactor;

                dustSystem.Emit(emitParams, 1);
            }
        }

        /// <summary>
        /// Menyinkronkan partikel siluet outline terhadap partikel debu utama setiap frame setelah simulasi partikel.
        /// </summary>
        private void LateUpdate()
        {
            SyncAllDustOutlines();
        }

        /// <summary>
        /// Menyalin state partikel aktif dari sistem debu kiri dan kanan ke sistem outline masing-masing tanpa alokasi memori.
        /// </summary>
        public void SyncAllDustOutlines()
        {
            SyncOutlinePair(leftDustParticle, leftDustOutlineParticle);
            SyncOutlinePair(rightDustParticle, rightDustOutlineParticle);
        }

        /// <summary>
        /// Menyalin buffer partikel aktif dari satu ParticleSystem sumber ke ParticleSystem outline pasangannya.
        /// </summary>
        /// <param name="sourceSystem">ParticleSystem debu utama.</param>
        /// <param name="outlineSystem">ParticleSystem siluet outline di belakangnya.</param>
        private void SyncOutlinePair(ParticleSystem sourceSystem, ParticleSystem outlineSystem)
        {
            if (sourceSystem == null || outlineSystem == null)
            {
                return;
            }

            // Hindari panggilan interop GetParticles melintasi batas C# <-> C++ WASM jika tidak ada partikel debu aktif,
            // dan hentikan simulator agar beban CPU = 0 saat roket sedang terbang/idle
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

            int activeCount = sourceSystem.GetParticles(particleBuffer);
            if (activeCount > 0)
            {
                for (int i = 0; i < activeCount; i++)
                {
                    particleBuffer[i].startColor = dustOutlineColor;
                    particleBuffer[i].startSize += dustOutlineThickness;
                }

                if (!outlineSystem.isPlaying)
                {
                    outlineSystem.Play();
                }

                outlineSystem.SetParticles(particleBuffer, activeCount);
            }
            else if (outlineSystem.isPlaying || outlineSystem.particleCount > 0)
            {
                outlineSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// Menghentikan dan membersihkan satu ParticleSystem jika tidak null.
        /// </summary>
        /// <param name="system">Target ParticleSystem yang akan dibersihkan.</param>
        private static void StopAndClearSystem(ParticleSystem system)
        {
            if (system != null)
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
