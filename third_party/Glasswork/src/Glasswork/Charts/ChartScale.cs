namespace Glasswork.Charts;

/// <summary>
/// A linear map from values to pixels: <see cref="DomainMinimum"/> lands on <see cref="RangeStart"/> and
/// <see cref="DomainMaximum"/> on <see cref="RangeEnd"/>, and values outside the domain extrapolate. A vertical value
/// axis starts at the plot's bottom edge and ends at its top, since screen pixels grow downward.
/// </summary>
/// <param name="DomainMinimum">The value at the start of the range.</param>
/// <param name="DomainMaximum">The value at the end of the range.</param>
/// <param name="RangeStart">The pixel coordinate of <see cref="DomainMinimum"/>.</param>
/// <param name="RangeEnd">The pixel coordinate of <see cref="DomainMaximum"/>.</param>
public readonly record struct ChartScale(float DomainMinimum, float DomainMaximum, float RangeStart, float RangeEnd)
{
    /// <summary>The value axis of a plot: the bottom of the domain on the plot's bottom edge, the top on its top edge.</summary>
    public static ChartScale Vertical(float minimum, float maximum, Rect plot) => new(minimum, maximum, plot.Max.Y, plot.Min.Y);

    /// <summary>The pixel coordinate of <paramref name="value"/>; an empty domain maps every value to the middle of the range.</summary>
    public float Map(float value)
    {
        var span = (double)DomainMaximum - DomainMinimum;
        if (!(span > 0.0 || span < 0.0) || !double.IsFinite(span))
        {
            return (RangeStart + RangeEnd) * 0.5f;
        }

        return (float)(RangeStart + (value - (double)DomainMinimum) / span * ((double)RangeEnd - RangeStart));
    }

    /// <summary>The value at pixel coordinate <paramref name="position"/>; an empty range maps every position to the bottom of the domain.</summary>
    public float Invert(float position)
    {
        var span = (double)RangeEnd - RangeStart;
        if (!(span > 0.0 || span < 0.0) || !double.IsFinite(span))
        {
            return DomainMinimum;
        }

        return (float)(DomainMinimum + (position - (double)RangeStart) / span * ((double)DomainMaximum - DomainMinimum));
    }
}
