using System;
using System.Globalization;
using Glasswork.Layout;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// The HUD kit: rings, bars, segmented bars, timers and pills, each a few nodes over a <see cref="Surface"/>. Every colour
/// and length but the caller's own comes from the surface's Look. The ring and the bar sweep toward a new fraction on the
/// Look's Spring, so a jump from a fifth to four fifths is seen travelling; <see cref="Look.ReduceMotion"/> snaps it.
/// </summary>
public static class Hud
{
    /// <summary>The characters a formatted time needs at most; 999:59:59, the longest the timer shows, takes nine.</summary>
    public const int TimeChars = 16;

    /// <summary>The gap between the segments of a <see cref="SegmentedBar"/> unless one is given, in logical units.</summary>
    public const float DefaultSegmentGap = 2f;

    private const int ShownSlot = 0;
    private const int VelocitySlot = 1;
    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;
    private const int SecondsPerHour = 3600;
    private const int TimeLines = 1;
    private const int PillLines = 1;
    private const string TwoDigits = "D2";

    // 999:59:59, the longest time the buffer formats; anything past it reads the same.
    private const float MaxSeconds = 3_599_999f;

    /// <summary>A track over the full circle in <see cref="Look.SecondaryFill"/> (or <paramref name="track"/>) and a progress arc of <paramref name="fraction"/>, clamped to 0 to 1 (a non-finite fraction reads as 0), clockwise from <paramref name="startAngle"/> (radians, 0 at the top), both stroked at <paramref name="thickness"/> inside a <paramref name="diameter"/> box; an empty fraction draws the track alone.</summary>
    public static void Ring(Surface surface, float fraction, float diameter, float thickness, Color color, Color? track = null, float startAngle = 0f)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        using (surface.Overlay(Square(diameter)))
        {
            var shown = Sweep(surface, Fraction(fraction));
            surface.Arc(diameter, thickness, 0f, MathF.Tau, track ?? look.SecondaryFill);
            if (shown > 0f)
            {
                surface.Arc(diameter, thickness, startAngle, startAngle + shown * MathF.Tau, color);
            }
        }
    }

    /// <summary>A capsule track of <paramref name="width"/> by <paramref name="height"/> in <see cref="Look.SecondaryFill"/> (or <paramref name="track"/>) with a capsule fill of <paramref name="fraction"/> of the width from the leading edge, clamped to 0 to 1 (a non-finite fraction reads as 0); an empty fraction draws the track alone.</summary>
    public static void Bar(Surface surface, float fraction, float width, float height, Color color, Color? track = null)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        using (surface.Row(Capsule(width, height, track ?? look.SecondaryFill)))
        {
            var shown = Sweep(surface, Fraction(fraction));
            if (shown > 0f)
            {
                surface.Decoration(Capsule(shown * width, height, color));
            }
        }
    }

    /// <summary><paramref name="total"/> capsule segments sharing <paramref name="width"/> with <paramref name="gap"/> between them, the first <paramref name="filled"/> in <paramref name="color"/> and the rest in <see cref="Look.SecondaryFill"/> (or <paramref name="track"/>); nothing for a total of zero.</summary>
    public static void SegmentedBar(Surface surface, int filled, int total, float width, float height, Color color, Color? track = null, float gap = DefaultSegmentGap)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (total <= 0)
        {
            return;
        }

        var trackColor = track ?? surface.Look.SecondaryFill;
        var lit = Math.Clamp(filled, 0, total);
        var row = default(BoxStyle);
        row.Width = Dimension.Pixels(width);
        row.Height = Dimension.Pixels(height);
        row.Spacing = gap;
        using (surface.Row(row))
        {
            var segment = Capsule(0f, height, trackColor);
            segment.Width = Dimension.Fill();
            for (var index = 0; index < total; index++)
            {
                segment.Fill = index < lit ? color : trackColor;
                surface.Decoration(segment);
            }
        }
    }

    /// <summary>A <see cref="Ring"/> of the remaining fraction at <see cref="Look.SliderTrackHeight"/> with the time centred in <see cref="TextRole.Mono"/>: minutes and seconds, or hours, minutes and seconds past an hour, rounded up so it reads 0:00 only when nothing remains.</summary>
    public static void Timer(Surface surface, float remainingSeconds, float totalSeconds, float diameter, Color color)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        var fraction = totalSeconds > 0f ? remainingSeconds / totalSeconds : 0f;
        Span<char> time = stackalloc char[TimeChars];
        var length = FormatTime(remainingSeconds, time);
        using (surface.Overlay(Square(diameter)))
        {
            Ring(surface, fraction, diameter, look.SliderTrackHeight, color);
            surface.Text(time[..length], TextRole.Mono, look.Label, TextAlign.Center, TimeLines);
        }
    }

    /// <summary>A capsule at <see cref="Look.ControlHeightSmall"/> with <see cref="Look.SpaceSmall"/> of horizontal padding, an optional icon at the Caption size and the text in semibold Caption, both in <paramref name="ink"/> over <paramref name="fill"/>. It hugs its content along a row; in a column, align it at the start so it keeps its width.</summary>
    public static void Pill(Surface surface, ReadOnlySpan<char> text, Color fill, Color ink, ReadOnlySpan<char> icon = default)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var look = surface.Look;
        var height = look.ControlHeightSmall;
        var layout = LayoutStyle.Default;
        layout.Axis = Axis.Horizontal;
        layout.Align = Align.Center;
        layout.Spacing = look.SpaceExtraSmall;
        layout.Padding = Insets.Symmetric(look.SpaceSmall, 0f);
        layout.Height = Dimension.Pixels(height);
        var style = default(BoxStyle);
        style.Layout = layout;
        style.Fill = fill;
        style.Radius = Corners.All(height * 0.5f);
        using (surface.Row(style))
        {
            if (!icon.IsEmpty)
            {
                surface.Icon(icon, look.Type.Size(TextRole.Caption), ink);
            }

            surface.Text(text, new TextStyle(TextRole.Caption, FontWeight.Semibold), ink, TextAlign.Start, PillLines);
        }
    }

    internal static int FormatTime(float seconds, Span<char> destination)
    {
        var total = WholeSeconds(seconds);
        var hours = total / SecondsPerHour;
        var minutes = total / SecondsPerMinute % MinutesPerHour;
        var remainder = total % SecondsPerMinute;
        var written = 0;
        if (hours > 0)
        {
            written += Write(hours, destination[written..], default);
            destination[written++] = ':';
            written += Write(minutes, destination[written..], TwoDigits);
        }
        else
        {
            written += Write(minutes, destination[written..], default);
        }

        destination[written++] = ':';
        written += Write(remainder, destination[written..], TwoDigits);
        return written;
    }

    private static int WholeSeconds(float seconds)
    {
        if (float.IsNaN(seconds) || seconds <= 0f)
        {
            return 0;
        }

        return (int)MathF.Ceiling(MathF.Min(seconds, MaxSeconds));
    }

    private static int Write(int value, Span<char> destination, ReadOnlySpan<char> format)
    {
        value.TryFormat(destination, out var written, format, CultureInfo.InvariantCulture);
        return written;
    }

    // Both refs are read before either is written. On the frame that creates the two slots, acquiring the second may grow
    // the slot table and leave the first ref on the old array, but that frame only writes the initial values back, so the
    // lost write changes nothing; on every later frame the slots exist and both refs stay valid.
    private static float Sweep(Surface surface, float target)
    {
        ref var velocity = ref surface.Value(VelocitySlot, 0f);
        ref var shown = ref surface.Value(ShownSlot, target);
        var look = surface.Look;
        if (look.ReduceMotion || !float.IsFinite(shown) || !float.IsFinite(velocity))
        {
            velocity = 0f;
            shown = target;
            return target;
        }

        var (next, nextVelocity) = look.Spring.Sample(surface.DeltaSeconds, shown, target, velocity);
        if (MathF.Abs(next - target) < Motion.RestDistance && MathF.Abs(nextVelocity) < Motion.RestDistance * look.Spring.NaturalFrequency)
        {
            velocity = 0f;
            shown = target;
            return target;
        }

        velocity = nextVelocity;
        shown = next;
        return next;
    }

    private static float Fraction(float value) => float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;

    private static BoxStyle Square(float side)
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Pixels(side);
        style.Height = Dimension.Pixels(side);
        return style;
    }

    private static BoxStyle Capsule(float width, float height, Color fill)
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Pixels(width);
        style.Height = Dimension.Pixels(height);
        style.Fill = fill;
        style.Radius = Corners.All(height * 0.5f);
        return style;
    }
}
