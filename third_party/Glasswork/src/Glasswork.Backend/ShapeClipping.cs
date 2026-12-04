using System;
using System.Numerics;
using Glasswork.Glass;
using TerraFX.Interop.Windows;

namespace Glasswork.Backend;

internal static class ShapeClipping
{
    public static float Reach(in GlassMaterial material)
    {
        var shadow = MathF.Max(0f, material.ShadowRadius) +
                     MathF.Max(MathF.Abs(material.ShadowOffset.X), MathF.Abs(material.ShadowOffset.Y));
        return shadow + MathF.Max(0f, material.MergeSmoothness);
    }

    public static bool IsOutside(in GlassShape shape, Vector2 clipMin, Vector2 clipMax, float reach)
    {
        if (clipMax.X <= clipMin.X || clipMax.Y <= clipMin.Y)
        {
            return true;
        }

        var grow = new Vector2(MathF.Max(0f, reach));
        var min = shape.Min - grow;
        var max = shape.Max + grow;
        return max.X <= clipMin.X || max.Y <= clipMin.Y || min.X >= clipMax.X || min.Y >= clipMax.Y;
    }

    public static int Visible(ReadOnlySpan<GlassShape> shapes, Vector2 clipMin, Vector2 clipMax, float reach, Span<GlassShape> visible)
    {
        var count = 0;
        for (var shapeIndex = 0; shapeIndex < shapes.Length && count < visible.Length; shapeIndex++)
        {
            if (IsOutside(in shapes[shapeIndex], clipMin, clipMax, reach))
            {
                continue;
            }

            visible[count] = shapes[shapeIndex];
            count++;
        }

        return count;
    }

    public static RECT ToTargetClip(in Vector4 clipRect, Vector2 viewportOrigin, uint targetWidth, uint targetHeight)
    {
        var width = (int)Math.Min(targetWidth, int.MaxValue);
        var height = (int)Math.Min(targetHeight, int.MaxValue);
        var left = (int)MathF.Floor(clipRect.X - viewportOrigin.X);
        var top = (int)MathF.Floor(clipRect.Y - viewportOrigin.Y);
        var right = (int)MathF.Ceiling(clipRect.Z - viewportOrigin.X);
        var bottom = (int)MathF.Ceiling(clipRect.W - viewportOrigin.Y);
        return new RECT
        {
            left = Math.Clamp(left, 0, width),
            top = Math.Clamp(top, 0, height),
            right = Math.Clamp(right, 0, width),
            bottom = Math.Clamp(bottom, 0, height),
        };
    }

    public static bool IsEmpty(in RECT clip) => clip.right <= clip.left || clip.bottom <= clip.top;
}
