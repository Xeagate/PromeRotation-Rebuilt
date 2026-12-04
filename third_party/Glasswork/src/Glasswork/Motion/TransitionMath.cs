using System.Numerics;
using Glasswork.Surfaces;

namespace Glasswork;

/// <summary>Turns a <see cref="TransitionKind"/> and a progress into what the painter applies to a subtree while it enters or exits: an opacity, an offset and a scale. Pure functions; the surface tracks the elapsed time.</summary>
public static class TransitionMath
{
    /// <summary>The scale a <see cref="TransitionKind.Scale"/> transition grows from and shrinks back to.</summary>
    public const float ScaleFrom = 0.92f;

    /// <summary>The progress of a transition <paramref name="elapsed"/> seconds in, 0 to 1 on a smooth step; 1 when the duration is zero or less.</summary>
    public static float Progress(float elapsed, float duration)
    {
        if (duration <= 0f)
        {
            return 1f;
        }

        return Easing.SmoothStep(elapsed / duration);
    }

    /// <summary>The opacity of the subtree: a <see cref="TransitionKind.Fade"/> runs from 0 to 1 while entering and back down while exiting; any other kind stays at 1.</summary>
    public static float Opacity(TransitionKind kind, float progress, bool entering)
    {
        if ((kind & TransitionKind.Fade) == 0)
        {
            return 1f;
        }

        return Visible(progress, entering);
    }

    /// <summary>The translation of the subtree. The slide kinds start <paramref name="distance"/> away from their resting place on their axis, below it for SlideUp, above for SlideDown, on the leading side for SlideLeading and the trailing side for SlideTrailing, and arrive at zero; exits run the same path backwards, and the flags add up. A distance of zero or less slides the whole <paramref name="size"/> on that axis instead. Pass the distance and the size in the same units; the offset comes back in them.</summary>
    public static Vector2 Offset(TransitionKind kind, float progress, bool entering, Vector2 size, float distance)
    {
        var remaining = 1f - Visible(progress, entering);
        var horizontal = distance > 0f ? distance : size.X;
        var vertical = distance > 0f ? distance : size.Y;
        var offset = Vector2.Zero;
        if ((kind & TransitionKind.SlideUp) != 0)
        {
            offset.Y += vertical * remaining;
        }

        if ((kind & TransitionKind.SlideDown) != 0)
        {
            offset.Y -= vertical * remaining;
        }

        if ((kind & TransitionKind.SlideLeading) != 0)
        {
            offset.X -= horizontal * remaining;
        }

        if ((kind & TransitionKind.SlideTrailing) != 0)
        {
            offset.X += horizontal * remaining;
        }

        return offset;
    }

    /// <summary>The scale of the subtree about its centre: a <see cref="TransitionKind.Scale"/> grows from <see cref="ScaleFrom"/> to 1 while entering and shrinks back while exiting; any other kind stays at 1.</summary>
    public static float Scale(TransitionKind kind, float progress, bool entering)
    {
        if ((kind & TransitionKind.Scale) == 0)
        {
            return 1f;
        }

        return Easing.Lerp(ScaleFrom, 1f, Visible(progress, entering));
    }

    private static float Visible(float progress, bool entering)
    {
        var clamped = Easing.Clamp01(progress);
        return entering ? clamped : 1f - clamped;
    }
}
