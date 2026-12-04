namespace Glasswork.Layout;

/// <summary>How a node sizes itself on one axis: fit the content, a logical length, a share of what the parent has left, or a fraction of the parent's inner length. A default dimension is <see cref="Auto"/>.</summary>
/// <param name="Kind">What <paramref name="Value"/> means.</param>
/// <param name="Value">The logical length for <see cref="DimensionKind.Pixels"/>, the weight for <see cref="DimensionKind.Fill"/>, the fraction for <see cref="DimensionKind.Fraction"/>; unused for <see cref="DimensionKind.Auto"/>.</param>
public readonly record struct Dimension(DimensionKind Kind, float Value)
{
    /// <summary>Fits the content.</summary>
    public static readonly Dimension Auto = default;

    /// <summary>A logical length, scaled to pixels when solving.</summary>
    public static Dimension Pixels(float value) => new(DimensionKind.Pixels, value);

    /// <summary>A share of what the parent has left on its main axis, in proportion to <paramref name="weight"/> among the Fill siblings; the whole proposal on any other axis.</summary>
    public static Dimension Fill(float weight = 1f) => new(DimensionKind.Fill, weight);

    /// <summary>A fraction, 0 to 1, of the parent's inner length on that axis.</summary>
    public static Dimension Fraction(float fraction) => new(DimensionKind.Fraction, fraction);

    /// <summary>True for a <see cref="DimensionKind.Fill"/> dimension.</summary>
    public bool IsFill => Kind == DimensionKind.Fill;

    /// <summary>A bare number is a logical length in pixels.</summary>
    public static implicit operator Dimension(float pixels) => Pixels(pixels);
}
