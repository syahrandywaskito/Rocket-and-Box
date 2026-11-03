using NUnit.Framework;
using ProjectRocket.Presentation.UI;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class LevelSelectEasterEggTests
    {
        private GameObject rocketObject;
        private LevelSelectRocketInteraction rocketInteraction;

        private GameObject planetObject;
        private LevelSelectPlanetInteraction planetInteraction;

        [SetUp]
        public void SetUp()
        {
            rocketObject = new GameObject("TestRocket", typeof(RectTransform));
            rocketInteraction = rocketObject.AddComponent<LevelSelectRocketInteraction>();

            planetObject = new GameObject("TestPlanet", typeof(RectTransform));
            planetInteraction = planetObject.AddComponent<LevelSelectPlanetInteraction>();
        }

        [TearDown]
        public void TearDown()
        {
            if (rocketObject != null) Object.DestroyImmediate(rocketObject);
            if (planetObject != null) Object.DestroyImmediate(planetObject);
        }

        [Test]
        public void RocketInteraction_HandleClick_IncrementsCount()
        {
            Assert.AreEqual(0, rocketInteraction.CurrentClickCount);
            Assert.IsFalse(rocketInteraction.IsBusy);

            rocketInteraction.HandleClick();

            Assert.AreEqual(1, rocketInteraction.CurrentClickCount);
            Assert.IsFalse(rocketInteraction.IsBusy);
        }

        [Test]
        public void RocketInteraction_ReachingSevenClicks_SetsBusy()
        {
            for (int i = 0; i < 6; i++)
            {
                rocketInteraction.HandleClick();
                Assert.IsFalse(rocketInteraction.IsBusy);
            }

            rocketInteraction.HandleClick(); // 7th click

            Assert.AreEqual(7, rocketInteraction.CurrentClickCount);
            Assert.IsTrue(rocketInteraction.IsBusy);

            // Additional clicks ignored while busy
            rocketInteraction.HandleClick();
            Assert.AreEqual(7, rocketInteraction.CurrentClickCount);
        }

        [Test]
        public void RocketInteraction_ResetState_RestoresScaleAndState()
        {
            rocketInteraction.HandleClick();
            rocketInteraction.ResetRocketState();

            Assert.AreEqual(0, rocketInteraction.CurrentClickCount);
            Assert.IsFalse(rocketInteraction.IsBusy);
        }

        [Test]
        public void PlanetInteraction_HandleClick_IncrementsCount()
        {
            Assert.AreEqual(0, planetInteraction.CurrentClickCount);
            Assert.IsFalse(planetInteraction.IsBusy);

            planetInteraction.HandleClick();

            Assert.AreEqual(1, planetInteraction.CurrentClickCount);
            Assert.IsFalse(planetInteraction.IsBusy);
        }

        [Test]
        public void PlanetInteraction_ReachingFiveClicks_SetsBusy()
        {
            for (int i = 0; i < 4; i++)
            {
                planetInteraction.HandleClick();
                Assert.IsFalse(planetInteraction.IsBusy);
            }

            planetInteraction.HandleClick(); // 5th click

            Assert.AreEqual(5, planetInteraction.CurrentClickCount);
            Assert.IsTrue(planetInteraction.IsBusy);

            // Additional clicks ignored while busy
            planetInteraction.HandleClick();
            Assert.AreEqual(5, planetInteraction.CurrentClickCount);
        }

        [Test]
        public void PlanetInteraction_ResetState_RestoresScaleAndState()
        {
            planetInteraction.HandleClick();
            planetInteraction.ResetPlanetState();

            Assert.AreEqual(0, planetInteraction.CurrentClickCount);
            Assert.IsFalse(planetInteraction.IsBusy);
            Assert.AreEqual(Vector3.one, planetObject.GetComponent<RectTransform>().localScale);
        }
    }
}
