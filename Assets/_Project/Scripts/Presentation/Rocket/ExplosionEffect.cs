using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation
{
    /// <summary>
    /// Menangani visualisasi efek kehancuran roket saat ujung Tip menabrak rintangan, termasuk memicu partikel ledakan dan menyembunyikan badan roket.
    /// </summary>
    public class ExplosionEffect : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel penerima sinyal resmi bahwa roket telah hancur dari GameStateManager.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        [Header("Visual References")]

        /// <summary>Komponen ParticleSystem serpihan ledakan roket.</summary>
        [SerializeField] private ParticleSystem explosionParticles;

        /// <summary>GameObject akar hierarki visual roket yang disembunyikan saat meledak.</summary>
        [SerializeField] private GameObject visualRootToHide;

        /// <summary>Daftar SpriteRenderer tambahan yang perlu disembunyikan jika visualRootToHide tidak diisi.</summary>
        [SerializeField] private SpriteRenderer[] renderersToHide;

        [Header("Procedural Debris")]

        /// <summary>Status apakah serpihan puing roket dimunculkan saat meledak.</summary>
        [SerializeField] private bool spawnDebrisPieces = true;

        /// <summary>Jumlah serpihan puing yang dimunculkan saat hancur.</summary>
        [SerializeField] private int debrisPieceCount = 6;

        /// <summary>Besar gaya dorong ledakan yang mementalkan serpihan puing menjauh.</summary>
        [SerializeField] private float explosionImpulseForce = 7f;

        /// <summary>Sprite dasar untuk serpihan puing roket.</summary>
        [SerializeField] private Sprite debrisSprite;

        /// <summary>Material URP 2D untuk serpihan puing.</summary>
        [SerializeField] private Material debrisMaterial;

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
        }

        /// <summary>
        /// Mengembalikan visual roket ke kondisi utuh saat respawn atau inisialisasi level.
        /// </summary>
        public void ResetVisualState()
        {
            EnsureRenderersToHide();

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

            if (explosionParticles != null && explosionParticles.isPlaying)
            {
                explosionParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>
        /// Menjalankan animasi kehancuran roket saat menerima sinyal roket hancur.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            EnsureRenderersToHide();

            // 1. Sembunyikan badan visual roket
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

            // 2. Mainkan partikel ledakan di lokasi roket jika ada
            if (explosionParticles != null)
            {
                explosionParticles.transform.position = transform.position;
                explosionParticles.Play();
            }

            // 3. Lontarkan serpihan puing roket berwarna-warni
            if (spawnDebrisPieces && debrisSprite != null)
            {
                SpawnDebrisPieces();
            }
        }

        /// <summary>
        /// Melontarkan beberapa serpihan kecil warna roket ke segala arah saat meledak.
        /// </summary>
        private void SpawnDebrisPieces()
        {
            Color[] debrisColors = new Color[]
            {
                new Color(0.95f, 0.25f, 0.25f), // Merah badan roket
                new Color(0.95f, 0.85f, 0.15f), // Kuning ujung Tip
                new Color(1.0f, 0.55f, 0.15f),  // Oranye api
                new Color(0.7f, 0.7f, 0.7f)     // Abu-abu thruster
            };

            Vector3 spawnOrigin = transform.position;
            for (int i = 0; i < debrisPieceCount; i++)
            {
                GameObject piece = new GameObject("RocketDebris");
                Vector2 randomOffset = Random.insideUnitCircle * 0.25f;
                piece.transform.position = spawnOrigin + (Vector3)randomOffset;
                piece.transform.localScale = Vector3.one * Random.Range(0.2f, 0.35f);

                SpriteRenderer sr = piece.AddComponent<SpriteRenderer>();
                sr.sprite = debrisSprite;
                sr.material = debrisMaterial;
                sr.color = debrisColors[i % debrisColors.Length];
                sr.sortingOrder = 5;

                Rigidbody2D rb = piece.AddComponent<Rigidbody2D>();
                Vector2 randomDirection = (Random.insideUnitCircle + Vector2.up * 0.4f).normalized;
                rb.AddForce(randomDirection * Random.Range(explosionImpulseForce * 0.6f, explosionImpulseForce * 1.3f), ForceMode2D.Impulse);
                rb.AddTorque(Random.Range(-15f, 15f), ForceMode2D.Impulse);

                Destroy(piece, 1.5f);
            }
        }
    }
}
