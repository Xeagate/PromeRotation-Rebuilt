using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

// The band is cut from the block's convex outline in slices across its width, every slice a fan shaded by the band's
// intensity at its corners, all written into one reservation of the draw list with no anti-aliased fringe between them.
internal static class ShimmerMesh
{
    // Each slice shades linearly between its edges; twelve keep the bell's shoulders from showing as bands on a large block.
    public const int Slices = 12;
    public const int MaxPolygonPoints = RoundedOutline.MaxPoints + 4;

    public static unsafe int Paint(ImDrawListPtr drawList, ReadOnlySpan<Vector2> outline, Color highlight, in ShimmerBand band)
    {
        if (outline.Length < 3 || outline.Length > RoundedOutline.MaxPoints || !highlight.IsVisible || !(band.Width > 0f))
        {
            return 0;
        }

        Span<float> positions = stackalloc float[outline.Length];
        var nearest = float.MaxValue;
        var farthest = float.MinValue;
        for (var index = 0; index < outline.Length; index++)
        {
            positions[index] = band.Position(outline[index]);
            nearest = MathF.Min(nearest, positions[index]);
            farthest = MathF.Max(farthest, positions[index]);
        }

        Span<Vector2> points = stackalloc Vector2[Slices * MaxPolygonPoints];
        Span<int> counts = stackalloc int[Slices];
        var vertexCount = 0;
        var indexCount = 0;
        var low = band.Center - band.Width * 0.5f;
        var step = band.Width / Slices;
        for (var sliceIndex = 0; sliceIndex < Slices; sliceIndex++)
        {
            var from = low + step * sliceIndex;
            var to = from + step;
            if (to <= nearest || from >= farthest)
            {
                continue;
            }

            var count = Slab(outline, positions, from, to, points.Slice(vertexCount, MaxPolygonPoints));
            if (count < 3)
            {
                continue;
            }

            counts[sliceIndex] = count;
            vertexCount += count;
            indexCount += (count - 2) * 3;
        }

        if (vertexCount == 0)
        {
            return 0;
        }

        drawList.PushTextureID(ImGui.GetFontTexIdWhitePixel());
        drawList.PrimReserve(indexCount, vertexCount);
        Write(drawList.Handle, points[..vertexCount], counts, ImGui.GetFontTexUvWhitePixel(), highlight, in band);
        drawList.PopTextureID();
        return vertexCount;
    }

    // One pass of a convex polygon against the slab from <= p <= to: each corner inside is kept, and each edge adds the
    // points where it crosses a limit, in the order it meets them.
    public static int Slab(ReadOnlySpan<Vector2> polygon, ReadOnlySpan<float> positions, float from, float to, Span<Vector2> output)
    {
        var count = 0;
        for (var index = 0; index < polygon.Length && count < output.Length - 2; index++)
        {
            var next = index + 1 == polygon.Length ? 0 : index + 1;
            var position = positions[index];
            var nextPosition = positions[next];
            if (position >= from && position <= to)
            {
                output[count++] = polygon[index];
            }

            if (position < nextPosition)
            {
                count = Cross(polygon[index], polygon[next], position, nextPosition, from, output, count);
                count = Cross(polygon[index], polygon[next], position, nextPosition, to, output, count);
            }
            else if (nextPosition < position)
            {
                count = Cross(polygon[index], polygon[next], position, nextPosition, to, output, count);
                count = Cross(polygon[index], polygon[next], position, nextPosition, from, output, count);
            }
        }

        return count;
    }

    private static int Cross(Vector2 start, Vector2 end, float startPosition, float endPosition, float limit, Span<Vector2> output, int count)
    {
        if ((limit <= startPosition || limit >= endPosition) && (limit <= endPosition || limit >= startPosition))
        {
            return count;
        }

        output[count] = Vector2.Lerp(start, end, (limit - startPosition) / (endPosition - startPosition));
        return count + 1;
    }

    private static unsafe void Write(ImDrawList* list, ReadOnlySpan<Vector2> points, ReadOnlySpan<int> counts, Vector2 uv, Color highlight, in ShimmerBand band)
    {
        var vertices = list->VtxWritePtr;
        var indices = list->IdxWritePtr;
        var first = list->VtxCurrentIdx;
        for (var index = 0; index < points.Length; index++)
        {
            var point = points[index];
            vertices[index] = new ImDrawVert { Pos = point, Uv = uv, Col = highlight.MultiplyAlpha(band.Intensity(point)).ToAbgr() };
        }

        var offset = 0;
        for (var sliceIndex = 0; sliceIndex < counts.Length; sliceIndex++)
        {
            var count = counts[sliceIndex];
            for (var corner = 1; corner < count - 1; corner++)
            {
                *indices++ = (ushort)(first + offset);
                *indices++ = (ushort)(first + offset + corner);
                *indices++ = (ushort)(first + offset + corner + 1);
            }

            offset += count;
        }

        list->VtxWritePtr = vertices + points.Length;
        list->IdxWritePtr = indices;
        list->VtxCurrentIdx = first + (uint)points.Length;
    }
}
