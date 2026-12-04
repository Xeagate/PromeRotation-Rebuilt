namespace Glasswork.Effects;

/// <summary>The burst a firework shell opens into.</summary>
public enum FireworkShell : byte
{
    /// <summary>A round burst of stars flying out every way and fading as they slow, the commonest shell.</summary>
    Peony = 0,

    /// <summary>Long-lived stars that droop under heavy air into hanging golden trails, cooling as they fall.</summary>
    Willow = 1,

    /// <summary>Stars thrown out at one speed and evenly spaced angles, so they open as a single ring.</summary>
    Ring = 2,
}
