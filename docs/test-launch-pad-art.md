# Test launch pad artwork integration

The +120m launch pad uses a separate visual child and a **non-solid, narrow
landing trigger** rather than the old wide solid collider. Walking from the
left or right no longer hits an invisible side wall. Landing from above or
entering the blue center from ground level still launches the player.
Both existing and newly generated scenes configure this during `Awake()`.

## Add your art

Place exactly one **transparent PNG** here:

```
Assets/Sisyphus2D/Resources/World/TestLaunchPadAncientBlue.png
```

Create the `World` folder if it does not already exist. Match the spelling
and capitalization exactly. The code loads `World/TestLaunchPadAncientBlue`.
The committed Unity `.png.meta` fixes the image to **Sprite (2D and UI),
Single**. Previously this PNG was automatically sliced into 71 pieces, and
part `_14` was displayed instead of the complete launcher. A plain
`Texture2D` also works through an automatic fallback.

Suggested import settings: **Filter Mode Point**, **Compression None**,
**Mip Maps Off**, **Alpha Is Transparency On**. Crop unnecessary transparent
borders from the PNG; otherwise the sprite may appear smaller than expected.

No replacement of `SisyTestLaunchPad.cs`, scene regeneration, sprite slicing
or extra Unity package is needed after adding the PNG.

## Position and sizing

- The root object keeps its original 3.2 x 0.36 scale, 120m launch and
  0.35-second retrigger cooldown.
- The collider is now a **trigger**, not a wall. Width is reduced to 62% of
  the original collision width (1.984 world units) and the region is 0.18
  world units tall. The trigger top retains the old contact height.
- The launcher cannot be stood on as a solid platform; it fires on overlap.
- `Launch pad visual` is a child with **no collider**. The code automatically
  cancels the root's nonuniform scale and preserves the PNG's aspect ratio.
- `artworkWidthMultiplier = 1.0` matches the entire PNG's width to the
  original 3.2-unit wide stone body, with uniform X/Y scaling. The image
  width is **independent** of the smaller landing trigger.
- `artworkSurfaceHeight = 0.44` is the normalized height (bottom = 0,
  top = 1) of the *stone landing surface* within the transparent image.
  The program aligns that point with the existing collider top. If the
  stone top in the PNG is higher or lower, adjust this value on the
  **SisyTestLaunchPad** component. The smaller trigger's top remains at
  the original landing height.
- The sprite uses an **Unlit** material automatically instead of inheriting
  the old green placeholder's Sprite-Lit-Default, which was black/invisible
  in the moonlit scene without a 2D light.
- Existing scene objects with the old `1.0 / 0.5` or `0.65 / 0.44`
  defaults are upgraded automatically on Awake to `1.0 / 0.44`.
  Artist-customized values are not overwritten.
- `launchFlashSeconds = 0.22` applies a brief cyan tint only after the
  existing launch collision succeeds.

## Fallback and checks

If the PNG is not found, the original colored rectangle remains visible and
the test launcher remains usable. There is no hard dependency on the art asset.

In PlayMode confirm that the art is a **single** platform rather than a
stretched/duplicated image; only one `Launch pad visual` child exists;
the blue surface overlaps the narrower trigger, and walking toward either
side no longer hits an invisible wall while the +120m launch still works.

The included PlayMode regression tests cover aspect ratio, collision
isolation, surface alignment, idempotent replacement and missing-art fallback.
Unity Editor compilation and in-game visual acceptance remain separate tasks.
