using NUnit.Framework;
using ProjectRocket.Data;
using ProjectRocket.Presentation.UI;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRocket.Tests.EditMode
{
    [TestFixture]
    public class TutorialPopupScreenTests
    {
        [Test]
        public void PCButtonIconsAtlas_ContainsAllRequiredSprites()
        {
            var spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>("Assets/_Project/Art/Icon/PCButtonIcons_Atlas.asset");
            Assert.IsNotNull(spriteAsset, "PCButtonIcons_Atlas.asset should exist.");

            string[] requiredIcons = {
                "IconButton_W",
                "IconButton_A",
                "IconButton_D",
                "IconButton_ArrowUp",
                "IconButton_ArrowLeft",
                "IconButton_ArrowRight"
            };

            foreach (string iconName in requiredIcons)
            {
                int index = spriteAsset.GetSpriteIndexFromName(iconName);
                Assert.AreNotEqual(-1, index, $"Sprite asset should contain {iconName}");
            }
        }

        [Test]
        public void TutorialBasicControls_KeyboardDescription_UsesSpriteTagsAndHighlights()
        {
            var tutorial = AssetDatabase.LoadAssetAtPath<TutorialData>("Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset");
            Assert.IsNotNull(tutorial, "Tutorial_BasicControls.asset should exist.");

            string desc = tutorial.GetDescription(ControlScheme.Keyboard);
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_W\">"), "Description should contain IconButton_W sprite tag.");
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_ArrowUp\">"), "Description should contain IconButton_ArrowUp sprite tag.");
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_A\">"), "Description should contain IconButton_A sprite tag.");
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_D\">"), "Description should contain IconButton_D sprite tag.");
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_ArrowLeft\">"), "Description should contain IconButton_ArrowLeft sprite tag.");
            Assert.IsTrue(desc.Contains("<sprite name=\"IconButton_ArrowRight\">"), "Description should contain IconButton_ArrowRight sprite tag.");
            Assert.IsTrue(desc.Contains("<color=#FF2E8A>"), "Description should contain #FF2E8A color tags.");
        }

        [Test]
        public void TutorialPopupScreen_CloseTutorial_ClosesAndRaisesEventImmediatelyWhenInactive()
        {
            var root = new GameObject("TestPopupRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();

            var container = new GameObject("PopupContainer");
            container.transform.SetParent(root.transform);
            container.SetActive(false);

            var panel = new GameObject("DialogPanel", typeof(RectTransform));
            panel.transform.SetParent(container.transform);

            var closedChannel = ScriptableObject.CreateInstance<TutorialDataEventChannel>();
            bool eventRaised = false;
            TutorialData closedReceived = null;
            closedChannel.OnEventRaised += data =>
            {
                eventRaised = true;
                closedReceived = data;
            };

            // Inject private fields via reflection
            typeof(TutorialPopupScreen).GetField("popupContainer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, container);
            typeof(TutorialPopupScreen).GetField("dialogPanel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, panel.GetComponent<RectTransform>());
            typeof(TutorialPopupScreen).GetField("onTutorialClosedChannel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, closedChannel);

            var testData = ScriptableObject.CreateInstance<TutorialData>();
            typeof(TutorialPopupScreen).GetField("currentTutorial", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, testData);

            popup.CloseTutorial();

            Assert.IsFalse(container.activeSelf, "PopupContainer should be inactive after close.");
            Assert.IsTrue(eventRaised, "onTutorialClosedChannel event should be raised.");
            Assert.AreEqual(testData, closedReceived, "Raised data should match currentTutorial.");

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(closedChannel);
            Object.DestroyImmediate(testData);
        }

        [Test]
        public void TutorialPopupScreen_PopInRoutine_InitializesScaleAtZero()
        {
            var root = new GameObject("TestRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();
            var panel = new GameObject("DialogPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.transform.SetParent(root.transform);
            panel.localScale = Vector3.one;

            typeof(TutorialPopupScreen).GetField("dialogPanel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, panel);

            var method = typeof(TutorialPopupScreen).GetMethod("PopInRoutine", BindingFlags.NonPublic | BindingFlags.Instance);
            var enumerator = (System.Collections.IEnumerator)method.Invoke(popup, null);

            enumerator.MoveNext();
            Assert.AreEqual(0f, panel.localScale.x, 0.001f);
            Assert.AreEqual(0f, panel.localScale.y, 0.001f);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void TutorialPopupScreen_PopOutRoutine_SetsIsClosingAndScalesDown()
        {
            var root = new GameObject("TestRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();
            var container = new GameObject("PopupContainer");
            container.transform.SetParent(root.transform);
            var panel = new GameObject("DialogPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.transform.SetParent(container.transform);
            panel.localScale = Vector3.one;

            var buttonObj = new GameObject("Button", typeof(RectTransform), typeof(Button));
            buttonObj.transform.SetParent(panel.transform);
            var button = buttonObj.GetComponent<Button>();

            typeof(TutorialPopupScreen).GetField("popupContainer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, container);
            typeof(TutorialPopupScreen).GetField("dialogPanel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, panel);
            typeof(TutorialPopupScreen).GetField("confirmButton", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, button);

            var method = typeof(TutorialPopupScreen).GetMethod("PopOutRoutine", BindingFlags.NonPublic | BindingFlags.Instance);
            var enumerator = (System.Collections.IEnumerator)method.Invoke(popup, null);

            enumerator.MoveNext();
            bool isClosing = (bool)typeof(TutorialPopupScreen).GetField("isClosing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(popup);
            Assert.IsTrue(isClosing, "isClosing should be set to true during pop-out.");
            Assert.IsFalse(button.interactable, "confirmButton should be non-interactable during pop-out.");

            Object.DestroyImmediate(root);
        }

        [Test]
        public void TutorialPopupScreen_Prefab_ConfirmButtonHasMenuButtonJuice()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/TutorialPopupScreen.prefab");
            Assert.IsNotNull(prefab, "TutorialPopupScreen.prefab should exist.");

            var popup = prefab.GetComponent<TutorialPopupScreen>();
            Assert.IsNotNull(popup, "TutorialPopupScreen component should exist on prefab.");
            Assert.IsNotNull(popup.ConfirmButton, "ConfirmButton should be referenced.");

            var juice = popup.ConfirmButton.GetComponent<MenuButtonJuice>();
            Assert.IsNotNull(juice, "ConfirmButton must have MenuButtonJuice for hover tilt and scale.");
        }

        [Test]
        public void TutorialPopupScreen_FocusDefaultSelectable_SelectsConfirmButton()
        {
            var esGo = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            var es = esGo.GetComponent<UnityEngine.EventSystems.EventSystem>();
            typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(es, null);

            var root = new GameObject("TestRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();
            var btnGo = new GameObject("ConfirmButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(root.transform);
            var btn = btnGo.GetComponent<Button>();

            typeof(TutorialPopupScreen).GetField("confirmButton", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, btn);

            es.SetSelectedGameObject(null);
            Assert.IsNull(es.currentSelectedGameObject);

            popup.FocusDefaultSelectable();
            Assert.AreEqual(btnGo, es.currentSelectedGameObject, "FocusDefaultSelectable should select ConfirmButton.");

            typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(es, null);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(esGo);
        }

        [Test]
        public void TutorialBasicControls_HasNineAnimationFramesConfigured()
        {
            var tutorial = AssetDatabase.LoadAssetAtPath<TutorialData>("Assets/_Project/Data/Tutorials/Tutorial_BasicControls.asset");
            Assert.IsNotNull(tutorial, "Tutorial_BasicControls.asset should exist.");
            Assert.IsNotNull(tutorial.AnimationFrames, "AnimationFrames should not be null.");
            Assert.AreEqual(9, tutorial.AnimationFrames.Length, "Tutorial 1 should have 9 animation frames.");
            for (int i = 0; i < tutorial.AnimationFrames.Length; i++)
            {
                Assert.IsNotNull(tutorial.AnimationFrames[i], $"Frame {i + 1} must not be null.");
            }
            Assert.Greater(tutorial.FramesPerSecond, 0f, "FramesPerSecond must be greater than 0.");
        }

        [Test]
        public void TutorialCargoBox_HasFourteenAnimationFramesConfiguredAndConfiguredOnLevelFour()
        {
            var tutorial = AssetDatabase.LoadAssetAtPath<TutorialData>("Assets/_Project/Data/Tutorials/Tutorial_CargoBox.asset");
            Assert.IsNotNull(tutorial, "Tutorial_CargoBox.asset should exist.");
            Assert.IsNotNull(tutorial.AnimationFrames, "AnimationFrames should not be null.");
            Assert.AreEqual(14, tutorial.AnimationFrames.Length, "Tutorial 2 (CargoBox) should have 14 animation frames.");
            for (int i = 0; i < tutorial.AnimationFrames.Length; i++)
            {
                Assert.IsNotNull(tutorial.AnimationFrames[i], $"CargoBox Frame {i + 1} must not be null.");
            }
            Assert.Greater(tutorial.FramesPerSecond, 0f, "FramesPerSecond must be greater than 0.");

            var level3 = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Project/Data/Levels/LevelData_03.asset");
            Assert.IsNotNull(level3, "LevelData_03.asset should exist.");
            Assert.IsFalse(level3.Tutorials != null && level3.Tutorials.Contains(tutorial), "Level 3 must not contain Tutorial_CargoBox.");

            var level4 = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Project/Data/Levels/LevelData_04.asset");
            Assert.IsNotNull(level4, "LevelData_04.asset should exist.");
            Assert.IsNotNull(level4.Tutorials, "Level 4 tutorials list should not be null.");
            Assert.IsTrue(level4.Tutorials.Contains(tutorial), "Level 4 must contain Tutorial_CargoBox.");
        }

        [Test]
        public void TutorialPopupScreen_StartAnimation_WithFrames_EnablesDisplayAndSetsInitialSprite()
        {
            var root = new GameObject("TestRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();

            var imgGo = new GameObject("AnimationDisplay", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(root.transform);
            imgGo.SetActive(false);
            var img = imgGo.GetComponent<Image>();

            var tutorial = ScriptableObject.CreateInstance<TutorialData>();
            var dummySprite = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
            typeof(TutorialData).GetField("animationFrames", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(tutorial, new Sprite[] { dummySprite });

            typeof(TutorialPopupScreen).GetField("animationDisplay", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, img);
            typeof(TutorialPopupScreen).GetField("currentTutorial", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, tutorial);

            var startAnimMethod = typeof(TutorialPopupScreen).GetMethod("StartAnimation", BindingFlags.NonPublic | BindingFlags.Instance);
            startAnimMethod.Invoke(popup, null);

            Assert.IsTrue(imgGo.activeSelf, "AnimationDisplay GameObject should be active when frames exist.");
            Assert.AreEqual(dummySprite, img.sprite, "Initial frame sprite should be set immediately.");

            var stopAnimMethod = typeof(TutorialPopupScreen).GetMethod("StopAnimation", BindingFlags.NonPublic | BindingFlags.Instance);
            stopAnimMethod.Invoke(popup, null);

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(tutorial);
            Object.DestroyImmediate(dummySprite.texture);
            Object.DestroyImmediate(dummySprite);
        }

        [Test]
        public void TutorialPopupScreen_StartAnimation_WithoutFrames_DisablesDisplay()
        {
            var root = new GameObject("TestRoot");
            var popup = root.AddComponent<TutorialPopupScreen>();

            var imgGo = new GameObject("AnimationDisplay", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(root.transform);
            imgGo.SetActive(true);
            var img = imgGo.GetComponent<Image>();
            var dummySprite = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
            img.sprite = dummySprite;

            var tutorial = ScriptableObject.CreateInstance<TutorialData>();
            // no frames

            typeof(TutorialPopupScreen).GetField("animationDisplay", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, img);
            typeof(TutorialPopupScreen).GetField("currentTutorial", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(popup, tutorial);

            var startAnimMethod = typeof(TutorialPopupScreen).GetMethod("StartAnimation", BindingFlags.NonPublic | BindingFlags.Instance);
            startAnimMethod.Invoke(popup, null);

            Assert.IsFalse(imgGo.activeSelf, "AnimationDisplay GameObject should be disabled when frames are empty.");
            Assert.IsNull(img.sprite, "Sprite should be reset to null when frames are empty.");

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(tutorial);
            Object.DestroyImmediate(dummySprite.texture);
            Object.DestroyImmediate(dummySprite);
        }
    }
}
