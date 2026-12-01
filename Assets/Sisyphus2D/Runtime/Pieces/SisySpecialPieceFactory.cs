using UnityEngine;

namespace Sisyphus2D
{
    // Runtime prototype sources for rare Special pieces.
    public static class SisySpecialPieceFactory
    {
        public static FallingPiece CreateBombAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_BombAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.08f, 1.08f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.85f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyBombAnchorFeature feature = root.AddComponent<SisyBombAnchorFeature>();
            feature.fuseSeconds = config != null
                ? config.bombAnchorFuseSeconds
                : 3f;
            feature.warningSeconds = config != null
                ? config.bombAnchorWarningSeconds
                : 1f;
            feature.explosionRadius = config != null
                ? config.bombAnchorExplosionRadius
                : 2.8f;
            feature.playerKnockbackSpeed = config != null
                ? config.bombAnchorPlayerKnockbackSpeed
                : 11f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Square;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateCorruptAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_CorruptAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            PolygonCollider2D collider = root.AddComponent<PolygonCollider2D>();
            collider.points = new[]
            {
                new Vector2(-0.76f, -0.44f),
                new Vector2(0.76f, -0.44f),
                new Vector2(0.50f, 0.44f),
                new Vector2(-0.50f, 0.44f)
            };

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.82f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyCorruptAnchorFeature feature = root.AddComponent<SisyCorruptAnchorFeature>();
            feature.radius = config != null
                ? config.corruptSpecialRadius
                : 4.5f;
            feature.pulseIntervalSeconds = config != null
                ? config.corruptSpecialPulseIntervalSeconds
                : 2.5f;
            feature.corruptionDurationSeconds = config != null
                ? config.corruptSpecialDurationSeconds
                : 4f;
            feature.corruptionDegreesPerSecond = config != null
                ? config.corruptSpecialDegreesPerSecond
                : 75f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Trapezoid;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateJesterBombTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_JesterBomb");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.60f;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.9f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyJesterBombFeature feature = root.AddComponent<SisyJesterBombFeature>();
            feature.minFuseSeconds = config != null
                ? config.jesterSpecialMinFuseSeconds
                : 5f;
            feature.maxFuseSeconds = config != null
                ? config.jesterSpecialMaxFuseSeconds
                : 12f;
            feature.warningSeconds = config != null
                ? config.jesterSpecialWarningSeconds
                : 0.8f;
            feature.explosionRadius = config != null
                ? config.jesterSpecialExplosionRadius
                : 3.2f;
            feature.playerKnockbackSpeed = config != null
                ? config.jesterSpecialPlayerKnockbackSpeed
                : 12f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Circle;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateMagnetAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_MagnetAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.58f;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.85f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyMagnetAnchorFeature feature = root.AddComponent<SisyMagnetAnchorFeature>();
            feature.minRadius = config != null
                ? config.magnetSpecialMinRadius
                : 3f;
            feature.maxRadius = config != null
                ? config.magnetSpecialRadius
                : 8f;
            feature.radius = feature.maxRadius;
            feature.acceleration = config != null
                ? config.magnetSpecialAcceleration
                : 22f;
            feature.pulseIntervalSeconds = config != null
                ? config.magnetSpecialPulseIntervalSeconds
                : 1.3f;
            feature.maxPulses = config != null
                ? config.radialSpecialMaxPulses
                : 7;
            feature.playerForceMultiplier = config != null
                ? config.magnetSpecialPlayerForceMultiplier
                : 0.75f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Circle;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateMovingAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_MovingAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.85f, 0.46f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.8f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyMovingAnchorFeature feature = root.AddComponent<SisyMovingAnchorFeature>();
            feature.minSpeed = config != null
                ? config.movingSpecialMinSpeed
                : 0.75f;
            feature.maxSpeed = config != null
                ? config.movingSpecialMaxSpeed
                : 2.8f;
            feature.travelDistance = config != null
                ? config.movingSpecialTravelDistance
                : 2.6f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreatePhaseAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_PhaseAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.55f, 0.52f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.75f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyPhaseAnchorFeature feature = root.AddComponent<SisyPhaseAnchorFeature>();
            feature.solidSeconds = config != null
                ? config.phaseSpecialSolidSeconds
                : 3f;
            feature.warningSeconds = config != null
                ? config.phaseSpecialWarningSeconds
                : 1f;
            feature.intangibleSeconds = config != null
                ? config.phaseSpecialIntangibleSeconds
                : 1.5f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateRepulsorAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_RepulsorAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.18f, 1.18f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.9f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyRepulsorAnchorFeature feature = root.AddComponent<SisyRepulsorAnchorFeature>();
            feature.minRadius = config != null
                ? config.repulsorSpecialMinRadius
                : 3f;
            feature.maxRadius = config != null
                ? config.repulsorSpecialRadius
                : 8f;
            feature.radius = feature.maxRadius;
            feature.pulseIntervalSeconds = config != null
                ? config.repulsorSpecialPulseIntervalSeconds
                : 1.2f;
            feature.maxPulses = config != null
                ? config.radialSpecialMaxPulses
                : 7;
            feature.impulse = config != null
                ? config.repulsorSpecialImpulse
                : 9.625f;
            feature.playerImpulseMultiplier = config != null
                ? config.repulsorSpecialPlayerImpulseMultiplier
                : 0.8f;
            feature.pinnedPushSpeed = config != null
                ? config.repulsorSpecialPinnedPushSpeed
                : 1.386f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Square;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }

        public static FallingPiece CreateRotatingAnchorTemplate(
            Transform parent,
            SisyGameConfig config = null)
        {
            GameObject root = new GameObject("RUNTIME TEMPLATE / Special_RotatingAnchor");
            root.SetActive(false);
            if (parent != null)
                root.transform.SetParent(parent, false);

            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.15f, 0.38f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.14f;
            body.mass = 0.8f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            SisyRotatingAnchorFeature feature = root.AddComponent<SisyRotatingAnchorFeature>();
            feature.minDegreesPerSecond = config != null
                ? config.rotatingSpecialMinDegreesPerSecond
                : 18f;
            feature.maxDegreesPerSecond = config != null
                ? config.rotatingSpecialMaxDegreesPerSecond
                : 130f;

            FallingPiece piece = root.AddComponent<FallingPiece>();
            piece.shape = SisyPieceShape.Rectangle;
            piece.role = SisyPieceRole.Special;
            piece.visual = renderer;

            return piece;
        }
    }
}
