using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

// A surface host paints one display list in several calls, one per channel between its embeds, so a fade opened in
// one call may close in a later one. Open fades carry over while the frame, the draw list and the origin stay the
// same; each call fades what it drew into its own channel, and anything else resets the stack.
internal static class SurfaceFades
{
    private const int MaxDepth = 16;

    private static readonly EdgeFadeArea[] Areas = new EdgeFadeArea[MaxDepth];
    private static readonly int[] Marks = new int[MaxDepth];
    private static int depth;
    private static int overflow;
    private static int frame = -1;
    private static nint list;
    private static Vector2 origin;

    public static int Open => depth + overflow;

    public static unsafe void Resume(ImDrawListPtr drawList, Vector2 surfaceOrigin)
    {
        var currentFrame = ImGui.GetFrameCount();
        var handle = (nint)drawList.Handle;
        if (currentFrame != frame || handle != list || surfaceOrigin != origin)
        {
            depth = 0;
            overflow = 0;
            frame = currentFrame;
            list = handle;
            origin = surfaceOrigin;
            return;
        }

        var mark = drawList.VtxBuffer.Size;
        for (var index = 0; index < depth; index++)
        {
            Marks[index] = mark;
        }
    }

    public static void Begin(ImDrawListPtr drawList, Rect visible, float length, Insets room, Look look, float scale)
    {
        if (depth == MaxDepth)
        {
            overflow++;
            return;
        }

        Areas[depth] = look.IncreaseContrast ? default : new EdgeFadeArea(visible, Insets.All(length), room, look.SpaceLarge * scale);
        Marks[depth] = drawList.VtxBuffer.Size;
        depth++;
    }

    public static void End(ImDrawListPtr drawList)
    {
        if (overflow > 0)
        {
            overflow--;
            return;
        }

        if (depth == 0)
        {
            return;
        }

        depth--;
        EdgeFadeVertices.Apply(drawList, Marks[depth], in Areas[depth]);
    }

    public static void Suspend(ImDrawListPtr drawList)
    {
        for (var index = depth - 1; index >= 0; index--)
        {
            EdgeFadeVertices.Apply(drawList, Marks[index], in Areas[index]);
        }
    }
}
