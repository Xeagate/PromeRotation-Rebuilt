using System;
using System.Numerics;
using Glasswork.Effects;

namespace Glasswork.Backend;

internal static class ParticleGeometry
{
    public const int SmallDotSegments = 6;
    public const int LargeDotSegments = 12;
    public const int QuadVertices = 8;
    public const int QuadIndices = 30;
    public const int StreakVertices = 5;
    public const int StreakIndices = 12;
    public const int StarPoints = 8;
    public const int StarVertices = StarPoints + 1;
    public const int StarIndices = StarPoints * 3;
    public const int MaxVertices = LargeDotSegments * 2;
    public const int MaxIndices = (LargeDotSegments - 2) * 3 + LargeDotSegments * 6;

    // A dot this small or smaller is a soft quad: its corners hide inside the fringe, and the quad measured about a
    // third cheaper than the hexagon at two thousand particles. Past ten pixels the hexagon's sides would show, so it
    // doubles.
    public const float SmallDotPixels = 4f;
    public const float LargeDotPixels = 10f;
    public const float FeatherPixels = 0.5f;
    public const float MinimumPixels = 0.05f;
    public const float DotSoftness = 0.8f;

    // A streak is as long as its size plus the distance it covers in this many seconds, the look of a short exposure.
    public const float StreakSeconds = 0.05f;
    public const float StreakWidth = 0.45f;
    public const float StreakMinimumWidthPixels = 1.5f;

    // A star's arms meet at a waist this fraction of their reach, thin enough to read as four points.
    public const float StarWaist = 0.22f;

    // The flutter turns at the golden ratio of the spin, so a square's flip never falls in step with its turn; it never
    // narrows past a sliver, and its back shows at seven tenths of its brightness.
    public const float FlutterRatio = 1.618034f;
    public const float MinimumFlip = 0.15f;
    public const uint BackShade = 179u;

    private const uint RgbMask = 0x00FFFFFFu;
    private const int AlphaShift = 24;
    private const int ChannelBits = 8;
    private const uint ChannelMask = 0xFFu;
    private const float Diagonal = 0.70710677f;

    private static readonly Vector2[] SmallCircle = Circle(SmallDotSegments);
    private static readonly Vector2[] LargeCircle = Circle(LargeDotSegments);

    public static int DotSegments(float size) => size > LargeDotPixels ? LargeDotSegments : SmallDotSegments;

    public static int Vertices(ParticleShape shape, float size) => shape switch
    {
        ParticleShape.Square => QuadVertices,
        ParticleShape.Streak => StreakVertices,
        ParticleShape.Star => StarVertices,
        _ => size <= SmallDotPixels ? QuadVertices : DotSegments(size) * 2,
    };

    public static int Indices(ParticleShape shape, float size)
    {
        switch (shape)
        {
            case ParticleShape.Square:
                return QuadIndices;
            case ParticleShape.Streak:
                return StreakIndices;
            case ParticleShape.Star:
                return StarIndices;
            default:
                if (size <= SmallDotPixels)
                {
                    return QuadIndices;
                }

                var segments = DotSegments(size);
                return (segments - 2) * 3 + segments * 6;
        }
    }

    public static uint Faded(uint packed, float opacity)
    {
        if (opacity >= 1f)
        {
            return packed;
        }

        var alpha = (uint)((packed >> AlphaShift) * opacity + 0.5f);
        return (packed & RgbMask) | (alpha << AlphaShift);
    }

    public static uint Shaded(uint packed, uint shade)
    {
        var red = ((packed & ChannelMask) * shade) >> ChannelBits;
        var green = (((packed >> ChannelBits) & ChannelMask) * shade) >> ChannelBits;
        var blue = (((packed >> (ChannelBits * 2)) & ChannelMask) * shade) >> ChannelBits;
        return (packed & ~RgbMask) | red | (green << ChannelBits) | (blue << (ChannelBits * 2));
    }

    public static void Dot(ref ParticleMesh mesh, Vector2 center, float size, uint color)
    {
        var radius = size * 0.5f;
        var fringe = MathF.Max(FeatherPixels * 2f, radius * DotSoftness);
        if (size <= SmallDotPixels)
        {
            FeatheredQuad(ref mesh, center, Vector2.UnitX, Vector2.UnitY, radius, radius, fringe * 0.5f, color);
            return;
        }

        var inner = MathF.Max(radius - fringe * 0.5f, 0f);
        var outer = radius + fringe * 0.5f;
        var directions = size > LargeDotPixels ? LargeCircle : SmallCircle;
        var segments = directions.Length;
        var clear = color & RgbMask;
        mesh.BeginShape();
        for (var segment = 0; segment < segments; segment++)
        {
            mesh.Vertex(center + directions[segment] * inner, color);
        }

        for (var segment = 0; segment < segments; segment++)
        {
            mesh.Vertex(center + directions[segment] * outer, clear);
        }

        for (var segment = 1; segment < segments - 1; segment++)
        {
            mesh.Triangle(0, segment, segment + 1);
        }

        for (var segment = 0; segment < segments; segment++)
        {
            var following = segment + 1 == segments ? 0 : segment + 1;
            mesh.Quad(segment, following, segments + following, segments + segment);
        }
    }

    public static void Square(ref ParticleMesh mesh, Vector2 center, float size, float rotation, uint color)
    {
        var (sine, cosine) = MathF.SinCos(rotation);
        var flip = MathF.Cos(rotation * FlutterRatio);
        var half = size * 0.5f;
        var face = flip < 0f ? Shaded(color, BackShade) : color;
        var halfAcross = half * MathF.Max(MathF.Abs(flip), MinimumFlip);
        FeatheredQuad(ref mesh, center, new Vector2(cosine, sine), new Vector2(-sine, cosine), half, halfAcross, FeatherPixels, face);
    }

    public static void Streak(ref ParticleMesh mesh, Vector2 head, Vector2 velocity, float size, uint color)
    {
        var speed = velocity.Length();
        var direction = speed > MinimumPixels ? velocity / speed : -Vector2.UnitY;
        var normal = new Vector2(-direction.Y, direction.X);
        var halfWidth = MathF.Max(size * StreakWidth, StreakMinimumWidthPixels) * 0.5f;
        var length = size + speed * StreakSeconds;
        var clear = color & RgbMask;
        mesh.BeginShape();
        mesh.Vertex(head + direction * halfWidth, clear);
        mesh.Vertex(head + normal * halfWidth, clear);
        mesh.Vertex(head, color);
        mesh.Vertex(head - normal * halfWidth, clear);
        mesh.Vertex(head - direction * length, clear);
        mesh.Triangle(0, 1, 2);
        mesh.Triangle(0, 2, 3);
        mesh.Triangle(1, 4, 2);
        mesh.Triangle(2, 4, 3);
    }

    public static void Star(ref ParticleMesh mesh, Vector2 center, float size, float rotation, uint color)
    {
        var (sine, cosine) = MathF.SinCos(rotation);
        var reach = size * 0.5f;
        var waist = reach * StarWaist;
        var along = new Vector2(cosine, sine);
        var across = new Vector2(-sine, cosine);
        var rising = (along + across) * (Diagonal * waist);
        var falling = (along - across) * (Diagonal * waist);
        var clear = color & RgbMask;
        mesh.BeginShape();
        mesh.Vertex(center, color);
        mesh.Vertex(center + along * reach, clear);
        mesh.Vertex(center + rising, color);
        mesh.Vertex(center + across * reach, clear);
        mesh.Vertex(center - falling, color);
        mesh.Vertex(center - along * reach, clear);
        mesh.Vertex(center - rising, color);
        mesh.Vertex(center - across * reach, clear);
        mesh.Vertex(center + falling, color);
        for (var point = 0; point < StarPoints; point++)
        {
            var following = point + 1 == StarPoints ? 1 : point + 2;
            mesh.Triangle(0, point + 1, following);
        }
    }

    private static void FeatheredQuad(ref ParticleMesh mesh, Vector2 center, Vector2 along, Vector2 across, float halfAlong, float halfAcross, float feather, uint color)
    {
        var innerAlong = along * MathF.Max(halfAlong - feather, 0f);
        var innerAcross = across * MathF.Max(halfAcross - feather, 0f);
        var outerAlong = along * (halfAlong + feather);
        var outerAcross = across * (halfAcross + feather);
        var clear = color & RgbMask;
        mesh.BeginShape();
        mesh.Vertex(center - innerAlong - innerAcross, color);
        mesh.Vertex(center + innerAlong - innerAcross, color);
        mesh.Vertex(center + innerAlong + innerAcross, color);
        mesh.Vertex(center - innerAlong + innerAcross, color);
        mesh.Vertex(center - outerAlong - outerAcross, clear);
        mesh.Vertex(center + outerAlong - outerAcross, clear);
        mesh.Vertex(center + outerAlong + outerAcross, clear);
        mesh.Vertex(center - outerAlong + outerAcross, clear);
        mesh.Quad(0, 1, 2, 3);
        for (var corner = 0; corner < 4; corner++)
        {
            var following = (corner + 1) & 3;
            mesh.Quad(corner, following, 4 + following, 4 + corner);
        }
    }

    private static Vector2[] Circle(int segments)
    {
        var directions = new Vector2[segments];
        for (var segment = 0; segment < segments; segment++)
        {
            var (sine, cosine) = MathF.SinCos(segment * MathF.Tau / segments);
            directions[segment] = new Vector2(cosine, sine);
        }

        return directions;
    }
}
