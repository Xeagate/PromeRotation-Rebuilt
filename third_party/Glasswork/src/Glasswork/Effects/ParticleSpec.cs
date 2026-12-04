using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// What an emitter releases: the shape, how many and how often, how long each lives, how it moves, how its size and
/// opacity change over its life, and its colours. Lengths are in logical units, which the emitter's scale turns into
/// pixels. A range is a <see cref="Vector2"/> of its minimum and maximum, and each particle draws its own value from it.
/// A plain copy with <c>with</c> is cheap: the colours are shared, not copied.
/// </summary>
public struct ParticleSpec
{
    /// <summary>What each particle looks like.</summary>
    public ParticleShape Shape;

    /// <summary>Particles per second for <see cref="EmitterKind.Stream"/> and <see cref="EmitterKind.Area"/>.</summary>
    public float Rate;

    /// <summary>Particles per burst.</summary>
    public int BurstCount;

    /// <summary>Seconds each particle lives, minimum and maximum.</summary>
    public Vector2 Lifetime;

    /// <summary>The launch speed in logical units per second, minimum and maximum.</summary>
    public Vector2 Speed;

    /// <summary>The launch direction in radians: 0 is up and angles turn clockwise, so a quarter turn is right.</summary>
    public float Direction;

    /// <summary>Radians either side of <see cref="Direction"/> a launch may turn; pi sends particles every way.</summary>
    public float Spread;

    /// <summary>A constant acceleration in logical units per second squared; a positive Y pulls down the screen.</summary>
    public Vector2 Gravity;

    /// <summary>The fraction of its velocity a particle loses each second, 0 to 1.</summary>
    public float Drag;

    /// <summary>A smooth wandering drift in logical units per second, different for every particle: snow's sway, dust's float.</summary>
    public float Turbulence;

    /// <summary>The size in logical units, minimum and maximum: a diameter for dots and stars, an edge for squares, a length for streaks.</summary>
    public Vector2 Size;

    /// <summary>The size multiplier at the end of life; 1 keeps the size, 0 shrinks a particle to nothing.</summary>
    public float SizeEnd;

    /// <summary>Radians per second each particle turns, minimum and maximum; a negative value turns anticlockwise.</summary>
    public Vector2 Spin;

    /// <summary>The fraction of its life a particle spends fading in from transparent.</summary>
    public float FadeIn;

    /// <summary>The fraction of its life a particle spends fading out to transparent.</summary>
    public float FadeOut;

    /// <summary>0 to 1, how deep each particle's opacity flickers on its own rhythm.</summary>
    public float Twinkle;

    /// <summary>The colours: each particle picks one, or runs through them all when <see cref="ColorOverLife"/> is set. Empty takes the emitter's default, the Look's <c>Accent</c> through <c>Gw</c>.</summary>
    public ReadOnlyMemory<Color> Colors;

    /// <summary>When set, every particle runs through <see cref="Colors"/> from the first to the last over its life (up to four of them) instead of picking one, the way an ember cools.</summary>
    public bool ColorOverLife;
}
