using System;
using System.Numerics;

namespace Glasswork.Backend;

internal static class TextPlacement
{
    public static float AlignOffset(float available, float content, TextAlign align) => align switch
    {
        TextAlign.Center => (available - content) * 0.5f,
        TextAlign.End => available - content,
        _ => 0f,
    };

    public static float CenteredTop(float top, float height, float contentHeight) => top + (height - contentHeight) * 0.5f;

    public static float HalfLeading(float lineHeight, float sizePixels) => (lineHeight - sizePixels) * 0.5f;

    public static int LineCount(float measuredHeight, float sizePixels)
    {
        if (sizePixels <= 0f || measuredHeight <= 0f)
        {
            return 1;
        }

        return Math.Max(1, (int)MathF.Round(measuredHeight / sizePixels));
    }

    public static int WidthBucket(float wrapWidth) => wrapWidth < 1f ? 0 : (int)wrapWidth;
}

internal struct InkBounds
{
    private float minX;
    private float minY;
    private float maxX;
    private float maxY;
    private float pen;

    public bool HasInk { get; private set; }

    public readonly float Advance => pen;

    public readonly Vector2 Center => new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

    public void Add(float x0, float y0, float x1, float y1, float advance)
    {
        if (x1 > x0 && y1 > y0)
        {
            if (HasInk)
            {
                minX = MathF.Min(minX, pen + x0);
                maxX = MathF.Max(maxX, pen + x1);
                minY = MathF.Min(minY, y0);
                maxY = MathF.Max(maxY, y1);
            }
            else
            {
                minX = pen + x0;
                maxX = pen + x1;
                minY = y0;
                maxY = y1;
                HasInk = true;
            }
        }

        pen += advance;
    }

    public readonly Vector2 Origin(Vector2 center, float scale, float sizePixels) =>
        HasInk ? center - Center * scale : center - new Vector2(pen * scale * 0.5f, sizePixels * 0.5f);
}
