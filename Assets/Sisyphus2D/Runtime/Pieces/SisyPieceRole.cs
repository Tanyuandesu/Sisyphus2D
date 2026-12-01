namespace Sisyphus2D
{
    // Role is independent from geometric shape. Functional and Special pieces
    // can reuse any collider/sprite shape without entering the normal-piece weight table.
    public enum SisyPieceRole
    {
        Normal = 0,
        Functional = 1,
        Special = 2
    }
}
