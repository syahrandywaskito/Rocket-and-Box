using System.Collections;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengelola animasi pop scale saat roket muncul di Start Pad dan memicu sinyal selesainya spawn.
    /// </summary>
    public class RocketSpawnTimer : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Transform target yang dianimasikan skalanya. Menggunakan transform roket jika tidak diisi.</summary>
        [SerializeField] private Transform visualTransform;

        /// <summary>Konfigurasi parameter fisik dan durasi roket.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel pemancar sinyal bahwa animasi kemunculan roket telah selesai.</summary>
        [SerializeField] private VoidEventChannel onRocketSpawnFinishedChannel;

        /// <summary>Skala target akhir roket.</summary>
        private Vector3 targetScale;

        /// <summary>Apakah proses spawning telah selesai.</summary>
        private bool isSpawnFinished;

        /// <summary>
        /// Transform aktif yang diskalakan.
        /// </summary>
        private Transform TargetTransform => visualTransform != null ? visualTransform : transform;

        /// <summary>
        /// Menginisialisasi skala target sebelum disembunyikan.
        /// </summary>
        private void Awake()
        {
            targetScale = TargetTransform.localScale;
            TargetTransform.localScale = Vector3.zero;
        }

        /// <summary>
        /// Memulai animasi kemunculan roket saat objek aktif.
        /// </summary>
        private void Start()
        {
            StartCoroutine(SpawnPopRoutine());
        }

        /// <summary>
        /// Menjalankan animasi pop scale dari 0 ke ukuran normal selama durasi yang ditentukan.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator SpawnPopRoutine()
        {
            float duration = config != null ? config.SpawnDurationSeconds : 0.35f;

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

                // Smoothstep pop easing (0 -> 1)
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                TargetTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, smoothT);

                yield return null;
            }

            CompleteSpawn();
        }

        /// <summary>
        /// Menuntaskan skala akhir dan menyiarkan event OnRocketSpawnFinished.
        /// </summary>
        private void CompleteSpawn()
        {
            if (isSpawnFinished)
            {
                return;
            }

            isSpawnFinished = true;
            TargetTransform.localScale = targetScale;

            if (onRocketSpawnFinishedChannel != null)
            {
                onRocketSpawnFinishedChannel.RaiseEvent();
            }
        }
    }
}
