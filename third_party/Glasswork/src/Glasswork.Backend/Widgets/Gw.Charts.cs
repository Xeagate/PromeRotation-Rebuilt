using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Charts;
using Glasswork.Charts;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const float ChartRows = 4f;
    private const float DonutRows = 3f;
    private const float GaugeRows = 2f;
    private const uint OrdinalMix = 0x9E3779B1u;

    private static readonly ChartTracks Tracks = new();
    private static readonly ChartOrdinals SparklineOrdinals = new();
    private static int tracksSweptFrame = -1;

    /// <summary>
    /// A small line through <paramref name="values"/> with a soft gradient under it when <paramref name="fill"/> is set,
    /// for a table cell or a row: <paramref name="width"/> logical units wide (the available width when zero) and
    /// <paramref name="height"/> tall (the Look's small control height when zero), fitted to the values' own range, in
    /// the accent or <paramref name="color"/>. Values that are not finite break the line. It reserves its size like
    /// <c>ImGui.Dummy</c> and keeps what it last showed, so new values spring from the old ones on the Look's spring
    /// (snapping under reduced motion or when the count changes). It is keyed by its order among the sparklines of the
    /// current id scope, so a list that pushes an id per row keeps each row's line its own.
    /// </summary>
    public static void Sparkline(ReadOnlySpan<float> values, float width = 0f, float height = 0f, Color? color = null, bool fill = true)
    {
        var look = Frame.Look;
        var lineWidth = width > 0f ? Px(width) : MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var size = new Vector2(lineWidth, Px(height > 0f ? height : look.ControlHeightSmall));
        var scope = ImGui.GetID("##gw.sparkline"u8);
        var key = scope + (uint)SparklineOrdinals.Next(Frame.FrameIndex, scope) * OrdinalMix;
        var rect = Display(size, out var disabled);
        ref var track = ref TrackFor(key, out var created);
        var reshaped = Tracks.Fit(ref track, 1, values.Length) | created;
        var span = ChartData.Extent(values, out var low, out var high) ? high - low : 0f;
        Follow(ref track, 0, values, reshaped, ChartMotion.Tolerance(span));
        if (!ImGui.IsRectVisible(rect.Min, rect.Max))
        {
            return;
        }

        ChartPaint.Sparkline(ImGui.GetWindowDrawList(), rect, track.Shown, Dimmed(color ?? look.Accent, disabled), fill, look, Frame.Scale);
    }

    /// <summary>
    /// A chart of <paramref name="series"/> over shared categories as lines, areas, bars or stacked bars, reserving one
    /// item <paramref name="width"/> logical units wide (the available width when zero) and as tall as the style says.
    /// Value labels in Caption and <c>SecondaryLabel</c> sit on the leading edge with a gridline in <c>Separator</c> at
    /// each nice tick, category labels sit under the plot (every other one, or fewer, when they would touch), and a
    /// legend follows when there is more than one series. Series take their own colour or the next of
    /// <see cref="ChartPalette"/>. While the item is hovered a guide marks the category under the pointer (a hairline
    /// with a dot on each line, or a wash behind a band of bars) and a card lists each series' value there. The chart
    /// keeps what it last showed, keyed by its item id, so new data and a new axis spring from the old ones on the
    /// Look's spring, snapping under reduced motion or when the series count or a series' length changes. It dims inside
    /// <c>ImGui.BeginDisabled</c> and takes no hover there. The spans stay the caller's.
    /// </summary>
    public static void Chart(ImU8String id, ChartKind kind, ReadOnlySpan<ChartSeries> series, in ChartStyle style = default, float width = 0f)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var chartWidth = width > 0f ? Px(width) : MathF.Max(ImGui.GetContentRegionAvail().X, 1f);
        var height = Px(style.Height > 0f ? style.Height : look.RowHeight * ChartRows);
        var anonymous = PushAnonymousId(id);
        var item = Reserve(IdFor(id, "##gw.chart"u8), new Vector2(chartWidth, height));
        PopAnonymousId(anonymous);
        var bounds = item.Rect;
        var layout = ChartPaint.Layout(bounds, in style, series, look, scale);
        ChartData.Extent(series, kind == ChartKind.StackedBar, out var low, out var high);
        var targetCount = ChartTicks.TargetCount(layout.PlotHeight(bounds), layout.LineHeight);
        var ticks = ChartTicks.Fit(low, high, kind != ChartKind.Line, style.Minimum, style.Maximum, targetCount);
        var stride = ChartData.CategoryCount(series);
        ref var track = ref TrackFor(item.Id, out var created);
        var reshaped = Tracks.Fit(ref track, series) | created;
        var tolerance = ChartMotion.Tolerance(ticks.Span);
        for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
        {
            Follow(ref track, seriesIndex, series[seriesIndex].Values.Span, reshaped, tolerance);
        }

        FollowAxis(ref track, ticks, reshaped);
        if (!ImGui.IsRectVisible(bounds.Min, bounds.Max))
        {
            return;
        }

        var colors = ChartScratch.Colors(series.Length);
        for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
        {
            colors[seriesIndex] = ChartPalette.For(look, in series[seriesIndex], seriesIndex);
        }

        var picture = new ChartPicture
        {
            Kind = kind,
            Series = series,
            Shown = track.Shown,
            Stride = stride,
            Colors = colors,
            Ticks = ticks,
            Minimum = track.Minimum.Current,
            Maximum = track.Maximum.Current,
            Style = style,
            Hovered = item.Hovered && !item.Disabled,
            Pointer = ImGui.GetIO().MousePos,
            Opacity = item.Disabled ? DisabledAlpha : 1f,
        };

        var drawList = ImGui.GetWindowDrawList();
        ChartPaint.Chart(drawList, bounds, in layout, in picture, look, scale);
        FocusRing(drawList, in item, Corners.All(Px(look.RadiusSmall)), look.CornerStyle);
    }

    /// <summary>
    /// A donut of <paramref name="values"/>, one segment each in the colours of <see cref="ChartPalette"/>, drawn as
    /// arcs with round caps and a gap of the Look's extra small spacing between them, starting at the top and running
    /// clockwise, <paramref name="diameter"/> logical units across (the Look's row height three times over when zero).
    /// <paramref name="centerText"/> sits in the hole in Title2; while the pointer rests on a segment that segment lifts
    /// outward and the hole shows its label from <paramref name="labels"/> and its share of the whole instead. Values that
    /// are not finite or not positive take no room. The segments spring from their old sizes to new ones, keyed by the
    /// item id, and snap under reduced motion or when the count changes.
    /// </summary>
    public static void DonutChart(ImU8String id, ReadOnlySpan<float> values, ReadOnlySpan<string> labels, float diameter = 0f, ReadOnlySpan<char> centerText = default)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var size = Px(diameter > 0f ? diameter : look.RowHeight * DonutRows);
        var anonymous = PushAnonymousId(id);
        var item = Reserve(IdFor(id, "##gw.donut"u8), new Vector2(size, size));
        PopAnonymousId(anonymous);
        var count = values.Length;
        ref var track = ref TrackFor(item.Id, out var created);
        var reshaped = Tracks.Fit(ref track, 2, count) | created;
        Follow(ref track, 0, values, reshaped, ChartMotion.Tolerance(ChartGeometry.Total(values, out _)));
        var ring = ChartPaint.Ring(item.Rect, look, scale);
        var hovered = item.Hovered && !item.Disabled
            ? ChartHitTest.Segment(track.CurrentOf(0), ChartGeometry.TopAngle, ring.Center, ring.Inner, ring.Outer + ring.Lift, ImGui.GetIO().MousePos)
            : -1;
        var lifts = ChartScratch.Third(count);
        for (var index = 0; index < count; index++)
        {
            lifts[index] = index == hovered ? 1f : 0f;
        }

        Follow(ref track, 1, lifts, reshaped, Glasswork.Motion.RestDistance);
        if (!ImGui.IsRectVisible(item.Rect.Min, item.Rect.Max))
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var opacity = item.Disabled ? DisabledAlpha : 1f;
        ChartPaint.Donut(drawList, item.Rect, track.CurrentOf(0), track.CurrentOf(1), hovered, values, labels, centerText, look, scale, opacity);
        FocusRing(drawList, in item, Corners.All(size * 0.5f), CornerStyle.Circular);
    }

    /// <summary>
    /// A gauge: a 240 degree track open at the bottom in the quiet fill, with an arc in the accent or
    /// <paramref name="color"/> sweeping clockwise to <paramref name="fraction"/> (clamped to 0 to 1; not finite reads as
    /// 0), both with round caps, the fraction as a percentage in Title2 in the centre and an optional
    /// <paramref name="label"/> in Caption in the opening. <paramref name="diameter"/> logical units across, the Look's
    /// row height twice over when zero. Stateless, like <see cref="ProgressRing"/>: animate the fraction yourself if it
    /// should glide. It reserves its size like <c>ImGui.Dummy</c> and dims inside <c>ImGui.BeginDisabled</c>.
    /// </summary>
    public static void Gauge(float fraction, float diameter = 0f, ReadOnlySpan<char> label = default, Color? color = null)
    {
        var look = Frame.Look;
        var size = Px(diameter > 0f ? diameter : look.RowHeight * GaugeRows);
        var rect = Display(new Vector2(size, size), out var disabled);
        if (!ImGui.IsRectVisible(rect.Min, rect.Max))
        {
            return;
        }

        ChartPaint.Gauge(ImGui.GetWindowDrawList(), rect, fraction, label, color ?? look.Accent, look, Frame.Scale, disabled ? DisabledAlpha : 1f);
    }

    /// <summary>The values the chart, donut or sparkline keyed by <paramref name="id"/> showed when it was last drawn, series after series, each as long as the longest; false when none is kept.</summary>
    internal static bool TryShownValues(uint id, out ReadOnlySpan<float> shown)
    {
        if (!Tracks.Contains(id))
        {
            shown = default;
            return false;
        }

        shown = Tracks.Get(id, out _).Shown;
        return true;
    }

    private static ref ChartTrack TrackFor(uint id, out bool created)
    {
        var frame = Frame.FrameIndex;
        if (frame != tracksSweptFrame)
        {
            tracksSweptFrame = frame;
            Tracks.Sweep(frame);
        }

        return ref Tracks.Get(id, out created);
    }

    private static void Follow(ref ChartTrack track, int seriesIndex, ReadOnlySpan<float> target, bool snap, float tolerance)
    {
        var look = Frame.Look;
        ChartMotion.Follow(track.CurrentOf(seriesIndex), track.VelocityOf(seriesIndex), target, snap || look.ReduceMotion, look.Spring, Frame.DeltaSeconds, tolerance);
    }

    private static void FollowAxis(ref ChartTrack track, ChartRange ticks, bool snap)
    {
        if (snap)
        {
            track.Minimum.Snap(ticks.Minimum);
            track.Maximum.Snap(ticks.Maximum);
            return;
        }

        Drive(ref track.Minimum, ticks.Minimum, Frame.Look.Spring);
        Drive(ref track.Maximum, ticks.Maximum, Frame.Look.Spring);
    }
}
