using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk memastikan kalkulasi dan properti RocketControlInput akurat.
    /// </summary>
    [TestFixture]
    public class RocketControlInputTests
    {
        /// <summary>
        /// Memastikan properti Thrust, TurnLeft, TurnRight sesuai dengan nilai yang diberikan saat konstruksi.
        /// </summary>
        [Test]
        public void Constructor_SetsPropertiesCorrectly()
        {
            RocketControlInput input = new RocketControlInput(true, false, true);

            Assert.IsTrue(input.Thrust);
            Assert.IsTrue(input.IsThrusting);
            Assert.IsFalse(input.TurnLeft);
            Assert.IsTrue(input.TurnRight);
        }

        /// <summary>
        /// Memastikan TurnDirection bernilai +1 saat hanya belok kiri yang ditekan.
        /// </summary>
        [Test]
        public void TurnDirection_LeftOnly_ReturnsPositiveOne()
        {
            RocketControlInput input = new RocketControlInput(false, true, false);

            Assert.AreEqual(1f, input.TurnDirection);
        }

        /// <summary>
        /// Memastikan TurnDirection bernilai -1 saat hanya belok kanan yang ditekan.
        /// </summary>
        [Test]
        public void TurnDirection_RightOnly_ReturnsNegativeOne()
        {
            RocketControlInput input = new RocketControlInput(false, false, true);

            Assert.AreEqual(-1f, input.TurnDirection);
        }

        /// <summary>
        /// Memastikan TurnDirection bernilai 0 saat kedua tombol belok ditekan bersamaan atau tidak sama sekali.
        /// </summary>
        [Test]
        public void TurnDirection_BothOrNone_ReturnsZero()
        {
            RocketControlInput neutralInput = new RocketControlInput(false, false, false);
            RocketControlInput bothInput = new RocketControlInput(false, true, true);

            Assert.AreEqual(0f, neutralInput.TurnDirection);
            Assert.AreEqual(0f, bothInput.TurnDirection);
        }

        /// <summary>
        /// Memastikan HasAnyInput bernilai true jika ada setidaknya satu input yang aktif.
        /// </summary>
        [Test]
        public void HasAnyInput_WhenAnyPressed_ReturnsTrue()
        {
            Assert.IsTrue(new RocketControlInput(true, false, false).HasAnyInput);
            Assert.IsTrue(new RocketControlInput(false, true, false).HasAnyInput);
            Assert.IsTrue(new RocketControlInput(false, false, true).HasAnyInput);
            Assert.IsFalse(new RocketControlInput(false, false, false).HasAnyInput);
        }
    }
}
