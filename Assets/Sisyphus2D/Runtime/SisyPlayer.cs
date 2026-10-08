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
        public bool SlowDescentActive { get; private set; }

        private Rigidbody2D body;
        private BoxCollider2D hitbox;
        private readonly RaycastHit2D[] supportHits = new RaycastHit2D[48];
        private float supportContactRemaining;
        private float spawnY;
        private float previousY;
        private float coyoteRemaining;
        private float jumpBufferRemaining;
        private SisyRestStation landedRestStation;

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
            if (input.TakeJump()) jumpBufferRemaining = session.config.jumpBufferSeconds;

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
                // A rest station only activates after the player has physically landed on it
                // and then performs the first jump from that confirmed landing.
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

            bool fast = input.FastFallHeld && !Grounded;
            bool slowDescent = input.SlowDescentHeld && !Grounded && v.y <= 0f && !fast;
            SlowDescentActive = slowDescent;

            if (fast && v.y > 0f && config.sCancelsUpwardMomentum)
                v.y = 0f;

            // Player uses per-body gravity, not Physics2D.gravity, so falling pieces are unaffected.
            float descentGravity = session.IsHard
                ? config.hard.boxGravity * 1.08f
                : config.easy.boxGravity * 1.08f;

            float gravity = v.y > 0f ? config.riseAcceleration : descentGravity;
            if (fast && v.y <= 0f)
                gravity *= stats.FastFallGravityMultiplier;
            else if (slowDescent)
                gravity *= stats.SlowDescentGravityMultiplier;

            body.gravityScale = gravity / Mathf.Max(0.001f, Mathf.Abs(Physics2D.gravity.y));

            float terminalMultiplier = fast
                ? stats.FastFallTerminalMultiplier
                : slowDescent ? stats.SlowDescentTerminalMultiplier : 1f;
            float maxFall = config.normalTerminalSpeed * terminalMultiplier;
            v.y = Mathf.Max(v.y, -maxFall);

            body.linearVelocity = v;
        }


        public void LaunchUpToHeightMeters(float heightMeters)
        {
            if (body == null || session == null || session.config == null) return;

            float heightWorld = Mathf.Max(0f, heightMeters) * session.config.unitsPerMeter;
            float upwardAcceleration = Mathf.Max(0.001f, session.config.riseAcceleration);
            float launchSpeed = Mathf.Sqrt(2f * upwardAcceleration * heightWorld);

            Vector2 v = body.linearVelocity;
            v.y = launchSpeed;
            body.linearVelocity = v;

            Grounded = false;
            SlowDescentActive = false;
            supportContactRemaining = 0f;
            coyoteRemaining = 0f;
            jumpBufferRemaining = 0f;
            landedRestStation = null;
        }

        public void ConfirmRestPlatformLanding(SisyRestStation station)
        {
            if (station == null) return;
            landedRestStation = station;
        }

        public void ClearRestPlatformLanding(SisyRestStation station)
        {
            if (landedRestStation == station)
                landedRestStation = null;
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
