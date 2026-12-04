using System;

namespace Glasswork.Backend.Charts;

internal struct ChartTrack
{
    public float[]? Current;
    public float[]? Velocity;
    public int[]? Lengths;
    public int SeriesCount;
    public int Stride;
    public SpringValue Minimum;
    public SpringValue Maximum;
    public int LastFrame;

    public readonly ReadOnlySpan<float> Shown => Current is null ? ReadOnlySpan<float>.Empty : Current.AsSpan(0, SeriesCount * Stride);

    public readonly Span<float> CurrentOf(int seriesIndex) => Current.AsSpan(seriesIndex * Stride, Stride);

    public readonly Span<float> VelocityOf(int seriesIndex) => Velocity.AsSpan(seriesIndex * Stride, Stride);
}
