using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

// Covers a rounded rect with a repeating tile (the grain's at one texel per pixel, or the rime's at its own size) without
// relying on the renderer's sampler wrapping: the rect is cut into tile-sized cells from its whole-pixel corner, each
// cell's texture coordinates run from 0 across it, a cell clear of the rounded corners is one quad, and a cell that
// touches a corner is the rounded outline clipped to the cell.
internal static class GrainTiles
{
    private const int ClipHeadroom = 8;

    public static void Emit(ImDrawListPtr drawList, Rect rect, Corners radius, ReadOnlySpan<Vector2> outline, ImTextureID texture, uint color, float tileSize = GrainTile.Size)
    {
        var origin = new Vector2(MathF.Floor(rect.Min.X), MathF.Floor(rect.Min.Y));
        var columns = (int)MathF.Ceiling((rect.Max.X - origin.X) / tileSize);
        var rows = (int)MathF.Ceiling((rect.Max.Y - origin.Y) / tileSize);
        if (columns <= 0 || rows <= 0)
        {
            return;
        }

        Span<Vector2> clipped = stackalloc Vector2[outline.Length + ClipHeadroom];
        Span<Vector2> scratch = stackalloc Vector2[outline.Length + ClipHeadroom];
        var vertexCount = 0;
        var indexCount = 0;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var points = CellPoints(Cell(origin, column, row, tileSize).Intersect(rect), rect, radius, outline, clipped, scratch);
                if (points >= 3)
                {
                    vertexCount += points;
                    indexCount += 3 * (points - 2);
                }
            }
        }

        if (vertexCount == 0)
        {
            return;
        }

        var mesh = new AmbientMesh(drawList, texture, indexCount, vertexCount);
        var written = 0;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var cell = Cell(origin, column, row, tileSize);
                var points = CellPoints(cell.Intersect(rect), rect, radius, outline, clipped, scratch);
                if (points < 3)
                {
                    continue;
                }

                for (var index = 0; index < points; index++)
                {
                    mesh.Vertex(clipped[index], (clipped[index] - cell.Min) / tileSize, color);
                }

                for (var index = 1; index < points - 1; index++)
                {
                    mesh.Triangle(written, written + index, written + index + 1);
                }

                written += points;
            }
        }

        mesh.Close();
    }

    private static Rect Cell(Vector2 origin, int column, int row, float tileSize) =>
        Rect.FromSize(origin + new Vector2(column, row) * tileSize, new Vector2(tileSize));

    private static int CellPoints(Rect box, Rect rect, Corners radius, ReadOnlySpan<Vector2> outline, Span<Vector2> clipped, Span<Vector2> scratch)
    {
        if (box.IsEmpty)
        {
            return 0;
        }

        if (!TouchesCorner(box, rect, radius))
        {
            clipped[0] = box.Min;
            clipped[1] = new Vector2(box.Max.X, box.Min.Y);
            clipped[2] = box.Max;
            clipped[3] = new Vector2(box.Min.X, box.Max.Y);
            return 4;
        }

        outline.CopyTo(clipped);
        var count = outline.Length;
        count = ClipAxis(clipped, count, scratch, 0, box.Min.X, true);
        count = ClipAxis(scratch, count, clipped, 0, box.Max.X, false);
        count = ClipAxis(clipped, count, scratch, 1, box.Min.Y, true);
        count = ClipAxis(scratch, count, clipped, 1, box.Max.Y, false);
        return count;
    }

    private static bool TouchesCorner(Rect box, Rect rect, Corners radius) =>
        Overlaps(box, Rect.FromSize(rect.Min, new Vector2(radius.TopLeft))) ||
        Overlaps(box, new Rect(new Vector2(rect.Max.X - radius.TopRight, rect.Min.Y), new Vector2(rect.Max.X, rect.Min.Y + radius.TopRight))) ||
        Overlaps(box, new Rect(rect.Max - new Vector2(radius.BottomRight), rect.Max)) ||
        Overlaps(box, new Rect(new Vector2(rect.Min.X, rect.Max.Y - radius.BottomLeft), new Vector2(rect.Min.X + radius.BottomLeft, rect.Max.Y)));

    private static bool Overlaps(Rect box, Rect corner) => !corner.IsEmpty && box.Overlaps(corner);

    // One Sutherland-Hodgman pass of a convex polygon against an axis-aligned line, keeping the side at or above the
    // line when keepAbove is set and at or below it otherwise.
    private static int ClipAxis(ReadOnlySpan<Vector2> input, int count, Span<Vector2> output, int axis, float line, bool keepAbove)
    {
        var written = 0;
        for (var index = 0; index < count; index++)
        {
            var current = input[index];
            var next = input[(index + 1) % count];
            var currentInside = Inside(current, axis, line, keepAbove);
            var nextInside = Inside(next, axis, line, keepAbove);
            if (currentInside)
            {
                output[written++] = current;
            }

            if (currentInside != nextInside)
            {
                var from = Component(current, axis);
                var to = Component(next, axis);
                output[written++] = Vector2.Lerp(current, next, (line - from) / (to - from));
            }
        }

        return written;
    }

    private static bool Inside(Vector2 point, int axis, float line, bool keepAbove) =>
        keepAbove ? Component(point, axis) >= line : Component(point, axis) <= line;

    private static float Component(Vector2 point, int axis) => axis == 0 ? point.X : point.Y;
}
