# Moonlit desert rest station platform

This rest-platform art is **generated in code**, not loaded from PNG.

All existing serialized and newly generated `One-way rest platform`
objects receive a muted blue-grey carved sandstone texture from
`SisyRestPlatform.Awake()`. The art is a `Night desert rest platform art`
child with an unlit SpriteRenderer. No scene regeneration is required.

Art direction:
- low-saturation midnight sandstone matching the starting desert ground
- narrow moonlit top edge and subdued shaded underside
- broad stone joints, occasional thin fissures and tiny gravel
- rare shallow geometric glyphs in dusty cyan rather than bright neon
- Point-filtered pixel surface; generated with a fixed local hash
  (never calls UnityEngine.Random, so gameplay randomness is unaffected)

The art is fitted to the **existing** platform BoxCollider2D width, height
and center. Original one-way collider and PlatformEffector2D are untouched.
No new colliders are introduced. The colored original SpriteRenderer is
disabled only when art is created successfully.

The visual sits under the rest station's fade root and is included in
`SisyRestStation.RefreshFadeRenderers()`: it blinks during the retirement
warning and remains at 30% alpha when support disappears, exactly like
the NPC. The same cached texture is reused for matching platform sizes.

Regression coverage: both rest stations generated from the factory,
unchanged collider/effector, visible art dimensions, unlit shader,
idempotence, shared sprite, and fade renderer registration.

**Validation still needed in Unity PlayMode:** check legibility against the
night sky, correct one-way landing and departure, and 30% retirement fade.
