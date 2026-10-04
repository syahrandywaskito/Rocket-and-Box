using NUnit.Framework;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk memastikan kalkulasi dimensi LevelFrameConfig akurat.
    /// </summary>
    [TestFixture]
    public class LevelFrameConfigTests
    {
        /// <summary>
        /// Memastikan properti ukuran setengah dan rasio aspek LevelFrameConfig sesuai dengan standar 32x18 (16:9).
        /// </summary>
        [Test]
        public void Dimensions_CalculatesHalfAndAspectRatioCorrectly()
        {
            LevelFrameConfig config = ScriptableObject.CreateInstance<LevelFrameConfig>();

            Assert.AreEqual(32f, config.FrameWidth);
            Assert.AreEqual(18f, config.FrameHeight);
            Assert.AreEqual(16f, config.HalfWidth);
            Assert.AreEqual(9f, config.HalfHeight);
            Assert.AreEqual(32f / 18f, config.AspectRatio, 0.001f);
            Assert.AreEqual(new Vector3(32f, 18f, 0f), config.FrameBounds.size);
            Assert.AreEqual(Vector3.zero, config.FrameBounds.center);

            Object.DestroyImmediate(config);
        }
    }
}
