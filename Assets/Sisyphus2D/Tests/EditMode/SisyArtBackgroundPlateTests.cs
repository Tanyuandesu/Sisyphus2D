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
        public void ZoomScale_RevealsAcrossFull300mAscent()
        {
            Assert.AreEqual(1.35f,
                SisyArtBackgroundPlate.ZoomScale(
                    0f, 0f, 300f, 1.35f, 1f),
                0.0001f);

            Assert.AreEqual(1.175f,
                SisyArtBackgroundPlate.ZoomScale(
                    150f, 0f, 300f, 1.35f, 1f),
                0.0001f);

            Assert.AreEqual(1f,
                SisyArtBackgroundPlate.ZoomScale(
                    300f, 0f, 300f, 1.35f, 1f),
                0.0001f);
        }

        [Test]
        public void LongPlateFraming_UsesNonLinearStageAllocation()
        {
            Assert.AreEqual(0f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    0f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(0.25f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    100f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(0.57f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    200f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(1f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    300f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(0.125f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    50f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(0.41f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    150f, 0f, 0.25f, 0.57f, 1f),
                0.0001f);

            Assert.AreEqual(0.785f,
                SisyArtBackgroundPlate.LongPlateFraming(
                    250f, 0f, 0.25f, 0.57f, 1f),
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
