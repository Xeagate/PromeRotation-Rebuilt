using System;

namespace Glasswork.Layout;

/// <summary>
/// The arithmetic of two panes sharing a length across a draggable divider, shared by <c>Surface.Splitter</c> and the
/// backend's <c>Gw.BeginSplit</c>, and public for plugins that draw their own: the first pane's share kept clear of
/// the minimum on both sides, and the share after a drag. Lengths are in pixels and exclude the divider.
/// </summary>
public static class SplitMath
{
    /// <summary>
    /// The first pane's share of <paramref name="length"/> with both panes at least <paramref name="minimum"/> long:
    /// clamped to [minimum / length, 1 - minimum / length], a minimum past half the length meeting at a half. Without
    /// a length (zero or less, or not finite) the share is only kept within [0, 1]; a share that is not a number reads
    /// as a half.
    /// </summary>
    public static float Clamp(float fraction, float length, float minimum)
    {
        var share = float.IsNaN(fraction) ? 0.5f : Math.Clamp(fraction, 0f, 1f);
        if (!(length > 0f) || !float.IsFinite(length))
        {
            return share;
        }

        var reach = Math.Clamp(float.IsFinite(minimum) ? minimum : 0f, 0f, length * 0.5f) / length;
        return Math.Clamp(share, reach, 1f - reach);
    }

    /// <summary>The first pane's share after the divider moved <paramref name="delta"/> pixels along the panes' axis (positive toward the second pane), clamped as <see cref="Clamp"/> keeps it.</summary>
    public static float Drag(float fraction, float delta, float length, float minimum)
    {
        if (!(length > 0f) || !float.IsFinite(length) || !float.IsFinite(delta))
        {
            return Clamp(fraction, length, minimum);
        }

        return Clamp(fraction + delta / length, length, minimum);
    }
}
