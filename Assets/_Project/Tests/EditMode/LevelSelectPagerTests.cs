using NUnit.Framework;
using ProjectRocket.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class LevelSelectPagerTests
    {
        private GameObject pagerGo;
        private LevelSelectPager pager;
        private Button prevBtn;
        private Button nextBtn;
        private GameObject prevLockIcon;
        private GameObject nextLockIcon;
        private TextMeshProUGUI prevText;
        private TextMeshProUGUI nextText;

        private Sprite unlockedSprite;
        private Sprite pressedSprite;
        private Sprite lockedSprite;

        [SetUp]
        public void SetUp()
        {
            unlockedSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            pressedSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            lockedSprite = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 4, 4), Vector2.zero);

            pagerGo = new GameObject("Pager", typeof(RectTransform), typeof(LevelSelectPager));
            pager = pagerGo.GetComponent<LevelSelectPager>();

            var prevGo = new GameObject("PrevButton", typeof(RectTransform), typeof(Image), typeof(Button));
            prevGo.transform.SetParent(pagerGo.transform, false);
            prevBtn = prevGo.GetComponent<Button>();

            prevLockIcon = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            prevLockIcon.transform.SetParent(prevGo.transform, false);

            var prevTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            prevTextGo.transform.SetParent(prevGo.transform, false);
            prevText = prevTextGo.GetComponent<TextMeshProUGUI>();

            var nextGo = new GameObject("NextButton", typeof(RectTransform), typeof(Image), typeof(Button));
            nextGo.transform.SetParent(pagerGo.transform, false);
            nextBtn = nextGo.GetComponent<Button>();

            nextLockIcon = new GameObject("LockIcon", typeof(RectTransform), typeof(Image));
            nextLockIcon.transform.SetParent(nextGo.transform, false);

            var nextTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            nextTextGo.transform.SetParent(nextGo.transform, false);
            nextText = nextTextGo.GetComponent<TextMeshProUGUI>();

            var so = new UnityEditor.SerializedObject(pager);
            so.FindProperty("prevButton").objectReferenceValue = prevBtn;
            so.FindProperty("nextButton").objectReferenceValue = nextBtn;
            so.FindProperty("unlockedButtonSprite").objectReferenceValue = unlockedSprite;
            so.FindProperty("unlockedPressedSprite").objectReferenceValue = pressedSprite;
            so.FindProperty("lockedButtonSprite").objectReferenceValue = lockedSprite;
            so.FindProperty("prevLockIcon").objectReferenceValue = prevLockIcon;
            so.FindProperty("nextLockIcon").objectReferenceValue = nextLockIcon;
            so.FindProperty("prevArrowText").objectReferenceValue = prevText;
            so.FindProperty("nextArrowText").objectReferenceValue = nextText;
            so.ApplyModifiedProperties();
        }

        [TearDown]
        public void TearDown()
        {
            if (pagerGo != null) Object.DestroyImmediate(pagerGo);
            if (unlockedSprite != null) Object.DestroyImmediate(unlockedSprite);
            if (pressedSprite != null) Object.DestroyImmediate(pressedSprite);
            if (lockedSprite != null) Object.DestroyImmediate(lockedSprite);
        }

        [Test]
        public void UpdateAreaInfo_FirstArea_NextLocked_ShowsLockedVisual()
        {
            pager.UpdateAreaInfo(currentArea: 0, totalAreas: 2, "Area 1", canUnlockNextArea: false);

            Assert.IsFalse(prevBtn.gameObject.activeSelf);
            Assert.IsTrue(nextBtn.gameObject.activeSelf);
            Assert.IsFalse(nextBtn.interactable);
            Assert.AreEqual(lockedSprite, nextBtn.GetComponent<Image>().sprite);
            Assert.IsTrue(nextLockIcon.activeSelf);
            Assert.IsFalse(nextText.gameObject.activeSelf);
        }

        [Test]
        public void UpdateAreaInfo_FirstArea_NextUnlocked_ShowsUnlockedVisual()
        {
            pager.UpdateAreaInfo(currentArea: 0, totalAreas: 2, "Area 1", canUnlockNextArea: true);

            Assert.IsFalse(prevBtn.gameObject.activeSelf);
            Assert.IsTrue(nextBtn.gameObject.activeSelf);
            Assert.IsTrue(nextBtn.interactable);
            Assert.AreEqual(unlockedSprite, nextBtn.GetComponent<Image>().sprite);
            Assert.IsFalse(nextLockIcon.activeSelf);
            Assert.IsFalse(nextText.gameObject.activeSelf);
        }

        [Test]
        public void UpdateAreaInfo_SecondArea_ShowsPrevButtonUnlocked()
        {
            pager.UpdateAreaInfo(currentArea: 1, totalAreas: 2, "Area 2", canUnlockNextArea: false);

            Assert.IsTrue(prevBtn.gameObject.activeSelf);
            Assert.IsTrue(prevBtn.interactable);
            Assert.AreEqual(unlockedSprite, prevBtn.GetComponent<Image>().sprite);
            Assert.IsFalse(prevLockIcon.activeSelf);
            Assert.IsFalse(prevText.gameObject.activeSelf);
            Assert.IsFalse(nextBtn.gameObject.activeSelf);
        }
    }
}
