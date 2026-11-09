using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sisyphus2D
{
    // All gameplay code depends on this adapter, not a particular Unity input backend.
    // Supports legacy Input, new Input System, or Both in Unity 6.
    public sealed class SisyInput : MonoBehaviour
    {
        public float Horizontal { get; private set; }
        public bool FastFallHeld { get; private set; }
        public bool SlowDescentHeld { get; private set; }
        public bool UpHeld { get; private set; }
        public bool TestPiecePassthroughHeld { get; private set; }
        public bool JumpQueued { get; private set; }
        public bool BreakQueued { get; private set; }
        public bool PauseQueued { get; private set; }
        public bool ResetQueued { get; private set; }
        public bool RainQueued { get; private set; }
        public bool BurstQueued { get; private set; }
        public int DifficultyQueued { get; private set; }
        public int AbilityPresetQueued { get; private set; }

        private readonly SisyCheatPhraseMatcher cheatMatcher =
            new SisyCheatPhraseMatcher();
        private int cheatCompletionsQueued;
        private int spaceTypedAsPhraseFrame = -1;

        // The system enables phrase capture only while the Pause menu is open.
        // Normal gameplay keys must not activate or suppress anything via Y.
        public bool CheatInputEnabled { get; set; }
        public bool CheatModalOpen { get; set; }
        public bool CheatTyping { get { return cheatMatcher.IsTyping; } }
        public int CheatTypedLength { get { return cheatMatcher.CharactersEntered; } }

#if ENABLE_INPUT_SYSTEM
        private Keyboard subscribedKeyboard;

        void OnEnable() { SyncTextInputKeyboard(); }

        void OnDisable()
        {
            if (subscribedKeyboard != null)
                subscribedKeyboard.onTextInput -= ReceiveCheatCharacter;
            subscribedKeyboard = null;
            ResetCheatEntry();
        }

        private void SyncTextInputKeyboard()
        {
            Keyboard current = Keyboard.current;
            if (subscribedKeyboard == current) return;

            if (subscribedKeyboard != null)
                subscribedKeyboard.onTextInput -= ReceiveCheatCharacter;
            subscribedKeyboard = current;
            if (subscribedKeyboard != null)
                subscribedKeyboard.onTextInput += ReceiveCheatCharacter;
        }
#endif

        // Also useful for PlayMode tests that simulate individual typed keys.
        public void ReceiveCheatCharacter(char character)
        {
            if (!CheatInputEnabled || CheatModalOpen || SisySettingsMenu.IsOpen)
                return;
            // A space pressed while typing belongs to the secret, even if
            // it was the wrong next character and resets phrase matching.
            if (character == ' ' && cheatMatcher.IsTyping)
                spaceTypedAsPhraseFrame = Time.frameCount;
            if (cheatMatcher.Feed(character, Time.unscaledTime))
                cheatCompletionsQueued++;
        }

        public int TakeCheatCompletions()
        {
            int count = cheatCompletionsQueued;
            cheatCompletionsQueued = 0;
            return count;
        }

        public void ResetCheatEntry()
        {
            cheatMatcher.Reset();
            cheatCompletionsQueued = 0;
            spaceTypedAsPhraseFrame = -1;
        }

        // Esc pauses or resumes. Space resumes only in the system menu
        // when not typing the secret phrase; its internal spaces stay text.
        // This shared rule is used by both keyboard backends.
        public static bool ShouldTogglePause(
            bool paused, bool escapePressed, bool spacePressed,
            bool typingPhrase, bool spaceUsedByPhrase = false)
        {
            return escapePressed ||
                (paused && spacePressed && !typingPhrase &&
                    !spaceUsedByPhrase);
        }

        private void SuppressGameplayControls()
        {
            Horizontal = 0f;
            FastFallHeld = false;
            SlowDescentHeld = false;
            UpHeld = false;
            TestPiecePassthroughHeld = false;
            ClearActionEdges();
        }

        void Update()
        {
            cheatMatcher.Tick(Time.unscaledTime);
#if ENABLE_INPUT_SYSTEM
            SyncTextInputKeyboard();
#elif ENABLE_LEGACY_INPUT_MANAGER
            // New Input System delivers text through onTextInput instead.
            if (CheatInputEnabled && !CheatModalOpen && !SisySettingsMenu.IsOpen)
            {
                string typed = Input.inputString;
                for (int i = 0; i < typed.Length; i++)
                    ReceiveCheatCharacter(typed[i]);
            }
#endif
            ApplyFrame(ReadKeyboardFrame());
        }

        // One set of rules after polling: settings and pause take precedence
        // over gameplay. Tests can supply a frame without a physical keyboard.
        public void ApplyFrame(SisyInputFrame frame)
        {
            if (SisySettingsMenu.IsOpen)
            {
                if (frame.EscapePressed) SisySettingsMenu.Close();
                SuppressGameplayControls();
                return;
            }
            if (CheatInputEnabled)
            {
                bool resume = ShouldTogglePause(true, frame.EscapePressed,
                    frame.SpacePressed, CheatTyping,
                    spaceTypedAsPhraseFrame == Time.frameCount);
                SuppressGameplayControls();
                if (resume) PauseQueued = true;
                return;
            }

            Horizontal = frame.Horizontal;
            FastFallHeld = frame.FastFallHeld;
            UpHeld = frame.UpHeld;
            SlowDescentHeld = frame.SpaceHeld || frame.UpHeld;
            TestPiecePassthroughHeld = frame.TestPiecePassthroughHeld;
            // Keep edges until the gameplay consumer takes them, even if
            // another rendered frame arrives before the next physics step.
            JumpQueued |= frame.JumpPressed;
            BreakQueued |= frame.BreakPressed;
            PauseQueued |= ShouldTogglePause(false, frame.EscapePressed, false, false);
            ResetQueued |= frame.ResetPressed;
            RainQueued |= frame.RainPressed;
            BurstQueued |= frame.BurstPressed;
            if (frame.DifficultyPressed > 0) DifficultyQueued = frame.DifficultyPressed;
            if (frame.AbilityPresetPressed > 0) AbilityPresetQueued = frame.AbilityPresetPressed;
        }

        // Backends translate keys to data only. No menu/cheat policy is copied
        // here. When Both is enabled, keep the original new-system precedence.
        private static SisyInputFrame ReadKeyboardFrame()
        {
            var frame = new SisyInputFrame();
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return frame;
            frame.Horizontal = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                             - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            frame.FastFallHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            frame.UpHeld = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            frame.SpaceHeld = kb.spaceKey.isPressed;
            frame.TestPiecePassthroughHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            frame.JumpPressed = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            frame.BreakPressed = kb.cKey.wasPressedThisFrame;
            frame.EscapePressed = kb.escapeKey.wasPressedThisFrame;
            frame.SpacePressed = kb.spaceKey.wasPressedThisFrame;
            frame.ResetPressed = kb.rKey.wasPressedThisFrame;
            frame.RainPressed = kb.bKey.wasPressedThisFrame;
            frame.BurstPressed = kb.nKey.wasPressedThisFrame;
            if (kb.digit1Key.wasPressedThisFrame) frame.DifficultyPressed = 1;
            if (kb.digit2Key.wasPressedThisFrame) frame.DifficultyPressed = 2;
            if (kb.f1Key.wasPressedThisFrame) frame.AbilityPresetPressed = 1;
            if (kb.f2Key.wasPressedThisFrame) frame.AbilityPresetPressed = 2;
            if (kb.f3Key.wasPressedThisFrame) frame.AbilityPresetPressed = 3;
#elif ENABLE_LEGACY_INPUT_MANAGER
            frame.Horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            frame.FastFallHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            frame.UpHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            frame.SpaceHeld = Input.GetKey(KeyCode.Space);
            frame.TestPiecePassthroughHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            frame.JumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            frame.BreakPressed = Input.GetKeyDown(KeyCode.C);
            frame.EscapePressed = Input.GetKeyDown(KeyCode.Escape);
            frame.SpacePressed = Input.GetKeyDown(KeyCode.Space);
            frame.ResetPressed = Input.GetKeyDown(KeyCode.R);
            frame.RainPressed = Input.GetKeyDown(KeyCode.B);
            frame.BurstPressed = Input.GetKeyDown(KeyCode.N);
            if (Input.GetKeyDown(KeyCode.Alpha1)) frame.DifficultyPressed = 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) frame.DifficultyPressed = 2;
            if (Input.GetKeyDown(KeyCode.F1)) frame.AbilityPresetPressed = 1;
            if (Input.GetKeyDown(KeyCode.F2)) frame.AbilityPresetPressed = 2;
            if (Input.GetKeyDown(KeyCode.F3)) frame.AbilityPresetPressed = 3;
#endif
            return frame;
        }

        public bool TakeJump() { bool v = JumpQueued; JumpQueued = false; return v; }
        public bool TakeBreak() { bool v = BreakQueued; BreakQueued = false; return v; }
        public bool TakePause() { bool v = PauseQueued; PauseQueued = false; return v; }
        public bool TakeReset() { bool v = ResetQueued; ResetQueued = false; return v; }
        public bool TakeRain() { bool v = RainQueued; RainQueued = false; return v; }
        public bool TakeBurst() { bool v = BurstQueued; BurstQueued = false; return v; }
        public int TakeDifficulty() { int v = DifficultyQueued; DifficultyQueued = 0; return v; }
        public int TakeAbilityPreset() { int v = AbilityPresetQueued; AbilityPresetQueued = 0; return v; }
        public void ClearActionEdges()
        {
            JumpQueued = BreakQueued = PauseQueued = ResetQueued = RainQueued = BurstQueued = false;
            DifficultyQueued = 0;
            AbilityPresetQueued = 0;
        }
    }
}
