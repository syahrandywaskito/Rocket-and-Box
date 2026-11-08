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
            // requiredByWidth = (32 * 0.5) / (4/3) = 16 / 1.3333 = 12.0f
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
            // Jika lebar pandangan kamera (ortho 9 * aspect 20/9 = 20 * 2 = 40 unit) lebih lebar dari frame 32 unit,
            // posisi X harus dikunci di 0 agar seimbang di tengah
            float orthoSize = 9f;
            float screenAspect = 20f / 9f;
            float frameWidth = 32f;
            float frameHeight = 18f;
            Vector2 target = new Vector2(10f, 5f);

            Vector3 clamped = LevelCameraMath.ClampCameraPosition(target, orthoSize, screenAspect, frameWidth, frameHeight, -10f);

            Assert.AreEqual(0f, clamped.x, Tolerance);
            Assert.AreEqual(0f, clamped.y, Tolerance); // Tinggi juga 18 = 18, jadi Y juga terkunci di 0
            Assert.AreEqual(-10f, clamped.z, Tolerance);
        }

        [Test]
        public void ClampCameraPosition_ZoomedIn_ClampsWithinLevelBoundaries()
        {
            // Zoomed-in: orthoSize = 6.8f, Aspect 16:9 (1.777f)
            // halfCamHeight = 6.8f, halfFrameHeight = 9.0f -> minY = -2.2f, maxY = +2.2f
            // halfCamWidth = 6.8 * (16/9) = ~12.088f, halfFrameWidth = 16.0f -> minX = -3.911f, maxX = +3.911f
            float orthoSize = 6.8f;
            float screenAspect = 16f / 9f;
            float frameWidth = 32f;
            float frameHeight = 18f;

            // Target di luar batas kanan atas ekstrem (100, 100)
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
            Vector2 deadZone = new Vector2(2f, 2f); // Toleransi radius +/- 1.0f

            Vector2 playerInside = new Vector2(5.5f, 4.7f);
            Vector2 newAnchor = LevelCameraMath.ApplyDeadZone(anchor, playerInside, deadZone);

            Assert.AreEqual(5f, newAnchor.x, Tolerance);
            Assert.AreEqual(5f, newAnchor.y, Tolerance);
        }

        [Test]
        public void ApplyDeadZone_ExceedsDeadZone_AnchorFollowsByDelta()
        {
            Vector2 anchor = new Vector2(0f, 0f);
            Vector2 deadZone = new Vector2(2f, 2f); // Toleransi +/- 1.0f

            // Bergerak ke X = 3.0f (melebihi batas +1.0f sebesar 2.0f)
            Vector2 playerOutside = new Vector2(3f, 0f);
            Vector2 newAnchor = LevelCameraMath.ApplyDeadZone(anchor, playerOutside, deadZone);

            Assert.AreEqual(2f, newAnchor.x, Tolerance); // 3f - 1f = 2f
            Assert.AreEqual(0f, newAnchor.y, Tolerance);
        }
    }
}
