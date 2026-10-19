# Sisyphus 2D — Living Background, Stage 2

This branch builds on Stage 1's camera-driven geometric backdrop. The new background stones are visual simulations, **not** real gameplay `FallingPiece` objects.

## Behavior

- Two sparse remote stone regions operate at **far depth 0.25** (left) and **middle depth 0.55** (right). These regions recur in alternating absolute 22-meter height bands, so they remain part of the world over a long climb rather than moving as fixed screen-space particles.
- Each reused scenery segment has one optional `SisyBackgroundStoneField`. It can display at most **14** tiny silhouettes. Stones fall and spin, settle into five narrow local columns, and occasionally drop two stones off the tallest column. Fallen fragments briefly tumble and fade before their sprites are reused.
- Sites are pooled with existing stage-1 chunks. Re-entering a height band resets that site from a repeatable seed; the static geometry remains deterministic. This is a lightweight local illusion of autonomous distant construction, not a persistent physics world/saved historical state.
- Simulation uses an independent xorshift sequence. It **never advances gameplay's `UnityEngine.Random` state**, never uses physics components, and never consumes the main spawner's `maxFalling` or `FallingPiece` pool.
- Background colors have deliberately low alpha; sprites are ordered **-59 and -34**, behind the foreground geometry and interface. No original game sprite art, collider, pin state, or gameplay timing is changed.
- `SisyBackgroundDirector.Refresh()` advances sites with `Time.deltaTime` after camera tracking. Pause/title/victory set time scale to 0, which freezes distant stones. Empty/inactive recycled sites do not update.
- Object count remains bounded after the first allocation; no per-tick GameObject creation. Only existing Stage 1 scenery chunks are reused.

## Manual Unity checks

1. In Test mode, stand still for ~15 seconds at a height with visible background areas. Distant stones should fall, stop, grow a small stack, and sometimes visibly collapse. This effect is intentionally modest.
2. Climb while watching the two remote regions. They should move with their corresponding parallax depths; the foreground stones stay highest contrast.
3. Hold W to change the camera framing, then release. No background field should suddenly start behaving like a foreground collider or move with the player directly.
4. Pause with Esc. Both distant simulations should freeze, then resume on unpause.
5. Use the Test launch pad and try Challenge progression at higher height bands. Stone regions should recycle cleanly and stay visible in both modes.
6. Repeat / restart: no particle or physics collisions, no accumulation of site children, no modifications to real falling-block density.

## Automated coverage

- EditMode: expected sparse alternating remote regions, identical seeds on revisiting absolute height indices, and independent depth seeds.
- PlayMode: falling->settled->collapsed transitions, nonzero visible pieces, pause Step(0), fixed-size sprite pool, no Rigidbody/Collider, no gameplay RNG use, and distant sites visible after 300m camera moves.

**Important:** GitHub source editing and static inspections are not Unity compilation. All tests still require a Unity Editor run.

## Deferred to Stage 3

Authored height-spanning ruins, skyline transitions, occlusion/fog art, and full 0–300m landmark composition. None of these are implemented here.
