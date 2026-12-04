using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Glass;

namespace Glasswork.Backend;

internal static unsafe class SharedCapture
{
    public const nint ResetRenderStateCallback = -8;

    // The renderer grows a composite's scissor by two pixels past the shadow; one more covers rounding to whole pixels.
    private const float CompositeMargin = 3f;
    private const float VertexMargin = 1f;
    private const int CommandSearchDepth = 4;

    public static bool CanShare(in GlassMaterial material) => !material.Layered && material.Opacity > 0f;

    public static void SamplingRegion(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, out Vector2 regionMin, out Vector2 regionMax)
    {
        Bounds(shapes, out var boundsMin, out var boundsMax);
        var pad = new Vector2(MathF.Max(0f, GlassRenderer.SamplingPad(in material)));
        regionMin = boundsMin - pad;
        regionMax = boundsMax + pad;
    }

    public static void CompositeRegion(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, Vector2 clipMin, Vector2 clipMax,
        out Vector2 paintedMin, out Vector2 paintedMax)
    {
        Bounds(shapes, out var boundsMin, out var boundsMax);
        var reach = new Vector2(ShapeClipping.Reach(in material) + CompositeMargin);
        paintedMin = Vector2.Max(boundsMin - reach, clipMin);
        paintedMax = Vector2.Min(boundsMax + reach, clipMax);
    }

    public static bool Admits(ref GlassGroup run, ImDrawList* drawList, in GlassMaterial material, Vector2 regionMin, Vector2 regionMax)
    {
        if (run.IsEmpty || run.LastDrawList != (nint)drawList || run.BlurLevels != material.BlurLevels || run.BlurSpread != material.BlurSpread)
        {
            return false;
        }

        if (!TryAddPaintedSince(ref run, drawList))
        {
            return false;
        }

        if (Overlaps(run.PaintedMin, run.PaintedMax, regionMin, regionMax))
        {
            return false;
        }

        return CostsNoMore(run.RegionMin, run.RegionMax, regionMin, regionMax);
    }

    // A capture of both regions together copies and blurs no more than one of each would.
    public static bool CostsNoMore(Vector2 runMin, Vector2 runMax, Vector2 regionMin, Vector2 regionMax)
    {
        var unionMin = Vector2.Min(runMin, regionMin);
        var unionMax = Vector2.Max(runMax, regionMax);
        return Area(unionMin, unionMax) <= Area(runMin, runMax) + Area(regionMin, regionMax);
    }

    public static bool TryAddPaintedSince(ref GlassGroup run, ImDrawList* drawList)
    {
        var commands = drawList->CmdBuffer;
        var marked = run.LastCommand;
        if (run.LastRequest == null || marked < 0 || marked >= commands.Size || commands.Data[marked].UserCallbackData != run.LastRequest)
        {
            return false;
        }

        for (var commandIndex = marked + 1; commandIndex < commands.Size; commandIndex++)
        {
            var command = commands.Data + commandIndex;
            if (command->UserCallback != null)
            {
                if ((nint)command->UserCallback == ResetRenderStateCallback || (nint)command->UserCallback == GlassLayer.AdditiveCallbackAddress)
                {
                    continue;
                }

                return false;
            }

            AddCommandBounds(ref run, drawList, command);
        }

        return true;
    }

    public static int FindCommand(ImDrawList* drawList, GlassRequest* request)
    {
        var commands = drawList->CmdBuffer;
        var lowest = Math.Max(0, commands.Size - CommandSearchDepth);
        for (var commandIndex = commands.Size - 1; commandIndex >= lowest; commandIndex--)
        {
            if (commands.Data[commandIndex].UserCallbackData == request)
            {
                return commandIndex;
            }
        }

        return -1;
    }

    public static bool Overlaps(Vector2 firstMin, Vector2 firstMax, Vector2 secondMin, Vector2 secondMax) =>
        firstMin.X < secondMax.X && firstMax.X > secondMin.X && firstMin.Y < secondMax.Y && firstMax.Y > secondMin.Y;

    private static float Area(Vector2 min, Vector2 max) => MathF.Max(0f, max.X - min.X) * MathF.Max(0f, max.Y - min.Y);

    public static void Bounds(ReadOnlySpan<GlassShape> shapes, out Vector2 boundsMin, out Vector2 boundsMax)
    {
        boundsMin = shapes[0].Min;
        boundsMax = shapes[0].Max;
        for (var shapeIndex = 1; shapeIndex < shapes.Length; shapeIndex++)
        {
            boundsMin = Vector2.Min(boundsMin, shapes[shapeIndex].Min);
            boundsMax = Vector2.Max(boundsMax, shapes[shapeIndex].Max);
        }
    }

    private static void AddCommandBounds(ref GlassGroup run, ImDrawList* drawList, ImDrawCmd* command)
    {
        var elements = (int)command->ElemCount;
        if (elements == 0)
        {
            return;
        }

        var indices = drawList->IdxBuffer.Data + command->IdxOffset;
        var vertices = drawList->VtxBuffer.Data + command->VtxOffset;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (var element = 0; element < elements; element++)
        {
            var position = vertices[indices[element]].Pos;
            min = Vector2.Min(min, position);
            max = Vector2.Max(max, position);
        }

        var clip = command->ClipRect;
        var margin = new Vector2(VertexMargin);
        run.AddPainted(Vector2.Max(min - margin, new Vector2(clip.X, clip.Y)), Vector2.Min(max + margin, new Vector2(clip.Z, clip.W)));
    }
}
