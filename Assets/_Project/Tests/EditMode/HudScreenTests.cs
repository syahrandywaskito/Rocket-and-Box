using NUnit.Framework;
using ProjectRocket.Data;
using ProjectRocket.Presentation.UI;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian unit untuk memverifikasi penyesuaian posisi tombol HUD dan visibilitas cue pada versi Mobile vs PC.
    /// </summary>
    [TestFixture]
    public class HudScreenTests
    {
        private GameObject rootGo;
        private HudScreen hudScreen;
        private RectTransform pauseButtonRT;
        private RectTransform restartButtonRT;
        private GameObject pauseCueGo;
        private GameObject restartCueGo;

        [SetUp]
        public void SetUp()
        {
            rootGo = new GameObject("TestHudScreen");
            hudScreen = rootGo.AddComponent<HudScreen>();

            var pauseGo = new GameObject("PauseButton");
            pauseGo.transform.SetParent(rootGo.transform, false);
            pauseButtonRT = pauseGo.AddComponent<RectTransform>();
            pauseButtonRT.anchoredPosition3D = new Vector3(-56.3f, -45.6f, 0f);
            var pauseBtn = pauseGo.AddComponent<Button>();

            var restartGo = new GameObject("RestartButton");
            restartGo.transform.SetParent(rootGo.transform, false);
            restartButtonRT = restartGo.AddComponent<RectTransform>();
            restartButtonRT.anchoredPosition3D = new Vector3(-187.4f, -47.2f, 0f);
            var restartBtn = restartGo.AddComponent<Button>();

            pauseCueGo = new GameObject("PauseCue");
            pauseCueGo.transform.SetParent(pauseGo.transform, false);

            restartCueGo = new GameObject("RestartCue");
            restartCueGo.transform.SetParent(restartGo.transform, false);

            // Injeksi field via reflection
            SetPrivateField(hudScreen, "pauseButton", pauseBtn);
            SetPrivateField(hudScreen, "restartButton", restartBtn);
            SetPrivateField(hudScreen, "pauseCue", pauseCueGo);
            SetPrivateField(hudScreen, "restartCue", restartCueGo);
            SetPrivateField(hudScreen, "mobilePausePosition", new Vector3(-75f, -60f, 0f));
            SetPrivateField(hudScreen, "mobileRestartPosition", new Vector3(-160f, -60f, 0f));
            SetPrivateField(hudScreen, "pcPausePosition", new Vector3(-56.3f, -45.6f, 0f));
            SetPrivateField(hudScreen, "pcRestartPosition", new Vector3(-187.4f, -47.2f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            MobileNavigationUtility.SetForcedMobile(null);
            if (rootGo != null)
            {
                Object.DestroyImmediate(rootGo);
            }
        }

        [Test]
        public void UpdateLayoutForScheme_MobileScheme_SetsAdjustedPositionsAndHidesCues()
        {
            MobileNavigationUtility.SetForcedMobile(null);
            hudScreen.UpdateLayoutForScheme(ControlScheme.Touch);

            // Posisi tombol di mobile sesuai spesifikasi
            Assert.AreEqual(-75f, pauseButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-60f, pauseButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(0f, pauseButtonRT.anchoredPosition3D.z, 0.01f);

            Assert.AreEqual(-160f, restartButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-60f, restartButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(0f, restartButtonRT.anchoredPosition3D.z, 0.01f);

            // Cues shortcut wajib hide di mobile
            Assert.IsFalse(pauseCueGo.activeSelf, "Pause cue must remain hidden on mobile.");
            Assert.IsFalse(restartCueGo.activeSelf, "Restart cue must remain hidden on mobile.");
        }

        [Test]
        public void UpdateLayoutForScheme_KeyboardScheme_RetainsDefaultPositionsAndShowsCues()
        {
            MobileNavigationUtility.SetForcedMobile(false);
            hudScreen.UpdateLayoutForScheme(ControlScheme.Keyboard);

            // Posisi tombol di PC tidak berubah (layout default)
            Assert.AreEqual(-56.3f, pauseButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-45.6f, pauseButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(0f, pauseButtonRT.anchoredPosition3D.z, 0.01f);

            Assert.AreEqual(-187.4f, restartButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-47.2f, restartButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(0f, restartButtonRT.anchoredPosition3D.z, 0.01f);

            // Cues shortcut aktif di PC
            Assert.IsTrue(pauseCueGo.activeSelf, "Pause cue should be visible on PC.");
            Assert.IsTrue(restartCueGo.activeSelf, "Restart cue should be visible on PC.");
        }

        [Test]
        public void ApplyPlatformPreview_Mobile_UpdatesLayoutInstantly()
        {
            hudScreen.ApplyPlatformPreview(PlatformPreviewMode.Mobile);

            Assert.AreEqual(-75f, pauseButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-60f, pauseButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(-160f, restartButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-60f, restartButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.IsFalse(pauseCueGo.activeSelf);
            Assert.IsFalse(restartCueGo.activeSelf);
        }

        [Test]
        public void ApplyPlatformPreview_PC_UpdatesLayoutInstantly()
        {
            hudScreen.ApplyPlatformPreview(PlatformPreviewMode.PC);

            Assert.AreEqual(-56.3f, pauseButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-45.6f, pauseButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.AreEqual(-187.4f, restartButtonRT.anchoredPosition3D.x, 0.01f);
            Assert.AreEqual(-47.2f, restartButtonRT.anchoredPosition3D.y, 0.01f);
            Assert.IsTrue(pauseCueGo.activeSelf);
            Assert.IsTrue(restartCueGo.activeSelf);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
