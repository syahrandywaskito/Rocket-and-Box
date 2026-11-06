using NUnit.Framework;
using ProjectRocket.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class WebPCNavigationFocusDetectorTests
    {
        private GameObject eventSystemGo;
        private EventSystem eventSystem;
        private GameObject detectorGo;
        private WebPCNavigationFocusDetector detector;
        private GameObject buttonGo;
        private Button button;

        [SetUp]
        public void SetUp()
        {
            eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemGo.GetComponent<EventSystem>();
            eventSystem.UpdateModules();

            detectorGo = new GameObject("Detector", typeof(WebPCNavigationFocusDetector));
            detector = detectorGo.GetComponent<WebPCNavigationFocusDetector>();
            detector.InitializeForTest();

            buttonGo = new GameObject("TestButton", typeof(RectTransform), typeof(Image), typeof(Button));
            button = buttonGo.GetComponent<Button>();
        }

        [TearDown]
        public void TearDown()
        {
            if (detectorGo != null) Object.DestroyImmediate(detectorGo);
            if (buttonGo != null) Object.DestroyImmediate(buttonGo);
            if (eventSystemGo != null) Object.DestroyImmediate(eventSystemGo);
        }

        [Test]
        public void Detector_SingletonInstance_RegistersCorrectly()
        {
            Assert.IsNotNull(WebPCNavigationFocusDetector.Instance);
        }

        [Test]
        public void Detector_ClearSelectionFocus_RemovesSelectedGameObject()
        {
            eventSystem.SetSelectedGameObject(buttonGo);
            Assert.AreEqual(buttonGo, eventSystem.currentSelectedGameObject);

            detector.ClearSelectionFocus(eventSystem);

            Assert.IsNull(eventSystem.currentSelectedGameObject);
        }

        [Test]
        public void Detector_RestoreNavigationFocus_SelectsAvailableSelectable()
        {
            eventSystem.SetSelectedGameObject(null);
            Assert.IsNull(eventSystem.currentSelectedGameObject);

            detector.RestoreNavigationFocus(eventSystem, new[] { button });

            Assert.IsNotNull(eventSystem.currentSelectedGameObject);
            var selectable = eventSystem.currentSelectedGameObject.GetComponent<Selectable>();
            Assert.IsNotNull(selectable);
            Assert.IsTrue(selectable.IsInteractable());
        }

        [Test]
        public void Detector_RestoreNavigationFocus_IgnoresSelectableWithNavigationModeNone()
        {
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            eventSystem.SetSelectedGameObject(null);

            detector.RestoreNavigationFocus(eventSystem, new[] { button });

            Assert.IsNull(eventSystem.currentSelectedGameObject, "Tombol dengan Navigation.Mode.None tidak boleh terpilih otomatis");
        }

        [Test]
        public void Detector_SetInputMode_SwitchesModes()
        {
            detector.SetInputMode(NavigationInputMode.Mouse);
            Assert.AreEqual(NavigationInputMode.Mouse, detector.CurrentInputMode);

            detector.SetInputMode(NavigationInputMode.Keyboard);
            Assert.AreEqual(NavigationInputMode.Keyboard, detector.CurrentInputMode);
        }

        [Test]
        public void Detector_KeyboardMode_FocusesSelectable_AndMouseMode_ClearsFocus()
        {
            // Keyboard mode: focus restored
            detector.SetInputMode(NavigationInputMode.Keyboard);
            eventSystem.SetSelectedGameObject(null);
            detector.RestoreNavigationFocus(eventSystem, new[] { button });
            Assert.AreEqual(buttonGo, eventSystem.currentSelectedGameObject, "Keyboard mode should focus active selectable");

            // Mouse mode: focus cleared
            detector.SetInputMode(NavigationInputMode.Mouse);
            detector.ClearSelectionFocus(eventSystem);
            Assert.IsNull(eventSystem.currentSelectedGameObject, "Mouse mode should clear focus to allow cursor hovering");
        }
    }
}
