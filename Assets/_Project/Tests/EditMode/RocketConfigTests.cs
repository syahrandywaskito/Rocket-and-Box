using NUnit.Framework;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk memverifikasi nilai default konfigurasi RocketConfig.
    /// </summary>
    [TestFixture]
    public class RocketConfigTests
    {
        /// <summary>
        /// Memastikan properti spawn dan win transition delay memiliki nilai default yang sesuai spesifikasi.
        /// </summary>
        [Test]
        public void RocketConfig_DefaultLifecycleValues_AreConfigured()
        {
            RocketConfig config = ScriptableObject.CreateInstance<RocketConfig>();

            Assert.AreEqual(0.35f, config.SpawnDurationSeconds, 0.001f);
            Assert.AreEqual(1.35f, config.WinTransitionDelaySeconds, 0.001f);
            Assert.AreEqual(22f, config.ThrustForce, 0.001f);
            Assert.AreEqual(4.5f, config.TurnTorque, 0.001f);
            Assert.AreEqual(0.5f, config.RegrabCooldownSeconds, 0.001f);
            Assert.AreEqual(0.8f, config.GrabJointDistance, 0.001f);
            Assert.AreEqual(4.0f, config.GrabJointFrequency, 0.001f);
            Assert.AreEqual(0.5f, config.GrabJointDampingRatio, 0.001f);

            Object.DestroyImmediate(config);
        }
    }
}
