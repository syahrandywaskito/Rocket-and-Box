using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian unit untuk memverifikasi logika timer penahan pendaratan (LandingHoldTimer).
    /// </summary>
    [TestFixture]
    public class LandingHoldTimerTests
    {
        [Test]
        public void HoldProgress_Initially_IsZeroAndNotComplete()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            Assert.AreEqual(0f, timer.HoldProgress);
            Assert.AreEqual(0f, timer.CurrentHoldDuration);
            Assert.IsFalse(timer.IsHoldComplete);
        }

        [Test]
        public void Update_InsideArea_IncreasesHoldProgress()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            timer.Update(isInsideArea: true, deltaTime: 0.1f);

            Assert.AreEqual(0.1f, timer.CurrentHoldDuration, 0.0001f);
            Assert.AreEqual(0.5f, timer.HoldProgress, 0.0001f);
            Assert.IsFalse(timer.IsHoldComplete);
        }

        [Test]
        public void Update_InsideArea_ReachingDuration_CompletesHold()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            bool completed = timer.Update(isInsideArea: true, deltaTime: 0.2f);

            Assert.IsTrue(completed);
            Assert.IsTrue(timer.IsHoldComplete);
            Assert.AreEqual(1f, timer.HoldProgress, 0.0001f);
        }

        [Test]
        public void Update_ExitsArea_WithinGracePeriod_DoesNotReset()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            // Hold 0.1s
            timer.Update(isInsideArea: true, deltaTime: 0.1f);

            // Keluar selama 0.03s (kurang dari toleransi 0.05s)
            timer.Update(isInsideArea: false, deltaTime: 0.03f);

            Assert.AreEqual(0.1f, timer.CurrentHoldDuration, 0.0001f);
            Assert.AreEqual(0.03f, timer.CurrentGraceDuration, 0.0001f);
            Assert.IsFalse(timer.IsHoldComplete);

            // Masuk lagi selama 0.1s -> total hold 0.2s -> Win
            bool completed = timer.Update(isInsideArea: true, deltaTime: 0.1f);

            Assert.IsTrue(completed);
            Assert.IsTrue(timer.IsHoldComplete);
        }

        [Test]
        public void Update_ExitsArea_ExceedingGracePeriod_ResetsHold()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            // Hold 0.1s
            timer.Update(isInsideArea: true, deltaTime: 0.1f);

            // Keluar melebihi toleransi (0.06s > 0.05s)
            timer.Update(isInsideArea: false, deltaTime: 0.06f);

            // Timer harus direset ke 0
            Assert.AreEqual(0f, timer.CurrentHoldDuration, 0.0001f);
            Assert.AreEqual(0f, timer.HoldProgress, 0.0001f);
            Assert.IsFalse(timer.IsHoldComplete);
        }

        [Test]
        public void Reset_ClearsHoldAndGraceState()
        {
            LandingHoldTimer timer = new LandingHoldTimer(0.2f, 0.05f);

            timer.Update(isInsideArea: true, deltaTime: 0.2f);
            Assert.IsTrue(timer.IsHoldComplete);

            timer.Reset();

            Assert.IsFalse(timer.IsHoldComplete);
            Assert.AreEqual(0f, timer.CurrentHoldDuration);
            Assert.AreEqual(0f, timer.CurrentGraceDuration);
            Assert.AreEqual(0f, timer.HoldProgress);
        }
    }
}
