using System;
using System.Numerics;

namespace Glasswork.Game;

/// <summary>
/// The pure geometry under world overlays: circles on the ground, polylines clipped to a rect, and the distance fade.
/// Nothing here allocates. The game's world is Y up, so the ground plane is X and Z.
/// </summary>
public static class WorldGeometry
{
    /// <summary>The fewest points <see cref="GroundCircle"/> accepts, enough for a ring to read as round.</summary>
    public const int MinimumCirclePoints = 16;

    /// <summary>
    /// The most holes <see cref="CutPolyline"/> cuts against: more than the game windows a frame's projector keeps, so a
    /// ring or a line that crosses every one of them still stops at each.
    /// </summary>
    public const int MaximumHoles = 128;

    /// <summary>
    /// Writes <paramref name="points"/>.Length points evenly around a circle of <paramref name="radius"/> on the
    /// ground plane at the centre's height, the first on the +X side and the rest turning toward +Z. The points are
    /// distinct: a ring closes by joining the last back to the first. Returns the count written, the span's length;
    /// throws when the span holds fewer than <see cref="MinimumCirclePoints"/>.
    /// </summary>
    public static int GroundCircle(Vector3 center, float radius, Span<Vector3> points)
    {
        if (points.Length < MinimumCirclePoints)
        {
            throw new ArgumentException($"A ground circle needs at least {MinimumCirclePoints} points.", nameof(points));
        }

        var step = MathF.Tau / points.Length;
        for (var index = 0; index < points.Length; index++)
        {
            var (sine, cosine) = MathF.SinCos(step * index);
            points[index] = new Vector3(center.X + radius * cosine, center.Y, center.Z + radius * sine);
        }

        return points.Length;
    }

    /// <summary>
    /// Clips a polyline to <paramref name="clip"/>, edges included, segment by segment (Liang-Barsky), and writes the
    /// runs that lie inside to <paramref name="output"/>, separated by NaN points. A NaN or infinite input point ends
    /// a run without a segment, so a caller marks a point behind the camera that way and no segment crosses the screen
    /// toward it. A segment that only touches the clip at one point draws nothing. Each segment writes at most three
    /// points, so an output of <c>3 * (points.Length - 1)</c> takes any polyline; a shorter one keeps the runs that
    /// fit. Returns the count written.
    /// </summary>
    public static int ClipPolyline(ReadOnlySpan<Vector2> points, Rect clip, Span<Vector2> output)
    {
        var written = 0;
        var runOpen = false;
        for (var index = 0; index + 1 < points.Length; index++)
        {
            var from = points[index];
            var to = points[index + 1];
            if (!IsFinite(from) || !IsFinite(to) || !TryClipSegment(from, to, clip, out var enter, out var leave))
            {
                runOpen = false;
                continue;
            }

            var continues = runOpen && enter <= 0f;
            var needed = continues ? 1 : written > 0 ? 3 : 2;
            if (written + needed > output.Length)
            {
                break;
            }

            if (!continues)
            {
                if (written > 0)
                {
                    output[written++] = new Vector2(float.NaN, float.NaN);
                }

                output[written++] = PointAt(from, to, enter, clip);
            }

            output[written++] = PointAt(from, to, leave, clip);
            runOpen = leave >= 1f;
        }

        return written;
    }

    /// <summary>
    /// Cuts the parts of a polyline that lie inside any of <paramref name="holes"/> (edges included) out of it and
    /// writes what remains to <paramref name="output"/> as runs separated by NaN points, the way
    /// <see cref="ClipPolyline"/> writes its runs: NaN or infinite input points end a run, and a run that crosses a
    /// hole stops at its edge and starts again past it. The first <see cref="MaximumHoles"/> holes count. A shorter
    /// output keeps the runs that fit (<see cref="TryCutPolyline"/> says when that happened). Returns the count written.
    /// </summary>
    public static int CutPolyline(ReadOnlySpan<Vector2> points, ReadOnlySpan<Rect> holes, Span<Vector2> output)
    {
        TryCutPolyline(points, holes, output, out var written);
        return written;
    }

    /// <summary>
    /// <see cref="CutPolyline"/> that reports whether the output held everything: true with every run written, false
    /// when the output was too short, with the runs that fit written. A caller with a buffer of its own grows it and
    /// cuts again until this returns true, so no stretch is dropped.
    /// </summary>
    public static bool TryCutPolyline(ReadOnlySpan<Vector2> points, ReadOnlySpan<Rect> holes, Span<Vector2> output, out int written)
    {
        var holeCount = Math.Min(holes.Length, MaximumHoles);
        Span<float> enters = stackalloc float[MaximumHoles];
        Span<float> leaves = stackalloc float[MaximumHoles];
        written = 0;
        var runOpen = false;
        for (var index = 0; index + 1 < points.Length; index++)
        {
            var from = points[index];
            var to = points[index + 1];
            if (!IsFinite(from) || !IsFinite(to))
            {
                runOpen = false;
                continue;
            }

            var cuts = HiddenIntervals(from, to, holes[..holeCount], enters, leaves);
            var cursor = 0f;
            for (var cut = 0; cut < cuts; cut++)
            {
                if (enters[cut] > cursor && !TryWritePiece(from, to, cursor, enters[cut], output, ref written, ref runOpen))
                {
                    return false;
                }

                cursor = MathF.Max(cursor, leaves[cut]);
                runOpen = false;
            }

            if (cursor < 1f && !TryWritePiece(from, to, cursor, 1f, output, ref written, ref runOpen))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// How visible something <paramref name="distance"/> away is: 1 at or inside <paramref name="near"/>, 0 at or past
    /// <paramref name="far"/>, and a smoothstep between. A far at or inside near cuts off at near; a NaN distance is 0.
    /// </summary>
    public static float Fade(float distance, float near, float far)
    {
        if (distance <= near)
        {
            return 1f;
        }

        if (!(distance < far))
        {
            return 0f;
        }

        var amount = (distance - near) / (far - near);
        return 1f - amount * amount * (3f - 2f * amount);
    }

    /// <summary>
    /// The part of the segment inside <paramref name="clip"/>, edges included, as the parameters where it enters and
    /// leaves (0 at <paramref name="from"/>, 1 at <paramref name="to"/>); false when no part of positive length is
    /// inside. Liang-Barsky: each edge narrows the interval by where the segment crosses it.
    /// </summary>
    internal static bool TryClipSegment(Vector2 from, Vector2 to, Rect clip, out float enter, out float leave)
    {
        enter = 0f;
        leave = 1f;
        var delta = to - from;
        if (!Narrow(-delta.X, from.X - clip.Min.X, ref enter, ref leave) ||
            !Narrow(delta.X, clip.Max.X - from.X, ref enter, ref leave) ||
            !Narrow(-delta.Y, from.Y - clip.Min.Y, ref enter, ref leave) ||
            !Narrow(delta.Y, clip.Max.Y - from.Y, ref enter, ref leave))
        {
            return false;
        }

        return enter < leave;
    }

    private static bool Narrow(float direction, float distance, ref float enter, ref float leave)
    {
        if (direction == 0f)
        {
            return distance >= 0f;
        }

        var crossing = distance / direction;
        if (direction < 0f)
        {
            if (crossing > leave)
            {
                return false;
            }

            enter = MathF.Max(enter, crossing);
            return true;
        }

        if (crossing < enter)
        {
            return false;
        }

        leave = MathF.Min(leave, crossing);
        return true;
    }

    private static int HiddenIntervals(Vector2 from, Vector2 to, ReadOnlySpan<Rect> holes, Span<float> enters, Span<float> leaves)
    {
        var count = 0;
        for (var hole = 0; hole < holes.Length; hole++)
        {
            if (!TryClipSegment(from, to, holes[hole], out var enter, out var leave))
            {
                continue;
            }

            var slot = count++;
            while (slot > 0 && enters[slot - 1] > enter)
            {
                enters[slot] = enters[slot - 1];
                leaves[slot] = leaves[slot - 1];
                slot--;
            }

            enters[slot] = enter;
            leaves[slot] = leave;
        }

        return count;
    }

    private static bool TryWritePiece(Vector2 from, Vector2 to, float start, float end, Span<Vector2> output, ref int written, ref bool runOpen)
    {
        var continues = runOpen && start <= 0f;
        var needed = continues ? 1 : written > 0 ? 3 : 2;
        if (written + needed > output.Length)
        {
            return false;
        }

        if (!continues)
        {
            if (written > 0)
            {
                output[written++] = new Vector2(float.NaN, float.NaN);
            }

            output[written++] = Vector2.Lerp(from, to, start);
        }

        output[written++] = end >= 1f ? to : Vector2.Lerp(from, to, end);
        runOpen = end >= 1f;
        return true;
    }

    private static Vector2 PointAt(Vector2 from, Vector2 to, float amount, Rect clip)
    {
        if (amount <= 0f)
        {
            return from;
        }

        if (amount >= 1f)
        {
            return to;
        }

        return Vector2.Clamp(Vector2.Lerp(from, to, amount), clip.Min, clip.Max);
    }

    private static bool IsFinite(Vector2 point) => float.IsFinite(point.X) && float.IsFinite(point.Y);
}
