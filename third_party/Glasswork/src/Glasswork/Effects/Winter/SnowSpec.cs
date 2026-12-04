namespace Glasswork.Effects;

/// <summary>
/// How a snow field falls: how much of it, how dense at its fullest, how fast, how hard the wind takes it, how large
/// the flakes are and their colours. A field at amount 0 is empty and one at 1 is a heavy fall; through <c>Gw</c> the
/// amount is multiplied by <see cref="Weather.Intensity"/>. Zero in a multiplier takes its default, so
/// <c>new SnowSpec { Amount = 0.6f }</c> is a complete spec, and <see cref="WinterPresets.Snow"/> sets the colours
/// from a Look.
/// </summary>
public struct SnowSpec
{
    /// <summary>0 to 1, the share of the field falling now; a change eases in over about a second as flakes fade in or out.</summary>
    public float Amount;

    /// <summary>Flakes per 100,000 square logical units at amount 1, across the three depths; 0 takes 140.</summary>
    public float Density;

    /// <summary>A multiplier on every flake's fall speed; 0 takes 1.</summary>
    public float FallSpeed;

    /// <summary>A multiplier on how far the wind carries the flakes; 0 takes 1.</summary>
    public float WindResponse;

    /// <summary>A multiplier on every flake's size; 0 takes 1.</summary>
    public float FlakeSize;

    /// <summary>The far and mid flakes' colour, its alpha multiplying theirs; transparent takes white.</summary>
    public Color Color;

    /// <summary>The near bokeh's colour, its alpha multiplying theirs; transparent takes a cool white.</summary>
    public Color BokehColor;
}
