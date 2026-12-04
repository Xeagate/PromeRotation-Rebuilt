using System.Numerics;

namespace PromeRotation.Rebuilt.Engine;

/// <summary>Geometry for the expanded two-row and compact one-row floating panel; visual pills may be shorter than their input hit areas.</summary>
public readonly record struct XaiverFloatingLayout(
    float Scale, float Gap, float HeaderHeight, float RailHeight, float EdgeClearance, float CompactIconWidth,
    Vector2 Minimum, Vector2 Maximum, Vector2 Default)
{
    public static XaiverFloatingLayout Measure(bool collapsed, float scale, float paddingX, float paddingY,
        float headerHeight, float segmentHeight, float minimumHit)
    {
        scale = float.IsFinite(scale) ? Math.Clamp(scale, .5f, 3f) : 1;
        var gap = (collapsed ? 5 : 9) * scale;
        var header = Math.Max(Math.Max(headerHeight, minimumHit), collapsed ? 0 : 42) * scale;
        var segments = Math.Max(Math.Max(segmentHeight, minimumHit * .75f), collapsed ? 0 : 43) * scale;
        var edge = 3 * scale;
        var minWidth = (collapsed ? 352 : 300) * scale + 2 * paddingX;
        if (collapsed)
            header = segments = Math.Max(header, segments);
        var minHeight = 2 * paddingY + 2 * edge + header + (collapsed ? 0 : segments + gap);
        var min = new Vector2(minWidth, minHeight);
        var max = new Vector2(720 * scale, collapsed ? minHeight : Math.Max(205 * scale, minHeight));
        var initial = new Vector2(Math.Max(minWidth, (collapsed ? 380 : 345) * scale),
            collapsed ? minHeight : Math.Max(112 * scale, minHeight));
        return new(scale, gap, header, segments, edge, 48 * scale, min, max, initial);
    }

    public float ActionWidth => 39 * Scale;
    /// <summary>At the default width, commands occupy the rightmost 36% of the row.</summary>
    public (float BrandWidth, float CommandWidth) ExpandedHeader(float available)
    {
        var command = Math.Clamp(available * .36f / 3, 35 * Scale, 55 * Scale);
        return (Math.Max(1, available - 3 * command - Gap), command);
    }

    public float ExpandedCommandInset => 2 * Scale;
    public float ExpandedArtworkSide => Math.Min(39 * Scale, HeaderHeight - 2 * ExpandedCommandInset);

    public float ModeRailInset => 4 * Scale;

    public float AvailableCompactRailWidth(float available) =>
        Math.Max(1, available - CompactIconWidth - 2 * ActionWidth - 3 * Gap);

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
    private Vector2 initialMouse;
    public bool WasDragged { get; private set; }

    public void Begin(Vector2 mouse, Vector2 window, bool locked)
    {
        initialMouse = mouse;
        WasDragged = false;
        offset = !locked && IsFinite(mouse) && IsFinite(window) ? mouse - window : null;
    }

    public Vector2? Update(Vector2 mouse, bool held, bool locked)
    {
        if (!held || locked)
        {
            offset = null;
            return null;
        }
        if (offset is not { } anchor || !IsFinite(mouse)) return null;
        if (!WasDragged)
        {
            if (Vector2.DistanceSquared(initialMouse, mouse) < 16) return null;
            WasDragged = true;
        }
        return mouse - anchor;
    }

    private static bool IsFinite(Vector2 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && Math.Abs(value.X) < 1e8f && Math.Abs(value.Y) < 1e8f;
}
