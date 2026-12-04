using System.Numerics;

namespace PromeRotation.Rebuilt.Engine;

/// <summary>Geometry for the two-row floating panel; visual pills may be shorter than their input hit areas.</summary>
public readonly record struct XaiverFloatingLayout(
    float Scale, float Gap, float HeaderHeight, Vector2 Minimum, Vector2 Maximum, Vector2 Default)
{
    public static XaiverFloatingLayout Measure(bool collapsed, float scale, float paddingX, float paddingY,
        float headerHeight, float segmentHeight, float minimumHit)
    {
        scale = float.IsFinite(scale) ? Math.Clamp(scale, .5f, 3f) : 1;
        var gap = 7 * scale;
        var header = Math.Max(headerHeight, minimumHit) * scale;
        var segments = Math.Max(segmentHeight, minimumHit) * scale;
        var minWidth = (collapsed ? 228 : 306) * scale + 2 * paddingX;
        var minHeight = 2 * paddingY + header + 8 * scale +
            (collapsed ? 0 : segments + 2 * gap);
        var min = new Vector2(minWidth, minHeight);
        var max = new Vector2(720 * scale, collapsed ? minHeight : Math.Max(205 * scale, minHeight));
        var initial = new Vector2(Math.Max(minWidth, (collapsed ? 292 : 375) * scale),
            collapsed ? minHeight : Math.Max(128 * scale, minHeight));
        return new(scale, gap, header, min, max, initial);
    }

    public float AvailableTitleWidth(float available, float icon, float settings, float action, bool collapsed) =>
        Math.Max(1, available - icon - settings - 2 * action - (collapsed ? 3 : 4) * Gap);

    public Vector2 Clamp(Vector2 size) => Vector2.Clamp(
        new(float.IsFinite(size.X) && size.X > 0 ? size.X : Default.X,
            float.IsFinite(size.Y) && size.Y > 0 ? size.Y : Default.Y), Minimum, Maximum);
}
