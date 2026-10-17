# Sisyphus 2D · User-provided PNGs, full-image stretching (v0.9)

**Source of truth:** the user's uploaded `貼圖包.zip` (2026-10-17).

All 15 game pieces have been mapped. The 5 ordinary silhouettes are individually separated from `基礎石（各種形狀）.png`; the other 10 sprites each use an entire standalone source image from the ZIP. The replacement **RGBA** atlas is committed as
`Assets/Sisyphus2D/Resources/Pieces/SisyUserPieceAtlas.png` (**1024×1024, Point filtering, no texture compression, 128 PPU**).

The old prototype `SisyPieceAtlas.png` has been removed from this branch.

## Source → runtime mapping

| Source in ZIP | Game role | Runtime identity | Collider size (unscaled world units) |
| --- | --- | --- | --- |
| 基礎石（各種形狀）.png (shape 1, left to right) | Normal Square | normal_square | 1 × 1 |
| 基礎石（各種形狀）.png (shape 2) | Normal Rectangle | normal_rectangle | 1.625 × 0.75 |
| 基礎石（各種形狀）.png (shape 3) | Normal Trapezoid | normal_trapezoid | 1.25 × 1 |
| 基礎石（各種形狀）.png (shape 4) | Normal Triangle | normal_triangle | 1.125 × 1.125 |
| 基礎石（各種形狀）.png (shape 5) | Normal Circle | normal_circle | 1 × 1 |
| 限時方塊.png | Temporary Anchor | temporary_anchor | 1.18 × 0.72 |
| 彈跳方塊.png | Bounce | bounce | 1.35 × 0.52 |
| 旋轉石.png | Rotating Anchor | rotating_anchor | 2.15 × 0.38 |
| 爆炸石.png | Bomb Anchor | bomb_anchor | 1.08 × 1.08 |
| 移動石.png | Moving Anchor | moving_anchor | 1.85 × 0.46 |
| 時隱時現石.png | Phase Anchor | phase_anchor | 1.55 × 0.52 |
| 引力石.png | Magnet Anchor | magnet_anchor | Ø 1.16 |
| 排斥石.png | Repulsor Anchor | repulsor_anchor | 1.18 × 1.18 |
| 隨爆石.png | Jester Bomb | jester_bomb | Ø 1.20 |
| 插画2.png | Corrupt Anchor | corrupt_anchor | 1.52 × 0.88 |

## How stretching works: **not cropping**

- The atlas stores complete, isolated PNG images. Separating the five normal stone icons from their shared sheet is **asset isolation**, not cropping any icon to fit the physics hitbox.
- `GetSprite` extracts each **entire** sprite region, not a cut-out based on the collision bounds.
- `SisyPixelPieceArt.TryApply` creates a **child SpriteRenderer** named `Sisy User Artwork` and disables the old root renderer. The original Box, Circle or Polygon Collider2D remains on the unchanged parent.
- `StretchFullImageToCollider` sets **independent X and Y localScale** using each collider's local width and height divided by the sprite's original width and height. It never crops the illustration or adjusts the physics transform.
- The parent still rotates and scales naturally as it falls and can pin or be recycled. On re-rent the existing child SpriteRenderer is reused; no repeated child allocation.
- Old prototype tint colors no longer recolor prepainted symbols. Warning alpha, Phase transparency, exhausted-field dimming and gameplay mechanics are preserved.

The images in the atlas were resized from the provided PNGs to a compact **128-pixels-per-world-unit working resolution**; for very high zoom levels, keep the originals from the user ZIP for future high-resolution export.

## Tests / status

EditMode coverage checks all 15 atlas regions and exact full-image stretch dimensions, with explicit thin-rectangle and circle/trapezoid collision bounds and renderer reuse. **Unity compilation and PlayMode visual verification have not been executed in the tool environment.**
