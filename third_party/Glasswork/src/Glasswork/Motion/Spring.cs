using System;

namespace Glasswork;

/// <summary>A critically damped smooth-damp: a value that follows whatever target it is handed each frame, carrying its velocity between frames so a moving target bends the motion instead of restarting it.</summary>
public struct Spring
{
    private bool moving;

    /// <summary>A spring resting at <paramref name="value"/>.</summary>
    public Spring(float value)
    {
        Value = value;
    }

    /// <summary>The current value.</summary>
    public float Value { get; private set; }

    /// <summary>The current velocity in units per second.</summary>
    public float Velocity { get; private set; }

    /// <summary>True while the spring sits on the target of its last step; a default spring rests at zero.</summary>
    public bool IsResting => !moving;

    /// <summary>Moves the value toward <paramref name="target"/> for <paramref name="deltaSeconds"/>, where <paramref name="smoothTime"/> is the seconds a resting spring takes to settle. The value never passes the target, and it snaps onto it and rests under <see cref="Motion.RestDistance"/>. Returns the new value.</summary>
    public float Step(float target, float smoothTime, float deltaSeconds)
    {
        if (smoothTime <= 0f)
        {
            return Arrive(target);
        }

        var spec = new SpringSpec(smoothTime, 0f);
        var before = Value - target;
        var (next, nextVelocity) = spec.Sample(deltaSeconds, Value, target, Velocity);
        var after = next - target;
        var crossedTarget = before * after < 0f;
        var rests = MathF.Abs(after) < Motion.RestDistance && MathF.Abs(nextVelocity) < Motion.RestDistance * spec.NaturalFrequency;
        if (crossedTarget || rests)
        {
            return Arrive(target);
        }

        Value = next;
        Velocity = nextVelocity;
        moving = true;
        return Value;
    }

    /// <summary>Ends the motion on <paramref name="target"/> with no velocity, the path reduced motion takes in place of <see cref="Step"/>. Returns the target.</summary>
    public float Arrive(float target)
    {
        SnapTo(target);
        return target;
    }

    /// <summary>Places the spring at <paramref name="value"/> at rest, as when a surface first appears or jumps without animating.</summary>
    public void SnapTo(float value)
    {
        Value = value;
        Velocity = 0f;
        moving = false;
    }

    /// <summary>Sets the velocity in units per second and keeps the value: a fling or a nudge the next steps carry toward the target.</summary>
    public void Launch(float velocity)
    {
        Velocity = velocity;
        moving = true;
    }

    /// <summary>The fraction of its distance a resting spring has covered after <paramref name="elapsed"/> seconds with the given smooth time: 0 at the start, 1 from <paramref name="smoothTime"/> on. The curve <see cref="Step"/> follows from rest, for callers that drive progress without state.</summary>
    public static float Settle(float elapsed, float smoothTime)
    {
        if (elapsed <= 0f)
        {
            return 0f;
        }

        if (smoothTime <= 0f)
        {
            return 1f;
        }

        var phase = SpringSpec.SettleConstant * elapsed / smoothTime;
        var progress = 1f - (1f + phase) * MathF.Exp(-phase);
        return progress >= 1f - SpringSpec.RestFraction ? 1f : progress;
    }
}
