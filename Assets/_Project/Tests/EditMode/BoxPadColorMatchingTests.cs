using NUnit.Framework;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using ProjectRocket.Presentation.Visual;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian EditMode untuk verifikasi pencocokan warna BoxPad dan visual SwitchPad.
    /// Memastikan aturan pad Red, Green, Blue, Orange, dan Any sesuai PRD 3.2.
    /// </summary>
    [TestFixture]
    public class BoxPadColorMatchingTests
    {
        private GameObject padObject;
        private SwitchPad switchPad;
        private GameObject boxObject;
        private Box box;

        [SetUp]
        public void SetUp()
        {
            padObject = new GameObject("TestPad");
            switchPad = padObject.AddComponent<SwitchPad>();

            boxObject = new GameObject("TestBox");
            box = boxObject.AddComponent<Box>();
        }

        [TearDown]
        public void TearDown()
        {
            if (padObject != null) Object.DestroyImmediate(padObject);
            if (boxObject != null) Object.DestroyImmediate(boxObject);
        }

        [Test]
        public void RedPad_OnlyAcceptsRedBox()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Red);

            box.SetColorType(BoxColorType.Red);
            Assert.IsTrue(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Green);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Blue);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Orange);
            Assert.IsFalse(switchPad.IsColorMatching(box));
        }

        [Test]
        public void GreenPad_OnlyAcceptsGreenBox()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Green);

            box.SetColorType(BoxColorType.Green);
            Assert.IsTrue(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Red);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Blue);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Orange);
            Assert.IsFalse(switchPad.IsColorMatching(box));
        }

        [Test]
        public void BluePad_OnlyAcceptsBlueBox()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Blue);

            box.SetColorType(BoxColorType.Blue);
            Assert.IsTrue(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Red);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Green);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Orange);
            Assert.IsFalse(switchPad.IsColorMatching(box));
        }

        [Test]
        public void OrangePad_OnlyAcceptsOrangeBox()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Orange);

            box.SetColorType(BoxColorType.Orange);
            Assert.IsTrue(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Red);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Green);
            Assert.IsFalse(switchPad.IsColorMatching(box));

            box.SetColorType(BoxColorType.Blue);
            Assert.IsFalse(switchPad.IsColorMatching(box));
        }

        [Test]
        public void AnyPad_AcceptsAllBoxColors()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Any);

            box.SetColorType(BoxColorType.Red);
            Assert.IsTrue(switchPad.IsColorMatching(box), "Any pad should accept Red box");

            box.SetColorType(BoxColorType.Green);
            Assert.IsTrue(switchPad.IsColorMatching(box), "Any pad should accept Green box");

            box.SetColorType(BoxColorType.Blue);
            Assert.IsTrue(switchPad.IsColorMatching(box), "Any pad should accept Blue box");

            box.SetColorType(BoxColorType.Orange);
            Assert.IsTrue(switchPad.IsColorMatching(box), "Any pad should accept Orange box");
        }

        [Test]
        public void DefaultHexColors_MatchSpecification()
        {
            ColorUtility.TryParseHtmlString("#FF2E8A", out Color expectedRed);
            ColorUtility.TryParseHtmlString("#3CFFAE", out Color expectedGreen);
            ColorUtility.TryParseHtmlString("#759CEA", out Color expectedBlue);
            ColorUtility.TryParseHtmlString("#FFB49E", out Color expectedOrange);
            ColorUtility.TryParseHtmlString("#FDF1FF", out Color expectedAny);

            Assert.AreEqual(expectedRed, BoxColorDefinition.GetDefaultColor(BoxColorType.Red));
            Assert.AreEqual(expectedGreen, BoxColorDefinition.GetDefaultColor(BoxColorType.Green));
            Assert.AreEqual(expectedBlue, BoxColorDefinition.GetDefaultColor(BoxColorType.Blue));
            Assert.AreEqual(expectedOrange, BoxColorDefinition.GetDefaultColor(BoxColorType.Orange));
            Assert.AreEqual(expectedAny, BoxColorDefinition.GetDefaultColor(BoxColorType.Any));
        }

        [Test]
        public void SwitchPad_ScaleDoesNotChangeOnStateChange()
        {
            var visual = padObject.AddComponent<SwitchPadVisual>();
            Vector3 initialScale = new Vector3(0.3f, 0.3f, 0.3f);
            padObject.transform.localScale = initialScale;

            switchPad.SetSwitchActive(true);
            Assert.AreEqual(initialScale, padObject.transform.localScale, "Scale must not change when active");

            switchPad.SetSwitchActive(false);
            Assert.AreEqual(initialScale, padObject.transform.localScale, "Scale must not change when inactive");
        }
    }
}
