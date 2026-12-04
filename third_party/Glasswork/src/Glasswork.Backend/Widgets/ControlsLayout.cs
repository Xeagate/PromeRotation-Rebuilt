using System;
using System.Numerics;

namespace Glasswork.Backend;

internal readonly record struct ButtonLayout(float Width, float LabelWidth, bool Truncates);

internal static class ControlsLayout
{
    public const int CheckmarkPoints = 3;

    private const float CheckStartX = 0.26f;
    private const float CheckStartY = 0.52f;
    private const float CheckCornerX = 0.43f;
    private const float CheckCornerY = 0.69f;
    private const float CheckEndX = 0.75f;
    private const float CheckEndY = 0.34f;

    public static ButtonLayout Button(float fixedWidth, float minWidth, float padding, float iconWidth, float gap, float labelWidth)
    {
        var joint = iconWidth > 0f && labelWidth > 0f ? gap : 0f;
        var chrome = padding * 2f + iconWidth + joint;
        if (fixedWidth <= 0f)
        {
            return new ButtonLayout(MathF.Max(chrome + labelWidth, minWidth), labelWidth, false);
        }

        var available = MathF.Max(0f, fixedWidth - chrome);
        return new ButtonLayout(fixedWidth, MathF.Min(labelWidth, available), labelWidth > available);
    }

    public static float ContentWidth(float iconWidth, float gap, float labelWidth) =>
        iconWidth + labelWidth + (iconWidth > 0f && labelWidth > 0f ? gap : 0f);

    public static float ItemWidth(bool hasWidth, float itemWidth, float fallback) =>
        MathF.Max(1f, hasWidth ? itemWidth : fallback);

    public static Corners ControlCorners(bool capsuleControls, float height, Corners token)
    {
        var half = MathF.Max(0f, height) * 0.5f;
        if (capsuleControls)
        {
            return Corners.All(half);
        }

        return new Corners(
            MathF.Min(token.TopLeft, half),
            MathF.Min(token.TopRight, half),
            MathF.Min(token.BottomRight, half),
            MathF.Min(token.BottomLeft, half));
    }

    public static Corners PillCorners(bool capsuleControls, float? radius, Vector2 size)
    {
        var token = radius is { } fixedRadius ? Corners.All(MathF.Max(0f, fixedRadius)) : Corners.All(MathF.Min(size.X, size.Y) * 0.5f);
        return ControlCorners(capsuleControls, size.Y, token);
    }

    public static bool PillShaped(bool capsuleControls, float? radius) => capsuleControls || radius is null;

    public static Corners Concentric(Corners outer, float inset, Vector2 innerSize)
    {
        var limit = MathF.Max(0f, MathF.Min(innerSize.X, innerSize.Y) * 0.5f);
        return new Corners(
            Math.Clamp(outer.TopLeft - inset, 0f, limit),
            Math.Clamp(outer.TopRight - inset, 0f, limit),
            Math.Clamp(outer.BottomRight - inset, 0f, limit),
            Math.Clamp(outer.BottomLeft - inset, 0f, limit));
    }

    public static void Checkmark(Rect box, Span<Vector2> points)
    {
        points[0] = box.Min + box.Size * new Vector2(CheckStartX, CheckStartY);
        points[1] = box.Min + box.Size * new Vector2(CheckCornerX, CheckCornerY);
        points[2] = box.Min + box.Size * new Vector2(CheckEndX, CheckEndY);
    }

    public static float CrispLine(float coordinate, float thickness)
    {
        var odd = ((int)MathF.Round(thickness) & 1) == 1;
        return odd ? MathF.Floor(coordinate) + 0.5f : MathF.Round(coordinate);
    }
}
