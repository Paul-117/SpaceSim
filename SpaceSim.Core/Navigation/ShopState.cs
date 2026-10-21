using System.Numerics;

namespace SpaceSim.Core.Navigation;

/// <summary>
/// Fixed neutral station inside an encounter. Its footprint is authoritative so
/// navigation, proximity interaction and rendering agree on the same location.
/// </summary>
public sealed class ShopState
{
    public const float DefaultWidthMeters = 1_000f;
    public const float DefaultDepthMeters = 1_000f;
    public const float DefaultInteractionRangeMeters = 200f;

    // One silhouette polygon per high-resolution asteroid-station sprite. The
    // renderer uses the same index, keeping collision inside the actual visible
    // asteroid rather than treating its square source texture as solid.
    // Coordinates are metres relative to the one-kilometre visual footprint.
    private static readonly Vector2[][] AsteroidCollisionProfiles =
    [
        [new(418f, 0f), new(408f, 109f), new(362f, 209f), new(255f, 255f), new(172f, 298f), new(90f, 338f), new(0f, 327f), new(-76f, 284f), new(-140f, 242f), new(-184f, 184f), new(-244f, 141f), new(-411f, 110f), new(-468f, 0f), new(-453f, -121f), new(-251f, -145f), new(-205f, -205f), new(-139f, -241f), new(-83f, -311f), new(0f, -360f), new(86f, -321f), new(201f, -348f), new(284f, -284f), new(400f, -231f), new(478f, -128f)],
        [new(492f, 0f), new(381f, 102f), new(321f, 186f), new(241f, 241f), new(148f, 256f), new(76f, 284f), new(0f, 298f), new(-83f, 310f), new(-156f, 270f), new(-222f, 222f), new(-281f, 162f), new(-313f, 84f), new(-465f, 0f), new(-421f, -113f), new(-337f, -195f), new(-220f, -220f), new(-151f, -262f), new(-84f, -313f), new(0f, -301f), new(82f, -305f), new(160f, -278f), new(242f, -242f), new(341f, -197f), new(449f, -120f)],
        [new(500f, 0f), new(436f, 117f), new(354f, 204f), new(270f, 270f), new(185f, 321f), new(102f, 380f), new(0f, 370f), new(-102f, 381f), new(-196f, 339f), new(-288f, 288f), new(-341f, 197f), new(-419f, 112f), new(-483f, 0f), new(-446f, -120f), new(-314f, -181f), new(-253f, -253f), new(-228f, -395f), new(-94f, -350f), new(0f, -360f), new(101f, -375f), new(192f, -333f), new(272f, -272f), new(359f, -208f), new(446f, -119f)],
        [new(471f, 0f), new(318f, 85f), new(337f, 195f), new(191f, 191f), new(121f, 209f), new(70f, 261f), new(0f, 260f), new(-57f, 212f), new(-120f, 207f), new(-186f, 186f), new(-235f, 136f), new(-280f, 75f), new(-464f, 0f), new(-421f, -113f), new(-286f, -165f), new(-180f, -180f), new(-133f, -231f), new(-71f, -264f), new(0f, -242f), new(68f, -253f), new(154f, -267f), new(226f, -226f), new(292f, -169f), new(406f, -109f)],
        [new(437f, 0f), new(426f, 114f), new(328f, 190f), new(261f, 261f), new(174f, 301f), new(101f, 377f), new(0f, 362f), new(-81f, 301f), new(-170f, 295f), new(-238f, 238f), new(-275f, 159f), new(-446f, 120f), new(-480f, 0f), new(-446f, -120f), new(-251f, -145f), new(-205f, -205f), new(-139f, -241f), new(-80f, -298f), new(0f, -360f), new(92f, -344f), new(209f, -362f), new(272f, -272f), new(361f, -209f), new(471f, -126f)]
    ];

    public Vector3 Position { get; }
    public float WidthMeters { get; }
    public float DepthMeters { get; }
    public float InteractionRangeMeters { get; }
    public int VisualVariant { get; }
    /// <summary>Visible outline radius on the positive X approach axis.</summary>
    public float CollisionRadiusXMeters => AsteroidCollisionProfiles[VisualVariant][0].X;
    /// <summary>Largest visible outline radius on the Z axis, retained for compact UI/readout use.</summary>
    public float CollisionRadiusZMeters => AsteroidCollisionProfiles[VisualVariant].Max(point => MathF.Abs(point.Y));
    public static int VisualVariantCount => AsteroidCollisionProfiles.Length;

    internal ShopState(Vector3 position, float widthMeters = DefaultWidthMeters,
        float depthMeters = DefaultDepthMeters, float interactionRangeMeters = DefaultInteractionRangeMeters,
        int visualVariant = 0)
    {
        Position = position;
        WidthMeters = widthMeters;
        DepthMeters = depthMeters;
        InteractionRangeMeters = interactionRangeMeters;
        VisualVariant = Math.Clamp(visualVariant, 0, AsteroidCollisionProfiles.Length - 1);
    }

    private Vector2 LocalPosition(Vector3 position) => new(position.X - Position.X, position.Z - Position.Z);

    /// <summary>Whether the X/Z point falls inside the actual visible asteroid silhouette.</summary>
    private bool IsInsideAsteroid(Vector3 position)
    {
        Vector2 point = LocalPosition(position);
        Vector2[] polygon = AsteroidCollisionProfiles[VisualVariant];
        bool inside = false;
        for (int i = 0, previous = polygon.Length - 1; i < polygon.Length; previous = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[previous];
            if ((a.Y > point.Y) == (b.Y > point.Y)) continue;
            float crossX = (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X;
            if (point.X < crossX) inside = !inside;
        }
        return inside;
    }

    /// <summary>
    /// Exact X/Z distance to the selected asteroid silhouette.
    /// </summary>
    public float DistanceToFootprint(Vector3 position)
    {
        if (IsInsideAsteroid(position)) return 0f;
        Vector2 point = LocalPosition(position);
        Vector2[] polygon = AsteroidCollisionProfiles[VisualVariant];
        float closestDistanceSquared = float.MaxValue;
        for (int i = 0; i < polygon.Length; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Length];
            Vector2 edge = b - a;
            float edgeLengthSquared = edge.LengthSquared();
            float t = edgeLengthSquared <= 0f ? 0f : Math.Clamp(Vector2.Dot(point - a, edge) / edgeLengthSquared, 0f, 1f);
            closestDistanceSquared = MathF.Min(closestDistanceSquared, Vector2.DistanceSquared(point, a + edge * t));
        }
        return MathF.Sqrt(closestDistanceSquared);
    }

    public bool IsInInteractionRange(Vector3 position) => DistanceToFootprint(position) <= InteractionRangeMeters;

    /// <summary>A direct contact is inside the asteroid-station's solid visible mass.</summary>
    public bool IsColliding(Vector3 position) => IsInsideAsteroid(position);
}
