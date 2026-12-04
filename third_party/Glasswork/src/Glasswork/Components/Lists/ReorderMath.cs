using System;

namespace Glasswork.Components;

/// <summary>
/// The index arithmetic of a list the user reorders by dragging, shared by <see cref="ListRows.Reorderable"/>,
/// <see cref="VirtualList"/> and the backend's <c>Gw.ReorderList</c>, and public for plugins that draw their own: where
/// a lifted row lands, how far each other row steps aside while it hovers, and the move itself. Rows sit one pitch
/// apart, or each its own pitch for the <see cref="DropIndex(int, float, ReadOnlySpan{float})"/> that takes them;
/// positions count from 0 at the top.
/// </summary>
public static class ReorderMath
{
    /// <summary>
    /// The position a row lifted from <paramref name="from"/> lands on after travelling <paramref name="offset"/>
    /// pixels (positive down) in a list of <paramref name="count"/> rows <paramref name="pitch"/> pixels apart: the slot
    /// its middle is nearest to, half a pitch of travel taking it one slot on, clamped to the list. A pitch that is not
    /// positive, or an offset that is not finite, leaves it where it was; an empty list answers 0.
    /// </summary>
    public static int DropIndex(int from, float offset, float pitch, int count)
    {
        if (count <= 0)
        {
            return 0;
        }

        var start = Math.Clamp(from, 0, count - 1);
        if (!(pitch > 0f) || !float.IsFinite(offset))
        {
            return start;
        }

        var steps = MathF.Round(offset / pitch, MidpointRounding.AwayFromZero);
        return (int)Math.Clamp(start + steps, 0f, count - 1);
    }

    /// <summary>
    /// The position a row lifted from <paramref name="from"/> lands on after travelling <paramref name="offset"/>
    /// pixels (positive down) in a list whose rows each take their own pitch, <paramref name="pitches"/> top to bottom
    /// (a row's height and the gap after it): the place where its middle, once the other rows close up around it,
    /// sits nearest the middle it is drawn at, a tie going to the place farther from where it was lifted. With every
    /// pitch the same it is <see cref="DropIndex(int, float, float, int)"/>; with a tall row passing short ones, or a
    /// short row passing tall ones, it is the place the row is drawn over. A pitch that is not positive, or an offset
    /// that is not finite, leaves it where it was; an empty list answers 0.
    /// </summary>
    public static int DropIndex(int from, float offset, ReadOnlySpan<float> pitches)
    {
        var count = pitches.Length;
        if (count == 0)
        {
            return 0;
        }

        var start = Math.Clamp(from, 0, count - 1);
        if (!float.IsFinite(offset) || !AllPositive(pitches))
        {
            return start;
        }

        var top = 0f;
        for (var position = 0; position < start; position++)
        {
            top += pitches[position];
        }

        var halfLifted = pitches[start] * 0.5f;
        var middle = top + halfLifted + offset;
        var best = start;
        var bestDistance = MathF.Abs(offset);
        var placeTop = 0f;
        for (var place = 0; place < count; place++)
        {
            var distance = MathF.Abs(middle - (placeTop + halfLifted));
            if (distance < bestDistance || (distance == bestDistance && Math.Abs(place - start) > Math.Abs(best - start)))
            {
                best = place;
                bestDistance = distance;
            }

            var next = place < start ? place : place + 1;
            if (next < count)
            {
                placeTop += pitches[next];
            }
        }

        return best;
    }

    /// <summary>
    /// How many slots the row at <paramref name="position"/> steps aside while the row lifted from
    /// <paramref name="from"/> hovers over <paramref name="target"/>: -1 (up) for the rows between them when it moves
    /// down, 1 (down) for those between them when it moves up, 0 for every other row and for the lifted row itself.
    /// </summary>
    public static int Shift(int position, int from, int target)
    {
        if (position == from)
        {
            return 0;
        }

        if (from < target && position > from && position <= target)
        {
            return -1;
        }

        return target < from && position >= target && position < from ? 1 : 0;
    }

    /// <summary>
    /// Moves the entry at <paramref name="from"/> to <paramref name="target"/> in place, the entries between them
    /// shifting by one toward the gap it left, as a drop leaves the list. Returns false when the two are the same and
    /// nothing moved; throws when either is outside the order.
    /// </summary>
    public static bool Move(Span<int> order, int from, int target)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(from, order.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(target, order.Length);
        if (from == target)
        {
            return false;
        }

        var moved = order[from];
        if (from < target)
        {
            order.Slice(from + 1, target - from).CopyTo(order.Slice(from, target - from));
        }
        else
        {
            order.Slice(target, from - target).CopyTo(order.Slice(target + 1, from - target));
        }

        order[target] = moved;
        return true;
    }

    private static bool AllPositive(ReadOnlySpan<float> pitches)
    {
        for (var position = 0; position < pitches.Length; position++)
        {
            if (!(pitches[position] > 0f) || !float.IsFinite(pitches[position]))
            {
                return false;
            }
        }

        return true;
    }
}
