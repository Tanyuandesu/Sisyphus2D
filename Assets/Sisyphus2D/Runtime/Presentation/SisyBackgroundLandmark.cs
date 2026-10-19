using System.Collections.Generic;
using UnityEngine;

namespace Sisyphus2D
{
    // Stage 3: stable landmarks spanning real game HEIGHT, not a slideshow of
    // screen-locked backdrops. All pieces are simple sprites: no physics or
    // background texture required. Later art can replace these silhouettes.
    public sealed class SisyBackgroundLandmark : MonoBehaviour
    {
        public enum LandmarkStyle
        {
            BuriedColonnade,
            BrokenViaduct,
            SilentBelfry,
            WindGate,
            HangingButtresses,
            ShatteredHalo,
            SummitNeedles,
            SummitBridge
        }

        public struct LandmarkSpec
        {
            public readonly string name;
            public readonly int depthLayer;
            public readonly float bottomMeters;
            public readonly float topMeters;
            public readonly float horizontal;
            public readonly LandmarkStyle style;

            public LandmarkSpec(string title, int layer, float bottom,
                float top, float horizontalPosition, LandmarkStyle shape)
            {
                name = title;
                depthLayer = layer;
                bottomMeters = bottom;
                topMeters = top;
                horizontal = horizontalPosition;
                style = shape;
            }
        }

        // Deliberate overlapping ranges. Their actual positions are tied to
        // absolute world heights, so 50m rest stops NEVER swap a whole image.
        // A few silhouettes continue beyond 300m: the game can finish, but
        // the distant world does not abruptly end there.
        private static readonly LandmarkSpec[] route =
        {
            new LandmarkSpec("01 / Buried colonnade", 0, -18f, 87f,
                -0.42f, LandmarkStyle.BuriedColonnade),
            new LandmarkSpec("02 / Fractured skybridge", 2, 38f, 105f,
                0.42f, LandmarkStyle.BrokenViaduct),
            new LandmarkSpec("03 / Silent belfry", 1, 80f, 158f,
                -0.58f, LandmarkStyle.SilentBelfry),
            new LandmarkSpec("04 / Wind gate above the clouds", 0,
                115f, 230f, 0.28f, LandmarkStyle.WindGate),
            new LandmarkSpec("05 / Suspended buttresses", 2, 163f, 237f,
                -0.43f, LandmarkStyle.HangingButtresses),
            new LandmarkSpec("06 / Shattered halo", 1, 204f, 280f,
                0.34f, LandmarkStyle.ShatteredHalo),
            new LandmarkSpec("07 / Summit needles", 0, 246f, 346f,
                -0.10f, LandmarkStyle.SummitNeedles),
            new LandmarkSpec("08 / Bridges past the summit", 1,
                271f, 332f, -0.43f, LandmarkStyle.SummitBridge)
        };

        private readonly List<SpriteRenderer> renderers =
            new List<SpriteRenderer>(24);
        private readonly List<Color> baseColors = new List<Color>(24);

        private LandmarkSpec spec;
        private float depthFactor;
        private float heightUnits;
        private float visualWidth;
        private float visualHeight;
        private float centerWorldHeight;
        private bool constructed;
        private bool shown;
        private float appliedOpacity = -1f;

        public static int RouteCount { get { return route.Length; } }
        public static LandmarkSpec RouteAt(int index) { return route[index]; }
        public LandmarkSpec Definition { get { return spec; } }
        public float DepthFactor { get { return depthFactor; } }
        public float CenterWorldHeight { get { return centerWorldHeight; } }
        public float ProjectedHeight { get { return visualHeight; } }
        public int GeometryCount { get { return renderers.Count; } }
        public bool IsShown { get { return shown; } }

        public static bool CoversHeight(LandmarkSpec definition, float meters)
        {
            return meters >= definition.bottomMeters &&
                meters <= definition.topMeters;
        }

        public void Configure(LandmarkSpec definition,
            Camera camera, float unitsPerMeter, float factor)
        {
            if (constructed || camera == null) return;
            spec = definition;
            heightUnits = Mathf.Max(0.01f, unitsPerMeter);
            depthFactor = Mathf.Clamp(factor, 0.01f, 0.95f);
            visualHeight = Mathf.Max(0.1f,
                (spec.topMeters - spec.bottomMeters) *
                heightUnits * depthFactor);
            visualWidth = Mathf.Clamp(
                camera.orthographicSize * camera.aspect * 0.82f,
                5f, 10f);
            centerWorldHeight = (spec.topMeters + spec.bottomMeters) *
                0.5f * heightUnits;

            // Its parent is the same parallax layer as the Stage 1 ruins:
            // layer.position = camera * (1 - depth).
            // World Y is the one and only game-height coordinate.
            transform.localPosition = new Vector3(
                spec.horizontal * camera.orthographicSize * camera.aspect,
                centerWorldHeight * depthFactor, 0f);

            BuildSilhouette();
            constructed = true;
            shown = false;
            // Do not render any out-of-view landmark before the first
            // director refresh, including during scene bootstrapping.
            gameObject.SetActive(false);
            UpdateForCamera(Vector2.zero, camera.orthographicSize,
                false, 1f);
        }

        public static float ProjectedCenter(float centerY,
            float cameraY, float factor)
        {
            return cameraY * (1f - Mathf.Clamp01(factor)) +
                centerY * Mathf.Clamp01(factor);
        }

        public static bool OverlapsView(float centerWorldY,
            float spanWorldY, float cameraY, float factor,
            float halfViewHeight)
        {
            float center = ProjectedCenter(centerWorldY, cameraY, factor);
            float halfSpan = Mathf.Max(0f, spanWorldY) *
                Mathf.Clamp01(factor) * 0.5f;
            // Culling only happens well OUTSIDE the visible bounds.
            return center + halfSpan + 2f >= cameraY - halfViewHeight &&
                center - halfSpan - 2f <= cameraY + halfViewHeight;
        }

        public void UpdateForCamera(Vector2 cameraXY,
            float halfViewHeight, bool enabled, float opacity)
        {
            if (!constructed) return;
            bool visible = enabled && OverlapsView(
                centerWorldHeight,
                (spec.topMeters - spec.bottomMeters) * heightUnits,
                cameraXY.y, depthFactor, halfViewHeight);
            if (shown != visible)
            {
                shown = visible;
                gameObject.SetActive(visible);
            }

            float alpha = Mathf.Clamp01(opacity);
            if (Mathf.Approximately(appliedOpacity, alpha)) return;
            appliedOpacity = alpha;
            for (int i = 0; i < renderers.Count; i++)
            {
                Color c = baseColors[i];
                c.a *= alpha;
                renderers[i].color = c;
            }
        }

        private Color SilhouetteColor()
        {
            switch (spec.depthLayer)
            {
                case 0:
                    return new Color(0.48f, 0.57f, 0.62f, 0.24f);
                case 1:
                    return new Color(0.43f, 0.53f, 0.55f, 0.28f);
                default:
                    return new Color(0.44f, 0.50f, 0.51f, 0.20f);
            }
        }

        // x/y/w/h are normalized against the landmark's projected width
        // and height. Gaps are intentional: the structure never paints an
        // opaque wall over the interactive game.
        private void Block(float x, float y, float width, float height,
            float rotation = 0f, float brightness = 1f,
            SisyPieceShape shape = SisyPieceShape.Square)
        {
            GameObject go = new GameObject("Stone silhouette");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(
                x * visualWidth, y * visualHeight, 0f);
            go.transform.localRotation =
                Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = new Vector3(
                Mathf.Max(0.035f, width * visualWidth),
                Mathf.Max(0.035f, height * visualHeight), 1f);

            int sorting = spec.depthLayer == 0 ? -96 :
                spec.depthLayer == 1 ? -72 : -47;
            Color c = SilhouetteColor();
            c.a *= Mathf.Clamp(brightness, 0.25f, 1.2f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (shape == SisyPieceShape.Square)
                SisyVisual.Setup(sr, c, sorting);
            else
                SisyVisual.SetupPieceShape(sr, shape, c, sorting);
            sr.color = c;
            renderers.Add(sr);
            baseColors.Add(c);
        }

        private void Arc(float radiusX, float radiusY,
            int pieces, int missingFrom, int missingTo)
        {
            for (int i = 0; i < pieces; i++)
            {
                if (i >= missingFrom && i <= missingTo) continue;
                float angle = (i + 0.5f) * 360f / pieces;
                float radians = angle * Mathf.Deg2Rad;
                Block(Mathf.Cos(radians) * radiusX,
                    Mathf.Sin(radians) * radiusY,
                    radiusX * 5.5f / pieces, 0.035f,
                    angle + 90f, 0.82f);
            }
        }

        private void BuildSilhouette()
        {
            switch (spec.style)
            {
                case LandmarkStyle.BuriedColonnade:
                    Block(0f, -0.46f, 1.04f, 0.06f);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = (i - 2f) * 0.22f;
                        Block(x, -0.12f, 0.065f, 0.61f,
                            i == 0 ? -3f : i == 4 ? 3f : 0f,
                            i == 2 ? 0.88f : 0.72f);
                        Block(x, 0.22f, 0.13f, 0.042f);
                    }
                    Block(-0.08f, 0.31f, 0.89f, 0.055f, -2f);
                    Block(0.30f, 0.39f, 0.31f, 0.04f, 9f, 0.8f);
                    break;

                case LandmarkStyle.BrokenViaduct:
                    for (int i = 0; i < 6; i++)
                    {
                        if (i == 3) continue;
                        float x = (i - 2.6f) * 0.20f;
                        Block(x, 0.16f + 0.025f * i,
                            0.18f, 0.036f, (i - 2) * 2.5f);
                    }
                    for (int i = 0; i < 3; i++)
                        Block((i - 1.2f) * 0.33f, -0.24f,
                            0.044f, 0.54f, i == 2 ? 6f : -2f, 0.73f);
                    Block(0.32f, -0.43f, 0.38f, 0.026f, -9f);
                    break;

                case LandmarkStyle.SilentBelfry:
                    Block(-0.21f, -0.08f, 0.11f, 0.76f);
                    Block(0.21f, -0.08f, 0.11f, 0.76f);
                    Block(0f, -0.46f, 0.67f, 0.055f);
                    Block(0f, 0.29f, 0.62f, 0.043f);
                    Block(0f, 0.40f, 0.75f, 0.07f, 0f, 0.85f);
                    Block(0f, 0.49f, 0.39f, 0.10f, 0f, 0.76f,
                        SisyPieceShape.Triangle);
                    Block(0f, 0.04f, 0.16f, 0.055f, 0f, 0.65f);
                    break;

                case LandmarkStyle.WindGate:
                    Block(-0.47f, -0.19f, 0.07f, 0.66f, -4f, 0.72f);
                    Block(0.47f, -0.19f, 0.07f, 0.66f, 5f, 0.72f);
                    Arc(0.49f, 0.35f, 15, 1, 3);
                    Block(0f, -0.45f, 0.71f, 0.026f, 1f, 0.65f);
                    break;

                case LandmarkStyle.HangingButtresses:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i - 1.5f) * 0.32f;
                        Block(x, -0.05f, 0.075f, 0.69f,
                            i % 2 == 0 ? -8f : 8f,
                            i == 1 ? 0.9f : 0.65f);
                    }
                    Block(-0.21f, 0.34f, 0.62f, 0.036f, -3f);
                    Block(0.27f, 0.41f, 0.43f, 0.031f, 9f);
                    Block(0.01f, -0.41f, 0.93f, 0.027f);
                    break;

                case LandmarkStyle.ShatteredHalo:
                    Arc(0.54f, 0.38f, 18, 3, 6);
                    Block(-0.20f, -0.42f, 0.032f, 0.35f, -13f, 0.7f);
                    Block(0.31f, -0.44f, 0.034f, 0.42f, 9f, 0.7f);
                    break;

                case LandmarkStyle.SummitNeedles:
                    for (int i = 0; i < 7; i++)
                    {
                        float x = (i - 3f) * 0.18f;
                        float h = 0.36f + (i % 3) * 0.16f;
                        Block(x, -0.49f + h * 0.5f, 0.050f, h,
                            (i - 3) * 2f, 0.5f + (i % 2) * 0.2f);
                        Block(x, -0.49f + h + 0.045f, 0.10f, 0.10f,
                            0f, 0.8f, SisyPieceShape.Triangle);
                    }
                    Block(0f, -0.49f, 1.0f, 0.026f, 0f, 0.68f);
                    break;

                case LandmarkStyle.SummitBridge:
                    for (int i = 0; i < 6; i++)
                    {
                        if (i == 2) continue;
                        float x = (i - 2.5f) * 0.23f;
                        Block(x, -0.06f + (i % 3) * 0.07f,
                            0.18f, 0.033f, (i - 2f) * 4f);
                    }
                    Block(-0.43f, -0.30f, 0.065f, 0.48f, -5f);
                    Block(0.38f, 0.08f, 0.065f, 0.54f, 6f);
                    break;
            }
        }
    }
}
