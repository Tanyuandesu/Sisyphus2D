using UnityEngine;

namespace Sisyphus2D
{
    // Stage 2.5: a sparse, continuously distributed "dust of the world".
    // Screen coverage uses a deterministic grid in PARALLAX world space;
    // the particles are NOT a screen-locked rain overlay. Nothing collides,
    // spawns gameplay blocks or changes UnityEngine.Random state.
    public sealed class SisyBackgroundDriftLayer : MonoBehaviour
    {
        private Camera camera;
        private SpriteRenderer[] fragments;
        private int columns;
        private int rows;
        private int depth;
        private float factor;

        public int FragmentCount
        {
            get { return fragments != null ? fragments.Length : 0; }
        }

        public float DepthFactor { get { return factor; } }

        public SpriteRenderer GetFragment(int index)
        {
            return fragments != null && index >= 0 &&
                index < fragments.Length ? fragments[index] : null;
        }

        public void Initialize(Camera gameCamera, float depthFactor,
            int layer, int columnCount, int rowCount)
        {
            if (fragments != null) return;
            camera = gameCamera;
            depth = layer;
            factor = Mathf.Clamp(depthFactor, 0.01f, 0.95f);
            columns = Mathf.Max(1, columnCount);
            rows = Mathf.Max(1, rowCount);
            fragments = new SpriteRenderer[columns * rows];

            Color c = TintForDepth();
            for (int i = 0; i < fragments.Length; i++)
            {
                GameObject go = new GameObject("Airborne shard " + i);
                go.transform.SetParent(transform, false);
                SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
                SisyPieceShape shape = (i % 5 == 0)
                    ? SisyPieceShape.Triangle
                    : (i % 3 == 0 ? SisyPieceShape.Rectangle
                        : SisyPieceShape.Square);
                SisyVisual.SetupPieceShape(sprite, shape, c,
                    depth == 0 ? -89 : depth == 1 ? -64 : -39);
                fragments[i] = sprite;
            }
        }

        private Color TintForDepth()
        {
            if (depth == 0)
                return new Color(0.63f, 0.69f, 0.72f, 0.105f);
            if (depth == 1)
                return new Color(0.63f, 0.69f, 0.70f, 0.15f);
            return new Color(0.67f, 0.70f, 0.69f, 0.12f);
        }

        public static Vector2 ProjectLatticePoint(Vector2 cameraXY,
            float depthFactor, Vector2 projectedAnchor)
        {
            return SisyBackgroundDirector.CameraOffset(cameraXY,
                depthFactor) + projectedAnchor;
        }

        public static int LatticeIndex(float cameraCoordinate,
            float depthFactor, float spacing)
        {
            return Mathf.FloorToInt(
                cameraCoordinate * Mathf.Clamp01(depthFactor) /
                Mathf.Max(0.0001f, spacing));
        }

        private static float Noise(int cellX, int cellY, int layer, int salt)
        {
            unchecked
            {
                return SisyBackgroundDirector.Variation(
                    cellX * 7349 + cellY * 3037, layer + 13, salt);
            }
        }

        // Called after SisyCamera has updated. elapsed is world/game time,
        // not unscaled time, so Esc pause freezes the visual falling motion.
        public void Refresh(Vector2 cameraXY, float elapsed)
        {
            if (camera == null || fragments == null) return;

            float viewW = camera.orthographicSize * 2f * camera.aspect;
            float viewH = camera.orthographicSize * 2f;
            // Overscan prevents naked strips at screen edges.
            float cellW = viewW * 1.50f / columns;
            float cellH = viewH * 1.55f / rows;
            int centerX = LatticeIndex(cameraXY.x, factor, cellW);
            int centerY = LatticeIndex(cameraXY.y, factor, cellH);
            float fallSpeed = depth == 0 ? 0.045f :
                depth == 1 ? 0.085f : 0.13f;

            for (int y = 0; y < rows; y++)
            {
                int cellY = centerY + y - rows / 2;
                for (int x = 0; x < columns; x++)
                {
                    int cellX = centerX + x - columns / 2;
                    int index = y * columns + x;
                    float jitterX = Noise(cellX, cellY, depth, 1);
                    float jitterY = Noise(cellX, cellY, depth, 2);
                    float sizeNoise = Noise(cellX, cellY, depth, 3);
                    float fadeNoise = Noise(cellX, cellY, depth, 4);
                    float motionNoise = Noise(cellX, cellY, depth, 5);

                    // Each lattice slot has a subtly different speed.
                    // Wrapping occurs inside its own small cell, not as a
                    // synchronous entire-screen wipe.
                    float yWithin = Mathf.Repeat(
                        jitterY * cellH -
                        elapsed * fallSpeed * (0.65f + motionNoise * 0.70f),
                        cellH);
                    float xWithin = cellW * (0.18f + jitterX * 0.64f);
                    float sway = Mathf.Sin(
                        elapsed * 0.21f + jitterY * 6.283185f) *
                        Mathf.Min(0.12f, cellW * 0.06f);

                    Vector2 anchor = new Vector2(
                        cellX * cellW + xWithin + sway,
                        cellY * cellH + yWithin);
                    Vector2 world = ProjectLatticePoint(
                        cameraXY, factor, anchor);
                    SpriteRenderer piece = fragments[index];
                    piece.transform.position = new Vector3(
                        world.x, world.y, 0f);
                    piece.transform.rotation = Quaternion.Euler(
                        0f, 0f, (sizeNoise - 0.5f) * 65f +
                            elapsed * (motionNoise - 0.5f) * 3f);
                    float baseSize = depth == 0 ? 0.052f :
                        depth == 1 ? 0.079f : 0.105f;
                    float scale = baseSize * (0.70f + sizeNoise * 0.62f);
                    piece.transform.localScale =
                        new Vector3(scale, scale * (0.75f + jitterY * 0.6f), 1f);

                    Color c = TintForDepth();
                    c.a *= Mathf.Lerp(0.45f, 1f, fadeNoise);
                    piece.color = c;
                }
            }
        }
    }
}
