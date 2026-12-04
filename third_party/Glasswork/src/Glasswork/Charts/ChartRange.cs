using System;

namespace Glasswork.Charts;

/// <summary>
/// A value axis: the values it spans and the step between its labelled ticks. The ticks are the whole multiples of
/// <see cref="Step"/> between <see cref="Minimum"/> and <see cref="Maximum"/>, both included, so a range widened to whole
/// steps by <see cref="ChartTicks.Nice"/> has a tick on each end and a range with a fixed bound may not.
/// </summary>
/// <param name="Minimum">The value at the bottom of the axis.</param>
/// <param name="Maximum">The value at the top of the axis.</param>
/// <param name="Step">The distance between two ticks, positive.</param>
public readonly record struct ChartRange(float Minimum, float Maximum, float Step)
{
    /// <summary>The most ticks a range reports, however small its step.</summary>
    public const int MaximumTickCount = 1000;

    // A multiple of the step within a millionth of a step past a bound still counts as on the bound, so float rounding never drops an end tick.
    private const double BoundTolerance = 1e-6;

    /// <summary>The distance from the bottom to the top of the axis.</summary>
    public float Span => Maximum - Minimum;

    /// <summary>How many ticks lie on the axis: zero when the step is not a positive finite number or the bounds are reversed.</summary>
    public int TickCount
    {
        get
        {
            if (!IsUsable)
            {
                return 0;
            }

            var last = Math.Floor(Maximum / (double)Step + BoundTolerance);
            var count = last - FirstMultiple + 1.0;
            return count <= 0.0 ? 0 : (int)Math.Min(count, MaximumTickCount);
        }
    }

    /// <summary>The value of the tick at <paramref name="index"/>, counted from the bottom; zero is never negative zero.</summary>
    public float Tick(int index) => (float)((FirstMultiple + index) * Step) + 0f;

    private bool IsUsable => Step > 0f && float.IsFinite(Step) && float.IsFinite(Minimum) && float.IsFinite(Maximum) && Maximum >= Minimum;

    private double FirstMultiple => Math.Ceiling(Minimum / (double)Step - BoundTolerance);
}
