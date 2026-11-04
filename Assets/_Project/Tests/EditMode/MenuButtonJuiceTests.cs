using System.Reflection;
using NUnit.Framework;
using ProjectRocket.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class MenuButtonJuiceTests
    {
        private GameObject buttonGo;
        private RectTransform rectTransform;
        private Button button;
        private MenuButtonJuice juice;
        private FieldInfo currentTargetTiltField;

        [SetUp]
        public void SetUp()
        {
            buttonGo = new GameObject("TestButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(MenuButtonJuice));
            rectTransform = buttonGo.GetComponent<RectTransform>();
            button = buttonGo.GetComponent<Button>();
            juice = buttonGo.GetComponent<MenuButtonJuice>();

            currentTargetTiltField = typeof(MenuButtonJuice).GetField("currentTargetTilt", BindingFlags.NonPublic | BindingFlags.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            if (buttonGo != null)
            {
                Object.DestroyImmediate(buttonGo);
            }
        }

        [Test]
        public void MenuButtonJuice_InitialState_RotationIsZero()
        {
            Assert.AreEqual(0f, rectTransform.localEulerAngles.z, 0.001f);
            float tilt = (float)currentTargetTiltField.GetValue(juice);
            Assert.AreEqual(0f, tilt, 0.001f);
        }

        [Test]
        public void MenuButtonJuice_OnPointerEnter_SetsTilt()
        {
            var ped = new PointerEventData(EventSystem.current);
            juice.OnPointerEnter(ped);

            float tilt = (float)currentTargetTiltField.GetValue(juice);
            Assert.AreNotEqual(0f, tilt);
        }

        [Test]
        public void MenuButtonJuice_OnPointerExit_ResetsTiltToZero()
        {
            var ped = new PointerEventData(EventSystem.current);
            juice.OnPointerEnter(ped);
            juice.OnPointerExit(ped);

            float tilt = (float)currentTargetTiltField.GetValue(juice);
            Assert.AreEqual(0f, tilt, 0.001f);
        }

        [Test]
        public void MenuButtonJuice_OnSelect_DoesNotApplyTilt()
        {
            var bed = new BaseEventData(EventSystem.current);
            juice.OnSelect(bed);

            float tilt = (float)currentTargetTiltField.GetValue(juice);
            Assert.AreEqual(0f, tilt, 0.001f, "Selecting a button should not apply tilt rotation");
        }

        [Test]
        public void MenuButtonJuice_OnPointerExit_ResetsTiltEvenIfSelected()
        {
            var bed = new BaseEventData(EventSystem.current);
            var ped = new PointerEventData(EventSystem.current);

            // Simulate button being hovered, selected/clicked, then pointer leaving
            juice.OnPointerEnter(ped);
            juice.OnSelect(bed);
            juice.OnPointerExit(ped);

            float tilt = (float)currentTargetTiltField.GetValue(juice);
            Assert.AreEqual(0f, tilt, 0.001f, "Tilt must reset to zero when pointer exits even if button remains selected");
        }
    }
}
