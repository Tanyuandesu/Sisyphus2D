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

        private Rigidbody2D body;
        private BoxCollider2D hitbox;
        private readonly RaycastHit2D[] supportHits = new RaycastHit2D[48];
        private float supportContactRemaining;
        private float spawnY;
        private float previousY;
        private float coyoteRemaining;
        private float jumpBufferRemaining;
        private SisyRestStation landedRestStation;
        private bool restLandingNeedsFreshJump;
        private int restLandingFrame = -1;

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
                // A rest landing must be followed by a genuinely new jump press.
                // Ignore an input edge from the same frame as snap/collision landing so
                // the approach jump can never auto-start REST.
                if (landedRestStation != null && restLandingNeedsFreshJump)
                {
                    if (Time.frameCount > restLandingFrame)
                    {
                        restLandingNeedsFreshJump = false;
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

            supportContactRemaining = Mathf.Max(0f, supportContactRemaining - dt);
            Grounded = HasJumpableSupport() || supportContactRemaining > 0f;
            coyoteRemaining = Grounded ? config.coyoteSeconds : Mathf.Max(0f, coyoteRemaining - dt);
            jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - dt);

            Vector2 v = body.linearVelocity;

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

            if (jumpBufferRemaining > 0f && coyoteRemaining > 0f)
            {
                if (landedRestStation != null && restLandingNeedsFreshJump)
                {
                    // Stale/pre-landing buffered input is not a valid rest-station departure jump.
                    jumpBufferRemaining = 0f;
                }
                else
                {
                    // The first fresh jump after the confirmed rest landing resumes piece spawning.
                    if (landedRestStation != null)
                    {
                        SisyRestStation station = landedRestStation;
                        landedRestStation = null;
                        station.ConfirmFirstJumpAfterLanding(this);
                    }

                    v.y = stats.JumpSpeed;
                    jumpBufferRemaining = 0f;
                    coyoteRemaining = 0f;
                    Grounded = false;
                }
            }

            bool fast = input.FastFallHeld && !Grounded;
            if (fast && v.y > 0f && config.sCancelsUpwardMomentum)
                v.y = 0f;

            // Player uses per-body gravity, not Physics2D.gravity, so falling pieces are unaffected.
            float descentGravity = session.IsHard
                ? config.hard.boxGravity * 1.08f
                : config.easy.boxGravity * 1.08f;

            float gravity = v.y > 0f ? config.riseAcceleration : descentGravity;
            if (fast && v.y <= 0f)
                gravity *= stats.FastFallGravityMultiplier;

            body.gravityScale = gravity / Mathf.Max(0.001f, Mathf.Abs(Physics2D.gravity.y));

            float maxFall = config.normalTerminalSpeed *
                (fast ? stats.FastFallTerminalMultiplier : 1f);
            v.y = Mathf.Max(v.y, -maxFall);

            body.linearVelocity = v;
        }


        public void SnapToRestFloor(SisyRestStation station, float floorTopY)
        {
            if (station == null || body == null || hitbox == null) return;

            // Put the player's collider cleanly on top of the rest floor while preserving X.
            float colliderBottomOffset = hitbox.bounds.center.y - hitbox.bounds.extents.y - transform.position.y;
            float targetY = floorTopY - colliderBottomOffset + 0.015f;

            Vector2 position = body.position;
            position.y = targetY;
            body.position = position;

            Vector2 velocity = body.linearVelocity;
            velocity.y = 0f;
            body.linearVelocity = velocity;

            supportContactRemaining = Mathf.Max(
                supportContactRemaining,
                Time.fixedDeltaTime * 3f);
            Grounded = true;
            coyoteRemaining = session != null && session.config != null
                ? session.config.coyoteSeconds
                : 0.11f;

            jumpBufferRemaining = 0f;
            landedRestStation = station;
            restLandingNeedsFreshJump = true;
            restLandingFrame = Time.frameCount;

            station.ConfirmPlayerLanded(this);
            Physics2D.SyncTransforms();
        }

        public void ConfirmRestPlatformLanding(SisyRestStation station)
        {
            if (station == null || station.IsRetired || station.HasDepartureJumped) return;

            if (landedRestStation != station)
            {
                jumpBufferRemaining = 0f;
                landedRestStation = station;
                restLandingNeedsFreshJump = true;
                restLandingFrame = Time.frameCount;
            }
        }

        public void ClearRestPlatformLanding(SisyRestStation station)
        {
            if (landedRestStation == station)
            {
                landedRestStation = null;
                restLandingNeedsFreshJump = false;
                restLandingFrame = -1;
            }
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
            if (piece != null) return piece.IsPinned;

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

            if (piece != null && !piece.IsPinned)
                piece.Pin();
        }
    }
}
