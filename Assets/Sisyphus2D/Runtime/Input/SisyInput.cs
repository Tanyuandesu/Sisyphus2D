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
            Keyboard kb = Keyboard.current;
            if (SisySettingsMenu.IsOpen)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    SisySettingsMenu.Close();
                SuppressGameplayControls();
                return;
            }
            if (CheatInputEnabled)
            {
                // Only pause/resume and text input exist on the system menu.
                // No gameplay shortcuts (R, C, movement, debug) can leak in.
                bool resume = kb != null && ShouldTogglePause(
                    true, kb.escapeKey.wasPressedThisFrame,
                    kb.spaceKey.wasPressedThisFrame, CheatTyping,
                    spaceTypedAsPhraseFrame == Time.frameCount);
                SuppressGameplayControls();
                if (resume) PauseQueued = true;
                return;
            }
            if (kb == null) { Horizontal = 0f; FastFallHeld = false; SlowDescentHeld = false; UpHeld = false; TestPiecePassthroughHeld = false; return; }
            Horizontal = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                       - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            FastFallHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            UpHeld = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            SlowDescentHeld = kb.spaceKey.isPressed || UpHeld;
            TestPiecePassthroughHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            JumpQueued |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            BreakQueued |= kb.cKey.wasPressedThisFrame;
            PauseQueued |= ShouldTogglePause(
                false, kb.escapeKey.wasPressedThisFrame, false, false);
            ResetQueued |= kb.rKey.wasPressedThisFrame;
            RainQueued |= kb.bKey.wasPressedThisFrame;
            BurstQueued |= kb.nKey.wasPressedThisFrame;
            if (kb.digit1Key.wasPressedThisFrame) DifficultyQueued = 1;
            if (kb.digit2Key.wasPressedThisFrame) DifficultyQueued = 2;
            if (kb.f1Key.wasPressedThisFrame) AbilityPresetQueued = 1;
            if (kb.f2Key.wasPressedThisFrame) AbilityPresetQueued = 2;
            if (kb.f3Key.wasPressedThisFrame) AbilityPresetQueued = 3;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (SisySettingsMenu.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                    SisySettingsMenu.Close();
                SuppressGameplayControls();
                return;
            }
            if (CheatInputEnabled)
            {
                if (!CheatModalOpen)
                {
                    string typed = Input.inputString;
                    for (int i = 0; i < typed.Length; i++)
                        ReceiveCheatCharacter(typed[i]);
                }
                bool resume = ShouldTogglePause(
                    true, Input.GetKeyDown(KeyCode.Escape),
                    Input.GetKeyDown(KeyCode.Space), CheatTyping,
                    spaceTypedAsPhraseFrame == Time.frameCount);
                SuppressGameplayControls();
                if (resume) PauseQueued = true;
                return;
            }
            Horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                       - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            FastFallHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            UpHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            SlowDescentHeld = Input.GetKey(KeyCode.Space) || UpHeld;
            TestPiecePassthroughHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            JumpQueued |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            BreakQueued |= Input.GetKeyDown(KeyCode.C);
            PauseQueued |= ShouldTogglePause(
                false, Input.GetKeyDown(KeyCode.Escape), false, false);
            ResetQueued |= Input.GetKeyDown(KeyCode.R);
            RainQueued |= Input.GetKeyDown(KeyCode.B);
            BurstQueued |= Input.GetKeyDown(KeyCode.N);
            if (Input.GetKeyDown(KeyCode.Alpha1)) DifficultyQueued = 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) DifficultyQueued = 2;
            if (Input.GetKeyDown(KeyCode.F1)) AbilityPresetQueued = 1;
            if (Input.GetKeyDown(KeyCode.F2)) AbilityPresetQueued = 2;
            if (Input.GetKeyDown(KeyCode.F3)) AbilityPresetQueued = 3;
#else
            Horizontal = 0f;
            FastFallHeld = false;
            SlowDescentHeld = false;
            UpHeld = false;
            TestPiecePassthroughHeld = false;
#endif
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
