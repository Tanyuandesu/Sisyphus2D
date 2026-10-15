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
        public void EscPausesAndEscOrSpaceResumesUnlessSpaceIsPhraseText()
        {
            // Playing: only Escape opens the system pause.
            Assert.IsTrue(SisyInput.ShouldTogglePause(false, true, false, false));
            Assert.IsFalse(SisyInput.ShouldTogglePause(false, false, true, false));
            Assert.IsFalse(SisyInput.ShouldTogglePause(false, false, false, false));

            // Paused: Escape is always available, even with a partial code.
            Assert.IsTrue(SisyInput.ShouldTogglePause(true, true, false, true));
            Assert.IsTrue(SisyInput.ShouldTogglePause(true, true, false, false));

            // Paused: Space resumes when idle, but not during phrase entry.
            Assert.IsTrue(SisyInput.ShouldTogglePause(true, false, true, false));
            Assert.IsFalse(SisyInput.ShouldTogglePause(true, false, true, true));
            // The last typed character may have invalidated the phrase,
            // but that same physical Space press still must not resume it.
            Assert.IsFalse(SisyInput.ShouldTogglePause(
                true, false, true, false, true));
            Assert.IsFalse(SisyInput.ShouldTogglePause(true, false, false, false));
        }

        [Test]
        public void SpacesInsideSecretPhraseAreRealTypedCharacters()
        {
            var matcher = new SisyCheatPhraseMatcher();
            float now = 0f;
            int spaces = 0;
            foreach (char letter in SisyCheatPhraseMatcher.Phrase)
            {
                if (letter == ' ')
                {
                    Assert.IsTrue(matcher.IsTyping);
                    spaces++;
                }
                bool completed = matcher.Feed(letter, now);
                if (letter == ' ')
                    Assert.IsFalse(completed);
                now += 0.02f;
            }
            Assert.AreEqual(5, spaces);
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
