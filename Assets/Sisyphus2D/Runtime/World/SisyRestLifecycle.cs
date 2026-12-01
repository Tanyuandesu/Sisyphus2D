namespace Sisyphus2D
{
    public enum SisyRestPhase { Unvisited, Resting, Departed, Retiring, Retired }

    // Pure lifecycle; scene geometry, NPCs and presentation are owned by adapters.
    public sealed class SisyRestLifecycle
    {
        public SisyRestPhase Phase { get; private set; }
        public float SecondsRemaining { get; private set; }
        public bool HasVisited { get { return Phase != SisyRestPhase.Unvisited; } }
        public bool IsResting { get { return Phase == SisyRestPhase.Resting || Phase == SisyRestPhase.Departed; } }

        public bool Land()
        {
            if (HasVisited) return false;
            Phase = SisyRestPhase.Resting;
            return true;
        }

        public bool Depart()
        {
            if (Phase != SisyRestPhase.Resting) return false;
            Phase = SisyRestPhase.Departed;
            return true;
        }

        public bool BeginRetirement(float seconds)
        {
            if (!IsResting) return false;
            Phase = SisyRestPhase.Retiring;
            SecondsRemaining = System.Math.Max(0f, seconds);
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (Phase != SisyRestPhase.Retiring) return false;
            SecondsRemaining = System.Math.Max(0f, SecondsRemaining - System.Math.Max(0f, deltaTime));
            if (SecondsRemaining > 0f) return false;
            Phase = SisyRestPhase.Retired;
            return true;
        }
    }
}
