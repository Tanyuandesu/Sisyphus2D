using UnityEngine;

namespace Sisyphus2D
{
    // Lightweight pooled visuals for Magnet/Repulsor anchors: a world-radius
    // indicator, inward-moving motes or a single expanding pulse ring.
    // No colliders or extra gameplay objects are created.
    public sealed class SisyRadialFieldVisuals : MonoBehaviour
    {
        private const int RingSegments = 64;
        private const int MoteCount = 12;
        private const float ShockwaveSeconds = 0.48f;
        private const float MagnetSweepSeconds = 1.4f;

        private static Material sharedLineMaterial;

        private LineRenderer radiusRing;
        private LineRenderer shockwaveRing;
        private TextMesh radiusLabel;
        private Renderer radiusLabelRenderer;
        private readonly SpriteRenderer[] motes = new SpriteRenderer[MoteCount];

        private float radius;
        private float previewMinRadius;
        private float previewMaxRadius;
        private float previewPhase;
        private bool previewing;
        private float shockwaveElapsed = ShockwaveSeconds;
        private float magnetSweepElapsed;
        private bool isMagnet;
        private bool activeField;

        public bool IsVisible { get { return activeField; } }
        public float DisplayRadius { get { return radius; } }
        public bool IsMagnet { get { return isMagnet; } }
        public bool IsPreviewing { get { return activeField && previewing; } }
        public string RevealedRadiusText
        {
            get { return activeField && !previewing && radiusLabel != null
                ? radiusLabel.text : string.Empty; }
        }

        // A falling anchor reveals no real radius. Its range indicator
        // oscillates between the configured bounds, but the actual radius
        // is independently rolled by the feature ONLY when it gets pinned.
        public void Preview(FallingPiece piece, float minRadius,
            float maxRadius, bool magnet)
        {
            if (piece == null) return;
            previewMinRadius = Mathf.Max(0.1f, Mathf.Min(minRadius, maxRadius));
            previewMaxRadius = Mathf.Max(previewMinRadius,
                Mathf.Max(minRadius, maxRadius));
            previewPhase = 0f;
            radius = (previewMinRadius + previewMaxRadius) * 0.5f;
            isMagnet = magnet;
            previewing = true;
            activeField = true;
            shockwaveElapsed = ShockwaveSeconds;
            EnsureVisuals();

            radiusRing.enabled = true;
            shockwaveRing.enabled = false;
            Color tint = magnet
                ? new Color(0.48f, 1f, 0.55f, 0.33f)
                : new Color(1f, 0.92f, 0.30f, 0.33f);
            radiusRing.startColor = tint;
            radiusRing.endColor = tint;
            if (radiusLabelRenderer != null) radiusLabelRenderer.enabled = false;
            for (int i = 0; i < MoteCount; i++)
                if (motes[i] != null) motes[i].enabled = false;

            Tick(piece, 0f);
        }

        public void Show(FallingPiece piece, float worldRadius, bool magnet)
        {
            if (piece == null) return;

            radius = Mathf.Max(0.1f, worldRadius);
            isMagnet = magnet;
            previewing = false;
            shockwaveElapsed = ShockwaveSeconds;
            magnetSweepElapsed = 0f;
            EnsureVisuals();

            activeField = true;
            radiusRing.enabled = true;
            // Both types share the SAME constant-radius indicator and the
            // same animated ring renderer. Magnet sweeps inward continuously;
            // Repulsor expands outward only on a pulse.
            shockwaveRing.enabled = isMagnet;

            Color tint = isMagnet
                ? new Color(0.48f, 1f, 0.55f, 0.58f)
                : new Color(1f, 0.92f, 0.30f, 0.58f);
            radiusRing.startColor = tint;
            radiusRing.endColor = tint;

            // The exact radius is revealed only once the physical field locks.
            if (radiusLabel != null)
            {
                radiusLabel.text = radius.ToString("0.0") + "m";
                radiusLabel.color = isMagnet
                    ? new Color(0.72f, 1f, 0.76f)
                    : new Color(1f, 0.97f, 0.59f);
            }
            if (radiusLabelRenderer != null) radiusLabelRenderer.enabled = true;

            for (int i = 0; i < MoteCount; i++)
            {
                if (motes[i] != null)
                    motes[i].enabled = isMagnet;
            }

            Tick(piece, 0f);
        }

        public void Pulse()
        {
            if (!activeField || isMagnet || shockwaveRing == null) return;
            shockwaveElapsed = 0f;
            shockwaveRing.enabled = true;
        }

        public void Tick(FallingPiece piece, float dt)
        {
            if (!activeField || piece == null)
                return;

            Vector2 center = piece.Hitbox != null
                ? (Vector2)piece.Hitbox.bounds.center
                : (Vector2)piece.transform.position;

            if (previewing)
            {
                previewPhase += Mathf.Max(0f, dt) * 2.8f;
                float t = 0.5f + 0.5f * Mathf.Sin(previewPhase);
                radius = Mathf.Lerp(previewMinRadius, previewMaxRadius, t);
                DrawRing(radiusRing, center, radius);
                return;
            }

            if (!piece.IsPinned) return;
            DrawRing(radiusRing, center, radius);
            if (radiusLabel != null)
                radiusLabel.transform.position =
                    new Vector3(center.x, center.y + 0.90f, -0.31f);

            if (isMagnet)
            {
                // Repeat a visible inward sweep inside the exact gameplay
                // radius, using the same animated circle as Repulsor's wave.
                magnetSweepElapsed = Mathf.Repeat(
                    magnetSweepElapsed + Mathf.Max(0f, dt),
                    MagnetSweepSeconds);
                float sweep = magnetSweepElapsed / MagnetSweepSeconds;
                DrawRing(shockwaveRing, center,
                    Mathf.Lerp(radius, 0.22f, sweep));
                Color sweepColor = new Color(0.52f, 1f, 0.62f,
                    0.75f * (1f - sweep));
                shockwaveRing.startColor = sweepColor;
                shockwaveRing.endColor = sweepColor;

                // Reusable sprites travel inward to visibly show field direction.
                for (int i = 0; i < MoteCount; i++)
                {
                    SpriteRenderer mote = motes[i];
                    if (mote == null) continue;

                    float phase = Mathf.Repeat(Time.time * 0.36f +
                        (float)i / MoteCount, 1f);
                    float angle = i * 2.39996323f + Time.time * 0.12f;
                    float d = radius * Mathf.Lerp(0.92f, 0.12f, phase);
                    mote.transform.position = new Vector3(
                        center.x + Mathf.Cos(angle) * d,
                        center.y + Mathf.Sin(angle) * d,
                        -0.24f);
                    float sx = Mathf.Max(0.01f,
                        Mathf.Abs(transform.lossyScale.x));
                    float sy = Mathf.Max(0.01f,
                        Mathf.Abs(transform.lossyScale.y));
                    mote.transform.localScale =
                        new Vector3(0.10f / sx, 0.10f / sy, 1f);
                    mote.color = new Color(0.66f, 1f, 0.73f,
                        Mathf.Lerp(0.18f, 0.92f, phase));
                }
            }
            else if (shockwaveRing != null && shockwaveRing.enabled)
            {
                shockwaveElapsed += Mathf.Max(0f, dt);
                float t = Mathf.Clamp01(shockwaveElapsed / ShockwaveSeconds);
                DrawRing(shockwaveRing, center,
                    Mathf.Lerp(0.22f, radius, t));
                Color waveColor = new Color(1f, 1f, 0.69f,
                    0.84f * (1f - t));
                shockwaveRing.startColor = waveColor;
                shockwaveRing.endColor = waveColor;

                if (t >= 1f)
                    shockwaveRing.enabled = false;
            }
        }

        public void Hide()
        {
            activeField = false;
            previewing = false;
            shockwaveElapsed = ShockwaveSeconds;
            magnetSweepElapsed = 0f;
            if (radiusRing != null) radiusRing.enabled = false;
            if (shockwaveRing != null) shockwaveRing.enabled = false;
            if (radiusLabelRenderer != null) radiusLabelRenderer.enabled = false;
            for (int i = 0; i < MoteCount; i++)
                if (motes[i] != null) motes[i].enabled = false;
        }

        private void EnsureVisuals()
        {
            if (radiusRing != null) return;

            radiusRing = CreateRing("Field / Range", 0.045f);
            shockwaveRing = CreateRing("Field / Shockwave", 0.12f);
            shockwaveRing.enabled = false;

            GameObject labelObject = new GameObject("Field / Radius label");
            labelObject.transform.SetParent(transform, false);
            radiusLabel = labelObject.AddComponent<TextMesh>();
            radiusLabel.anchor = TextAnchor.MiddleCenter;
            radiusLabel.alignment = TextAlignment.Center;
            radiusLabel.fontSize = 48;
            radiusLabel.characterSize = 0.09f;
            radiusLabel.text = string.Empty;
            radiusLabelRenderer = radiusLabel.GetComponent<Renderer>();
            if (radiusLabelRenderer != null)
            {
                radiusLabelRenderer.sortingOrder = 12;
                radiusLabelRenderer.enabled = false;
            }

            for (int i = 0; i < MoteCount; i++)
            {
                GameObject dot = new GameObject("Field / Inward mote " + i);
                dot.transform.SetParent(transform, false);
                SpriteRenderer sr = dot.AddComponent<SpriteRenderer>();
                sr.sprite = SisyVisual.Square;
                sr.sortingOrder = 10;
                sr.enabled = false;
                motes[i] = sr;
            }
        }

        private LineRenderer CreateRing(string name, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = 9;
            lr.numCornerVertices = 0;
            lr.numCapVertices = 0;

            if (sharedLineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null) sharedLineMaterial = new Material(shader);
            }
            if (sharedLineMaterial != null)
                lr.sharedMaterial = sharedLineMaterial;

            return lr;
        }

        private static void DrawRing(LineRenderer line,
            Vector2 center, float worldRadius)
        {
            if (line == null) return;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = (2f * Mathf.PI * i) / RingSegments;
                line.SetPosition(i, new Vector3(
                    center.x + Mathf.Cos(a) * worldRadius,
                    center.y + Mathf.Sin(a) * worldRadius, -0.23f));
            }
        }

        void OnDisable() { Hide(); }
    }
}
