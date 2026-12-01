using NUnit.Framework;
using UnityEngine;

namespace Sisyphus2D.Tests
{
    public sealed class ChallengeRulesTests
    {
        private SisyGameConfig config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<SisyGameConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
        }

        [TestCase(0f, 0.30f)]
        [TestCase(49.99f, 0.30f)]
        [TestCase(50f, 0.43f)]
        [TestCase(99.99f, 0.43f)]
        [TestCase(100f, 0.56f)]
        [TestCase(150f, 0.69f)]
        [TestCase(200f, 0.82f)]
        [TestCase(250f, 0.95f)]
        [TestCase(299.9f, 0.95f)]
        [TestCase(300f, 0.95f)]
        [TestCase(400f, 0.95f)]
        public void EffectChanceStepsAcrossSixFiftyMeterBands(
            float height, float expected)
        {
            Assert.AreEqual(
                expected,
                SisyChallengeRules.EffectChance(config, height),
                0.0001f);
        }

        [Test]
        public void HardChallengeProvidesFiveRestStopsBefore300mFinish()
        {
            Assert.AreEqual(300f, config.challengeGoalMeters);
            Assert.AreEqual(50f, config.challengeRestEveryMeters);
            Assert.AreEqual(5, SisyChallengeRules.RestStationCount(config));
            Assert.AreEqual(0.30f, config.challengeStartingEffectChance);
            Assert.AreEqual(0.95f, config.challengeFinalEffectChance);
        }

        [Test]
        public void ChallengeRulesDoNotModifyOriginalTestModeCurve()
        {
            float functional;
            float special;
            SisySpawnRules.GetNonNormalChances(
                config, 0f, config.firstRestMeters,
                out functional, out special);
            Assert.AreEqual(0f, functional);
            Assert.AreEqual(0f, special);

            Assert.AreEqual(0.30f,
                SisyChallengeRules.EffectChance(config, 0f), 0.0001f);
        }
    }
}
