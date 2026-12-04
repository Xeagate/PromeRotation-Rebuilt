using System;
using System.Numerics;
using Glasswork.Charts;

namespace Glasswork.Backend.Charts;

internal readonly ref struct ChartPicture
{
    public ChartKind Kind { get; init; }

    public ReadOnlySpan<ChartSeries> Series { get; init; }

    public ReadOnlySpan<float> Shown { get; init; }

    public int Stride { get; init; }

    public ReadOnlySpan<Color> Colors { get; init; }

    public ChartRange Ticks { get; init; }

    public float Minimum { get; init; }

    public float Maximum { get; init; }

    public ChartStyle Style { get; init; }

    public bool Hovered { get; init; }

    public Vector2 Pointer { get; init; }

    public float Opacity { get; init; }

    public bool Banded => Kind is ChartKind.Bar or ChartKind.StackedBar;

    public ReadOnlySpan<float> ShownOf(int seriesIndex) => Shown.Slice(seriesIndex * Stride, Stride);
}

internal readonly record struct ChartLayout(float LineHeight, float Gap, float Top, float Bottom, float CategoryRow, int LegendLines)
{
    public float PlotHeight(Rect bounds) => MathF.Max(bounds.Height - Top - Bottom, 0f);
}
