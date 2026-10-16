using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Tes untuk <see cref="AudioEventRuntimeState"/>: cooldown dan batas instance.
    /// </summary>
    public class AudioEventRuntimeStateTests
    {
        /// <summary>
        /// Membuat state runtime untuk tes.
        /// </summary>
        /// <returns>State baru.</returns>
        private static AudioEventRuntimeState CreateState()
        {
            return new AudioEventRuntimeState(new AudioClipSelector(new AudioRandomizer(1)));
        }

        /// <summary>Pemutaran pertama tidak pernah terkena cooldown.</summary>
        [Test]
        public void CanPlay_FirstPlay_IsAllowedEvenWithCooldown()
        {
            Assert.IsTrue(CreateState().CanPlay(0.0, 5f, 8));
        }

        /// <summary>Pemutaran sebelum cooldown selesai ditolak, setelahnya diizinkan.</summary>
        [Test]
        public void CanPlay_WithinCooldown_IsBlockedUntilCooldownEnds()
        {
            AudioEventRuntimeState state = CreateState();
            state.RegisterPlay(10.0);
            state.RegisterStop();

            Assert.IsFalse(state.CanPlay(10.5, 1f, 8));
            Assert.IsTrue(state.CanPlay(11.0, 1f, 8));
        }

        /// <summary>Batas instance menolak pemutaran baru sampai ada yang berhenti.</summary>
        [Test]
        public void CanPlay_AtMaxInstances_IsBlockedUntilOneStops()
        {
            AudioEventRuntimeState state = CreateState();
            state.RegisterPlay(0.0);
            state.RegisterPlay(0.0);

            Assert.IsFalse(state.CanPlay(1.0, 0f, 2));
            state.RegisterStop();
            Assert.IsTrue(state.CanPlay(1.0, 0f, 2));
        }

        /// <summary>RegisterStop berlebih tidak membuat hitungan negatif.</summary>
        [Test]
        public void RegisterStop_WhenNoneActive_StaysZero()
        {
            AudioEventRuntimeState state = CreateState();
            state.RegisterStop();
            Assert.AreEqual(0, state.ActiveInstanceCount);
        }
    }
}
