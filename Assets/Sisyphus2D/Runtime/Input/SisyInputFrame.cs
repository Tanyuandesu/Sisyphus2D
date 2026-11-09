namespace Sisyphus2D
{
    // A value captured for one rendered frame. "Held" lasts while a key is
    // down; "Pressed" is an edge that SisyInput queues until consumed.
    public struct SisyInputFrame
    {
        public float Horizontal;
        public bool FastFallHeld;
        public bool UpHeld;
        public bool SpaceHeld;
        public bool TestPiecePassthroughHeld;
        public bool JumpPressed;
        public bool BreakPressed;
        public bool EscapePressed;
        public bool SpacePressed;
        public bool ResetPressed;
        public bool RainPressed;
        public bool BurstPressed;
        public int DifficultyPressed;
        public int AbilityPresetPressed;
    }
}
