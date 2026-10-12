using System;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Mengelola status permainan saat ini dan menegakkan aturan transisi state yang valid.
    /// </summary>
    public class GameStateMachine
    {
        /// <summary>Status permainan yang sedang aktif saat ini.</summary>
        private GameState currentState;

        /// <summary>Event aksi yang dipicu setiap kali terjadi perubahan status permainan yang sah.</summary>
        public event Action<GameState> OnStateChanged;

        /// <summary>
        /// Menginisialisasi state machine dengan status awal tertentu.
        /// </summary>
        /// <param name="initialState">Status awal saat state machine dibuat (default: Spawning).</param>
        public GameStateMachine(GameState initialState = GameState.Spawning)
        {
            currentState = initialState;
        }

        /// <summary>
        /// Mendapatkan status permainan yang sedang aktif saat ini.
        /// </summary>
        public GameState CurrentState => currentState;

        /// <summary>
        /// Mencoba melakukan transisi status ke status target baru.
        /// </summary>
        /// <param name="targetState">Status baru yang dituju.</param>
        /// <returns>True jika transisi sah dan berhasil diterapkan, false jika transisi ditolak.</returns>
        public bool TryTransitionTo(GameState targetState)
        {
            if (!CanTransition(currentState, targetState))
            {
                return false;
            }

            currentState = targetState;
            OnStateChanged?.Invoke(currentState);
            return true;
        }

        /// <summary>
        /// Mengatur ulang status state machine ke status awal tanpa memicu event transisi bersyarat.
        /// </summary>
        /// <param name="initialState">Status yang ditetapkan (default: Spawning).</param>
        public void Reset(GameState initialState = GameState.Spawning)
        {
            currentState = initialState;
            OnStateChanged?.Invoke(currentState);
        }

        /// <summary>
        /// Memeriksa apakah perpindahan dari satu status ke status lain diizinkan oleh aturan permainan.
        /// </summary>
        /// <param name="fromState">Status asal.</param>
        /// <param name="toState">Status tujuan.</param>
        /// <returns>True jika aturan permainan mengizinkan perpindahan tersebut.</returns>
        private bool CanTransition(GameState fromState, GameState toState)
        {
            if (fromState == toState)
            {
                return false;
            }

            return fromState switch
            {
                GameState.Spawning => toState == GameState.Playing || toState == GameState.ShowingTutorial || toState == GameState.Paused,
                GameState.ShowingTutorial => toState == GameState.Spawning || toState == GameState.Playing,
                GameState.Playing => toState == GameState.Won || toState == GameState.Lost || toState == GameState.Paused,
                GameState.Paused => toState == GameState.Playing || toState == GameState.Spawning,
                GameState.Won => toState == GameState.Spawning,
                GameState.Lost => toState == GameState.Spawning,
                _ => false
            };
        }
    }
}
