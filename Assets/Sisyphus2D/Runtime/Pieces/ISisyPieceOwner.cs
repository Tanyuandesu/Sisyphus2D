namespace Sisyphus2D
{
    public interface ISisyPieceOwner
    {
        void NotifyPinned(FallingPiece piece);
        void Recycle(FallingPiece piece);
    }
}
