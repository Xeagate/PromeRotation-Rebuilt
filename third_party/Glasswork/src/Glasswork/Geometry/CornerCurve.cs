namespace Glasswork;

/// <summary>The superellipse exponents behind <see cref="CornerStyle"/>, shared by every renderer so fills, strokes and glass agree.</summary>
public static class CornerCurve
{
    /// <summary>The exponent of a circular corner.</summary>
    public const float CircularExponent = 2f;

    /// <summary>The exponent of a continuous corner: |x|^e + |y|^e = r^e inside the corner box.</summary>
    public const float ContinuousExponent = 4.2f;

    /// <summary>The exponent for a style.</summary>
    public static float Exponent(CornerStyle style) =>
        style == CornerStyle.Continuous ? ContinuousExponent : CircularExponent;
}
