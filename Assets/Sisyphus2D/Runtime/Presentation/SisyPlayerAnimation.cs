using UnityEngine;

namespace Sisyphus2D
{
    // Lightweight two-direction sprite animator for the current side-view climbing prototype.
    // PixelLab source art is imported as directional/action strips under Resources/PlayerAnimation.
    [RequireComponent(typeof(Rigidbody2D), typeof(SisyPlayer))]
    public sealed class SisyPlayerAnimation : MonoBehaviour
    {
        public SisyPlayer player;
        public SpriteRenderer visual;

        [Header("Imported strip layout")]
        [Min(1)] public int frameWidth = 180;
        [Min(1)] public int frameHeight = 180;
        [Min(1f)] public float pixelsPerUnit = 140f;

        [Header("Playback")]
        [Min(1f)] public float idleFps = 7f;
        [Min(1f)] public float runFps = 12f;
        [Range(0f, 89f)] public float maxRunSlopeAngle = 55f;

        [Header("Jump pose")]
        [Tooltip("PixelLab Jumping frame held for the entire airborne phase, Mario-style.")]
        [Range(0, 8)] public int airborneFrame = 3;

        [Header("Ability air poses")]
        [Min(1f)] public float slowDescentFps = 12f;
        [Range(0, 8)] public int slowDescentHoldFrame = 6;
        [Min(1f)] public float fastFallFps = 12f;
        [Range(0, 8)] public int fastFallHoldFrame = 6;

        private Rigidbody2D body;
        private Sprite[] idleEast;
        private Sprite[] idleWest;
        private Sprite[] jumpEast;
        private Sprite[] jumpWest;
        private Sprite[] runEast;
        private Sprite[] runWest;
        private Sprite[] slowDescentSouth;
        private Sprite[] fastFallEast;
        private Sprite[] fastFallWest;

        private bool artReady;
        private bool facingEast = true;
        private float stateTime;
        private VisualState state = VisualState.None;

        private enum VisualState
        {
            None,
            Idle,
            Run,
            Airborne,
            SlowDescent,
            FastFall
        }

        void Awake()
        {
            if (player == null) player = GetComponent<SisyPlayer>();
            body = GetComponent<Rigidbody2D>();
            if (visual == null && player != null) visual = player.visual;
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();

            idleEast = LoadStrip("PlayerAnimation/Idle_East");
            idleWest = LoadStrip("PlayerAnimation/Idle_West");
            jumpEast = LoadStrip("PlayerAnimation/Jump_East");
            jumpWest = LoadStrip("PlayerAnimation/Jump_West");
            runEast = LoadStrip("PlayerAnimation/Run_East");
            runWest = LoadStrip("PlayerAnimation/Run_West");
            slowDescentSouth = LoadStrip("PlayerAnimation/SlowDescent_South");
            fastFallEast = LoadStrip("PlayerAnimation/FastFall_East");
            fastFallWest = LoadStrip("PlayerAnimation/FastFall_West");

            artReady =
                HasFrames(idleEast) && HasFrames(idleWest) &&
                HasFrames(jumpEast) && HasFrames(jumpWest) &&
                HasFrames(runEast) && HasFrames(runWest);

            if (!artReady || visual == null)
            {
                enabled = false;
                return;
            }

            // Replace the white-box body without touching the gameplay collider.
            visual.color = Color.white;
            visual.flipX = false;
            visual.flipY = false;
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            visual.sortingOrder = 20;

            if (player != null && player.eye != null)
                player.eye.gameObject.SetActive(false);

            SetState(VisualState.Idle);
            ApplyFrame(idleEast, 0);
        }

        void Update()
        {
            if (!artReady || player == null || body == null || visual == null) return;

            float inputHorizontal = player.input != null
                ? player.input.Horizontal
                : 0f;
            float velocityHorizontal = body.linearVelocity.x;

            // Direction follows deliberate input first, then real horizontal movement.
            // This prevents one side from falling back to idle while the body is still moving.
            float facingSignal = Mathf.Abs(inputHorizontal) > 0.05f
                ? inputHorizontal
                : velocityHorizontal;

            if (facingSignal > 0.05f) facingEast = true;
            else if (facingSignal < -0.05f) facingEast = false;

            bool grounded = player.Grounded && player.HasWalkableFootContact(maxRunSlopeAngle);

            if (grounded)
            {
                // Horizontal input is authoritative for the run animation.
                // This guarantees A = dedicated Running West and D = dedicated Running East.
                bool inputRun = Mathf.Abs(inputHorizontal) > 0.05f;
                VisualState desired = inputRun
                    ? VisualState.Run
                    : VisualState.Idle;

                if (state != desired)
                    SetState(desired);

                stateTime += Time.deltaTime;

                if (state == VisualState.Run)
                {
                    Sprite[] runFrames;
                    if (inputHorizontal > 0.05f)
                        runFrames = runEast;
                    else if (inputHorizontal < -0.05f)
                        runFrames = runWest;
                    else
                        runFrames = velocityHorizontal >= 0f ? runEast : runWest;

                    float referenceSpeed = player.session != null &&
                        player.session.PlayerStats != null
                        ? Mathf.Max(0.01f, player.session.PlayerStats.RunSpeed)
                        : Mathf.Max(0.01f, Mathf.Abs(velocityHorizontal));

                    float cadence = runFps * Mathf.Clamp(
                        Mathf.Abs(velocityHorizontal) / referenceSpeed,
                        0.35f,
                        1.25f);

                    PlayLoop(runFrames, cadence);
                }
                else
                {
                    PlayLoop(facingEast ? idleEast : idleWest, idleFps);
                }
            }
            else
            {
                bool hasFastFallArt = HasFrames(fastFallEast) && HasFrames(fastFallWest);
                bool hasSlowDescentArt = HasFrames(slowDescentSouth);

                VisualState desired =
                    player.FastFallActive && hasFastFallArt
                        ? VisualState.FastFall
                        : player.SlowDescentActive && hasSlowDescentArt
                            ? VisualState.SlowDescent
                            : VisualState.Airborne;

                if (state != desired)
                    SetState(desired);

                stateTime += Time.deltaTime;

                switch (state)
                {
                    case VisualState.SlowDescent:
                        // Play the approach into the spread-arm pose once, then hold it
                        // for as long as slow descent remains active.
                        PlayOnceAndHold(
                            slowDescentSouth,
                            slowDescentFps,
                            slowDescentHoldFrame);
                        break;

                    case VisualState.FastFall:
                        // Preserve true East/West art. Do not flip one side.
                        PlayOnceAndHold(
                            GetFacingFrames(fastFallEast, fastFallWest),
                            fastFallFps,
                            fastFallHoldFrame);
                        break;

                    default:
                        // Classic platformer logic: one stable airborne pose.
                        // Physics controls the arc; the sprite does not flap through a jump cycle.
                        ApplyFrame(
                            GetFacingFrames(jumpEast, jumpWest),
                            airborneFrame);
                        break;
                }
            }

        }

        private void PlayLoop(Sprite[] frames, float fps)
        {
            if (!HasFrames(frames)) return;

            int index = Mathf.FloorToInt(stateTime * fps) % frames.Length;
            ApplyFrame(frames, index);
        }

        private void PlayOnceAndHold(Sprite[] frames, float fps, int holdFrame)
        {
            if (!HasFrames(frames)) return;

            int last = Mathf.Clamp(holdFrame, 0, frames.Length - 1);
            int index = Mathf.Min(
                Mathf.FloorToInt(stateTime * Mathf.Max(1f, fps)),
                last);
            ApplyFrame(frames, index);
        }

        private Sprite[] GetFacingFrames(Sprite[] east, Sprite[] west)
        {
            return facingEast ? east : west;
        }

        private void SetState(VisualState next)
        {
            state = next;
            stateTime = 0f;
        }

        private void ApplyFrame(Sprite[] frames, int index)
        {
            if (!HasFrames(frames)) return;
            visual.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }

        private Sprite[] LoadStrip(string resourcePath)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null || frameWidth <= 0 || frameHeight <= 0) return null;
            if (texture.height < frameHeight || texture.width < frameWidth) return null;

            int count = texture.width / frameWidth;
            if (count <= 0) return null;

            Sprite[] frames = new Sprite[count];

            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(
                    texture,
                    new Rect(i * frameWidth, 0f, frameWidth, frameHeight),
                    new Vector2(0.5f, 0.5f),
                    pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect);
                frames[i].name = resourcePath.Replace('/', '_') + "_" + i.ToString("00");
            }

            return frames;
        }

        private static bool HasFrames(Sprite[] frames)
        {
            return frames != null && frames.Length > 0;
        }

        void OnDestroy()
        {
            DestroyFrames(idleEast);
            DestroyFrames(idleWest);
            DestroyFrames(jumpEast);
            DestroyFrames(jumpWest);
            DestroyFrames(runEast);
            DestroyFrames(runWest);
            DestroyFrames(slowDescentSouth);
            DestroyFrames(fastFallEast);
            DestroyFrames(fastFallWest);
        }

        private static void DestroyFrames(Sprite[] frames)
        {
            if (frames == null) return;

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    Destroy(frames[i]);
            }
        }
    }
}
