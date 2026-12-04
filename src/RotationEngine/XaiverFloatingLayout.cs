using System.Numerics;

namespace PromeRotation.Rebuilt.Engine;

/// <summary>Geometry for the two-row floating panel; visual pills may be shorter than their input hit areas.</summary>
public readonly record struct XaiverFloatingLayout(
    float Scale, float Gap, float HeaderHeight, float RailHeight, float EdgeClearance,
    Vector2 Minimum, Vector2 Maximum, Vector2 Default)
{
    public static XaiverFloatingLayout Measure(bool collapsed, float scale, float paddingX, float paddingY,
        float headerHeight, float segmentHeight, float minimumHit)
    {
        scale = float.IsFinite(scale) ? Math.Clamp(scale, .5f, 3f) : 1;
        var gap = 7 * scale;
        var header = Math.Max(headerHeight, minimumHit) * scale;
        var segments = Math.Max(segmentHeight, minimumHit) * scale;
        var edge = 12 * scale;
        var minWidth = (collapsed ? 280 : 352) * scale + 2 * paddingX;
        var minHeight = 2 * paddingY + 2 * edge + header + (collapsed ? 0 : segments + gap);
        var min = new Vector2(minWidth, minHeight);
        var max = new Vector2(720 * scale, collapsed ? minHeight : Math.Max(205 * scale, minHeight));
        var initial = new Vector2(Math.Max(minWidth, (collapsed ? 313 : 420) * scale),
            collapsed ? minHeight : Math.Max(146 * scale, minHeight));
        return new(scale, gap, header, segments, edge, min, max, initial);
    }

    public float AvailableTitleWidth(float available, float icon, float settings, float action, bool collapsed) =>
        Math.Max(1, available - icon - settings - 2 * action - (collapsed ? 3 : 4) * Gap);

    public float RailTop(float cursorY, float windowHeight, float paddingY) =>
        Math.Max(cursorY + Gap, windowHeight - paddingY - EdgeClearance - RailHeight);

    public Vector2 Clamp(Vector2 size) => Vector2.Clamp(
        new(float.IsFinite(size.X) && size.X > 0 ? size.X : Default.X,
            float.IsFinite(size.Y) && size.Y > 0 ? size.Y : Default.Y), Minimum, Maximum);
}

/// <summary>Keeps the grab offset independently of widget hover or focus after a valid press.</summary>
public struct XaiverFloatingDrag
{
    private Vector2? offset;

    public void Begin(Vector2 mouse, Vector2 window, bool locked)
        => offset = !locked && IsFinite(mouse) && IsFinite(window) ? mouse - window : null;

    public Vector2? Update(Vector2 mouse, bool held, bool locked)
    {
        if (!held || locked)
        {
            offset = null;
            return null;
        }
        return offset is { } anchor && IsFinite(mouse) ? mouse - anchor : null;
    }

    private static bool IsFinite(Vector2 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && Math.Abs(value.X) < 1e8f && Math.Abs(value.Y) < 1e8f;
}
