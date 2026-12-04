using System;

namespace Glasswork;

/// <summary>A spring described by how it feels, a perceptual duration and a bounce, evaluated in closed form so a step of any length lands exactly on the curve.</summary>
/// <param name="Duration">The perceptual duration in seconds: a critically damped spring settles to within <see cref="RestFraction"/> of its target around this time. Bouncier springs ring for longer.</param>
/// <param name="Bounce">How much the spring overshoots, from -1 to 1: 0 is critically damped, positive values ring (1 never stops), negative values are overdamped and arrive late.</param>
public readonly record struct SpringSpec(float Duration, float Bounce)
{
    /// <summary>The fraction of the distance still to travel that counts as settled: a thousandth, the convention the duration is defined by.</summary>
    public const float RestFraction = 0.001f;

    /// <summary>The natural frequency times the duration: the dimensionless time at which a critically damped spring released from rest is within <see cref="RestFraction"/> of its target, the root of (1 + u) e^(-u) = RestFraction.</summary>
    public const float SettleConstant = 9.2334135f;

    /// <summary>The everyday spring: 0.30 seconds, no bounce.</summary>
    public static readonly SpringSpec Smooth = new(0.30f, 0f);

    /// <summary>A quick spring for small controls: 0.20 seconds, no bounce.</summary>
    public static readonly SpringSpec Snappy = new(0.20f, 0f);

    /// <summary>A slow spring for large surfaces: 0.45 seconds, no bounce.</summary>
    public static readonly SpringSpec Gentle = new(0.45f, 0f);

    /// <summary>A playful spring: 0.35 seconds with a quarter of bounce.</summary>
    public static readonly SpringSpec Bouncy = new(0.35f, 0.25f);

    private const float MinBounce = -1f;
    private const float MaxBounce = 1f;
    private const double CriticalBand = 1e-6;

    /// <summary>True when the duration is zero or less: the spring arrives at once.</summary>
    public bool IsInstant => Duration <= 0f;

    /// <summary>The damping as a fraction of critical damping: 1 at bounce 0, 0 at bounce 1, 2 at bounce -1.</summary>
    public float DampingRatio => 1f - Math.Clamp(Bounce, MinBounce, MaxBounce);

    /// <summary>The undamped angular frequency in radians per second; infinite for an instant spring.</summary>
    public float NaturalFrequency => IsInstant ? float.PositiveInfinity : SettleConstant / Duration;

    /// <summary>The position after <paramref name="time"/> seconds of a spring released at <paramref name="from"/> toward <paramref name="to"/> with an initial velocity.</summary>
    public float Evaluate(float time, float from, float to, float initialVelocity) =>
        Sample(time, from, to, initialVelocity).Value;

    /// <summary>The velocity after <paramref name="time"/> seconds of a spring released at <paramref name="from"/> toward <paramref name="to"/> with an initial velocity.</summary>
    public float Velocity(float time, float from, float to, float initialVelocity) =>
        Sample(time, from, to, initialVelocity).Velocity;

    /// <summary>The position and velocity after <paramref name="time"/> seconds, computed together so a stepping caller pays for the exponentials once.</summary>
    public (float Value, float Velocity) Sample(float time, float from, float to, float initialVelocity)
    {
        if (IsInstant)
        {
            return (to, 0f);
        }

        if (time <= 0f)
        {
            return (from, initialVelocity);
        }

        var displacement = (double)from - to;
        var velocity = (double)initialVelocity;
        var omega = (double)NaturalFrequency;
        var dampingRatio = (double)DampingRatio;
        var seconds = (double)time;
        if (Math.Abs(dampingRatio - 1.0) < CriticalBand)
        {
            return Resolve(to, CriticallyDamped(displacement, velocity, omega, seconds));
        }

        if (dampingRatio < 1.0)
        {
            return Resolve(to, Underdamped(displacement, velocity, omega, dampingRatio, seconds));
        }

        return Resolve(to, Overdamped(displacement, velocity, omega, dampingRatio, seconds));
    }

    private static (float Value, float Velocity) Resolve(float to, (double Displacement, double Velocity) state) =>
        ((float)(to + state.Displacement), (float)state.Velocity);

    private static (double Displacement, double Velocity) CriticallyDamped(double displacement, double velocity, double omega, double seconds)
    {
        var decay = Math.Exp(-omega * seconds);
        var drift = velocity + omega * displacement;
        return ((displacement + drift * seconds) * decay, (velocity - omega * drift * seconds) * decay);
    }

    private static (double Displacement, double Velocity) Underdamped(double displacement, double velocity, double omega, double dampingRatio, double seconds)
    {
        var dampedOmega = omega * Math.Sqrt(1.0 - dampingRatio * dampingRatio);
        var decay = Math.Exp(-dampingRatio * omega * seconds);
        var phase = dampedOmega * seconds;
        var cosine = Math.Cos(phase);
        var sine = Math.Sin(phase);
        var ringing = (velocity + dampingRatio * omega * displacement) / dampedOmega;
        var pull = (omega * omega * displacement + dampingRatio * omega * velocity) / dampedOmega;
        return (decay * (displacement * cosine + ringing * sine), decay * (velocity * cosine - pull * sine));
    }

    private static (double Displacement, double Velocity) Overdamped(double displacement, double velocity, double omega, double dampingRatio, double seconds)
    {
        var spread = omega * Math.Sqrt(dampingRatio * dampingRatio - 1.0);
        var slowRoot = -dampingRatio * omega + spread;
        var fastRoot = -dampingRatio * omega - spread;
        var slowDecay = Math.Exp(slowRoot * seconds);
        var fastDecay = Math.Exp(fastRoot * seconds);
        var rootGap = slowRoot - fastRoot;
        var nextDisplacement = displacement * (slowRoot * fastDecay - fastRoot * slowDecay) + velocity * (slowDecay - fastDecay);
        var nextVelocity = displacement * slowRoot * fastRoot * (fastDecay - slowDecay) + velocity * (slowRoot * slowDecay - fastRoot * fastDecay);
        return (nextDisplacement / rootGap, nextVelocity / rootGap);
    }
}
