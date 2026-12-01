using UnityEngine;

namespace Sisyphus2D
{
    // Anti-cheese rule for repeated wall-jumping. Staying inside either side-wall
    // strip continuously for long enough summons a large fist from that wall and
    // launches the player toward the horizontal center of the world.
    public sealed class SisyWallCheesePunisher : MonoBehaviour
    {
        public SisyGameSession session;
        public SisyPlayer player;
        public Collider2D worldGround;

        public float WallSeconds { get; private set; }
        public int CurrentWallSide { get; private set; }
        public int LastPunchSide { get; private set; }
        public bool PunchActive { get; private set; }

        private float punchTime;
        private bool punchApplied;
        private GameObject fistRoot;
        private Vector3 fistStart;
        private Vector3 fistStrike;
        private float fistY;

        private const float ApproachSeconds = 0.20f;
        private const float HoldSeconds = 0.07f;
        private const float RetractSeconds = 0.28f;

        void Start()
        {
            ResolveReferences();
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f)
                return;

            ResolveReferences();

            if (session == null || player == null || session.config == null)
            {
                ResetTracking();
                return;
            }

            if (PunchActive)
            {
                TickPunch(dt);
                return;
            }

            if (!session.IsPlaying || session.IsResting)
            {
                ResetTracking();
                return;
            }

            int side = EvaluateWallSide();
            if (side == 0)
            {
                ResetTracking();
                return;
            }

            if (CurrentWallSide != side)
            {
                CurrentWallSide = side;
                WallSeconds = 0f;
            }

            WallSeconds += dt;
            if (WallSeconds + 0.0001f <
                Mathf.Max(0.1f, session.config.wallCheesePunishSeconds))
                return;

            BeginPunch(side);
        }

        private void ResolveReferences()
        {
            if (session == null)
                session = FindFirstObjectByType<SisyGameSession>();

            if (player == null && session != null)
                player = session.player;

            if (worldGround == null)
                worldGround = SisyWorldGeometry.FindGround();
        }

        private int EvaluateWallSide()
        {
            if (player == null || player.Hitbox == null || worldGround == null)
                return 0;

            Bounds playerBounds = player.Hitbox.bounds;
            Bounds worldBounds = worldGround.bounds;
            float nearDistance = Mathf.Max(
                0.05f,
                session.config.wallCheeseNearWallDistance);

            float leftGap = playerBounds.min.x - worldBounds.min.x;
            float rightGap = worldBounds.max.x - playerBounds.max.x;

            bool nearLeft = leftGap <= nearDistance;
            bool nearRight = rightGap <= nearDistance;

            if (nearLeft && nearRight)
                return leftGap <= rightGap ? -1 : 1;
            if (nearLeft)
                return -1;
            if (nearRight)
                return 1;
            return 0;
        }

        private void BeginPunch(int side)
        {
            PunchActive = true;
            LastPunchSide = side;
            CurrentWallSide = side;
            WallSeconds = 0f;
            punchTime = 0f;
            punchApplied = false;

            CreateFist(side);
        }

        private void TickPunch(float dt)
        {
            punchTime += dt;

            if (!punchApplied && punchTime >= ApproachSeconds)
            {
                ApplyPunch();
                punchApplied = true;
            }

            UpdateFistPose();

            if (punchTime <
                ApproachSeconds + HoldSeconds + RetractSeconds)
                return;

            DestroyFist();
            PunchActive = false;
            CurrentWallSide = 0;
            WallSeconds = 0f;
        }

        private void ApplyPunch()
        {
            if (player == null || session == null || session.config == null)
                return;

            float centerX = worldGround != null
                ? worldGround.bounds.center.x
                : 0f;

            player.PunchTowardWorldX(
                centerX,
                session.config.wallCheesePunchTravelSeconds,
                session.config.wallCheesePunchUpwardSpeed);
        }

        private void CreateFist(int side)
        {
            DestroyFist();

            float wallX;
            if (worldGround != null)
            {
                wallX = side < 0
                    ? worldGround.bounds.min.x
                    : worldGround.bounds.max.x;
            }
            else
            {
                float half = session != null && session.config != null
                    ? session.config.worldWidth * 0.5f
                    : 18f;
                wallX = side < 0 ? -half : half;
            }

            fistY = player != null ? player.transform.position.y + 0.05f : 0f;

            float outsideX = wallX + side * 3.4f;
            float strikeX = player != null
                ? player.transform.position.x + side * 0.85f
                : wallX - side * 0.85f;

            fistStart = new Vector3(outsideX, fistY, -1f);
            fistStrike = new Vector3(strikeX, fistY, -1f);

            fistRoot = new GameObject("ANTI-CHEESE FIST");
            fistRoot.transform.position = fistStart;
            fistRoot.transform.localScale =
                new Vector3(side < 0 ? 1f : -1f, 1f, 1f);

            CreateFistPart("Palm", fistRoot.transform,
                new Vector2(0f, 0f), new Vector2(1.85f, 1.45f),
                new Color(0.96f, 0.58f, 0.34f), 70);

            CreateFistPart("Knuckle 1", fistRoot.transform,
                new Vector2(0.62f, 0.67f), new Vector2(0.48f, 0.62f),
                new Color(1f, 0.68f, 0.42f), 71);
            CreateFistPart("Knuckle 2", fistRoot.transform,
                new Vector2(0.18f, 0.76f), new Vector2(0.48f, 0.68f),
                new Color(1f, 0.68f, 0.42f), 71);
            CreateFistPart("Knuckle 3", fistRoot.transform,
                new Vector2(-0.26f, 0.73f), new Vector2(0.48f, 0.64f),
                new Color(1f, 0.68f, 0.42f), 71);
            CreateFistPart("Knuckle 4", fistRoot.transform,
                new Vector2(-0.70f, 0.58f), new Vector2(0.44f, 0.52f),
                new Color(1f, 0.68f, 0.42f), 71);

            CreateFistPart("Thumb", fistRoot.transform,
                new Vector2(0.68f, -0.30f), new Vector2(0.52f, 0.82f),
                new Color(1f, 0.64f, 0.38f), 72);

            CreateFistPart("Wrist", fistRoot.transform,
                new Vector2(-1.28f, -0.08f), new Vector2(0.90f, 0.82f),
                new Color(0.88f, 0.42f, 0.26f), 69);
        }

        private void UpdateFistPose()
        {
            if (fistRoot == null)
                return;

            Vector3 position;
            if (punchTime < ApproachSeconds)
            {
                float t = Mathf.Clamp01(punchTime / ApproachSeconds);
                t = 1f - (1f - t) * (1f - t);
                position = Vector3.Lerp(fistStart, fistStrike, t);
            }
            else if (punchTime < ApproachSeconds + HoldSeconds)
            {
                position = fistStrike;
            }
            else
            {
                float t = Mathf.Clamp01(
                    (punchTime - ApproachSeconds - HoldSeconds) /
                    RetractSeconds);
                position = Vector3.Lerp(fistStrike, fistStart, t);
            }

            position.y = fistY;
            fistRoot.transform.position = position;
        }

        private static void CreateFistPart(
            string name,
            Transform parent,
            Vector2 localPosition,
            Vector2 scale,
            Color color,
            int sortingOrder)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            SisyVisual.Setup(renderer, color, sortingOrder);
        }

        private void ResetTracking()
        {
            CurrentWallSide = 0;
            WallSeconds = 0f;
        }

        private void DestroyFist()
        {
            if (fistRoot == null)
                return;

            Destroy(fistRoot);
            fistRoot = null;
        }

        void OnDisable()
        {
            DestroyFist();
            PunchActive = false;
            ResetTracking();
        }
    }
}
