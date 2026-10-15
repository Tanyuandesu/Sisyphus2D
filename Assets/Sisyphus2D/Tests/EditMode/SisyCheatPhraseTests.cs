using NUnit.Framework;

namespace Sisyphus2D.Tests
{
    public sealed class SisyCheatPhraseTests
    {
        [Test]
        public void FullPhraseAwardsExactlyOneCreditAndCanBeRepeated()
        {
            var matcher = new SisyCheatPhraseMatcher();
            float now = 0f;
            for (int repetition = 0; repetition < 3; repetition++)
            {
                int completed = 0;
                foreach (char letter in SisyCheatPhraseMatcher.Phrase)
                {
                    if (matcher.Feed(letter, now))
                        completed++;
                    now += 0.02f;
                }

                Assert.AreEqual(1, completed);
                Assert.IsFalse(matcher.IsTyping);
                Assert.AreEqual(0, matcher.CharactersEntered);
            }
        }

        [Test]
        public void IgnoresCapitalizationButRequiresSpacesAndCorrectSequence()
        {
            var matcher = new SisyCheatPhraseMatcher();
            float now = 0f;
            int completed = 0;
            foreach (char letter in SisyCheatPhraseMatcher.Phrase.ToUpperInvariant())
            {
                if (matcher.Feed(letter, now))
                    completed++;
                now += 0.03f;
            }
            Assert.AreEqual(1, completed);

            foreach (char letter in "youarethestoneofsisyphus")
                Assert.IsFalse(matcher.Feed(letter, now += 0.03f));
            Assert.IsFalse(matcher.IsTyping);
        }

        [Test]
        public void WrongCharacterEscapeAndTimeoutCancelEntry()
        {
            var matcher = new SisyCheatPhraseMatcher();
            Assert.IsFalse(matcher.Feed('y', 0f));
            Assert.IsTrue(matcher.IsTyping);
            Assert.IsFalse(matcher.Feed('x', 0.1f));
            Assert.IsFalse(matcher.IsTyping);

            matcher.Feed('y', 1f);
            matcher.Feed((char)27, 1.1f);
            Assert.IsFalse(matcher.IsTyping);

            matcher.Feed('y', 2f);
            matcher.Tick(2f + SisyCheatPhraseMatcher.TimeoutSeconds + 0.1f);
            Assert.IsFalse(matcher.IsTyping);

            matcher.Feed('y', 9f);
            matcher.Feed('\b', 9.1f);
            Assert.IsFalse(matcher.IsTyping);
        }
    }
}
