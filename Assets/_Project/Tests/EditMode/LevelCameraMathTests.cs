using NUnit.Framework;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian unit untuk memverifikasi logika matematika kamera level (LevelCameraMath).
    /// </summary>
    [TestFixture]
    public class LevelCameraMathTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void CalculateFitOrthoSize_Standard16x9_ReturnsHalfHeight()
        {
            // Frame 32 x 18 unit, Aspect 16:9 (1.7777f)
            float frameWidth = 32f;
            float frameHeight = 18f;
            float screenAspect = 16f / 9f;

            float orthoSize = LevelCameraMath.CalculateFitOrthoSize(frameWidth, frameHeight, screenAspect);

            Assert.AreEqual(9f, orthoSize, Tolerance);
        }

        [Test]
        public void CalculateFitOrthoSize_Narrow4x3_ReturnsRequiredByWidth()
        {
            // Pada rasio 4:3 (1.3333f), tinggi kamera harus bertambah agar lebar 32 unit tetap terlihat penuh
            float frameWidth = 32f;
            float frameHeight = 18f;
            float screenAspect = 4f / 3f;

            float orthoSize = LevelCameraMath.CalculateFitOrthoSize(frameWidth, frameHeight, screenAspect);

            Assert.AreEqual(12f, orthoSize, Tolerance);
        }

        [Test]
        public void CalculateFitOrthoSize_UltraWide20x9_ReturnsRequiredByHeight()
        {
            // Pada 20:9 (2.2222f), lebar lebih dari cukup, batas pembatas adalah tinggi frame
            float frameWidth = 32f;
            float frameHeight = 18f;
            float screenAspect = 20f / 9f;

            float orthoSize = LevelCameraMath.CalculateFitOrthoSize(frameWidth, frameHeight, screenAspect);

            Assert.AreEqual(9f, orthoSize, Tolerance);
        }

        [Test]
        public void ClampCameraPosition_ViewportWiderThanFrame_ClampsXToZero()
        {
            float orthoSize = 9f;
            float screenAspect = 20f / 9f;
            float frameWidth = 32f;
            float frameHeight = 18f;
            Vector2 target = new Vector2(10f, 5f);

            Vector3 clamped = LevelCameraMath.ClampCameraPosition(target, orthoSize, screenAspect, frameWidth, frameHeight, -10f);

            Assert.AreEqual(0f, clamped.x, Tolerance);
            Assert.AreEqual(0f, clamped.y, Tolerance);
            Assert.AreEqual(-10f, clamped.z, Tolerance);
        }

        [Test]
        public void ClampCameraPosition_ZoomedIn_ClampsWithinLevelBoundaries()
        {
            float orthoSize = 6.8f;
            float screenAspect = 16f / 9f;
            float frameWidth = 32f;
            float frameHeight = 18f;

            Vector2 extremeTarget = new Vector2(100f, 100f);
            Vector3 clamped = LevelCameraMath.ClampCameraPosition(extremeTarget, orthoSize, screenAspect, frameWidth, frameHeight, -10f);

            float expectedMaxX = 16f - (6.8f * (16f / 9f));
            float expectedMaxY = 9f - 6.8f;

            Assert.AreEqual(expectedMaxX, clamped.x, Tolerance);
            Assert.AreEqual(expectedMaxY, clamped.y, Tolerance);
            Assert.AreEqual(-10f, clamped.z, Tolerance);
        }

        [Test]
        public void ApplyDeadZone_InsideDeadZone_AnchorDoesNotMove()
        {
            Vector2 anchor = new Vector2(5f, 5f);
            Vector2 deadZone = new Vector2(2f, 2f);

            Vector2 playerInside = new Vector2(5.5f, 4.7f);
            Vector2 newAnchor = LevelCameraMath.ApplyDeadZone(anchor, playerInside, deadZone);

            Assert.AreEqual(5f, newAnchor.x, Tolerance);
            Assert.AreEqual(5f, newAnchor.y, Tolerance);
        }

        [Test]
        public void ApplyDeadZone_ExceedsDeadZone_AnchorFollowsByDelta()
        {
            Vector2 anchor = new Vector2(0f, 0f);
            Vector2 deadZone = new Vector2(2f, 2f);

            Vector2 playerOutside = new Vector2(3f, 0f);
            Vector2 newAnchor = LevelCameraMath.ApplyDeadZone(anchor, playerOutside, deadZone);

            Assert.AreEqual(2f, newAnchor.x, Tolerance);
            Assert.AreEqual(0f, newAnchor.y, Tolerance);
        }

        [Test]
        public void IsMobileFramingEligible_DesktopKeyboard_ReturnsFalse()
        {
            // Di desktop PC dengan keyboard, kamera hybrid mobile tidak boleh aktif
            bool eligible = LevelCameraMath.IsMobileFramingEligible(isMobilePlatform: false, isTouchScheme: false);
            Assert.IsFalse(eligible);
        }

        [Test]
        public void IsMobileFramingEligible_MobilePlatform_ReturnsTrue()
        {
            bool eligible = LevelCameraMath.IsMobileFramingEligible(isMobilePlatform: true, isTouchScheme: false);
            Assert.IsTrue(eligible);
        }

        [Test]
        public void IsMobileFramingEligible_TouchControlScheme_ReturnsTrue()
        {
            bool eligible = LevelCameraMath.IsMobileFramingEligible(isMobilePlatform: false, isTouchScheme: true);
            Assert.IsTrue(eligible);
        }

        [Test]
        public void IsMobileFramingEligible_FeatureDisabled_ReturnsFalse()
        {
            bool eligible = LevelCameraMath.IsMobileFramingEligible(isMobilePlatform: true, isTouchScheme: true, enableMobileFraming: false);
            Assert.IsFalse(eligible);
        }

        [Test]
        public void ResolveTargetOrthoSize_PC_AlwaysReturnsFitOrthoSize()
        {
            // PC: Baik saat isZoomedIn true maupun false, tetap mengembalikan fitOrthoSize normal (9.0f)
            float orthoSizeZoomed = LevelCameraMath.ResolveTargetOrthoSize(isMobile: false, isZoomedIn: true, mobileZoomSize: 6.8f, fitOrthoSize: 9f);
            float orthoSizeNormal = LevelCameraMath.ResolveTargetOrthoSize(isMobile: false, isZoomedIn: false, mobileZoomSize: 6.8f, fitOrthoSize: 9f);

            Assert.AreEqual(9f, orthoSizeZoomed, Tolerance);
            Assert.AreEqual(9f, orthoSizeNormal, Tolerance);
        }

        [Test]
        public void ResolveTargetOrthoSize_Mobile_ReturnsZoomWhenZoomedIn()
        {
            float orthoSizeZoomed = LevelCameraMath.ResolveTargetOrthoSize(isMobile: true, isZoomedIn: true, mobileZoomSize: 6.8f, fitOrthoSize: 9f);
            float orthoSizeOverview = LevelCameraMath.ResolveTargetOrthoSize(isMobile: true, isZoomedIn: false, mobileZoomSize: 6.8f, fitOrthoSize: 9f);

            Assert.AreEqual(6.8f, orthoSizeZoomed, Tolerance);
            Assert.AreEqual(9f, orthoSizeOverview, Tolerance);
        }

        [Test]
        public void ResolveCameraPosition_PC_AlwaysReturnsBasePosition()
        {
            Vector3 basePos = new Vector3(0f, 0f, -10f);
            Vector2 rocketPos = new Vector2(10f, 5f);

            // PC: Meskipun target bergerak jauh, posisi kamera selalu tetap di pusat (0, 0, -10)
            Vector3 pos = LevelCameraMath.ResolveCameraPosition(
                isMobile: false,
                isFollowing: true,
                rocketPos,
                orthoSize: 6.8f,
                screenAspect: 16f / 9f,
                frameWidth: 32f,
                frameHeight: 18f,
                basePos
            );

            Assert.AreEqual(0f, pos.x, Tolerance);
            Assert.AreEqual(0f, pos.y, Tolerance);
            Assert.AreEqual(-10f, pos.z, Tolerance);
        }
    }
}
