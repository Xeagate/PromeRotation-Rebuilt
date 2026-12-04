using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

// Where content was painted in one window since its run of glass took its capture, on a grid of small cells over the
// run's sampling region. At the Reduced rung a run shares one capture across glass that overlaps (glass never sees the
// run's earlier glass); a member keeps the shared capture only while nothing painted since the capture lies under its
// shape, or that content would vanish beneath glass sampling the backdrop from before it. Triangles mark the cells
// their bounds touch, so a scrollbar or a border along the window's edge marks only the edge, and text above a card
// only its rows. Content fainter than a quarter opacity, as a card's own shadow rings or a hover wash, marks nothing:
// glass over it hides little, and the shadow a card casts is not meant to show through the card.
internal sealed unsafe class WindowCover
{
    public const float EdgeAllowance = 3f;

    private const int MaxCellsPerSide = 512;
    private const float MinCellSize = 4f;
    private const int BitsPerWord = 64;
    private const uint FaintAlpha = 64;

    private ulong[] cells = new ulong[BitsPerWord];
    private Vector2 origin;
    private float cellSize = MinCellSize;
    private int columns;
    private int rows;
    private int wordsPerRow;

    public void Start(Vector2 regionMin, Vector2 regionMax)
    {
        origin = regionMin;
        var size = Vector2.Max(regionMax - regionMin, Vector2.One);
        cellSize = MathF.Max(MinCellSize, MathF.Max(size.X, size.Y) / MaxCellsPerSide);
        columns = Math.Max(1, (int)MathF.Ceiling(size.X / cellSize));
        rows = Math.Max(1, (int)MathF.Ceiling(size.Y / cellSize));
        wordsPerRow = (columns + BitsPerWord - 1) / BitsPerWord;
        var words = wordsPerRow * rows;
        if (cells.Length < words)
        {
            cells = new ulong[Math.Max(words, cells.Length * 2)];
        }

        Array.Clear(cells, 0, words);
    }

    public void MarkCommand(ImDrawList* drawList, ImDrawCmd* command)
    {
        var elements = (int)command->ElemCount;
        var indices = drawList->IdxBuffer.Data + command->IdxOffset;
        var vertices = drawList->VtxBuffer.Data + command->VtxOffset;
        var clip = command->ClipRect;
        var clipMin = new Vector2(clip.X, clip.Y);
        var clipMax = new Vector2(clip.Z, clip.W);
        for (var element = 0; element + 2 < elements; element += 3)
        {
            var first = vertices[indices[element]];
            var second = vertices[indices[element + 1]];
            var third = vertices[indices[element + 2]];
            if (first.Col >> 24 < FaintAlpha && second.Col >> 24 < FaintAlpha && third.Col >> 24 < FaintAlpha)
            {
                continue;
            }

            var min = Vector2.Max(Vector2.Min(Vector2.Min(first.Pos, second.Pos), third.Pos), clipMin);
            var max = Vector2.Min(Vector2.Max(Vector2.Max(first.Pos, second.Pos), third.Pos), clipMax);
            Mark(min, max);
        }
    }

    // Whether content lies under the request's shapes within its clip, more than EdgeAllowance in from their edge.
    public bool AnyPainted(GlassRequest* request, Vector2 clipMin, Vector2 clipMax)
    {
        var inset = new Vector2(EdgeAllowance);
        for (var shapeIndex = 0; shapeIndex < request->ShapeCount; shapeIndex++)
        {
            var shape = request->Shapes[shapeIndex];
            var min = Vector2.Max(shape.Min + inset, clipMin);
            var max = Vector2.Min(shape.Max - inset, clipMax);
            if (max.X > min.X && max.Y > min.Y && AnyIn(min, max))
            {
                return true;
            }
        }

        return false;
    }

    private bool AnyIn(Vector2 min, Vector2 max)
    {
        CellRange(min, max, out var left, out var top, out var right, out var bottom);
        left = Math.Max(left, 0);
        top = Math.Max(top, 0);
        right = Math.Min(right, columns - 1);
        bottom = Math.Min(bottom, rows - 1);
        for (var row = top; row <= bottom; row++)
        {
            var rowStart = row * wordsPerRow;
            for (var column = left; column <= right; column++)
            {
                if ((cells[rowStart + column / BitsPerWord] & (1UL << (column % BitsPerWord))) != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void Mark(Vector2 min, Vector2 max)
    {
        if (max.X <= min.X || max.Y <= min.Y)
        {
            return;
        }

        CellRange(min, max, out var left, out var top, out var right, out var bottom);
        if (right < 0 || bottom < 0 || left >= columns || top >= rows)
        {
            return;
        }

        left = Math.Max(left, 0);
        top = Math.Max(top, 0);
        right = Math.Min(right, columns - 1);
        bottom = Math.Min(bottom, rows - 1);
        for (var row = top; row <= bottom; row++)
        {
            var rowStart = row * wordsPerRow;
            for (var column = left; column <= right; column++)
            {
                cells[rowStart + column / BitsPerWord] |= 1UL << (column % BitsPerWord);
            }
        }
    }

    private void CellRange(Vector2 min, Vector2 max, out int left, out int top, out int right, out int bottom)
    {
        left = (int)MathF.Floor((min.X - origin.X) / cellSize);
        top = (int)MathF.Floor((min.Y - origin.Y) / cellSize);
        right = (int)MathF.Floor((max.X - origin.X) / cellSize);
        bottom = (int)MathF.Floor((max.Y - origin.Y) / cellSize);
    }
}
