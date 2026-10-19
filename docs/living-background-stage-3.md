# Sisyphus 2D · Living Background Stage 3 (composition prototype)

Stage 3 is intentionally **only a static, height-anchored silhouette prototype**. It sits on top of Stage 2.5's drifting shards and distributed stone fields. Stage 2.5 is NOT finalized, and no tuning of its activity densities is included in this branch.

## New world-height landmarks

`SisyBackgroundLandmark` defines eight continuous, overlapping 0–300m (plus above-goal) silhouette groups:

| Landmark | Height span | Depth | Purpose |
| --- | --- | --- | --- |
| Buried colonnade | -18 to 87 m | Extreme far 0.08 | Massive old foundations beneath the ascent |
| Fractured skybridge | 38 to 105 m | Mid 0.55 | A more readable middle-distance ruin |
| Silent belfry | 80 to 158 m | Far 0.25 | A tower visible across several camera heights |
| Wind gate above the clouds | 115 to 230 m | Extreme far 0.08 | Vast arch hinted behind the activity |
| Suspended buttresses | 163 to 237 m | Mid 0.55 | Close fragments that scroll faster |
| Shattered halo | 204 to 280 m | Far 0.25 | Large broken circular silhouette |
| Summit needles | 246 to 346 m | Extreme far 0.08 | A skyline that continues past the 300m win |
| Bridges past the summit | 271 to 332 m | Far 0.25 | Additional remaining ruins above the goal |

These **are not eight discrete background images**. The visual geometry belongs to absolute game coordinates (`heightMeters * config.unitsPerMeter`) and is placed under the same three parallax roots created in Stage 1. The camera's already smoothed position handles movement, W look-down, teleport, and descent. No scene file or `SisyCamera` tracking changes.

All silhouettes are composed from the existing simple square/triangle sprites, with air gaps, low-opacity muted colors, and negative sorting orders below foreground gameplay. There are **no physics/collision components**. The eight groups are created once, then simply culled outside camera height; they are not respawned or re-randomized.

## Simple A/B composition comparison

In Play Mode, select **Main Camera** and inspect `SisyBackgroundDirector`:

- `Show Landmarks = true` is the initial state. Turn it OFF to inspect the exact Stage 2.5 drift and distant stone-field layout by itself, then turn it ON to see how the static structures affect the total composition.
- `Landmark Opacity = 0.90` by default. Lower if landmarks compete with the player's real landing surfaces.
- Leave the depth coefficients `0.08 / 0.25 / 0.55` unchanged while making the first comparison. They belong to the underlying Stage 1/2.5 projection model.

### Suggested visual checks

1. Start in Test mode, inspect 0–50m; the colonnade should suggest old massive structures without hiding the real stones.
2. Use the existing Test launch mechanism / climb to roughly 100–150m. Fractured bridge and tower should enter/leave the view gradually rather than pop at an exact 50m threshold.
3. At 200–250m, the airy arch, hanging buttresses and broken circular form should present different sizes and movement speeds.
4. At 300m, tall distant needles should remain visible above the game's finish height; no visible abrupt 'end of world'.
5. Hold W to change the camera framing and return. Landmark coordinates must be stable, and nearby foreground platforms must stay legible.
6. Pause, restart, compare with Show Landmarks disabled and enabled. The Stage 2.5 airborne and stone fields are unchanged.
7. Unity Test Runner: run all EditMode/PlayMode tests, including `PersistentRouteLandmarksCoverEveryRestBandAndContinueAboveGoal` and `HeightLandmarksStayAnchoredDuringAscentLookDownAndReturn`.

## Remaining design freedom

The landmarks' shape grammar, color, arrangement, opacity and actual art are **placeholders**. They intentionally do not dictate final mythology/worldbuilding. The next composition iteration should be informed by a real screenshot of this assembled scene; Stage 2.5 can be edited independently without rebuilding or reauthoring the large static height anchors.

**Validation:** GitHub static code and geometric-height checks only. No Unity compilation, automated test run or real gameplay screenshot has yet been performed here.
