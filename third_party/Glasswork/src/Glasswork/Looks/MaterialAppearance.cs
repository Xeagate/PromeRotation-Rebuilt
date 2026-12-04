namespace Glasswork;

/// <summary>Whether a material takes the light or the dark tuning, or follows the Look.</summary>
public enum MaterialAppearance
{
    /// <summary>Follows <see cref="Look.IsLight"/>.</summary>
    Auto = 0,

    /// <summary>The light tuning, for dark ink.</summary>
    Light = 1,

    /// <summary>The dark tuning, for light ink.</summary>
    Dark = 2,
}
