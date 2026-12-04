namespace Glasswork.Effects;

/// <summary>What one particle looks like. Its size is a diameter for dots and stars, an edge for squares and a length for streaks.</summary>
public enum ParticleShape : byte
{
    /// <summary>A soft round dot.</summary>
    Dot = 0,

    /// <summary>A confetti square that spins and flutters, its back a shade darker.</summary>
    Square = 1,

    /// <summary>A line along the velocity, bright at its head and fading toward its tail, longer the faster it moves.</summary>
    Streak = 2,

    /// <summary>A four-point sparkle, bright at its centre with arms fading to their tips.</summary>
    Star = 3,
}
