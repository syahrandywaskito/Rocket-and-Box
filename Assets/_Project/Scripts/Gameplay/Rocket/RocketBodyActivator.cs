using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Gameplay
{
    /// <summary>
    /// Mengendalikan simulasi fisika Rigidbody2D roket (beku atau aktif) berdasarkan status GameState.
    /// </summary>
    public class RocketBodyActivator : MonoBehaviour
    {
        [Header("References")]

        /// <summary>Rigidbody2D roket yang dikendalikan aktivasinya.</summary>
        [SerializeField] private Rigidbody2D rocketBody;

        [Header("Event Channels")]

        /// <summary>Event channel penerima siaran perubahan status GameState.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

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
        /// Melepaskan listener event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.OnEventRaised -= HandleGameStateChanged;
            }
        }

        private bool hasReceivedGameState;

        /// <summary>
        /// Membekukan roket secara default saat permainan dimulai jika belum menerima event GameState.
        /// </summary>
        private void Start()
        {
            if (!hasReceivedGameState)
            {
                FreezePhysics();
            }
        }

        /// <summary>
        /// Menangani perubahan status permainan dan menyesuaikan keadaan simulasi fisika.
        /// </summary>
        /// <param name="newState">Status GameState terbaru.</param>
        private void HandleGameStateChanged(GameState newState)
        {
            hasReceivedGameState = true;
            switch (newState)
            {
                case GameState.Spawning:
                case GameState.Playing:
                case GameState.Won:
                    ActivatePhysics();
                    break;

                case GameState.ShowingTutorial:
                case GameState.Lost:
                case GameState.Paused:
                    FreezePhysics();
                    break;
            }
        }

        /// <summary>
        /// Membekukan simulasi fisika roket dan menghentikan pergerakan seketika.
        /// </summary>
        public void FreezePhysics()
        {
            if (rocketBody == null)
            {
                return;
            }

            rocketBody.simulated = false;
            rocketBody.linearVelocity = Vector2.zero;
            rocketBody.angularVelocity = 0f;
        }

        /// <summary>
        /// Mengaktifkan kembali simulasi fisika dinamis pada roket.
        /// </summary>
        public void ActivatePhysics()
        {
            if (rocketBody == null)
            {
                return;
            }

            rocketBody.bodyType = RigidbodyType2D.Dynamic;
            rocketBody.simulated = true;
        }
    }
}
