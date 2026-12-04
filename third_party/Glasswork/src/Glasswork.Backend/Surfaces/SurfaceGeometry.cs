using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Surfaces;

internal static class SurfaceGeometry
{
    private const float QuarterTurn = MathF.PI * 0.5f;

    // A surface measures its arcs from the top, clockwise; ImGui measures from the right, clockwise as well because its Y axis points down.
    public static float ToImGuiAngle(float angle) => angle - QuarterTurn;

    public static float ArcRadius(Rect rect, float thickness) => MathF.Min(rect.Width, rect.Height) * 0.5f - thickness * 0.5f;

    public static ImDrawFlags RoundedCorners(Corners radius)
    {
        var flags = ImDrawFlags.None;
        if (radius.TopLeft > 0f)
        {
            flags |= ImDrawFlags.RoundCornersTopLeft;
        }

        if (radius.TopRight > 0f)
        {
            flags |= ImDrawFlags.RoundCornersTopRight;
        }

        if (radius.BottomRight > 0f)
        {
            flags |= ImDrawFlags.RoundCornersBottomRight;
        }

        if (radius.BottomLeft > 0f)
        {
            flags |= ImDrawFlags.RoundCornersBottomLeft;
        }

        return flags == ImDrawFlags.None ? ImDrawFlags.RoundCornersNone : flags;
    }
}
