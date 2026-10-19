using UnityEngine;

namespace Sisyphus2D
{
    // Stage 2: distant, VISUAL-ONLY stone ecology. No Rigidbody2D,
    // Collider2D, FallingPiece, gameplay RNG or spawning budget.
    // Each reused backdrop chunk gets a small deterministic falling /
    // settling / occasional partial collapse simulation.
    public sealed class SisyBackgroundStoneField : MonoBehaviour
    {
        public const int StoneCapacity = 7;
        private const int Columns = 3;
        private const float StackStep = 0.27f;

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
            public int column;
        }

        private readonly Stone[] stones = new Stone[StoneCapacity];
        private uint randomState;
        private float height;
        private float spawnCountdown;
        private float collapseCountdown;
        private Color baseColor;
        private int backgroundLayer;
        private bool initialized;
        private bool siteActive;

        public int SiteIndex { get; private set; }
        public int SiteSlot { get; private set; }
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
                ? new Color(0.49f, 0.56f, 0.58f, 0.19f)
                : new Color(0.57f, 0.61f, 0.60f, 0.24f);

            for (int i = 0; i < StoneCapacity; i++)
            {
                GameObject actor = new GameObject("Remote stone " + i);
                actor.transform.SetParent(transform, false);
                SpriteRenderer renderer = actor.AddComponent<SpriteRenderer>();
                // Always behind foreground platforms, walls and player.
                SisyPieceShape shape = (SisyPieceShape)(i % 4);
                SisyVisual.SetupPieceShape(renderer, shape, baseColor,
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

        // Called ONLY when a pooled scenery chunk is assigned a new absolute
        // height index. Sparse, alternating sites keep the sky uncrowded.
        public void Bind(int worldIndex, float segmentVisualHeight,
            float horizontalOffset, bool visible, int siteSlot = 0,
            float verticalOffset = 0f)
        {
            if (!initialized) return;
            if (!visible)
            {
                siteActive = false;
                HideAll();
                gameObject.SetActive(false);
                return;
            }

            SiteIndex = worldIndex;
            SiteSlot = siteSlot;
            height = Mathf.Max(3f, segmentVisualHeight);
            transform.localPosition = new Vector3(
                horizontalOffset, verticalOffset, 0f);
            // Distinct slots in the same chunk have independent timelines.
            randomState = Seed(worldIndex, backgroundLayer) ^
                (uint)(siteSlot + 1) * 2654435761u;
            if (randomState == 0u) randomState = 0xA341316Cu;
            spawnCountdown = 0.10f + NextFloat() * 0.80f;
            collapseCountdown = 11f + NextFloat() * 5f;
            CollapseEvents = 0;
            HideAll();
            siteActive = true;
            gameObject.SetActive(true);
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
            // camera teleport; never fast-forward thousands of rock events.
            float remaining = Mathf.Min(elapsed, 0.5f);
            while (remaining > 0f)
            {
                float dt = Mathf.Min(0.05f, remaining);
                Simulate(dt);
                remaining -= dt;
            }
        }

        private void Simulate(float dt)
        {
            float floor = -height * 0.36f;
            for (int i = 0; i < stones.Length; i++)
            {
                Stone stone = stones[i];
                switch (stone.state)
                {
                    case StoneState.Falling:
                        stone.velocity.y -= 0.72f * dt;
                        stone.position += stone.velocity * dt;
                        stone.angle += stone.spin * dt;
                        float top = floor + StackStep * CountSettledInColumn(stone.column);
                        if (stone.position.y <= top)
                        {
                            stone.position.y = top;
                            stone.velocity = Vector2.zero;
                            stone.state = StoneState.Settled;
                        }
                        break;
                    case StoneState.Collapsing:
                        stone.velocity.y -= 2.2f * dt;
                        stone.position += stone.velocity * dt;
                        stone.angle += stone.spin * dt;
                        stone.fade -= dt * 1.6f;
                        if (stone.fade <= 0f || stone.position.y < floor - 2.5f)
                        {
                            Retire(stone);
                            continue;
                        }
                        break;
                }
                if (stone.state != StoneState.Free)
                    Draw(stone);
            }

            spawnCountdown -= dt;
            if (spawnCountdown <= 0f)
            {
                Spawn();
                spawnCountdown += 1.05f + NextFloat() * 0.65f;
            }

            collapseCountdown -= dt;
            if (collapseCountdown <= 0f)
            {
                CollapseTop();
                collapseCountdown += 10f + NextFloat() * 5f;
            }
        }

        private int CountSettledInColumn(int column)
        {
            int count = 0;
            for (int i = 0; i < stones.Length; i++)
                if (stones[i].state == StoneState.Settled &&
                    stones[i].column == column)
                    count++;
            return count;
        }

        private void Spawn()
        {
            Stone free = null;
            for (int i = 0; i < stones.Length; i++)
                if (stones[i].state == StoneState.Free)
                {
                    free = stones[i];
                    break;
                }
            if (free == null) return;

            free.column = Mathf.Min(Columns - 1,
                Mathf.FloorToInt(NextFloat() * Columns));
            free.size = 0.12f + NextFloat() * 0.105f;
            free.angle = (NextFloat() - 0.5f) * 38f;
            free.spin = (NextFloat() - 0.5f) * 44f;
            free.fade = 1f;
            free.position = new Vector2(
                (free.column - (Columns - 1) * 0.5f) * 0.32f
                    + (NextFloat() - 0.5f) * 0.12f,
                height * (0.39f + NextFloat() * 0.13f));
            free.velocity = new Vector2(0f, -1.25f - NextFloat() * 0.65f);
            free.state = StoneState.Falling;
            free.renderer.enabled = true;
            Draw(free);
        }

        private void CollapseTop()
        {
            int tallestColumn = -1;
            int tallestCount = 0;
            for (int col = 0; col < Columns; col++)
            {
                int count = CountSettledInColumn(col);
                if (count > tallestCount)
                {
                    tallestCount = count;
                    tallestColumn = col;
                }
            }
            if (tallestColumn < 0) return;

            // Remove the two highest stones, not the entire structure.
            // Inactive pieces are reused in subsequent simulated rainfall.
            int removals = Mathf.Min(2, tallestCount);
            for (int n = 0; n < removals; n++)
            {
                Stone top = null;
                for (int i = 0; i < stones.Length; i++)
                {
                    Stone candidate = stones[i];
                    if (candidate.state == StoneState.Settled &&
                        candidate.column == tallestColumn &&
                        (top == null || candidate.position.y > top.position.y))
                        top = candidate;
                }
                if (top == null) break;
                top.state = StoneState.Collapsing;
                top.velocity = new Vector2(
                    (tallestColumn < Columns / 2 ? -1f : 1f) *
                    (0.70f + NextFloat() * 0.65f), 0.4f);
                top.spin = (NextFloat() - 0.5f) * 160f;
                top.fade = 1f;
            }
            CollapseEvents++;
        }

        private void Draw(Stone stone)
        {
            Transform t = stone.renderer.transform;
            t.localPosition = new Vector3(
                stone.position.x, stone.position.y, 0f);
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
