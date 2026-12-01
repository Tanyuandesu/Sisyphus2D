using UnityEngine;

namespace Sisyphus2D
{
    // Special piece that repeatedly phases out after being pinned.
    // The cycle is: solid -> warning -> intangible -> solid.
    public sealed class SisyPhaseAnchorFeature : SisyPieceFeature
    {
        [Min(0.1f)] public float solidSeconds = 3f;
        [Min(0.05f)] public float warningSeconds = 1f;
        [Min(0.1f)] public float intangibleSeconds = 1.5f;

        public enum PhaseState
        {
            Solid,
            Warning,
            Intangible
        }

        public PhaseState CurrentState { get; private set; } = PhaseState.Solid;
        public float StateRemaining { get; private set; }

        public override void OnRented(FallingPiece piece)
        {
            CurrentState = PhaseState.Solid;
            StateRemaining = 0f;
            if (piece != null)
                piece.SetPinnedCollisionEnabled(true);
            SetVisual(piece, new Color(0.56f, 0.34f, 1f, 1f));
        }

        public override void OnPinned(FallingPiece piece)
        {
            EnterSolid(piece);
        }

        public override void OnTick(FallingPiece piece, float dt)
        {
            if (piece == null || !piece.IsActive || !piece.IsPinned || dt <= 0f)
                return;

            float remainingDt = dt;
            int guard = 0;
            while (remainingDt > 0f && guard++ < 8)
            {
                if (StateRemaining <= 0f)
                    Advance(piece);

                float step = Mathf.Min(remainingDt, Mathf.Max(0.0001f, StateRemaining));
                StateRemaining -= step;
                remainingDt -= step;

                if (CurrentState == PhaseState.Warning)
                {
                    float warning = Mathf.Max(0.05f, warningSeconds);
                    float t = Mathf.Clamp01(StateRemaining / warning);
                    bool flash = Mathf.FloorToInt(StateRemaining * 14f) % 2 == 0;
                    SetVisual(piece, flash
                        ? new Color(0.88f, 0.78f, 1f, Mathf.Lerp(0.35f, 0.8f, t))
                        : new Color(0.56f, 0.34f, 1f, Mathf.Lerp(0.25f, 0.65f, t)));
                }
            }

            if (StateRemaining <= 0f)
                Advance(piece);
        }

        public override void OnReturnedToPool(FallingPiece piece)
        {
            CurrentState = PhaseState.Solid;
            StateRemaining = 0f;
            if (piece != null)
                piece.SetPinnedCollisionEnabled(true);
        }

        private void Advance(FallingPiece piece)
        {
            switch (CurrentState)
            {
                case PhaseState.Solid:
                    EnterWarning(piece);
                    break;
                case PhaseState.Warning:
                    EnterIntangible(piece);
                    break;
                default:
                    EnterSolid(piece);
                    break;
            }
        }

        private void EnterSolid(FallingPiece piece)
        {
            CurrentState = PhaseState.Solid;
            StateRemaining = Mathf.Max(0.1f, solidSeconds);
            piece.SetPinnedCollisionEnabled(true);
            SetVisual(piece, new Color(0.56f, 0.34f, 1f, 1f));
        }

        private void EnterWarning(FallingPiece piece)
        {
            CurrentState = PhaseState.Warning;
            StateRemaining = Mathf.Max(0.05f, warningSeconds);
            piece.SetPinnedCollisionEnabled(true);
            SetVisual(piece, new Color(0.80f, 0.66f, 1f, 0.65f));
        }

        private void EnterIntangible(FallingPiece piece)
        {
            CurrentState = PhaseState.Intangible;
            StateRemaining = Mathf.Max(0.1f, intangibleSeconds);
            piece.SetPinnedCollisionEnabled(false);
            SetVisual(piece, new Color(0.56f, 0.34f, 1f, 0.22f));
        }

        private static void SetVisual(FallingPiece piece, Color color)
        {
            if (piece == null) return;
            SpriteRenderer renderer = piece.visual != null
                ? piece.visual
                : piece.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
                SisyPixelPieceArt.SetTint(renderer, color);
        }
    }
}
