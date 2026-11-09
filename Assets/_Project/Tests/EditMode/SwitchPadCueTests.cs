using NUnit.Framework;
using ProjectRocket.Data;
using ProjectRocket.Gameplay;
using ProjectRocket.Presentation.Visual;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian EditMode untuk verifikasi perilaku penyerapan Box oleh SwitchPad
    /// dan pembaruan visual indikator Cue (Empty -> Fill) berbasis grid.
    /// </summary>
    [TestFixture]
    public class SwitchPadCueTests
    {
        private GameObject padObject;
        private SwitchPad switchPad;
        private SwitchPadVisual visual;

        private GameObject boxObject;
        private Box box;

        [SetUp]
        public void SetUp()
        {
            padObject = new GameObject("TestSwitchPad");
            switchPad = padObject.AddComponent<SwitchPad>();
            visual = padObject.AddComponent<SwitchPadVisual>();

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
        public void MatchingBox_IsConsumedAndIncrementsCount()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Red);
            switchPad.SetRequiredBoxCount(1);
            box.SetColorType(BoxColorType.Red);

            Assert.AreEqual(0, switchPad.CurrentCount);
            Assert.IsFalse(switchPad.IsActive);

            var enterMethod = typeof(SwitchPad).GetMethod("OnMatchingBoxEnter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            enterMethod.Invoke(switchPad, new object[] { box });

            Assert.AreEqual(1, switchPad.CurrentCount);
            Assert.IsTrue(switchPad.IsActive);
            Assert.IsTrue(box == null || !box.gameObject.activeSelf);
        }

        [Test]
        public void MatchingBox_UpdatesCueFromEmptyToFill()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Red);
            switchPad.SetRequiredBoxCount(1);
            visual.ApplyVisual();

            Transform cueGrid = padObject.transform.Find("CueGrid");
            Assert.IsNotNull(cueGrid);
            Assert.AreEqual(1, cueGrid.childCount);

            SpriteRenderer cue0 = cueGrid.GetChild(0).GetComponent<SpriteRenderer>();
            Assert.IsNotNull(cue0);
            Assert.IsTrue(cue0.sprite.name.Contains("Empty"));

            box.SetColorType(BoxColorType.Red);
            var enterMethod = typeof(SwitchPad).GetMethod("OnMatchingBoxEnter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            enterMethod.Invoke(switchPad, new object[] { box });

            Assert.IsTrue(cue0.sprite.name.Contains("Fill"));
        }

        [Test]
        public void MultipleBoxes_UpdateCuesSequentially()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Green);
            switchPad.SetRequiredBoxCount(2);
            visual.ApplyVisual();

            Transform cueGrid = padObject.transform.Find("CueGrid");
            Assert.AreEqual(2, cueGrid.childCount);

            SpriteRenderer cue0 = cueGrid.GetChild(0).GetComponent<SpriteRenderer>();
            SpriteRenderer cue1 = cueGrid.GetChild(1).GetComponent<SpriteRenderer>();

            Assert.IsTrue(cue0.sprite.name.Contains("Empty"));
            Assert.IsTrue(cue1.sprite.name.Contains("Empty"));
            Assert.IsFalse(switchPad.IsActive);

            // Box pertama masuk
            box.SetColorType(BoxColorType.Green);
            var enterMethod = typeof(SwitchPad).GetMethod("OnMatchingBoxEnter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            enterMethod.Invoke(switchPad, new object[] { box });

            Assert.AreEqual(1, switchPad.CurrentCount);
            Assert.IsFalse(switchPad.IsActive);
            Assert.IsTrue(cue0.sprite.name.Contains("Fill"));
            Assert.IsTrue(cue1.sprite.name.Contains("Empty"));

            // Box kedua masuk
            GameObject box2Go = new GameObject("TestBox2");
            Box box2 = box2Go.AddComponent<Box>();
            box2.SetColorType(BoxColorType.Green);

            enterMethod.Invoke(switchPad, new object[] { box2 });

            Assert.AreEqual(2, switchPad.CurrentCount);
            Assert.IsTrue(switchPad.IsActive);
            Assert.IsTrue(cue0.sprite.name.Contains("Fill"));
            Assert.IsTrue(cue1.sprite.name.Contains("Fill"));

            if (box2Go != null) Object.DestroyImmediate(box2Go);
        }

        [Test]
        public void NonMatchingBox_IsNotConsumedByPad()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Blue);
            switchPad.SetRequiredBoxCount(1);
            visual.ApplyVisual();

            box.SetColorType(BoxColorType.Red);
            Assert.IsFalse(switchPad.IsColorMatching(box));
            Assert.AreEqual(0, switchPad.CurrentCount);
        }

        [Test]
        public void ResetDepositedBoxes_RestoresCuesToEmpty()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Orange);
            switchPad.SetRequiredBoxCount(1);
            visual.ApplyVisual();

            box.SetColorType(BoxColorType.Orange);
            var enterMethod = typeof(SwitchPad).GetMethod("OnMatchingBoxEnter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            enterMethod.Invoke(switchPad, new object[] { box });

            Assert.AreEqual(1, switchPad.CurrentCount);
            Assert.IsTrue(switchPad.IsActive);

            Transform cueGrid = padObject.transform.Find("CueGrid");
            SpriteRenderer cue0 = cueGrid.GetChild(0).GetComponent<SpriteRenderer>();
            Assert.IsTrue(cue0.sprite.name.Contains("Fill"));

            switchPad.ResetDepositedBoxes();
            Assert.AreEqual(0, switchPad.CurrentCount);
            Assert.IsFalse(switchPad.IsActive);
            Assert.IsTrue(cue0.sprite.name.Contains("Empty"));
        }

        [Test]
        public void Wire_TransmitsSignalToDoor_WhenQuotaReached()
        {
            switchPad.SetAcceptedColorType(BoxColorType.Red);
            switchPad.SetRequiredBoxCount(1);

            GameObject doorObj = new GameObject("TestDoor");
            Door door = doorObj.AddComponent<Door>();
            var switchPadField = typeof(Door).GetField("switchPad",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            switchPadField?.SetValue(door, switchPad);

            SwitchPadWire wire = padObject.AddComponent<SwitchPadWire>();
            wire.TargetDoor = door;

            bool arrived = false;
            wire.TransmitSignal(() => arrived = true);

            // In EditMode, TransmitSignal invokes callback immediately
            Assert.IsTrue(arrived);

            Object.DestroyImmediate(doorObj);
        }
    }
}
