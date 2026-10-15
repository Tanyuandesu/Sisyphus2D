using System;
using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class SisyPlayer : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyInput input;
        public SpriteRenderer visual;
        public Transform eye;

        public float BestHeight { get; private set; }
        public float TotalAscent { get; private set; }
        public bool Grounded { get; private set; }
        public float VerticalSpeed { get { return body != null ? body.linearVelocity.y : 0f; } }
        public bool FastFallActive { get; private set; }
        public bool SlowDescentActive { get; private set; }
        public bool RestSnapBypassActive { get; private set; }
        public bool TestPiecePassthroughActive { get; private set; }
        public float ExternalHorizontalControlLockRemaining { get; private set; }

        private Rigidbody2D body;
        private BoxCollider2D hitbox;
        private readonly RaycastHit2D[] supportHits = new RaycastHit2D[48];
        private float supportContactRemaining;
        private float spawnY;
        private float previousY;
        private float coyoteRemaining;
        private float jumpBufferRemaining;
        private float slowDescentUsedSeconds;
        public event Action Jumped;
        private bool landingNeedsFreshJump;
        private int landingFrame = -1;
        // Applied after normal movement so the magnetic pull cannot be
        // overwritten by the player's next horizontal-control calculation.
        private Vector2 pendingMagneticVelocity;
        private float magneticHorizontalVelocity;

        public BoxCollider2D Hitbox { get { return hitbox; } }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<BoxCollider2D>();
            body.freezeRotation = true;
            SisyVisual.Setup(visual != null ? visual : GetComponentInChildren<SpriteRenderer>(),
                new Color(0.96f, 0.47f, 0.44f), 20);
            spawnY = transform.position.y;
            previousY = spawnY;
            coyoteRemaining = 0.11f;
        }

        void Update()
        {
            if (session == null || !session.IsPlaying || input == null) return;

            if (input.TakeJump())
            {
                // A gated landing requires a new press after the landing frame.
                if (landingNeedsFreshJump)
                {
                    if (Time.frameCount > landingFrame)
                    {
                        landingNeedsFreshJump = false;
                        jumpBufferRemaining = session.config.jumpBufferSeconds;
                    }
                }
                else
                {
                    jumpBufferRemaining = session.config.jumpBufferSeconds;
                }
            }

            if (eye != null && Mathf.Abs(input.Horizontal) > 0.1f)
            {
                Vector3 pos = eye.localPosition;
                pos.x = Mathf.Abs(pos.x) * Mathf.Sign(input.Horizontal);
                eye.localPosition = pos;
            }

            float y = transform.position.y;
            TotalAscent += Mathf.Max(0f, y - previousY);
            previousY = y;
            BestHeight = Mathf.Max(BestHeight, y - spawnY);
        }

        void FixedUpdate()
        {
            if (session == null || !session.IsPlaying || input == null || session.PlayerStats == null) return;

            SisyGameConfig config = session.config;
            SisyPlayerRuntimeStats stats = session.PlayerStats;
            float dt = Time.fixedDeltaTime;

            UpdateTestPiecePassthrough(!session.IsChallenge && input.TestPiecePassthroughHeld);
            ExternalHorizontalControlLockRemaining = Mathf.Max(
                0f,
                ExternalHorizontalControlLockRemaining - dt);

            supportContactRemaining = Mathf.Max(0f, supportContactRemaining - dt);
            Grounded = HasJumpableSupport() || supportContactRemaining > 0f;
            if (Grounded)
            {
                slowDescentUsedSeconds = 0f;
                RestSnapBypassActive = false;
            }
            else if (RestSnapBypassActive && body.linearVelocity.y <= 0f)
            {
                // Test launches bypass upward rest-floor snapping only until the apex.
                // Descent can then land naturally on the target rest platform.
                RestSnapBypassActive = false;
            }

            coyoteRemaining = Grounded ? config.coyoteSeconds : Mathf.Max(0f, coyoteRemaining - dt);
            jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - dt);

            Vector2 v = body.linearVelocity;
            // Horizontal control remains responsive, while persistent field
            // drift is independently integrated instead of being reset by
            // v.x = RunSpeed on the next physics tick.
            v.x -= magneticHorizontalVelocity;

            if (ExternalHorizontalControlLockRemaining <= 0f)
            {
                if (Grounded)
                {
                    // Ground movement is deliberately symmetric and immediate.
                    // A and D always produce the same absolute run speed, including direction reversals.
                    if (Mathf.Abs(input.Horizontal) > 0.01f)
                    {
                        v.x = input.Horizontal * stats.RunSpeed;
                    }
                    else
                    {
                        v.x = Mathf.MoveTowards(v.x, 0f, dt * 95f);
                    }
                }
                else
                {
                    // Air movement keeps the softer acceleration model so Air Control remains meaningful.
                    float airAcceleration =
                        (Mathf.Abs(input.Horizontal) > 0f ? 75f : 95f) *
                        stats.AirControlMultiplier;

                    v.x = Mathf.MoveTowards(
                        v.x,
                        input.Horizontal * stats.RunSpeed,
                        dt * airAcceleration);
                }
            }

            if (jumpBufferRemaining > 0f && coyoteRemaining > 0f)
            {
                if (landingNeedsFreshJump)
                {
                    // Discard input buffered before a gated landing.
                    jumpBufferRemaining = 0f;
                }
                else
                {
                    Jumped?.Invoke();
                    v.y = stats.JumpSpeed;
                    jumpBufferRemaining = 0f;
                    coyoteRemaining = 0f;
                    Grounded = false;
                }
            }

            bool fast = input.FastFallHeld && !Grounded;
            bool slowDescentRequested =
                input.SlowDescentHeld && !Grounded && v.y <= 0f && !fast;

            int slowDescentLevel = session.AbilityLevels != null
                ? session.AbilityLevels.slowDescent
                : 0;

            float slowGravityMultiplier = 1f;
            float slowTerminalMultiplier = 1f;
            bool slowDescentHasEffect = false;

            if (slowDescentRequested)
            {
                slowGravityMultiplier = SisySlowDescentDecay.ResolveMultiplier(
                    config.slowDescentGravityMultipliers,
                    slowDescentLevel,
                    slowDescentUsedSeconds,
                    config.slowDescentStageSeconds);

                slowTerminalMultiplier = SisySlowDescentDecay.ResolveMultiplier(
                    config.slowDescentTerminalMultipliers,
                    slowDescentLevel,
                    slowDescentUsedSeconds,
                    config.slowDescentStageSeconds);

                slowDescentHasEffect =
                    slowGravityMultiplier < 0.9999f ||
                    slowTerminalMultiplier < 0.9999f;

                if (slowDescentHasEffect)
                    slowDescentUsedSeconds += dt;
            }

            FastFallActive = fast;
            SlowDescentActive = slowDescentRequested && slowDescentHasEffect;

            if (fast && v.y > 0f && config.sCancelsUpwardMomentum)
                v.y = 0f;

            // Player uses per-body gravity, not Physics2D.gravity, so falling pieces are unaffected.
            float descentGravity = session.IsHard
                ? config.hardPlayerFallGravity : config.easyPlayerFallGravity;

            float gravity = v.y > 0f ? config.riseAcceleration : descentGravity;
            if (fast && v.y <= 0f)
                gravity *= stats.FastFallGravityMultiplier;
            else if (SlowDescentActive)
                gravity *= slowGravityMultiplier;

            body.gravityScale = gravity / Mathf.Max(0.001f, Mathf.Abs(Physics2D.gravity.y));

            float terminalMultiplier = fast
                ? stats.FastFallTerminalMultiplier
                : SlowDescentActive ? slowTerminalMultiplier : 1f;
            float maxFall = config.normalTerminalSpeed * terminalMultiplier;
            v.y = Mathf.Max(v.y, -maxFall);

            magneticHorizontalVelocity = Mathf.Clamp(
                Mathf.MoveTowards(magneticHorizontalVelocity,
                    0f, dt * 4f) + pendingMagneticVelocity.x,
                -9f, 9f);
            v.x += magneticHorizontalVelocity;
            v.y += pendingMagneticVelocity.y;
            pendingMagneticVelocity = Vector2.zero;
            body.linearVelocity = v;
        }

        // Continuous radial fields add their velocity change after movement
        // input is resolved. This preserves regular run/jump controls.
        public void ApplyMagneticFieldVelocity(Vector2 delta)
        {
            if (body == null || !body.simulated || !isActiveAndEnabled)
                return;
            pendingMagneticVelocity += delta;
        }

        // Discrete outward pulses visibly throw the player rather than
        // having the next FixedUpdate immediately erase horizontal motion.
        public void ApplyRepulsorPulse(Vector2 delta)
        {
            if (body == null || !body.simulated || !isActiveAndEnabled)
                return;
            // A pulse overrides lingering magnetic drift so the kick
            // is immediately visible instead of being counteracted.
            magneticHorizontalVelocity = 0f;
            pendingMagneticVelocity = Vector2.zero;
            ApplyExternalVelocity(delta);
            ExternalHorizontalControlLockRemaining = Mathf.Max(
                ExternalHorizontalControlLockRemaining, 0.32f);
        }

        public void LaunchUpToHeightMeters(float heightMeters)
        {
            if (body == null || session == null || session.config == null) return;

            float heightWorld = Mathf.Max(0f, heightMeters) * session.config.unitsPerMeter;
            float upwardAcceleration = Mathf.Max(0.001f, session.config.riseAcceleration);
            float launchSpeed = Mathf.Sqrt(2f * upwardAcceleration * heightWorld);

            Vector2 velocity = body.linearVelocity;
            velocity.y = launchSpeed;
            body.linearVelocity = velocity;

            supportContactRemaining = 0f;
            slowDescentUsedSeconds = 0f;
            RestSnapBypassActive = true;
            FastFallActive = false;
            SlowDescentActive = false;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            Grounded = false;
            ClearLandingJumpGate();
        }

        public void ApplyExternalVelocity(Vector2 velocityDelta)
        {
            if (body == null)
                return;

            body.linearVelocity += velocityDelta;
            supportContactRemaining = 0f;
            slowDescentUsedSeconds = 0f;
            FastFallActive = false;
            SlowDescentActive = false;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            Grounded = false;
        }

        public void PunchTowardWorldX(
            float targetX,
            float travelSeconds,
            float upwardSpeed)
        {
            if (body == null)
                return;

            float deltaX = targetX - body.position.x;
            if (Mathf.Abs(deltaX) < 0.01f)
                return;

            float travel = Mathf.Max(0.1f, travelSeconds);
            float horizontalSpeed = Mathf.Clamp(
                Mathf.Abs(deltaX) / travel,
                12f,
                32f);

            Vector2 velocity = body.linearVelocity;
            velocity.x = Mathf.Sign(deltaX) * horizontalSpeed;
            velocity.y = Mathf.Max(velocity.y, Mathf.Max(0f, upwardSpeed));
            body.linearVelocity = velocity;

            ExternalHorizontalControlLockRemaining = travel;
            supportContactRemaining = 0f;
            slowDescentUsedSeconds = 0f;
            FastFallActive = false;
            SlowDescentActive = false;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            Grounded = false;
            ClearLandingJumpGate();
        }

        public void LaunchUpward(float speed)
        {
            if (body == null) return;

            Vector2 velocity = body.linearVelocity;
            velocity.y = Mathf.Max(velocity.y, Mathf.Max(0f, speed));
            body.linearVelocity = velocity;

            supportContactRemaining = 0f;
            slowDescentUsedSeconds = 0f;
            FastFallActive = false;
            SlowDescentActive = false;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            Grounded = false;
        }

        // Generic landing operations; movement has no knowledge of rest stations or NPCs.
        public void SnapToFloor(float floorTopY)
        {
            if (body == null || hitbox == null) return;
            float bottomOffset = hitbox.bounds.min.y - transform.position.y;
            Vector2 position = body.position;
            position.y = floorTopY - bottomOffset + 0.015f;
            body.position = position;
            Vector2 velocity = body.linearVelocity;
            velocity.y = 0f;
            body.linearVelocity = velocity;
            supportContactRemaining = Mathf.Max(supportContactRemaining, Time.fixedDeltaTime * 3f);
            Grounded = true;
            coyoteRemaining = session != null && session.config != null ? session.config.coyoteSeconds : 0.11f;
            RequireFreshJumpAfterLanding();
            Physics2D.SyncTransforms();
        }

        public void RequireFreshJumpAfterLanding()
        {
            jumpBufferRemaining = 0f;
            landingNeedsFreshJump = true;
            landingFrame = Time.frameCount;
        }

        public void ClearLandingJumpGate()
        {
            landingNeedsFreshJump = false;
            landingFrame = -1;
        }

        private readonly ContactPoint2D[] animationContacts = new ContactPoint2D[48];

        // Animation needs current footing, not the forgiving jump/grip grace period.
        public bool HasWalkableFootContact(float maxSlopeAngle)
        {
            if (hitbox == null) return false;
            int count = hitbox.GetContacts(animationContacts);
            for (int i = 0; i < count; i++)
            {
                ContactPoint2D contact = animationContacts[i];
                Collider2D surface = contact.collider == hitbox ? contact.otherCollider : contact.collider;
                if (!IsJumpableSurface(surface)) continue;
                Vector2 normal = contact.collider == hitbox ? -contact.normal : contact.normal;
                if (normal.y > 0f && Vector2.Angle(normal, Vector2.up) <= maxSlopeAngle &&
                    contact.point.y < hitbox.bounds.center.y) return true;
            }
            return false;
        }

        private bool HasJumpableSupport()
        {
            if (session == null || session.config == null || hitbox == null) return false;

            ContactFilter2D filter = new ContactFilter2D().NoFilter();
            filter.useTriggers = false;
            int count = hitbox.Cast(Vector2.down, filter, supportHits, session.config.groundProbeDistance);

            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = supportHits[i];
                Collider2D collider = hit.collider;
                if (!IsJumpableSurface(collider)) continue;
                if (IsSlopeAllowed(hit.normal)) return true;
            }

            return false;
        }

        private bool IsJumpableSurface(Collider2D collider)
        {
            if (collider == null || collider == hitbox) return false;

            FallingPiece piece = collider.GetComponent<FallingPiece>();
            if (piece != null)
                return !TestPiecePassthroughActive && piece.IsPinned;

            return collider.GetComponent<SisyGround>() != null;
        }

        private bool IsSlopeAllowed(Vector2 normal)
        {
            if (normal.sqrMagnitude < 0.0001f || normal.y <= 0f) return false;

            float slopeAngle = Vector2.Angle(normal, Vector2.up);
            return slopeAngle <= session.MaxJumpableSlopeAngle + 0.25f;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            TouchBox(collision);
            RegisterJumpableSupport(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            TouchBox(collision);
            RegisterJumpableSupport(collision);
        }

        private void RegisterJumpableSupport(Collision2D collision)
        {
            if (session == null || session.config == null || collision == null) return;

            Collider2D a = collision.collider;
            Collider2D b = collision.otherCollider;
            Collider2D surface = a == hitbox ? b : b == hitbox ? a : a;

            if (!IsJumpableSurface(surface))
            {
                Collider2D alternate = surface == a ? b : a;
                if (!IsJumpableSurface(alternate)) return;
            }

            int contacts = collision.contactCount;
            for (int i = 0; i < contacts; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                if (!IsSlopeAllowed(contact.normal)) continue;

                supportContactRemaining = Mathf.Max(
                    supportContactRemaining,
                    Time.fixedDeltaTime * 2.5f);
                return;
            }
        }

        private void TouchBox(Collision2D collision)
        {
            if (session == null || !session.IsPlaying) return;

            FallingPiece piece = collision.collider != null
                ? collision.collider.GetComponent<FallingPiece>()
                : null;

            if (piece == null && collision.otherCollider != null)
                piece = collision.otherCollider.GetComponent<FallingPiece>();

            if (piece != null && !TestPiecePassthroughActive && !piece.IsPinned)
                piece.Pin();
        }

        private void UpdateTestPiecePassthrough(bool requested)
        {
            if (TestPiecePassthroughActive == requested)
                return;

            TestPiecePassthroughActive = requested;
            supportContactRemaining = 0f;

            if (session != null && session.spawner != null && hitbox != null)
                session.spawner.SetTestPiecePassthrough(hitbox, requested);
        }

        void OnDisable()
        {
            if (TestPiecePassthroughActive &&
                session != null &&
                session.spawner != null &&
                hitbox != null)
            {
                session.spawner.SetTestPiecePassthrough(hitbox, false);
            }

            TestPiecePassthroughActive = false;
        }
    }
}
