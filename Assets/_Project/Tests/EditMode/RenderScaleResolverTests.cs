using NUnit.Framework;
using ProjectRocket.Core;
using ProjectRocket.Data;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian logika murni pemetaan batas rasio render scale (PRD 9.5, A-36).
    /// </summary>
    public class RenderScaleResolverTests
    {
        [Test]
        public void ResolvePixelRatioLimit_LowQuality_ReturnsOne()
        {
            float limit = RenderScaleResolver.ResolvePixelRatioLimit(GraphicsQuality.Low);
            Assert.AreEqual(1.0f, limit);
        }

        [Test]
        public void ResolvePixelRatioLimit_MediumQuality_ReturnsOneAndHalf()
        {
            float limit = RenderScaleResolver.ResolvePixelRatioLimit(GraphicsQuality.Medium);
            Assert.AreEqual(1.5f, limit);
        }

        [Test]
        public void ResolvePixelRatioLimit_HighQuality_ReturnsTwo()
        {
            float limit = RenderScaleResolver.ResolvePixelRatioLimit(GraphicsQuality.High);
            Assert.AreEqual(2.0f, limit);
        }
    }
}
