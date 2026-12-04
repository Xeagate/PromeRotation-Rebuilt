namespace Glasswork.Effects;

/// <summary>
/// A coloured glow around a shape: soft rings that fall off outward on the curve the shadow uses, under the shape and
/// past its edge. The default draws nothing, because its intensity is 0.
/// </summary>
public struct GlowSpec
{
    /// <summary>The glow's colour; transparent takes the Look's <c>Accent</c>. Its own alpha multiplies the intensity.</summary>
    public Color Color;

    /// <summary>How far the glow reaches past the shape, in logical units; 0 takes 16.</summary>
    public float Radius;

    /// <summary>The alpha at the shape's edge, 0 to 1; 0 draws nothing.</summary>
    public float Intensity;

    /// <summary>Breaths per second; 0 holds the glow steady. A pulse breathes between 60 and 100 percent of <see cref="Intensity"/>, and holds at 100 percent under reduced motion.</summary>
    public float PulseHertz;
}
