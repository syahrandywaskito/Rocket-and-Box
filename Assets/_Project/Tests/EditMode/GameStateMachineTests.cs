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
        /// Memastikan status awal state machine secara default adalah Spawning.
        /// </summary>
        [Test]
        public void InitialState_DefaultsToSpawning()
        {
            GameStateMachine stateMachine = new GameStateMachine();

            Assert.AreEqual(GameState.Spawning, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi dari Spawning ke Playing diizinkan.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromSpawningToPlaying_ReturnsTrue()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Spawning);

            bool isSuccess = stateMachine.TryTransitionTo(GameState.Playing);

            Assert.IsTrue(isSuccess);
            Assert.AreEqual(GameState.Playing, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi dari Spawning ke ShowingTutorial diizinkan.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromSpawningToShowingTutorial_ReturnsTrue()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Spawning);

            bool isSuccess = stateMachine.TryTransitionTo(GameState.ShowingTutorial);

            Assert.IsTrue(isSuccess);
            Assert.AreEqual(GameState.ShowingTutorial, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi langsung dari Spawning ke Won ditolak.
        /// </summary>
        [Test]
        public void TryTransitionTo_FromSpawningToWon_ReturnsFalse()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Spawning);

            bool isSuccess = stateMachine.TryTransitionTo(GameState.Won);

            Assert.IsFalse(isSuccess);
            Assert.AreEqual(GameState.Spawning, stateMachine.CurrentState);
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
            GameStateMachine stateMachine = new GameStateMachine(GameState.Spawning);
            GameState capturedState = GameState.Spawning;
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

        /// <summary>
        /// Memastikan transisi dari Spawning ke Paused dan kembali ke Spawning diizinkan (PRD 9.8).
        /// </summary>
        [Test]
        public void TryTransitionTo_FromSpawningToPausedAndBack_ReturnsTrue()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Spawning);

            Assert.IsTrue(stateMachine.TryTransitionTo(GameState.Paused));
            Assert.AreEqual(GameState.Paused, stateMachine.CurrentState);

            Assert.IsTrue(stateMachine.TryTransitionTo(GameState.Spawning));
            Assert.AreEqual(GameState.Spawning, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi dari Playing ke Paused dan kembali ke Playing diizinkan (PRD 9.8).
        /// </summary>
        [Test]
        public void TryTransitionTo_FromPlayingToPausedAndBack_ReturnsTrue()
        {
            GameStateMachine stateMachine = new GameStateMachine(GameState.Playing);

            Assert.IsTrue(stateMachine.TryTransitionTo(GameState.Paused));
            Assert.AreEqual(GameState.Paused, stateMachine.CurrentState);

            Assert.IsTrue(stateMachine.TryTransitionTo(GameState.Playing));
            Assert.AreEqual(GameState.Playing, stateMachine.CurrentState);
        }

        /// <summary>
        /// Memastikan transisi ke Paused dari Won, Lost, atau ShowingTutorial ditolak (PRD 9.8).
        /// </summary>
        [Test]
        public void TryTransitionTo_FromWonOrLostToPaused_ReturnsFalse()
        {
            GameStateMachine wonMachine = new GameStateMachine(GameState.Won);
            GameStateMachine lostMachine = new GameStateMachine(GameState.Lost);
            GameStateMachine tutorialMachine = new GameStateMachine(GameState.ShowingTutorial);

            Assert.IsFalse(wonMachine.TryTransitionTo(GameState.Paused));
            Assert.IsFalse(lostMachine.TryTransitionTo(GameState.Paused));
            Assert.IsFalse(tutorialMachine.TryTransitionTo(GameState.Paused));
        }
    }
}
