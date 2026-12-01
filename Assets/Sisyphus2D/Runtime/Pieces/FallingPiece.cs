using UnityEngine;

namespace Sisyphus2D
{
    // Generic runtime object for every falling physical piece.
    // Shape is defined by whichever Collider2D is placed on the prefab.
    [RequireComponent(typeof(Rigidbody2D))]
    public class FallingPiece : MonoBehaviour
    {
        public bool IsPinned { get; private set; }
        public int SpawnId { get; private set; }
        public bool IsActive { get; private set; }
        public float Lifetime { get; private set; }
        public float TimeAlive { get; private set; }
        public float WarningRemaining { get; private set; }
        public bool IsCorrupted { get { return CorruptionRemaining > 0f; } }
        public float CorruptionRemaining { get; private set; }
        public Collider2D Hitbox { get; private set; }
        public SisyPieceShape Shape { get { return shape; } }
        public SisyPieceRole Role { get { return role; } }
        internal FallingPiece PoolSource { get; private set; }

        [Header("Piece identity")]
        public SisyPieceShape shape = SisyPieceShape.Square;
        public SisyPieceRole role = SisyPieceRole.Normal;

        [Tooltip("Optional. If empty, the first SpriteRenderer in this object or its children is used.")]
        public SpriteRenderer visual;

        protected Rigidbody2D Body { get; private set; }
        protected SpriteRenderer Drawing { get; private set; }

        private ISisyPieceOwner owner;
        private SisyPieceFeature[] features;
        private float corruptionDegreesPerSecond;
        private float corruptionDirection = 1f;

        protected virtual void Awake()
        {
            CacheRuntimeComponents();

            if (Hitbox == null)
            {
                Debug.LogError("Sisyphus: FallingPiece requires one Collider2D on the same GameObject.", this);
                enabled = false;
                return;
            }

            if (Drawing == null)
            {
                Debug.LogError("Sisyphus: FallingPiece requires a SpriteRenderer on itself or a child.", this);
                enabled = false;
                return;
            }

            SisyVisual.SetupPieceShape(Drawing, shape, new Color(0.96f, 0.75f, 0.44f), 5);
        }

        private void CacheRuntimeComponents()
        {
            Body = GetComponent<Rigidbody2D>();
            Hitbox = GetComponent<Collider2D>();
            Drawing = visual != null ? visual : GetComponentInChildren<SpriteRenderer>();
            features = GetComponents<SisyPieceFeature>();
        }

        public void Rent(ISisyPieceOwner spawner, FallingPiece poolSource, int id, Vector2 location, Vector2 localScale, float degrees,
            Vector2 initialVelocity, float angularVelocity, float gravitationalAcceleration, float lifetime)
        {
            CacheRuntimeComponents();
            owner = spawner;
            PoolSource = poolSource != null ? poolSource : this;
            SpawnId = id;
            IsActive = true;
            IsPinned = false;
            TimeAlive = 0f;
            WarningRemaining = 0f;
            CorruptionRemaining = 0f;
            corruptionDegreesPerSecond = 0f;
            corruptionDirection = 1f;
            Lifetime = lifetime;

            // Prepare the whole pose while inactive so pooled pieces never flash at the prefab origin.
            if (gameObject.activeSelf) gameObject.SetActive(false);
            transform.SetPositionAndRotation(new Vector3(location.x, location.y, 0f),
                Quaternion.Euler(0f, 0f, degrees));
            transform.localScale = new Vector3(localScale.x, localScale.y, 1f);

            Hitbox.enabled = true;
            Body.simulated = false;
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.position = location;
            Body.rotation = degrees;
            Body.linearVelocity = Vector2.zero;
            Body.angularVelocity = 0f;
            Body.gravityScale = gravitationalAcceleration / Mathf.Max(0.001f, Mathf.Abs(Physics2D.gravity.y));

            SisyVisual.SetupPieceShape(Drawing, shape, new Color(0.96f, 0.75f, 0.44f), 5);
            // The pixel atlas is selected by actual feature identity,
            // including the distinct rectangle sizes. Never overwrite an
            // authored prefab's non-procedural SpriteRenderer artwork.
            SisyPixelPieceArt.TryApply(this);
            // The full-image stretch renderer may have moved to a child to
            // decouple artwork dimensions from the physics collider.
            // Refresh Drawing immediately so all later tint/blink paths
            // address the visible renderer, including after pool reuse.
            CacheRuntimeComponents();
            // Stage 1: the common tint helper gives unpinned user sprites
            // a gentle warmth without overwriting their authored colors.
            SisyPixelPieceArt.SetTint(
                Drawing, new Color(0.96f, 0.75f, 0.44f));

            gameObject.SetActive(true);
            Body.position = location;
            Body.rotation = degrees;
            Body.linearVelocity = initialVelocity;
            Body.angularVelocity = angularVelocity;
            Body.simulated = true;

            for (int i = 0; i < features.Length; i++)
                if (features[i] != null) features[i].OnRented(this);
        }

        // Player contact freezes the current physical pose exactly as it is.
        public void Pin()
        {
            if (!IsActive || IsPinned || owner == null) return;

            float capturedAngle = Body.rotation;
            Vector2 capturedPosition = Body.position;
            IsPinned = true;
            WarningRemaining = 0f;

            Body.linearVelocity = Vector2.zero;
            Body.angularVelocity = 0f;
            Body.bodyType = RigidbodyType2D.Static;

            if ((Body.position - capturedPosition).sqrMagnitude > 0.000001f)
                Body.position = capturedPosition;
            if (Mathf.Abs(Mathf.DeltaAngle(Body.rotation, capturedAngle)) > 0.001f)
                Body.rotation = capturedAngle;

            SisyPixelPieceArt.SetTint(
                Drawing, new Color(0.40f, 0.82f, 0.68f));
            owner.NotifyPinned(this);

            for (int i = 0; i < features.Length; i++)
                if (features[i] != null) features[i].OnPinned(this);

            // Pinned-only outer silhouette: show after the feature applied
            // any custom pinned alpha (especially Phase / Bomb warnings).
            // Keep physics root and original SpriteRenderer unchanged.
            if (IsActive)
            {
                SisyPinnedEdgeVisual edge =
                    GetComponent<SisyPinnedEdgeVisual>();
                if (edge != null) edge.ShowPinned();

                // Only one pin activation per rental can trigger the
                // 0.12-second flash and five world-space pixel dust motes.
                SisyPiecePinFeedback feedback =
                    GetComponent<SisyPiecePinFeedback>();
                if (feedback != null) feedback.TriggerOnPin();
            }

            // Stage 1: SetTint above, and every feature's later SetTint,
            // resolve the pinned state through the same subtle cool tint.
            // Do not overwrite it with a separate normal-piece color here.
        }

        public void RotatePinned(float deltaDegrees)
        {
            if (!IsActive || !IsPinned || Body == null)
                return;

            Body.rotation = Mathf.Repeat(Body.rotation + deltaDegrees + 180f, 360f) - 180f;
        }

        public void SetPinnedKinematicVelocity(Vector2 velocity)
        {
            if (!IsActive || !IsPinned || Body == null)
                return;

            if (Body.bodyType != RigidbodyType2D.Kinematic)
                Body.bodyType = RigidbodyType2D.Kinematic;

            Body.linearVelocity = velocity;
            Body.angularVelocity = 0f;
        }

        public void SetPinnedPositionX(float x)
        {
            if (!IsActive || !IsPinned || Body == null)
                return;

            Vector2 position = Body.position;
            position.x = x;
            Body.position = position;
        }

        // A pinned piece remains pinned while a Repulsor slowly displaces its
        // physics pose. Static and Kinematic platforms both support positioning
        // without turning them back into falling Dynamic bodies.
        public void DisplacePinned(Vector2 delta)
        {
            if (!IsActive || !IsPinned || Body == null ||
                delta.sqrMagnitude <= 0f)
                return;

            Body.position += delta;
        }

        public void ApplyFallingVelocityDelta(Vector2 delta)
        {
            if (!IsActive || IsPinned || Body == null ||
                Body.bodyType != RigidbodyType2D.Dynamic)
                return;

            Body.linearVelocity += delta;
        }

        public void SetPinnedCollisionEnabled(bool enabled)
        {
            if (!IsActive || Hitbox == null)
                return;

            Hitbox.enabled = enabled;
        }

        public bool ApplyTemporaryCorruption(
            float durationSeconds,
            float degreesPerSecond)
        {
            if (!IsActive || !IsPinned || IsCorrupted)
                return false;

            CorruptionRemaining = Mathf.Max(0.1f, durationSeconds);
            corruptionDegreesPerSecond = Mathf.Max(1f, degreesPerSecond);

            int parity = SpawnId + Mathf.FloorToInt(TimeAlive * 10f);
            corruptionDirection = (parity & 1) == 0 ? -1f : 1f;
            return true;
        }

        public void BeginWarning(float seconds)
        {
            if (IsPinned && WarningRemaining <= 0f)
                WarningRemaining = Mathf.Max(0.02f, seconds);
        }

        public void Tick(float dt, float cameraBottom, float terminalSpeed)
        {
            if (!IsActive) return;
            TimeAlive += dt;

            for (int i = 0; i < features.Length; i++)
                if (features[i] != null) features[i].OnTick(this, dt);

            // A feature may recycle the piece during its tick (for example, an explosion).
            if (!IsActive)
                return;

            if (IsPinned)
            {
                if (CorruptionRemaining > 0f && dt > 0f)
                {
                    float step = Mathf.Min(dt, CorruptionRemaining);
                    RotatePinned(
                        corruptionDirection *
                        corruptionDegreesPerSecond *
                        step);

                    CorruptionRemaining = Mathf.Max(
                        0f,
                        CorruptionRemaining - dt);

                    if (CorruptionRemaining <= 0f)
                    {
                        corruptionDegreesPerSecond = 0f;
                        corruptionDirection = 1f;
                    }
                }

                if (WarningRemaining > 0f)
                {
                    WarningRemaining -= dt;
                    bool alertFrame =
                        Mathf.FloorToInt(WarningRemaining * 15f) % 2 == 0;
                    SisyPixelPieceArt.SetTint(Drawing, alertFrame
                        ? new Color(1f, 0.42f, 0.44f, 0.38f)
                        : new Color(0.40f, 0.82f, 0.68f));

                    if (WarningRemaining <= 0f)
                        owner.Recycle(this);
                }
                return;
            }

            Vector2 velocity = Body.linearVelocity;
            if (velocity.y < -terminalSpeed)
            {
                velocity.y = -terminalSpeed;
                Body.linearVelocity = velocity;
            }

            float lowerExtent = Hitbox != null ? Hitbox.bounds.extents.y : 0.5f;
            if (TimeAlive >= Lifetime || transform.position.y + lowerExtent < cameraBottom - 3f)
                owner.Recycle(this);
        }

        public void RecycleNow()
        {
            if (!IsActive || owner == null)
                return;

            owner.Recycle(this);
        }

        public void ReturnToPool()
        {
            if (!IsActive) return;

            // End the one-shot and clear its recycled dust first, before
            // any feature's OnReturnedToPool callback runs.
            SisyPiecePinFeedback feedback =
                GetComponent<SisyPiecePinFeedback>();
            if (feedback != null) feedback.ResetForPool();

            // Hide BEFORE any feature cleanup and re-rent: pooled sprites
            // must never briefly expose a stale pinned outline.
            SisyPinnedEdgeVisual pinnedEdge =
                GetComponent<SisyPinnedEdgeVisual>();
            if (pinnedEdge != null) pinnedEdge.HideForPool();

            for (int i = 0; i < features.Length; i++)
                if (features[i] != null) features[i].OnReturnedToPool(this);

            IsActive = false;
            IsPinned = false;
            WarningRemaining = 0f;
            CorruptionRemaining = 0f;
            corruptionDegreesPerSecond = 0f;
            corruptionDirection = 1f;
            if (Hitbox != null) Hitbox.enabled = true;
            // Unity 6 does not allow velocity writes on a Static body.
            // Pin already cleared its motion; dynamic/kinematic pieces still
            // need explicit cleanup before the next rental.
            if (Body.bodyType != RigidbodyType2D.Static)
            {
                Body.linearVelocity = Vector2.zero;
                Body.angularVelocity = 0f;
            }
            Body.simulated = false;
            gameObject.SetActive(false);
        }

    }
}
