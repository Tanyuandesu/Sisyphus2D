# Sisyphus 2D – 15 shape-true pixel pieces

The game loads `Resources/Pieces/SisyPieceAtlas.png` from `SisyPixelPieceArt.cs`.
The atlas is **512 × 224**, transparently indexed, **64 pixels per world unit**, Point-filtered, and shipped in the same branch as the runtime code. No separate import is necessary.

The original image-generation **reference sheet is not a usable Unity Sprite atlas**: it includes labels, background, shadows and alternate samples. The committed PNG is a clean, game-resolution interpretation with only the fifteen actual pieces and matching proportions. It is not a literal crop of the AI sheet.

| Atlas row | Order, left to right |
| --- | --- |
| 0 | normal_square, normal_rectangle, normal_trapezoid, normal_triangle, normal_circle |
| 1 | temporary_anchor, bounce, rotating_anchor, bomb_anchor, moving_anchor |
| 2 | phase_anchor, magnet_anchor, repulsor_anchor, jester_bomb, corrupt_anchor |

Regions are listed with exact sizes and top-left offsets in `SisyPixelPieceArt.regions`. You can replace the PNG with revised artwork **without changing the C# code** as long as region dimensions, positions and alpha are preserved.

## Visual integration rules

- Every piece is selected by **component identity first**, shape second; this avoids confusing the rotating/moving/phase/bounce/temporary rectangles.
- Normal pieces use five silhouettes. All specials use their correct collider proportions (e.g. rotating 138×24, magnet 74×74, corrupt trapezoid 97×56).
- Color-coded functional symbols are prepainted into the sprite, and `SisyPixelPieceArt.SetTint` prevents previous prototype color tint from destroying them.
- The same `FallingPiece.Rent` hook is used in both Test and Challenge, and sprite pooling is supported.
- Warning opacity, phase transparency, exhausted Magnet/Repulsor dimming, and collisions are preserved.
- **Any explicitly authored non-procedural prefab SpriteRenderer is left alone.** Only missing, old procedural, or already-installed SisyPixel sprites are replaced.
- If the atlas is missing, the game falls back to the original procedural white-box sprites and logs a warning.

## Implementation and testing

Test with the scene's normal spawn, then manually force the special roles. Verify very thin rotating pieces, two different circles, and the two trapezoids; those are the most likely places to catch sprite/collider mismatch. PlayMode tests have not yet been executed in the Unity Editor.
