using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Menganimasikan efek visual nyala api dan partikel thruster saat roket mendorong maju, serta memudarkannya secara bertahap saat permainan berakhir.
    /// </summary>
    public class ThrusterEffects : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel pendengar masukan kendali input roket untuk membaca status tombol Thrust.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Event channel pendengar status permainan untuk mematikan dan memudarkan api saat bukan fase bermain.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel pendengar sinyal roket hancur untuk langsung menghentikan semburan partikel.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Visual References")]

        /// <summary>Daftar SpriteRenderer visual lidah api thruster opsional (jika ada).</summary>
        [SerializeField] private SpriteRenderer[] flameRenderers;

        /// <summary>Daftar ParticleSystem semburan api thruster utama.</summary>
        [SerializeField] private ParticleSystem[] flameParticles;

        [Header("Animation Tuning")]

        /// <summary>Kecepatan transisi membesarnya semburan api saat tombol dorong ditekan.</summary>
        [SerializeField] private float fadeInSpeed = 18f;

        /// <summary>Kecepatan transisi memudarnya semburan api saat tombol dorong dilepas atau status menang tercapai.</summary>
        [SerializeField] private float fadeOutSpeed = 10f;

        /// <summary>Laju pancaran partikel maksimum per detik saat dorongan penuh.</summary>
        [SerializeField] private float maxParticleEmissionRate = 75f;

        /// <summary>Skala maksimum lidah api sprite opsional saat dorongan penuh dalam sumbu lokal.</summary>
        [SerializeField] private Vector3 maxFlameScale = new Vector3(1f, 1.4f, 1f);

        /// <summary>Warna dasar nyala lidah api sprite opsional.</summary>
        [SerializeField] private Color flameColor = new Color(1f, 0.65f, 0.15f, 1f);

        /// <summary>Status apakah masukan tombol dorong roket saat ini sedang aktif.</summary>
        private bool isThrusting;

        /// <summary>Status apakah kendali pemain sedang diizinkan berdasarkan status permainan aktif.</summary>
        private bool isControlEnabled = true;

        /// <summary>Tingkat intensitas nyala api saat ini dalam rentang 0.0 hingga 1.0.</summary>
        private float currentIntensity;

        /// <summary>
        /// Mendaftarkan pendengar event channel saat komponen aktif.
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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }

            ResetVisuals();
        }

        /// <summary>
        /// Melepaskan pendengar event channel saat komponen nonaktif.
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

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }
        }

        /// <summary>
        /// Mengatur status dorongan berdasarkan data masukan kendali terbaru.
        /// </summary>
        /// <param name="input">Struct masukan kendali input roket.</param>
        private void HandleControlInputChanged(RocketControlInput input)
        {
            isThrusting = isControlEnabled && input.Thrust;
        }

        /// <summary>
        /// Memperbarui izin kendali visual api berdasarkan perubahan status alur permainan.
        /// </summary>
        /// <param name="newState">Status GameState terbaru.</param>
        private void HandleGameStateChanged(GameState newState)
        {
            isControlEnabled = newState == GameState.Playing;
            if (!isControlEnabled)
            {
                isThrusting = false;
            }
        }

        /// <summary>
        /// Menghentikan dan membersihkan seluruh partikel api seketika saat roket hancur.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            isThrusting = false;
            currentIntensity = 0f;
            ApplyIntensityToVisuals(0f);

            if (flameParticles != null)
            {
                for (int i = 0; i < flameParticles.Length; i++)
                {
                    if (flameParticles[i] != null)
                    {
                        flameParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }
        }

        /// <summary>
        /// Mengembalikan visual nyala api ke kondisi awal tidak aktif.
        /// </summary>
        private void ResetVisuals()
        {
            currentIntensity = 0f;
            ApplyIntensityToVisuals(0f);

            if (flameParticles != null)
            {
                for (int i = 0; i < flameParticles.Length; i++)
                {
                    if (flameParticles[i] != null)
                    {
                        flameParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }
        }

        /// <summary>
        /// Memperbarui intensitas dan animasi lidah api secara halus pada setiap frame.
        /// </summary>
        private void Update()
        {
            float targetIntensity = (isThrusting && isControlEnabled) ? 1f : 0f;
            float stepSpeed = (targetIntensity > currentIntensity) ? fadeInSpeed : fadeOutSpeed;

            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, stepSpeed * Time.deltaTime);

            ApplyIntensityToVisuals(currentIntensity);
        }

        /// <summary>
        /// Menerapkan nilai intensitas ke laju emisi partikel serta visual nyala api.
        /// </summary>
        /// <param name="intensity">Nilai intensitas nyala api (0.0 - 1.0).</param>
        private void ApplyIntensityToVisuals(float intensity)
        {
            bool isVisible = intensity > 0.001f;

            if (flameRenderers != null)
            {
                int rendererCount = flameRenderers.Length;
                for (int i = 0; i < rendererCount; i++)
                {
                    SpriteRenderer flame = flameRenderers[i];
                    if (flame == null)
                    {
                        continue;
                    }

                    flame.enabled = isVisible;
                    if (isVisible)
                    {
                        float scaleX = maxFlameScale.x * (0.8f + 0.2f * intensity);
                        float scaleY = maxFlameScale.y * intensity;
                        flame.transform.localScale = new Vector3(scaleX, scaleY, maxFlameScale.z);

                        Color currentColor = flameColor;
                        currentColor.a = flameColor.a * intensity;
                        flame.color = currentColor;
                    }
                }
            }

            if (flameParticles != null)
            {
                int particleCount = flameParticles.Length;
                for (int i = 0; i < particleCount; i++)
                {
                    ParticleSystem particle = flameParticles[i];
                    if (particle == null)
                    {
                        continue;
                    }

                    ParticleSystem.EmissionModule emission = particle.emission;
                    emission.rateOverTimeMultiplier = maxParticleEmissionRate * intensity;

                    if (intensity > 0.02f)
                    {
                        if (!particle.isPlaying)
                        {
                            particle.Play();
                        }
                    }
                    else if (particle.isPlaying)
                    {
                        particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }
        }
    }
}
