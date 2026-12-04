using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

// Shapes the winter painters write into an AmbientMesh: a turned sprite quad, a filled ellipse and a feathered soft
// dot, each returning the vertices it wrote so a caller can count before it reserves.
internal static class WinterMesh
{
    public const int SpriteVertices = 4;
    public const int SpriteIndices = 6;
    public const int EllipseSegments = 10;
    public const int EllipseVertices = EllipseSegments + 1;
    public const int EllipseIndices = EllipseSegments * 3;
    public const int SoftDotSegments = 12;
    public const int SoftDotVertices = SoftDotSegments + 1;
    public const int SoftDotIndices = SoftDotSegments * 3;
    public const uint RgbMask = 0x00FFFFFFu;

    // A multiple of both segment counts, so each shape takes every few entries of one table.
    private const int RingSteps = 60;

    private static readonly Vector2[] Ring = Circle(RingSteps);

    public static void Sprite(ref AmbientMesh mesh, ref int written, Vector2 center, float size, float rotation, Rect uv, uint color)
    {
        var half = size * 0.5f;
        var (sine, cosine) = MathF.SinCos(rotation);
        var along = new Vector2(cosine, sine) * half;
        var across = new Vector2(-sine, cosine) * half;
        mesh.Vertex(center - along - across, uv.Min, color);
        mesh.Vertex(center + along - across, new Vector2(uv.Max.X, uv.Min.Y), color);
        mesh.Vertex(center + along + across, uv.Max, color);
        mesh.Vertex(center - along + across, new Vector2(uv.Min.X, uv.Max.Y), color);
        mesh.Quad(written, written + 1, written + 2, written + 3);
        written += SpriteVertices;
    }

    public static void Ellipse(ref AmbientMesh mesh, ref int written, Vector2 center, Vector2 radii, uint color)
    {
        var first = written;
        mesh.Vertex(center, color);
        for (var segment = 0; segment < EllipseSegments; segment++)
        {
            mesh.Vertex(center + Direction(segment, EllipseSegments) * radii, color);
        }

        for (var segment = 0; segment < EllipseSegments; segment++)
        {
            var following = segment + 1 == EllipseSegments ? 1 : segment + 2;
            mesh.Triangle(first, first + 1 + segment, first + following);
        }

        written += EllipseVertices;
    }

    // A fan bright at its centre and clear at its rim: a halo or a bokeh disc where there is no sprite to draw it with.
    public static void SoftDot(ref AmbientMesh mesh, ref int written, Vector2 center, float radius, uint color)
    {
        var first = written;
        var clear = color & RgbMask;
        mesh.Vertex(center, color);
        for (var segment = 0; segment < SoftDotSegments; segment++)
        {
            mesh.Vertex(center + Direction(segment, SoftDotSegments) * radius, clear);
        }

        for (var segment = 0; segment < SoftDotSegments; segment++)
        {
            var following = segment + 1 == SoftDotSegments ? 1 : segment + 2;
            mesh.Triangle(first, first + 1 + segment, first + following);
        }

        written += SoftDotVertices;
    }

    public static uint Packed(Color color, float alpha)
    {
        var faded = color.A * alpha;
        return color.WithAlpha(Math.Clamp(faded, 0f, 1f)).ToAbgr();
    }

    public static ImTextureID Texture(nint texture) => new(texture);

    private static Vector2 Direction(int segment, int segments) => Ring[segment * (RingSteps / segments)];

    private static Vector2[] Circle(int segments)
    {
        var directions = new Vector2[segments];
        for (var segment = 0; segment < directions.Length; segment++)
        {
            var (sine, cosine) = MathF.SinCos(segment * MathF.Tau / directions.Length);
            directions[segment] = new Vector2(cosine, sine);
        }

        return directions;
    }
}
