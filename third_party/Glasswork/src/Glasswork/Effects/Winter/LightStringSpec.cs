using System;

namespace Glasswork.Effects;

/// <summary>
/// A strand of lights hung between two points: how many bulbs, how far the wire sags, how the bulbs shine and how
/// fast, their size and glow, how far the wind swings the strand, and the colours. Zero in a field takes its default,
/// so <c>new LightStringSpec { Mode = LightMode.Chase }</c> is a complete spec, and
/// <see cref="WinterPresets.Lights"/> sets the wire and the bulbs from a Look.
/// </summary>
public struct LightStringSpec
{
    /// <summary>Bulbs along the strand, evenly spaced; 0 takes 12.</summary>
    public int Bulbs;

    /// <summary>How far the wire's middle hangs below the straight line between its ends, in logical units; 0 takes 16.</summary>
    public float Sag;

    /// <summary>How the bulbs change their brightness.</summary>
    public LightMode Mode;

    /// <summary>A multiplier on the mode's pace; 0 takes 1.</summary>
    public float Speed;

    /// <summary>A bulb's height in logical units; 0 takes 5.5.</summary>
    public float BulbSize;

    /// <summary>The radius of a bulb's glow in logical units; 0 takes 13, and a negative radius draws the bulbs without glows.</summary>
    public float Glow;

    /// <summary>How far the strand's middle swings at the wind's fullest lean, in logical units; 0 takes 3.</summary>
    public float Sway;

    /// <summary>The wire's colour; transparent takes a dark green.</summary>
    public Color Wire;

    /// <summary>The bulbs' colours, taken in turn along the strand; empty takes red, amber, green, blue and warm white.</summary>
    public ReadOnlyMemory<Color> Colors;
}
