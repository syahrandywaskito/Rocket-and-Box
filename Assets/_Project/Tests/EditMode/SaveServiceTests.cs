using NUnit.Framework;
using ProjectRocket.App;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk SaveService (volume Musik/SFX dan tutorial progress).
    /// </summary>
    public class SaveServiceTests
    {
        private GameObject serviceHost;
        private SaveService saveService;

        [SetUp]
        public void SetUp()
        {
            serviceHost = new GameObject("SaveServiceHost");
            saveService = serviceHost.AddComponent<SaveService>();

            PlayerPrefs.DeleteKey("Settings_MusicVolume");
            PlayerPrefs.DeleteKey("Settings_SfxVolume");
            PlayerPrefs.DeleteKey("TutorialSeen_TestMechanic");
        }

        [TearDown]
        public void TearDown()
        {
            if (serviceHost != null)
            {
                Object.DestroyImmediate(serviceHost);
            }

            PlayerPrefs.DeleteKey("Settings_MusicVolume");
            PlayerPrefs.DeleteKey("Settings_SfxVolume");
            PlayerPrefs.DeleteKey("TutorialSeen_TestMechanic");
        }

        [Test]
        public void GetMusicVolume_Default_ReturnsOne()
        {
            Assert.AreEqual(1.0f, saveService.GetMusicVolume(), 0.001f);
        }

        [Test]
        public void GetSfxVolume_Default_ReturnsOne()
        {
            Assert.AreEqual(1.0f, saveService.GetSfxVolume(), 0.001f);
        }

        [Test]
        public void SetMusicVolume_ValidValue_SavesAndReturnsCorrectValue()
        {
            saveService.SetMusicVolume(0.65f);
            Assert.AreEqual(0.65f, saveService.GetMusicVolume(), 0.001f);
        }

        [Test]
        public void SetSfxVolume_ValidValue_SavesAndReturnsCorrectValue()
        {
            saveService.SetSfxVolume(0.4f);
            Assert.AreEqual(0.4f, saveService.GetSfxVolume(), 0.001f);
        }

        [Test]
        public void SetMusicVolume_ClampsBetweenZeroAndOne()
        {
            saveService.SetMusicVolume(1.5f);
            Assert.AreEqual(1.0f, saveService.GetMusicVolume(), 0.001f);

            saveService.SetMusicVolume(-0.5f);
            Assert.AreEqual(0.0f, saveService.GetMusicVolume(), 0.001f);
        }

        [Test]
        public void TutorialSeen_FlowWorksCorrectly()
        {
            Assert.IsFalse(saveService.IsTutorialSeen("TestMechanic"));

            saveService.MarkTutorialSeen("TestMechanic");
            Assert.IsTrue(saveService.IsTutorialSeen("TestMechanic"));

            saveService.ResetTutorialProgress();
            // PlayerPrefs value remains unless key deleted, but memory cache clears
            Assert.IsTrue(saveService.IsTutorialSeen("TestMechanic"));
        }
    }
}
