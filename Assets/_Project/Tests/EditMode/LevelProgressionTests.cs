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

        /// <summary>
        /// Memastikan ShouldShowContinue bernilai false jika belum ada level yang tamat (0).
        /// </summary>
        [Test]
        public void ShouldShowContinue_WhenZero_ReturnsFalse()
        {
            Assert.IsFalse(LevelProgression.ShouldShowContinue(0));
        }

        /// <summary>
        /// Memastikan ShouldShowContinue bernilai true jika sudah ada level yang tamat (> 0).
        /// </summary>
        [Test]
        public void ShouldShowContinue_WhenGreaterThanZero_ReturnsTrue()
        {
            Assert.IsTrue(LevelProgression.ShouldShowContinue(1));
            Assert.IsTrue(LevelProgression.ShouldShowContinue(3));
        }

        /// <summary>
        /// Memastikan IsAllLevelsCompleted mendeteksi saat seluruh level telah ditamatkan.
        /// </summary>
        [Test]
        public void IsAllLevelsCompleted_DetectsCompletionCorrectly()
        {
            Assert.IsFalse(LevelProgression.IsAllLevelsCompleted(0, 4));
            Assert.IsFalse(LevelProgression.IsAllLevelsCompleted(3, 4));
            Assert.IsTrue(LevelProgression.IsAllLevelsCompleted(4, 4));
            Assert.IsTrue(LevelProgression.IsAllLevelsCompleted(5, 4));
        }

        /// <summary>
        /// Memastikan GetContinueTargetLevelIndex mengembalikan indeks level berikutnya yang terbuka.
        /// </summary>
        [Test]
        public void GetContinueTargetLevelIndex_ReturnsNextUnlockedLevelIndex()
        {
            // Level 0 selesai (belum ada): target indeks 0 (Level 1)
            Assert.AreEqual(0, LevelProgression.GetContinueTargetLevelIndex(0, 4));

            // Level 1 selesai (highest = 1): target indeks 1 (Level 2)
            Assert.AreEqual(1, LevelProgression.GetContinueTargetLevelIndex(1, 4));

            // Level 3 selesai (highest = 3): target indeks 3 (Level 4)
            Assert.AreEqual(3, LevelProgression.GetContinueTargetLevelIndex(3, 4));

            // Semua level selesai (highest = 4 dari 4 level): dibatasi ke level terakhir (indeks 3)
            Assert.AreEqual(3, LevelProgression.GetContinueTargetLevelIndex(4, 4));
        }

        /// <summary>
        /// Memastikan GetLevelStatus menentukan status Locked, Unlocked, dan Completed dengan tepat.
        /// </summary>
        [Test]
        public void GetLevelStatus_EvaluatesStatusCorrectly()
        {
            // Belum ada level selesai (highest = 0)
            Assert.AreEqual(LevelTileStatus.Unlocked, LevelProgression.GetLevelStatus(0, 0));
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatus(1, 0));
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatus(2, 0));

            // Level 1 selesai (highest = 1)
            Assert.AreEqual(LevelTileStatus.Completed, LevelProgression.GetLevelStatus(0, 1));
            Assert.AreEqual(LevelTileStatus.Unlocked, LevelProgression.GetLevelStatus(1, 1));
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatus(2, 1));
        }

        /// <summary>
        /// Memastikan syarat pembukaan next area (minimal 8 level selesai di area saat ini) dievaluasi dengan benar.
        /// </summary>
        [Test]
        public void CanUnlockNextArea_RequiresAtLeastEightLevels()
        {
            Assert.IsFalse(LevelProgression.CanUnlockNextArea(0));
            Assert.IsFalse(LevelProgression.CanUnlockNextArea(7));
            Assert.IsTrue(LevelProgression.CanUnlockNextArea(8));
            Assert.IsTrue(LevelProgression.CanUnlockNextArea(10));
        }

        /// <summary>
        /// Memastikan status keterbukaan Area dievaluasi dengan tepat sesuai syarat progresi.
        /// </summary>
        [Test]
        public void IsAreaUnlocked_EvaluatesAreaHierarchy()
        {
            // Area 0 selalu terbuka
            Assert.IsTrue(LevelProgression.IsAreaUnlocked(0, null));

            // Area 1 terbuka hanya jika Area 0 menyelesaikan minimal 8 level
            Assert.IsFalse(LevelProgression.IsAreaUnlocked(1, a => 7));
            Assert.IsTrue(LevelProgression.IsAreaUnlocked(1, a => 8));

            // Area 2 membutuhkan Area 0 dan Area 1 selesai >= 8
            Assert.IsFalse(LevelProgression.IsAreaUnlocked(2, a => a == 0 ? 8 : 7));
            Assert.IsTrue(LevelProgression.IsAreaUnlocked(2, a => 8));
        }

        /// <summary>
        /// Memastikan GetLevelStatusInArea menentukan status level berformat 1-X di dalam area dengan tepat.
        /// </summary>
        [Test]
        public void GetLevelStatusInArea_EvaluatesCorrectly()
        {
            // Jika area terkunci, semua level locked
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatusInArea(0, idx => false, false));

            // Area terbuka: level pertama (0) unlocked
            Assert.AreEqual(LevelTileStatus.Unlocked, LevelProgression.GetLevelStatusInArea(0, idx => false, true));
            // Level kedua (1) locked jika level 0 belum selesai
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatusInArea(1, idx => false, true));

            // Jika level 0 selesai: level 0 completed, level 1 unlocked
            Assert.AreEqual(LevelTileStatus.Completed, LevelProgression.GetLevelStatusInArea(0, idx => idx == 0, true));
            Assert.AreEqual(LevelTileStatus.Unlocked, LevelProgression.GetLevelStatusInArea(1, idx => idx == 0, true));
            Assert.AreEqual(LevelTileStatus.Locked, LevelProgression.GetLevelStatusInArea(2, idx => idx == 0, true));
        }
    }
}
