using NUnit.Framework;
using ProjectRocket.Presentation.Visual;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class BoxLandingDustEffectTests
    {
        private GameObject boxObject;
        private BoxLandingDustEffect dustEffect;
        private ParticleSystem mainParticle;
        private ParticleSystem outlineParticle;

        [SetUp]
        public void SetUp()
        {
            boxObject = new GameObject("TestBox");
            dustEffect = boxObject.AddComponent<BoxLandingDustEffect>();

            var mainGo = new GameObject("LandingDust");
            mainGo.transform.SetParent(boxObject.transform);
            mainParticle = mainGo.AddComponent<ParticleSystem>();

            var outlineGo = new GameObject("LandingDustOutline");
            outlineGo.transform.SetParent(boxObject.transform);
            outlineParticle = outlineGo.AddComponent<ParticleSystem>();

            dustEffect.SetParticleSystems(mainParticle, outlineParticle);
        }

        [TearDown]
        public void TearDown()
        {
            if (boxObject != null)
            {
                Object.DestroyImmediate(boxObject);
            }
        }

        [Test]
        public void FindReferences_AutomaticallyWiresChildParticles()
        {
            var testGo = new GameObject("AutoBox");
            var effect = testGo.AddComponent<BoxLandingDustEffect>();

            var mainChild = new GameObject("LandingDust");
            mainChild.transform.SetParent(testGo.transform);
            var expectedMain = mainChild.AddComponent<ParticleSystem>();

            var outlineChild = new GameObject("LandingDustOutline");
            outlineChild.transform.SetParent(testGo.transform);
            var expectedOutline = outlineChild.AddComponent<ParticleSystem>();

            effect.FindReferences();

            Assert.AreEqual(expectedMain, effect.DustParticle);
            Assert.AreEqual(expectedOutline, effect.DustOutlineParticle);

            Object.DestroyImmediate(testGo);
        }

        [Test]
        public void PlayLandingDust_EmitsParticles()
        {
            mainParticle.Play();
            outlineParticle.Play();

            int initialCount = mainParticle.particleCount;
            Assert.AreEqual(0, initialCount);

            dustEffect.PlayLandingDust(Vector2.zero, Vector2.up, 2.5f);

            Assert.Greater(mainParticle.particleCount, 0, "Main dust particle system should emit particles on ground impact.");
        }

        [Test]
        public void SyncDustOutline_CopiesParticlesWithOutlineColor()
        {
            mainParticle.Play();
            outlineParticle.Play();

            dustEffect.PlayLandingDust(Vector2.zero, Vector2.up, 3.0f);
            dustEffect.SyncDustOutline();

            Assert.AreEqual(mainParticle.particleCount, outlineParticle.particleCount, "Outline particle system should mirror active main particles.");
        }

        [Test]
        public void ClearAllDust_StopsAndClearsParticles()
        {
            mainParticle.Play();
            outlineParticle.Play();

            dustEffect.PlayLandingDust(Vector2.zero, Vector2.up, 2.0f);
            Assert.Greater(mainParticle.particleCount, 0);

            dustEffect.ClearAllDust();
            Assert.AreEqual(0, mainParticle.particleCount);
            Assert.AreEqual(0, outlineParticle.particleCount);
        }
    }
}
