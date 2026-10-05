using UnityEngine;

namespace Sisyphus2D
{
    // Lightweight two-direction sprite animator for the current side-view climbing prototype.
    // PixelLab source art is imported as six horizontal strips under Resources/PlayerAnimation.
    [RequireComponent(typeof(Rigidbody2D), typeof(SisyPlayer))]
    public sealed class SisyPlayerAnimation : MonoBehaviour
    {
        public SisyPlayer player;
        public SpriteRenderer visual;

        [Header("Imported strip layout")]
        [Min(1)] public int frameWidth = 120;
        [Min(1)] public int frameHeight = 150;
        [Min(1f)] public float pixelsPerUnit = 140f;

        [Header("Playback")]
        [Min(1f)] public float idleFps = 7f;
        [Min(1f)] public float runFps = 12f;
        [Min(1f)] public float jumpFps = 12f;
        [Min(0.02f)] public float landingSeconds = 0.12f;

        private Rigidbody2D body;
        private Sprite[] idleEast;
        private Sprite[] idleWest;
        private Sprite[] jumpEast;
        private Sprite[] jumpWest;
        private Sprite[] runEast;
        private Sprite[] runWest;

        private bool artReady;
        private bool facingEast = true;
        private bool wasGrounded;
        private float stateTime;
        private VisualState state = VisualState.None;

        private enum VisualState
        {
            None,
            Idle,
            Run,
            Rise,
            Fall,
            Land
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
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.zero;
            visual.sortingOrder = 20;

            if (player != null && player.eye != null)
                player.eye.gameObject.SetActive(false);

            wasGrounded = true;
            SetState(VisualState.Idle);
            ApplyFrame(idleEast, 0);
        }

        void Update()
        {
            if (!artReady || player == null || body == null || visual == null) return;

            float horizontal = player.input != null
                ? player.input.Horizontal
                : body.linearVelocity.x;

            if (horizontal > 0.05f) facingEast = true;
            else if (horizontal < -0.05f) facingEast = false;

            bool grounded = player.Grounded;
            float verticalSpeed = player.VerticalSpeed;

            if (grounded)
            {
                if (!wasGrounded)
                    SetState(VisualState.Land);

                if (state == VisualState.Land)
                {
                    stateTime += Time.deltaTime;
                    PlayLanding();

                    if (stateTime >= landingSeconds)
                        SetState(Mathf.Abs(horizontal) > 0.05f
                            ? VisualState.Run
                            : VisualState.Idle);
                }
                else
                {
                    VisualState desired = Mathf.Abs(horizontal) > 0.05f
                        ? VisualState.Run
                        : VisualState.Idle;

                    if (state != desired)
                        SetState(desired);

                    stateTime += Time.deltaTime;
                    PlayGrounded();
                }
            }
            else
            {
                VisualState desired = verticalSpeed > 0.25f
                    ? VisualState.Rise
                    : VisualState.Fall;

                if (state != desired)
                    SetState(desired);

                stateTime += Time.deltaTime;
                PlayAirborne();
            }

            wasGrounded = grounded;
        }

        private void PlayGrounded()
        {
            Sprite[] frames = GetFacingFrames(state == VisualState.Run ? runEast : idleEast,
                state == VisualState.Run ? runWest : idleWest);

            float fps = state == VisualState.Run ? runFps : idleFps;
            int index = frames.Length > 0
                ? Mathf.FloorToInt(stateTime * fps) % frames.Length
                : 0;

            ApplyFrame(frames, index);
        }

        private void PlayAirborne()
        {
            Sprite[] frames = GetFacingFrames(jumpEast, jumpWest);
            if (!HasFrames(frames)) return;

            if (state == VisualState.Rise)
            {
                // PixelLab's full jump contains takeoff, apex, fall and landing.
                // During ascent we only consume its takeoff/apex portion.
                int lastRiseFrame = Mathf.Min(5, frames.Length - 1);
                int index = Mathf.Min(lastRiseFrame,
                    Mathf.FloorToInt(stateTime * jumpFps));
                ApplyFrame(frames, index);
                return;
            }

            // Hold a clear descending pose until real physics says the player landed.
            ApplyFrame(frames, Mathf.Min(6, frames.Length - 1));
        }

        private void PlayLanding()
        {
            Sprite[] frames = GetFacingFrames(jumpEast, jumpWest);
            if (!HasFrames(frames)) return;

            int first = Mathf.Min(7, frames.Length - 1);
            int last = Mathf.Min(8, frames.Length - 1);
            float t = landingSeconds > 0f
                ? Mathf.Clamp01(stateTime / landingSeconds)
                : 1f;

            ApplyFrame(frames, t < 0.5f ? first : last);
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
