namespace Glasswork.Effects;

/// <summary>
/// How an element tilts toward the pointer while it hovers: how far it turns, how much it lifts, how strong a sheen
/// follows the pointer and how far a floating layer shifts against the turn. A zero field takes its default, so
/// <c>default</c> is the standard tilt with no sheen.
/// </summary>
public struct TiltSpec
{
    /// <summary>The turn <see cref="MaxDegrees"/> takes at zero: 6 degrees.</summary>
    public const float DefaultMaxDegrees = 6f;

    /// <summary>The scale <see cref="Lift"/> takes at zero: 1.02.</summary>
    public const float DefaultLift = 1.02f;

    /// <summary>The shift <see cref="Parallax"/> takes at zero: 6 logical units.</summary>
    public const float DefaultParallax = 6f;

    /// <summary>The furthest the element turns toward the pointer, in degrees, reached at its edges; 0 takes <see cref="DefaultMaxDegrees"/>.</summary>
    public float MaxDegrees;

    /// <summary>The scale about the centre while hovered; 0 or less takes <see cref="DefaultLift"/>, and 1 never lifts.</summary>
    public float Lift;

    /// <summary>0 to 1: the strength of a soft white highlight that follows the pointer; 0 draws none.</summary>
    public float Sheen;

    /// <summary>Logical units a layer at depth 1 shifts against a turn of <see cref="DefaultMaxDegrees"/>, in proportion to the turn's sine at other angles; 0 takes <see cref="DefaultParallax"/>.</summary>
    public float Parallax;

    /// <summary>The spec with every zero replaced by its default and the sheen limited to 0 to 1.</summary>
    public readonly TiltSpec WithDefaults() => new()
    {
        MaxDegrees = MaxDegrees != 0f ? MaxDegrees : DefaultMaxDegrees,
        Lift = Lift > 0f ? Lift : DefaultLift,
        Sheen = Easing.Clamp01(Sheen),
        Parallax = Parallax != 0f ? Parallax : DefaultParallax,
    };
}
