# Living Background · Stage 2.5: diffuse activity

This is a corrective pass for the Stage 2 background concentrating into one or two visible "hotspots". It builds on `feature/v1.0-living-background-stones` without changing the gameplay camera, physics, falling-piece pool, or user artwork.

## Visual intent

The background is a vast space with faint motion EVERYWHERE, punctuated by a few distant stone structures. A small screen-fixed particle rain is **not** the goal.

### 1. Distributed sparse remote settlements

- Far layer: **up to 3 independent settlement slots per height chunk**.
- Middle layer: **up to 2 independent settlement slots per chunk**.
- The slots' X and Y positions use deterministic hash values based on the absolute chunk index, depth and site slot. They cover horizontal bands instead of always using fixed left/right coordinates.
- Their visibility is sparse and deterministic; the former anchor slots still appear at their previous periodic height indices.
- Each activity site now has **7 reusable stone renderers**, previously 14, and softer alpha + smaller blocks. It still falls, settles into short columns, and occasionally sheds the top one or two stones.
- Pooled scenes and old-altitude return reconstruct the same site distribution and independent site seeds. The remote stack is deliberately a visual simulation, not a persistently saved independent world.

### 2. Diffuse full-screen airborne drift

`SisyBackgroundDriftLayer` adds THREE lightweight world-anchored parallax grids:

| Depth | Parallax factor | Fragment grid | Look |
| --- | ---: | ---: | --- |
| Extreme distance | 0.08 | 8 x 4 = 32 | Smallest, faintest particles |
| Far distance | 0.25 | 6 x 3 = 18 | Sparse distant fragments |
| Middle distance | 0.55 | 4 x 3 = 12 | Slightly larger, still translucent |

**62 fixed SpriteRenderers total**, allocated once per scene. No ParticleSystem, physics, prefab or GameObject creation during animation.

Fragments are laid out in a deterministic **world-space projected lattice**, with slight unique rotations, sizes, shifts and falling speeds. Lattice positions depend on absolute camera position and depth, so they are not simply glued to the screen. They cover the viewport with overscan. Movement is calculated using game `Time.time`, so pause and completion stop the drift, and pausing does not gradually push the background out of sync.

The backdrop remains low-contrast and behind all gameplay renderers; these fragments are *much smaller* than actual falling pieces.

## What is NOT included

- No Stage 3 authored 0–300m height landmarks, parallax clouds, art assets, advanced fog or full three-dimensional physics.
- No new moving colliders, `Rigidbody2D`, `FallingPiece`, gameplay RNG usage or changes to foreground block rendering.

## Manual Unity checks

1. Pull `feature/v1.0-living-background-diffuse`, enter **Test** mode and stand still. Tiny fragments should move in the left, center, right, upper and lower background; not cluster only around one spot.
2. Watch the sparse larger groups for ~20 seconds. Occasional settling and partial collapse should still occur, but not dominate the screen.
3. Climb, hold W to look down, and jump back to a previous altitude. Depth-specific movement should remain coherent and prior world seeds should repeat.
4. Test a camera width/aspect different from your usual window. Drift should continue covering the screen with overscan; spot any visibility gaps.
5. Pause with Esc. Both the remote settlements and the diffuse fragments should freeze.
6. Verify background never covers the interactive blocks or changes gameplay falling frequency. Inspect the hierarchy: each drift field has exactly 32/18/12 reusable renderers and each settlement slot has exactly seven.

## Tests

- EditMode: independent world seeds, sparse multi-site coverage and X spread, depth-space parallax lattice projection.
- PlayMode: full-screen distribution checks, world-time stop, fragment pool stability, independent settlement slots, no collision, no random-state changes, alongside all prior Stage 1 and 2 tests.

**Status:** static source checks only. Unity Editor compilation, automated test runs, performance capture and final visual review must still be performed in Unity.
