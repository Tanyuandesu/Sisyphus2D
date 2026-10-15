using UnityEngine;

namespace Sisyphus2D
{
    // Accepts a typed secret phrase, one printable character at a time.
    // Called only by the system pause menu. Y starts matching the phrase,
    // but never pauses the game; mistakes and timeouts reset this text buffer.
    public sealed class SisyCheatPhraseMatcher
    {
        public const string Phrase = "you are the stone of sisyphus";
        public const float TimeoutSeconds = 5f;

        public int CharactersEntered { get; private set; }
        public bool IsTyping { get { return CharactersEntered > 0; } }

        private float lastCharacterAt;

        public void Reset()
        {
            CharactersEntered = 0;
            lastCharacterAt = 0f;
        }

        public void Tick(float now)
        {
            if (IsTyping && now - lastCharacterAt > TimeoutSeconds)
                Reset();
        }

        // A successful match is a single credit. The trailing comma in a
        // sentence describing the code is not part of the phrase.
        public bool Feed(char character, float now)
        {
            Tick(now);

            if (character == '\b' || character == (char)27)
            {
                Reset();
                return false;
            }

            char key = char.ToLowerInvariant(character);
            if (key == Phrase[CharactersEntered])
            {
                CharactersEntered++;
                lastCharacterAt = now;
                if (CharactersEntered == Phrase.Length)
                {
                    Reset();
                    return true;
                }
                return false;
            }

            // A fresh Y may begin another attempt immediately.
            CharactersEntered = key == Phrase[0] ? 1 : 0;
            lastCharacterAt = CharactersEntered != 0 ? now : 0f;
            return false;
        }
    }
}
