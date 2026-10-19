using UnityEngine;

namespace Sisyphus2D
{
    // Distant, VISUAL-ONLY stone rain. No Rigidbody2D, Collider2D,
    // FallingPiece, gameplay RNG or world-bottom simulation.
    //
    // Each visible parallax chunk owns a tiny deterministic object pool.
    // Stones are pre-distributed across the whole chunk, fall continuously,
    // and recycle above the chunk after leaving its lower edge. This makes
    // the background read as diffuse weather instead of local settlements.
    public sealed class SisyBackgroundStoneField : MonoBehaviour
    {
        public const int StoneCapacity = 14;
        // Keep the renderer pool size stable, but only animate ten stones.
        // 10 / 14 = 71.4%, i.e. roughly 30% less visible density.
        private const int ActiveStoneCount = 10;

        private const int HorizontalLanes = 7;
        private const int RespawnCandidateCount = 8;
        private const float TopSpawnMin = 0.54f;
        private const float TopSpawnMax = 0.62f;
        private const float BottomRecycle = -0.62f;
        // Let upward camera motion reinforce the sense of falling, but cap
        // the extra screen-space drop so a fast jump never becomes a snap.
        private const float MaxCameraAddedFallSpeed = 0.85f;

        // Settled / Collapsing are kept for API compatibility with earlier
        // tests/debug UI, but the diffuse field intentionally never uses them.
        public enum StoneState { Free, Falling, Settled, Collapsing }

        private sealed class Stone
        {
            public SpriteRenderer renderer;
            public StoneState state;
            public Vector2 position;
            public Vector2 velocity;
            public float angle;
            public float spin;
            public float size;
            public float fade;
            public int lane;
        }

        private readonly Stone[] stones = new Stone[StoneCapacity];
        private uint randomState;
        private float height;
        private float halfWidth;
        private Color baseColor;
        private int backgroundLayer;
        private bool initialized;
        private bool siteActive;
        // Visual-only Y compensation keeps the rain stable on screen while
        // the camera or a recycled parallax chunk moves underneath it.
        private float visualOffsetY;

        public int SiteIndex { get; private set; }
        public bool IsSiteActive { get { return siteActive; } }
        public int StoneRendererCount { get { return initialized ? stones.Length : 0; } }
        public int CollapseEvents { get; private set; }
        public int SettledCount { get { return CountState(StoneState.Settled); } }
        public int FallingCount { get { return CountState(StoneState.Falling); } }
        public int CollapsingCount { get { return CountState(StoneState.Collapsing); } }
        public int LiveCount { get { return StoneCapacity - CountState(StoneState.Free); } }

        public SpriteRenderer GetStoneRenderer(int index)
        {
            return initialized && index >= 0 && index < StoneCapacity
                ? stones[index].renderer : null;
        }

        public void Initialize(int depthLayer)
        {
            if (initialized) return;

            backgroundLayer = depthLayer;
            baseColor = depthLayer == 1
                ? new Color(0.49f, 0.56f, 0.58f, 0.25f)
                : new Color(0.57f, 0.61f, 0.60f, 0.32f);

            for (int i = 0; i < StoneCapacity; i++)
            {
                GameObject actor = new GameObject("Remote falling stone " + i);
                actor.transform.SetParent(transform, false);

                SpriteRenderer renderer = actor.AddComponent<SpriteRenderer>();
                SisyPieceShape shape = (SisyPieceShape)(i % 4);
                SisyVisual.SetupPieceShape(
                    renderer,
                    shape,
                    baseColor,
                    depthLayer == 1 ? -59 : -34);
                renderer.enabled = false;

                stones[i] = new Stone
                {
                    renderer = renderer,
                    state = StoneState.Free
                };
            }

            initialized = true;
            siteActive = false;
            gameObject.SetActive(false);
        }

        // The fourth argument is the horizontal half-extent of the diffuse
        // field, not a left/right cluster offset. When a pooled backdrop
        // chunk is rebound to another absolute height, preserve the existing
        // rain instead of rebuilding it in one frame.
        public void Bind(
            int worldIndex,
            float segmentVisualHeight,
            float horizontalHalfExtent,
            bool visible)
        {
            if (!initialized) return;

            if (!visible)
            {
                siteActive = false;
                HideAll();
                visualOffsetY = 0f;
                gameObject.SetActive(false);
                return;
            }

            float newHeight = Mathf.Max(3f, segmentVisualHeight);
            bool preserveRain = siteActive && gameObject.activeSelf;

            if (preserveRain)
            {
                // chunk.root has already moved to worldIndex * newHeight.
                // Cancel that discrete pooled-chunk jump so every stone keeps
                // the same apparent screen position.
                visualOffsetY -= (worldIndex - SiteIndex) * newHeight;
            }

            SiteIndex = worldIndex;
            height = newHeight;
            halfWidth = Mathf.Max(4f, horizontalHalfExtent);
            transform.localPosition = Vector3.zero;
            CollapseEvents = 0;

            if (preserveRain)
                return;

            randomState = Seed(worldIndex, backgroundLayer);
            visualOffsetY = 0f;
            HideAll();
            siteActive = true;
            gameObject.SetActive(true);
            PrefillDiffuseField();
        }

        // Stabilize vertical screen motion without making the rain look
        // frozen during a jump:
        // - camera moving DOWN would push the whole field UP, so cancel it;
        // - camera moving UP naturally pushes the field DOWN, which helps the
        //   falling read, but clamp that added drop to avoid collective snaps.
        public void CompensateCameraMotion(
            float cameraDeltaY,
            float parallaxFactor,
            float deltaTime)
        {
            if (!siteActive) return;

            float factor = Mathf.Clamp01(parallaxFactor);
            float rawScreenDelta = -factor * cameraDeltaY;

            float allowedScreenDelta;
            if (rawScreenDelta > 0f)
            {
                // Never let a descending camera make the stones rise.
                allowedScreenDelta = 0f;
            }
            else
            {
                // Preserve some natural downward parallax on ascent, but make
                // it continuous even when the player/camera moves very fast.
                float maxDrop = MaxCameraAddedFallSpeed *
                    Mathf.Max(0f, deltaTime);
                allowedScreenDelta = Mathf.Max(rawScreenDelta, -maxDrop);
            }

            visualOffsetY += allowedScreenDelta - rawScreenDelta;
        }

        public static uint Seed(int worldIndex, int layer)
        {
            unchecked
            {
                uint value = (uint)worldIndex * 747796405u
                    ^ (uint)(layer + 1) * 2891336453u ^ 0x9E3779B9u;
                return value == 0u ? 0xA341316Cu : value;
            }
        }

        private float NextFloat()
        {
            // Independent deterministic xorshift. NEVER touches Unity's
            // Random.state used by player-facing spawning.
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            return (randomState & 0xffffffu) / 16777216f;
        }

        private int CountState(StoneState state)
        {
            if (!initialized) return 0;

            int count = 0;
            for (int i = 0; i < stones.Length; i++)
                if (stones[i].state == state) count++;
            return count;
        }

        public void Step(float elapsed)
        {
            if (!siteActive || elapsed <= 0f) return;

            // Avoid giant simulation jumps when resuming a paused tab or
            // camera teleport.
            float remaining = Mathf.Min(elapsed, 0.5f);
            while (remaining > 0f)
            {
                float dt = Mathf.Min(0.05f, remaining);
                Simulate(dt);
                remaining -= dt;
            }
        }

        private void PrefillDiffuseField()
        {
            // Start already filled instead of waiting for a batch of rocks to
            // enter from one point. X is stratified; Y uses an irrational
            // sequence plus jitter so the stones do not form rows.
            const float golden = 0.61803398875f;

            for (int i = 0; i < ActiveStoneCount; i++)
            {
                Stone stone = stones[i];

                int lane = i % HorizontalLanes;
                float laneJitter = (NextFloat() - 0.5f) * 0.62f;
                float lane01 = (lane + 0.5f + laneJitter) / HorizontalLanes;

                float y01 = Mathf.Repeat(
                    (i + 0.5f) * golden + NextFloat() * 0.17f,
                    1f);

                stone.lane = lane;
                stone.position = new Vector2(
                    Mathf.Lerp(-halfWidth, halfWidth, lane01),
                    Mathf.Lerp(-height * 0.52f, height * 0.52f, y01));

                RandomizeMotion(stone, false);
                stone.fade = 1f;
                stone.state = StoneState.Falling;
                stone.renderer.enabled = true;
                Draw(stone);
            }
        }

        private void Simulate(float dt)
        {
            float bottom = height * BottomRecycle;

            for (int i = 0; i < ActiveStoneCount; i++)
            {
                Stone stone = stones[i];
                if (stone.state != StoneState.Falling)
                    continue;

                stone.position += stone.velocity * dt;
                stone.angle += stone.spin * dt;
                stone.fade = Mathf.MoveTowards(stone.fade, 1f, dt * 1.8f);

                // Horizontal movement is tiny and only breaks the vertical
                // regularity. Wrap beyond an overscanned field edge.
                float wrap = halfWidth * 1.06f;
                if (stone.position.x < -wrap)
                    stone.position.x = wrap;
                else if (stone.position.x > wrap)
                    stone.position.x = -wrap;

                if (stone.position.y + visualOffsetY < bottom)
                    RecycleAbove(stone);

                Draw(stone);
            }
        }

        private void RandomizeMotion(Stone stone, bool enteringFromTop)
        {
            float depthSpeed = backgroundLayer == 1 ? 0.72f : 0.98f;
            float speedVariation = 0.68f + NextFloat() * 0.64f;

            stone.velocity = new Vector2(
                (NextFloat() - 0.5f) * (backgroundLayer == 1 ? 0.10f : 0.16f),
                -depthSpeed * speedVariation);

            stone.size = backgroundLayer == 1
                ? 0.13f + NextFloat() * 0.16f
                : 0.18f + NextFloat() * 0.20f;

            stone.angle = (NextFloat() - 0.5f) * 70f;
            stone.spin = (NextFloat() - 0.5f)
                * (backgroundLayer == 1 ? 32f : 52f);

            if (enteringFromTop)
                stone.fade = 0f;
        }

        private void RecycleAbove(Stone stone)
        {
            float spawnDisplayY =
                height * Mathf.Lerp(TopSpawnMin, TopSpawnMax, NextFloat());

            stone.position = new Vector2(
                ChooseDiffuseRespawnX(),
                spawnDisplayY - visualOffsetY);

            stone.lane = LaneForX(stone.position.x);
            RandomizeMotion(stone, true);
            stone.state = StoneState.Falling;
            stone.renderer.enabled = true;
        }

        private float ChooseDiffuseRespawnX()
        {
            // Try several candidate positions and keep the one with the
            // greatest distance from stones already near the upper band.
            // This small best-candidate pass removes the "fungal colony"
            // clusters produced by pure random spawning.
            float bestX = 0f;
            float bestDistance = -1f;

            for (int attempt = 0; attempt < RespawnCandidateCount; attempt++)
            {
                int lane = Mathf.Min(
                    HorizontalLanes - 1,
                    Mathf.FloorToInt(NextFloat() * HorizontalLanes));

                float laneCenter =
                    ((lane + 0.5f) / HorizontalLanes) * 2f - 1f;
                float laneHalfWidth = 1f / HorizontalLanes;
                float normalizedX = laneCenter
                    + (NextFloat() - 0.5f) * laneHalfWidth * 1.25f;
                float candidateX = normalizedX * halfWidth;

                float nearest = halfWidth * 2f;
                for (int i = 0; i < ActiveStoneCount; i++)
                {
                    Stone other = stones[i];
                    if (other.state != StoneState.Falling
                        || other.position.y + visualOffsetY < height * 0.10f)
                        continue;

                    nearest = Mathf.Min(
                        nearest,
                        Mathf.Abs(candidateX - other.position.x));
                }

                if (nearest > bestDistance)
                {
                    bestDistance = nearest;
                    bestX = candidateX;
                }
            }

            return Mathf.Clamp(bestX, -halfWidth, halfWidth);
        }

        private int LaneForX(float x)
        {
            float normalized = Mathf.InverseLerp(-halfWidth, halfWidth, x);
            return Mathf.Clamp(
                Mathf.FloorToInt(normalized * HorizontalLanes),
                0,
                HorizontalLanes - 1);
        }

        private void Draw(Stone stone)
        {
            Transform t = stone.renderer.transform;
            t.localPosition = new Vector3(
                stone.position.x,
                stone.position.y + visualOffsetY,
                0f);
            t.localRotation = Quaternion.Euler(0f, 0f, stone.angle);
            t.localScale = new Vector3(stone.size, stone.size, 1f);

            Color color = baseColor;
            color.a *= Mathf.Clamp01(stone.fade);
            stone.renderer.color = color;
        }

        private void Retire(Stone stone)
        {
            stone.state = StoneState.Free;
            stone.renderer.enabled = false;
        }

        private void HideAll()
        {
            if (!initialized) return;

            for (int i = 0; i < stones.Length; i++)
                Retire(stones[i]);
        }
    }
}
