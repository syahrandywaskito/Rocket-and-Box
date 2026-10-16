using NUnit.Framework;
using ProjectRocket.App;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk SaveService (SaveData, volume Musik/SFX, level progress, dan tutorial).
    /// </summary>
    public class SaveServiceTests
    {
        private const string SaveKey = "ProjectRocket_SaveData";
        private const string MusicKey = "Settings_MusicVolume";
        private const string SfxKey = "Settings_SfxVolume";
        private const string TutorialKey = "TutorialSeen_TestMechanic";

        private GameObject serviceHost;
        private SaveService saveService;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(SfxKey);
            PlayerPrefs.DeleteKey(TutorialKey);

            serviceHost = new GameObject("SaveServiceHost");
            saveService = serviceHost.AddComponent<SaveService>();
            saveService.Load();
        }

        [TearDown]
        public void TearDown()
        {
            if (serviceHost != null)
            {
                Object.DestroyImmediate(serviceHost);
            }

            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(SfxKey);
            PlayerPrefs.DeleteKey(TutorialKey);
        }

        [Test]
        public void GetMusicVolume_Default_ReturnsOne()
        {
            Assert.AreEqual(1.0f, saveService.GetMusicVolume(), 0.001f);
            Assert.AreEqual(1.0f, saveService.MusicVolume, 0.001f);
        }

        [Test]
        public void GetSfxVolume_Default_ReturnsOne()
        {
            Assert.AreEqual(1.0f, saveService.GetSfxVolume(), 0.001f);
            Assert.AreEqual(1.0f, saveService.SfxVolume, 0.001f);
        }

        [Test]
        public void SetMusicVolume_ValidValue_SavesAndReturnsCorrectValue()
        {
            saveService.SetMusicVolume(0.65f);
            Assert.AreEqual(0.65f, saveService.GetMusicVolume(), 0.001f);
            Assert.AreEqual(0.65f, saveService.MusicVolume, 0.001f);
        }

        [Test]
        public void SetSfxVolume_ValidValue_SavesAndReturnsCorrectValue()
        {
            saveService.SetSfxVolume(0.4f);
            Assert.AreEqual(0.4f, saveService.GetSfxVolume(), 0.001f);
            Assert.AreEqual(0.4f, saveService.SfxVolume, 0.001f);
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
        public void HighestCompletedLevelNumber_DefaultIsZero_UpdatesCorrectly()
        {
            Assert.AreEqual(0, saveService.HighestCompletedLevelNumber);

            saveService.SetHighestCompletedLevel(2);
            Assert.AreEqual(2, saveService.HighestCompletedLevelNumber);

            // Nilai lebih kecil tidak menurunkan progress
            saveService.SetHighestCompletedLevel(1);
            Assert.AreEqual(2, saveService.HighestCompletedLevelNumber);
        }

        [Test]
        public void TutorialSeen_FlowWorksCorrectly()
        {
            Assert.IsFalse(saveService.IsTutorialSeen("TestMechanic"));
            Assert.IsFalse(saveService.HasSeenTutorial("TestMechanic"));

            saveService.MarkTutorialSeen("TestMechanic");
            Assert.IsTrue(saveService.IsTutorialSeen("TestMechanic"));
            Assert.IsTrue(saveService.HasSeenTutorial("TestMechanic"));

            saveService.ResetTutorialProgress();
            Assert.IsFalse(saveService.HasSeenTutorial("TestMechanic"));
        }

        [Test]
        public void Load_CorruptedJson_FallbacksToDefaultsGracefully()
        {
            PlayerPrefs.SetString(SaveKey, "{ corrupted json invalid %$#@! }");
            PlayerPrefs.Save();

            saveService.Load();

            Assert.AreEqual(0, saveService.HighestCompletedLevelNumber);
            Assert.AreEqual(1.0f, saveService.MusicVolume, 0.001f);
            Assert.AreEqual(1.0f, saveService.SfxVolume, 0.001f);
        }

        [Test]
        public void ProgressReaderScope_OnCurrentChanged_FiresWhenChanged()
        {
            bool eventFired = false;
            System.Action handler = () => eventFired = true;

            Core.ProgressReaderScope.OnCurrentChanged += handler;
            try
            {
                Core.ProgressReaderScope.Current = saveService;
                Assert.IsTrue(eventFired);
            }
            finally
            {
                Core.ProgressReaderScope.OnCurrentChanged -= handler;
            }
        }
    }
}
