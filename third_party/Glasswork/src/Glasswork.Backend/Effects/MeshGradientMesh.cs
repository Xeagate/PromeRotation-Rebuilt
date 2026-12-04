using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

// The mesh behind Paint.MeshGradient: the rounded outline resampled to points about PointSpacing apart, copies of it
// scaled toward the centre every RingSpacing along the longer half axis, a centre vertex, and with anti-aliasing a
// fringe one pixel wide that fades the edge out the way ImGui's own fills do. Every vertex takes the field's colour at
// its place. Those spacings keep the field's linear interpolation within a step of eight bit colour for the widths
// the field uses, and a 1280 by 800 rect at about two thousand vertices.
internal static class MeshGradientMesh
{
    public const float PointSpacing = 40f;
    public const float RingSpacing = 40f;
    public const int MaxRingPoints = 256;
    public const int MaxRings = 24;
    private const float FringeWidth = 1f;
    private const float MaxMiterScale = 100f;
    private const uint AlphaMask = 0x00FFFFFFu;

    public static int Resample(ReadOnlySpan<Vector2> outline, Span<Vector2> ring, float spacing)
    {
        var count = outline.Length;
        if (count == 0)
        {
            return 0;
        }

        var perimeter = 0f;
        for (var index = 0; index < count; index++)
        {
            perimeter += Vector2.Distance(outline[index], outline[(index + 1) % count]);
        }

        var budget = Math.Max(1, Math.Min(ring.Length, MaxRingPoints) - count);
        var step = MathF.Max(MathF.Max(spacing, 1f), perimeter / budget);
        var written = 0;
        for (var index = 0; index < count; index++)
        {
            var from = outline[index];
            var to = outline[(index + 1) % count];
            var pieces = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to) / step));
            for (var piece = 0; piece < pieces; piece++)
            {
                ring[written++] = Vector2.Lerp(from, to, piece / (float)pieces);
            }
        }

        return written;
    }

    public static int RingCount(Rect rect) =>
        Math.Clamp((int)MathF.Ceiling(MathF.Max(rect.Width, rect.Height) * 0.5f / RingSpacing), 1, MaxRings);

    public static int VertexCount(int points, int rings, bool antiAliased) => points * rings + 1 + (antiAliased ? points : 0);

    public static int IndexCount(int points, int rings, bool antiAliased) => 6 * points * (rings - 1) + 3 * points + (antiAliased ? 6 * points : 0);

    public static void Emit(ImDrawListPtr drawList, Rect rect, ReadOnlySpan<Vector2> ring, in MeshGradientSampler sampler, float opacity, bool antiAliased)
    {
        var points = ring.Length;
        if (points < 3)
        {
            return;
        }

        var rings = RingCount(rect);
        Span<Vector2> edge = stackalloc Vector2[points];
        Span<Vector2> fringe = stackalloc Vector2[points];
        Span<uint> edgeColors = stackalloc uint[points];
        Outset(ring, edge, fringe, antiAliased);
        var center = rect.Center;
        var origin = rect.Min;
        var inverseSize = new Vector2(1f / rect.Width, 1f / rect.Height);
        var mesh = new AmbientMesh(drawList, AmbientMesh.WhitePixelTexture(drawList), IndexCount(points, rings, antiAliased), VertexCount(points, rings, antiAliased));
        for (var ringIndex = 0; ringIndex < rings; ringIndex++)
        {
            var scale = 1f - ringIndex / (float)rings;
            for (var index = 0; index < points; index++)
            {
                var position = center + (edge[index] - center) * scale;
                var color = sampler.Evaluate((position - origin) * inverseSize).MultiplyAlpha(opacity).ToAbgr();
                if (ringIndex == 0)
                {
                    edgeColors[index] = color;
                }

                mesh.Vertex(position, color);
            }
        }

        mesh.Vertex(center, sampler.Evaluate((center - origin) * inverseSize).MultiplyAlpha(opacity).ToAbgr());
        if (antiAliased)
        {
            for (var index = 0; index < points; index++)
            {
                mesh.Vertex(fringe[index], edgeColors[index] & AlphaMask);
            }
        }

        WriteIndices(ref mesh, points, rings, antiAliased);
        mesh.Close();
    }

    private static void WriteIndices(ref AmbientMesh mesh, int points, int rings, bool antiAliased)
    {
        for (var ringIndex = 0; ringIndex < rings - 1; ringIndex++)
        {
            var outer = ringIndex * points;
            var inner = outer + points;
            for (var index = 0; index < points; index++)
            {
                var next = (index + 1) % points;
                mesh.Quad(outer + index, outer + next, inner + next, inner + index);
            }
        }

        var innermost = (rings - 1) * points;
        var centerVertex = rings * points;
        for (var index = 0; index < points; index++)
        {
            mesh.Triangle(innermost + index, innermost + (index + 1) % points, centerVertex);
        }

        if (!antiAliased)
        {
            return;
        }

        var fringeStart = centerVertex + 1;
        for (var index = 0; index < points; index++)
        {
            var next = (index + 1) % points;
            mesh.Quad(fringeStart + index, fringeStart + next, next, index);
        }
    }

    // The miter normal of each point of a clockwise outline, as ImGui's anti-aliased fill computes it: half a fringe
    // inside for the solid edge, half outside for the transparent one.
    private static void Outset(ReadOnlySpan<Vector2> ring, Span<Vector2> edge, Span<Vector2> fringe, bool antiAliased)
    {
        var points = ring.Length;
        if (!antiAliased)
        {
            ring.CopyTo(edge);
            return;
        }

        for (var index = 0; index < points; index++)
        {
            var previous = ring[(index + points - 1) % points];
            var current = ring[index];
            var next = ring[(index + 1) % points];
            var normal = (Outward(previous, current) + Outward(current, next)) * 0.5f;
            var lengthSquared = normal.LengthSquared();
            if (lengthSquared > 1e-6f)
            {
                normal *= MathF.Min(1f / lengthSquared, MaxMiterScale);
            }

            var half = normal * (FringeWidth * 0.5f);
            edge[index] = current - half;
            fringe[index] = current + half;
        }
    }

    private static Vector2 Outward(Vector2 from, Vector2 to)
    {
        var direction = to - from;
        var length = direction.Length();
        return length > 0f ? new Vector2(direction.Y, -direction.X) / length : Vector2.Zero;
    }
}
