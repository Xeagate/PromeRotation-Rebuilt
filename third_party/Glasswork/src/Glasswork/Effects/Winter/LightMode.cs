namespace Glasswork.Effects;

/// <summary>How the bulbs of a light string change their brightness over time.</summary>
public enum LightMode : byte
{
    /// <summary>Each bulb flickers on its own rhythm, dipping now and then, the way old strings shimmer.</summary>
    Twinkle = 0,

    /// <summary>A wave of brightness runs along the string from its start to its end.</summary>
    Chase = 1,

    /// <summary>The whole string swells and dims together, slowly.</summary>
    Breathe = 2,

    /// <summary>Every bulb burns at full brightness; what reduced motion shows whatever the mode.</summary>
    Steady = 3,
}
