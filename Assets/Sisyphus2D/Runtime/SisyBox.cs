using UnityEngine;

namespace Sisyphus2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class SisyBox : MonoBehaviour
    {
        public bool IsPinned { get; private set; }
        public int SpawnId { get; private set; }
        public bool IsActive { get; private set; }
        public float Lifetime { get; private set; }
        public float TimeAlive { get; private set; }
        public float WarningRemaining { get; private set; }
        public BoxCollider2D Hitbox { get; private set; }

        private Rigidbody2D body;
        private SpriteRenderer drawing;
        private SisySpawner owner;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Hitbox = GetComponent<BoxCollider2D>();
            drawing = GetComponent<SpriteRenderer>();
            SisyVisual.Setup(drawing, new Color(0.96f, 0.75f, 0.44f), 5);
        }

        public void Rent(SisySpawner spawner, int id, Vector2 location, float size, float degrees,
            Vector2 initialVelocity, float angularVelocity, float gravitationalAcceleration, float lifetime)
        {
            owner = spawner;
            SpawnId = id;
            IsActive = true;
            IsPinned = false;
            TimeAlive = 0f;
            WarningRemaining = 0f;
            Lifetime = lifetime;

            // Prepare the complete pose while inactive.  This prevents a newly-created box from
            // being visible/physical for an instant at the prefab origin near the ground.
            if (gameObject.activeSelf) gameObject.SetActive(false);
            transform.SetPositionAndRotation(new Vector3(location.x, location.y, 0f),
                Quaternion.Euler(0f, 0f, degrees));
            transform.localScale = new Vector3(size, size, 1f);

            body.simulated = false;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.position = location;
            body.rotation = degrees;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.gravityScale = gravitationalAcceleration / Mathf.Max(0.001f, Mathf.Abs(Physics2D.gravity.y));
            SisyVisual.Setup(drawing, new Color(0.96f, 0.75f, 0.44f), 5);
            drawing.color = new Color(0.96f, 0.75f, 0.44f);

            gameObject.SetActive(true);
            // Re-assert world-space pose after activation, then release the body into simulation.
            body.position = location;
            body.rotation = degrees;
            body.linearVelocity = initialVelocity;
            body.angularVelocity = angularVelocity;
            body.simulated = true;
        }

        // Called on player contact. Preserve the physical angle BEFORE and AFTER bodyType change.
        public void Pin()
        {
            if (!IsActive || IsPinned || owner == null) return;
            float capturedAngle = body.rotation;
            Vector2 capturedPosition = body.position;
            IsPinned = true;
            WarningRemaining = 0f;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.bodyType = RigidbodyType2D.Static;
            if ((body.position - capturedPosition).sqrMagnitude > 0.000001f)
                body.position = capturedPosition;
            if (Mathf.Abs(Mathf.DeltaAngle(body.rotation, capturedAngle)) > 0.001f)
                body.rotation = capturedAngle;
            drawing.color = new Color(0.40f, 0.82f, 0.68f);
            owner.NotifyPinned(this);
        }

        public void BeginWarning(float seconds)
        {
            if (IsPinned && WarningRemaining <= 0f) WarningRemaining = Mathf.Max(0.02f, seconds);
        }

        public void Tick(float dt, float cameraBottom, float terminalSpeed)
        {
            if (!IsActive) return;
            TimeAlive += dt;
            if (IsPinned)
            {
                if (WarningRemaining > 0f)
                {
                    WarningRemaining -= dt;
                    drawing.color = Mathf.FloorToInt(WarningRemaining * 15f) % 2 == 0
                        ? new Color(1f, 0.42f, 0.44f) : new Color(0.40f, 0.82f, 0.68f);
                    if (WarningRemaining <= 0f) owner.Recycle(this);
                }
                return;
            }
            // Rigidbody gravity runs in Physics2D; speed is clamped separately.
            Vector2 v = body.linearVelocity;
            if (v.y < -terminalSpeed) { v.y = -terminalSpeed; body.linearVelocity = v; }
            if (TimeAlive >= Lifetime || transform.position.y + transform.localScale.y < cameraBottom - 3f)
                owner.Recycle(this);
        }

        public void ReturnToPool()
        {
            if (!IsActive) return;
            IsActive = false;
            IsPinned = false;
            WarningRemaining = 0f;
            body.simulated = false;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            gameObject.SetActive(false);
        }

        void OnCollisionEnter2D(Collision2D other)
        {
            if (!IsActive || IsPinned || owner == null) return;

            // HTML prototype parity:
            // Ground contact does NOT recycle or pin a falling yellow box.
            // It remains a normal Dynamic Rigidbody2D, so Physics2D lets it land, bounce,
            // slide and rest on the floor until the player touches it or its lifetime expires.
            bool hitGround = (other.collider != null && other.collider.GetComponent<SisyGround>() != null)
                || (other.otherCollider != null && other.otherCollider.GetComponent<SisyGround>() != null);
            if (hitGround) return;

            // Only player contact converts the current physical pose into a pinned green platform.
            bool hitPlayer = (other.collider != null && other.collider.GetComponent<SisyPlayer>() != null)
                || (other.otherCollider != null && other.otherCollider.GetComponent<SisyPlayer>() != null);
            if (hitPlayer) Pin();
        }
    }
}
