using NUnit.Framework;
using UnityEngine;

namespace Sisyphus2D.Tests
{
    public sealed class SisyArtBackgroundPlateTests
    {
        [Test]
        public void HeightProgress_ClampsAndSmoothlyInterpolates()
        {
            Assert.AreEqual(0f,
                SisyArtBackgroundPlate.HeightProgress(0f, 15f, 100f),
                0.0001f);

            Assert.AreEqual(1f,
                SisyArtBackgroundPlate.HeightProgress(120f, 15f, 100f),
                0.0001f);

            float middle =
                SisyArtBackgroundPlate.HeightProgress(57.5f, 15f, 100f);

            Assert.AreEqual(0.5f, middle, 0.0001f);
        }

        [Test]
        public void ZoomScale_RevealsFullCompositionBy100m()
        {
            Assert.AreEqual(1.35f,
                SisyArtBackgroundPlate.ZoomScale(
                    0f, 0f, 100f, 1.35f, 1f),
                0.0001f);

            Assert.AreEqual(1.175f,
                SisyArtBackgroundPlate.ZoomScale(
                    50f, 0f, 100f, 1.35f, 1f),
                0.0001f);

            Assert.AreEqual(1f,
                SisyArtBackgroundPlate.ZoomScale(
                    100f, 0f, 100f, 1.35f, 1f),
                0.0001f);
        }

        [Test]
        public void PlatePosition_LeavesOnlyTinyResidualParallax()
        {
            Vector2 result = SisyArtBackgroundPlate.PlatePosition(
                new Vector2(10f, 100f),
                0.02f,
                0.008f);

            Assert.AreEqual(9.8f, result.x, 0.0001f);
            Assert.AreEqual(99.2f, result.y, 0.0001f);

            Assert.AreEqual(-0.2f, result.x - 10f, 0.0001f);
            Assert.AreEqual(-0.8f, result.y - 100f, 0.0001f);
        }
    }
}
