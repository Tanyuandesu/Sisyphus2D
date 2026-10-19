# Sisyphus 2D · Living Background, Stage 1

**Scope:** White-box scenery/parallax only. No background stone simulations, 300m authored landmarks, particle effects, or production backgrounds in this stage.

## How it runs

- `SisyBackgroundBootstrap` automatically finds the active scene's existing orthographic `SisyCamera` and adds exactly one `SisyBackgroundDirector` without rewriting the `.unity` scene.
- `SisyBackgroundDirector` runs its `LateUpdate` after the original camera-follow `LateUpdate` and reads the **actual camera position**. This includes the existing hold-W / look-down framing.
- It creates three purely visual layers of deterministic geometric ruins, behind all actual gameplay sprites (sorting orders -90 / -65 / -40; foreground terrain is at -2).
- Default parallax coefficients: **0.08 / 0.25 / 0.55**. At coefficient `p`, projected anchor position is `camera * (1-p) + authored * p`, so there is no accumulated delta error after look-down, teleport, restart, or downward camera movement.
- A small fixed pool of height chunks per layer is recycled. Chunk appearance is seeded by the absolute chunk index, so revisiting previous heights always produces the same silhouettes.
- Chunk height is `chunkHeightMeters * config.unitsPerMeter`; current default is 22m. Challenge's 300m and the open test share this background.

## Scene/visual controls

In Play Mode, select the **Main Camera**, open `SisyBackgroundDirector`:
- `extremeDistance`: default `0.08`
- `farDistance`: default `0.25`
- `middleDistance`: default `0.55`
- `chunkHeightMeters`: default `22`

Note: the director builds its geometry on initialization; change the depth parameters before entering Play Mode for a reliable comparison in this first prototype.

A separate root called `SISY BACKGROUND / stage-1 parallax` will appear in the Hierarchy. It has no Rigidbody or Collider components. No user artwork, gameplay physics, and no pixel atlas are modified.

## Expected manual checks

1. Start the Test mode. Move upward and sideways: near ruins should visibly move more than far ruins.
2. Hold **W** long enough to activate the existing camera look-down framing; scenery should follow the **camera**, not jump toward the player.
3. Reach higher altitudes or use the existing Test launch pad; going back to an earlier camera height should reproduce the same silhouettes.
4. Restart, then start Challenge mode. Geometry should appear in both modes without duplicate background roots.
5. Confirm all imagery remains behind the real blocks, NPCs, walls, and platforms, and that no background objects block movement.

## Automated checks

- EditMode: camera projection and deterministic chunk index/variation.
- PlayMode: all three layers, distinct depth offsets, 300m camera pose, no colliders/bodies, stable silhouettes on return, and no object-count growth after repeated refresh.

Tests and compiler still require an actual Unity Editor run. This code-only GitHub workflow cannot report them as passed.
