using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk memverifikasi logika progresi level.
    /// </summary>
    [TestFixture]
    public class LevelProgressionTests
    {
        /// <summary>
        /// Memastikan HasNextLevel mengembalikan true jika masih ada level berikutnya.
        /// </summary>
        [Test]
        public void HasNextLevel_WhenNotLastLevel_ReturnsTrue()
        {
            int currentIndex = 0;
            int totalLevels = 3;

            bool hasNext = LevelProgression.HasNextLevel(currentIndex, totalLevels);

            Assert.IsTrue(hasNext);
        }

        /// <summary>
        /// Memastikan HasNextLevel mengembalikan false jika sudah di level terakhir.
        /// </summary>
        [Test]
        public void HasNextLevel_WhenLastLevel_ReturnsFalse()
        {
            int currentIndex = 2;
            int totalLevels = 3;

            bool hasNext = LevelProgression.HasNextLevel(currentIndex, totalLevels);

            Assert.IsFalse(hasNext);
        }

        /// <summary>
        /// Memastikan indeks bertambah satu jika belum mencapai akhir katalog.
        /// </summary>
        [Test]
        public void GetNextLevelIndex_IncrementsIndex_WhenWithinBounds()
        {
            int currentIndex = 1;
            int totalLevels = 4;

            int nextIndex = LevelProgression.GetNextLevelIndex(currentIndex, totalLevels);

            Assert.AreEqual(2, nextIndex);
        }

        /// <summary>
        /// Memastikan indeks tidak melampaui indeks maksimum jika sudah di level terakhir.
        /// </summary>
        [Test]
        public void GetNextLevelIndex_ClampsToLastIndex_WhenAtEnd()
        {
            int currentIndex = 2;
            int totalLevels = 3;

            int nextIndex = LevelProgression.GetNextLevelIndex(currentIndex, totalLevels);

            Assert.AreEqual(2, nextIndex);
        }

        /// <summary>
        /// Memastikan indeks negatif dibulatkan menjadi nol.
        /// </summary>
        [Test]
        public void ClampLevelIndex_NegativeIndex_ReturnsZero()
        {
            int clamped = LevelProgression.ClampLevelIndex(-5, 5);

            Assert.AreEqual(0, clamped);
        }
    }
}
