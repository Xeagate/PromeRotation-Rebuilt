namespace Glasswork.Effects;

/// <summary>How an emitter releases its particles.</summary>
public enum EmitterKind
{
    /// <summary>All at once from a point: <see cref="ParticleSpec.BurstCount"/> particles from the area's centre.</summary>
    Burst = 0,

    /// <summary>Continuously from a point, the area's centre, along <see cref="ParticleSpec.Direction"/>.</summary>
    Stream = 1,

    /// <summary>Continuously from anywhere in a rectangle, so the area stays evenly filled.</summary>
    Area = 2,
}
