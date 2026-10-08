using System.Collections;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Meredam kecepatan gerak dan putaran roket secara bertahap saat kondisi menang (Won) agar roket mendarat lembut dan tidak membeku mendadak.
    /// </summary>
    public class RocketWinSettler : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang diredam laju fisika pergerakannya.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        /// <summary>Konfigurasi parameter roket untuk durasi dan nilai hambatan settling.</summary>
        [SerializeField] private RocketConfig config;

        [Header("Event Channels")]

        /// <summary>Event channel pemantau status permainan untuk mendeteksi kondisi menang.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Coroutine peredaman bertahap yang sedang aktif.</summary>
        private Coroutine settleCoroutine;

        /// <summary>
        /// Menginisialisasi komponen dan mencari referensi Rigidbody2D roket secara otomatis jika belum diisi.
        /// </summary>
        private void Awake()
        {
            if (rocketBody == null)
            {
                rocketBody = GetComponent<Rigidbody2D>();
            }
        }

        /// <summary>
        /// Mendaftarkan listener event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised += HandleGameStateChanged;
            }
        }

        /// <summary>
        /// Melepaskan listener event channel saat komponen dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }

            StopSettleRoutine();
        }

        /// <summary>
        /// Menangani perubahan status GameState untuk memulai proses peredaman halus saat menang.
        /// </summary>
        /// <param name="newState">Status GameState baru.</param>
        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Won)
            {
                StartSettleRoutine();
            }
            else if (newState == GameState.Spawning)
            {
                StopSettleRoutine();
            }
        }

        /// <summary>
        /// Memulai coroutine peredaman bertahap jika belum berjalan.
        /// </summary>
        private void StartSettleRoutine()
        {
            StopSettleRoutine();

            if (isActiveAndEnabled && rocketBody != null)
            {
                settleCoroutine = StartCoroutine(SmoothSettleRoutine());
            }
        }

        /// <summary>
        /// Menghentikan coroutine peredaman jika sedang berjalan.
        /// </summary>
        private void StopSettleRoutine()
        {
            if (settleCoroutine != null)
            {
                StopCoroutine(settleCoroutine);
                settleCoroutine = null;
            }
        }

        /// <summary>
        /// Menginterpolasi redaman linier dan redaman sudut Rigidbody2D secara bertahap selama durasi settling.
        /// </summary>
        /// <returns>Enumerator coroutine langkah fisika.</returns>
        private IEnumerator SmoothSettleRoutine()
        {
            float duration = config != null ? config.WinSettleDurationSeconds : 1.0f;
            float targetLinearDrag = config != null ? config.WinSettleLinearDrag : 3.5f;
            float targetAngularDrag = config != null ? config.WinSettleAngularDrag : 9.0f;

            float initialLinearDrag = rocketBody.linearDamping;
            float initialAngularDrag = rocketBody.angularDamping;

            float elapsedTime = 0f;

            WaitForFixedUpdate fixedWait = new WaitForFixedUpdate();

            while (elapsedTime < duration)
            {
                yield return fixedWait;
                elapsedTime += Time.fixedDeltaTime;

                float progress = Mathf.Clamp01(elapsedTime / duration);

                // Menggunakan smooth step interpolasi agar transisi redaman terasa organik dan empuk
                float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

                rocketBody.linearDamping = Mathf.Lerp(initialLinearDrag, targetLinearDrag, smoothProgress);
                rocketBody.angularDamping = Mathf.Lerp(initialAngularDrag, targetAngularDrag, smoothProgress);
            }

            rocketBody.linearDamping = targetLinearDrag;
            rocketBody.angularDamping = targetAngularDrag;
            settleCoroutine = null;
        }
    }
}
