using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

internal static class EdgeFadeVertices
{
    private const int AlphaShift = 24;
    private const uint ColorMask = 0x00FFFFFFu;

    // Snapping the inner clip to whole pixels can leave a content command's clip a fraction outside it.
    private const float ClipTolerance = 0.5f;

    // ImGui draws a child's own decorations (its background, border and scrollbars) into the child's draw list before
    // its content whenever the parent's list is still empty, under the child's outer clip; the content starts under the
    // inner clip. The vertices the leading commands outside the inner clip reference are those decorations.
    public static int FirstContentVertex(ImDrawListPtr drawList, Rect contentClip)
    {
        ref var commands = ref drawList.CmdBuffer;
        ref var indices = ref drawList.IdxBuffer;
        var first = 0;
        for (var command = 0; command < commands.Size; command++)
        {
            ref var drawCommand = ref commands.Ref(command);
            if (drawCommand.ElemCount == 0)
            {
                continue;
            }

            if (Within(drawCommand.ClipRect, contentClip))
            {
                return first;
            }

            var end = (int)(drawCommand.IdxOffset + drawCommand.ElemCount);
            for (var index = (int)drawCommand.IdxOffset; index < end; index++)
            {
                first = Math.Max(first, (int)drawCommand.VtxOffset + indices[index] + 1);
            }
        }

        return first;
    }

    public static int Apply(ImDrawListPtr drawList, int firstVertex, in EdgeFadeArea area)
    {
        if (!area.IsActive)
        {
            return 0;
        }

        ref var vertices = ref drawList.VtxBuffer;
        var faded = 0;
        for (var index = Math.Max(0, firstVertex); index < vertices.Size; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            var alpha = area.Alpha(vertex.Pos);
            if (alpha >= 1f)
            {
                continue;
            }

            var scaled = (uint)MathF.Round((vertex.Col >> AlphaShift) * Math.Clamp(alpha, 0f, 1f));
            vertex.Col = (vertex.Col & ColorMask) | (scaled << AlphaShift);
            faded++;
        }

        return faded;
    }

    private static bool Within(Vector4 clip, Rect bounds) =>
        clip.X >= bounds.Min.X - ClipTolerance && clip.Y >= bounds.Min.Y - ClipTolerance &&
        clip.Z <= bounds.Max.X + ClipTolerance && clip.W <= bounds.Max.Y + ClipTolerance;
}
