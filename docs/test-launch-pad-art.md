# Test launch pad artwork integration

The +120m launch pad uses a separate visual child while keeping the original
`SisyTestLaunchPad` component and `BoxCollider2D`. Existing generated scenes
and newly generated scenes both create the visual during `Awake()`.

## Add your art

Place exactly one **transparent PNG** here:

```
Assets/Sisyphus2D/Resources/World/TestLaunchPadAncientBlue.png
```

Create the `World` folder if it does not already exist. Match the spelling
and capitalization exactly. The code loads `World/TestLaunchPadAncientBlue`.
A file imported as **Sprite (2D and UI), Single** is preferred. A plain
`Texture2D` also works through an automatic fallback.

Suggested import settings: **Filter Mode Point**, **Compression None**,
**Mip Maps Off**, **Alpha Is Transparency On**. Crop unnecessary transparent
borders from the PNG; otherwise the sprite may appear smaller than expected.

No replacement of `SisyTestLaunchPad.cs`, scene regeneration, sprite slicing
or extra Unity package is needed after adding the PNG.

## Position and sizing

- The root object keeps its original 3.2 x 0.36 local scale, collider, test
  launch to 120m and 0.35-second retrigger cooldown.
- `Launch pad visual` is a child with **no collider**. The code automatically
  cancels the root's nonuniform scale and preserves the PNG's aspect ratio.
- `artworkWidthMultiplier = 1` fits the displayed art's width to the old
  landing pad's collider width.
- `artworkSurfaceHeight = 0.5` is the normalized height (bottom = 0,
  top = 1) of the *stone landing surface* within the transparent image.
  The program aligns that point with the existing collider top. If the
  stone top in the PNG is higher or lower, adjust this value on the
  **SisyTestLaunchPad** component during PlayMode, then restart PlayMode
  to see the updated value. Do **not** resize the collision root.
- `launchFlashSeconds = 0.22` applies a brief cyan tint only after the
  existing launch collision succeeds.

## Fallback and checks

If the PNG is not found, the original colored rectangle remains visible and
the test launcher remains usable. There is no hard dependency on the art asset.

In PlayMode confirm that the art is a **single** platform rather than a
stretched/duplicated image; only one `Launch pad visual` child exists;
the stone's upper contact surface coincides with the player's original
landing plane; and touching the top still launches the player to 120m.

The included PlayMode regression tests cover aspect ratio, collision
isolation, surface alignment, idempotent replacement and missing-art fallback.
Unity Editor compilation and in-game visual acceptance remain separate tasks.
