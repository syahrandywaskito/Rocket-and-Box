using NUnit.Framework;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian konfigurasi parameter tali visual (RopeConfig).
    /// </summary>
    public class RopeConfigTests
    {
        [Test]
        public void DefaultValues_MatchSpecifications()
        {
            RopeConfig config = ScriptableObject.CreateInstance<RopeConfig>();

            Assert.AreEqual(8, config.PointCount);
            Assert.AreEqual(3, config.IterationCount);
            Assert.AreEqual(1.05f, config.SlackFactor, 0.001f);
            Assert.AreEqual(9.81f, config.Gravity, 0.001f);
            Assert.AreEqual(0.95f, config.Damping, 0.001f);
            Assert.AreEqual(0.08f, config.Width, 0.001f);
            Assert.AreEqual(0.15f, config.RetractDurationSeconds, 0.001f);

            Object.DestroyImmediate(config);
        }
    }
}
