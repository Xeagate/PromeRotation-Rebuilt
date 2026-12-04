using System;

namespace Glasswork;

/// <summary>A value animated by a <see cref="SpringSpec"/> toward a target it remembers: retarget it at any moment and the motion continues from its current position and velocity.</summary>
public struct SpringValue
{
    /// <summary>A spring value resting at <paramref name="value"/> with the given spec.</summary>
    public SpringValue(float value, SpringSpec spec)
    {
        Current = value;
        Target = value;
        Spec = spec;
    }

    /// <summary>The current value.</summary>
    public float Current { get; private set; }

    /// <summary>The current velocity in units per second.</summary>
    public float Velocity { get; private set; }

    /// <summary>The value the spring is heading for.</summary>
    public float Target { get; private set; }

    /// <summary>The duration and bounce of the motion; a default spec is instant.</summary>
    public SpringSpec Spec { get; set; }

    /// <summary>True when the value sits on its target: the distance under <see cref="Motion.RestDistance"/> and the velocity under what the spring would turn into that distance, never an equality test.</summary>
    public bool IsSettled =>
        MathF.Abs(Current - Target) < Motion.RestDistance &&
        MathF.Abs(Velocity) < Motion.RestDistance * Spec.NaturalFrequency;

    /// <summary>Heads for a new target, keeping the current value and velocity so the motion bends rather than jumps.</summary>
    public void Retarget(float target)
    {
        Target = target;
    }

    /// <summary>Heads for a new target at a new pace, keeping the current value and velocity.</summary>
    public void Retarget(float target, SpringSpec spec)
    {
        Target = target;
        Spec = spec;
    }

    /// <summary>Jumps to <paramref name="value"/> at rest, target included.</summary>
    public void Snap(float value)
    {
        Current = value;
        Target = value;
        Velocity = 0f;
    }

    /// <summary>Moves the value <paramref name="deltaSeconds"/> along the exact spring curve from its current state, and snaps onto the target once settled. Returns the new value.</summary>
    public float Advance(float deltaSeconds)
    {
        if (IsSettled)
        {
            Snap(Target);
            return Current;
        }

        var (next, nextVelocity) = Spec.Sample(deltaSeconds, Current, Target, Velocity);
        Current = next;
        Velocity = nextVelocity;
        if (IsSettled)
        {
            Snap(Target);
        }

        return Current;
    }
}
