using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk memastikan logika transisi GameStateMachine berjalan sesuai aturan.
    /// </summary>
    [TestFixture]
    public class GameStateMachineTests
    {
        /// <summary>
        /// Memastikan status awal state machine secara default adalah Ready.
        /// </summary>
        [Test]
        public void InitialState_DefaultsToReady()
        {
            GameStateMachine stateMachine = new GameStateMachine();

            Assert.AreEqual(GameState.Ready, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi dari Ready ke Playing diizinkan.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromReadyToPlaying_ReturnsTrue()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Ready);

            bool isSuccess = stateMachine.TryTransitionTo(GameState.Playing);

            Assert.IsTrue(isSuccess);
            Assert.AreEqual(GameState.Playing, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi langsung dari Ready ke Won ditolak.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromReadyToWon_ReturnsFalse()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Ready);

            bool isSuccess = stateMachine.TryTransitionTo(GameState.Won);

            Assert.IsFalse(isSuccess);
            Assert.AreEqual(GameState.Ready, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi dari Playing ke Won dan Lost diizinkan.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromPlayingToEndStates_ReturnsTrue()
        {
            GameStateMachine winMachine = new GameStateMachine(GameState.Playing);
            GameStateMachine loseMachine = new GameStateMachine(GameState.Playing);

            Assert.IsTrue(winMachine.TryTransitionTo(GameState.Won));
            Assert.IsTrue(loseMachine.TryTransitionTo(GameState.Lost));
        }

        /// <summary>
        /// Memastikan event OnStateChanged dipicu saat terjadi transisi yang sah.
        /// </summary>
        [Test]
        public void TryTransitionTo_ValidTransition_TriggersEvent()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Ready);
            GameState capturedState = GameState.Ready;
            bool eventTriggered = false;

            stateMachine.OnStateChanged += newState =>
            {
                eventTriggered = true;
                capturedState = newState;
            };

            stateMachine.TryTransitionTo(GameState.Playing);

            Assert.IsTrue(eventTriggered);
            Assert.AreEqual(GameState.Playing, capturedState);
        }
    }
}
