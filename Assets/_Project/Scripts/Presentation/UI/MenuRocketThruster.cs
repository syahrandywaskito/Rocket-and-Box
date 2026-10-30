using UnityEngine;

namespace ProjectRocket.Presentation.UI
{
    /// <summary>
    /// Mengontrol semburan partikel thruster pada roket di Menu Utama dengan tampilan full speed,
    /// serta menyinkronkan partikel outline tepi secara otomatis.
    /// </summary>
    [DisallowMultipleComponent]
    public class MenuRocketThruster : MonoBehaviour
    {
        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem[] flameParticles;
        [SerializeField] private ParticleSystem[] flameOutlineParticles;

        [Header("Outline Styling")]
        [SerializeField] private Color32 particleOutlineColor = new Color32(20, 10, 52, 255);
        [SerializeField] private float particleOutlineThickness = 0.35f;

        private readonly ParticleSystem.Particle[] particleBuffer = new ParticleSystem.Particle[64];

        private void OnEnable()
        {
            if (flameParticles != null)
            {
                for (int i = 0; i < flameParticles.Length; i++)
                {
                    if (flameParticles[i] != null)
                    {
                        flameParticles[i].Play();
                    }
                }
            }
        }

        private void OnDisable()
        {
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

            if (flameOutlineParticles != null)
            {
                for (int i = 0; i < flameOutlineParticles.Length; i++)
                {
                    if (flameOutlineParticles[i] != null)
                    {
                        flameOutlineParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            SyncOutlineParticles();
        }

        private void SyncOutlineParticles()
        {
            if (flameParticles == null || flameOutlineParticles == null) return;

            int pairCount = Mathf.Min(flameParticles.Length, flameOutlineParticles.Length);
            for (int i = 0; i < pairCount; i++)
            {
                ParticleSystem source = flameParticles[i];
                ParticleSystem outline = flameOutlineParticles[i];
                if (source == null || outline == null) continue;

                if (source.particleCount == 0)
                {
                    if (outline.isPlaying || outline.particleCount > 0)
                    {
                        outline.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                    continue;
                }

                int count = source.GetParticles(particleBuffer);
                if (count > 0)
                {
                    for (int p = 0; p < count; p++)
                    {
                        particleBuffer[p].startColor = particleOutlineColor;
                        particleBuffer[p].startSize += particleOutlineThickness;
                    }

                    if (!outline.isPlaying)
                    {
                        outline.Play();
                    }

                    outline.SetParticles(particleBuffer, count);
                }
                else if (outline.isPlaying || outline.particleCount > 0)
                {
                    outline.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
    }
}
