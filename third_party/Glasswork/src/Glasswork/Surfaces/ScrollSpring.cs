using System;

namespace Glasswork.Surfaces;

internal struct ScrollSpring
{
    // Half a pixel: closer than that the content cannot move on screen.
    private const float RestDistance = 0.5f;

    public float Current;
    public float Velocity;
    public float Target;
    public SpringSpec Spec;

    public readonly bool IsSettled => MathF.Abs(Current - Target) < RestDistance && ScrollPhysics.IsResting(Velocity);

    public void Start(float from, float velocity, float target, SpringSpec spec)
    {
        Current = from;
        Velocity = velocity;
        Target = target;
        Spec = spec;
    }

    public void Advance(float deltaSeconds)
    {
        var (value, velocity) = Spec.Sample(deltaSeconds, Current, Target, Velocity);
        Current = value;
        Velocity = velocity;
        if (!IsSettled)
        {
            return;
        }

        Current = Target;
        Velocity = 0f;
    }
}
