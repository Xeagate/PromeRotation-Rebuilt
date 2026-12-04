using System;

namespace Glasswork.Backend.Charts;

internal static class ChartMotion
{
    public static void Follow(Span<float> current, Span<float> velocity, ReadOnlySpan<float> target, bool snap, SpringSpec spec, float deltaSeconds, float tolerance)
    {
        if (snap)
        {
            Snap(current, velocity, target);
            return;
        }

        Step(current, velocity, target, spec, deltaSeconds, tolerance);
    }

    public static void Step(Span<float> current, Span<float> velocity, ReadOnlySpan<float> target, SpringSpec spec, float deltaSeconds, float tolerance)
    {
        var restSpeed = tolerance * spec.NaturalFrequency;
        for (var index = 0; index < current.Length; index++)
        {
            var goal = index < target.Length ? target[index] : float.NaN;
            var value = current[index];
            if (!float.IsFinite(goal) || !float.IsFinite(value))
            {
                current[index] = goal;
                velocity[index] = 0f;
                continue;
            }

            var (next, nextVelocity) = spec.Sample(deltaSeconds, value, goal, velocity[index]);
            if (MathF.Abs(next - goal) < tolerance && !(MathF.Abs(nextVelocity) >= restSpeed))
            {
                current[index] = goal;
                velocity[index] = 0f;
                continue;
            }

            current[index] = next;
            velocity[index] = nextVelocity;
        }
    }

    public static void Snap(Span<float> current, Span<float> velocity, ReadOnlySpan<float> target)
    {
        for (var index = 0; index < current.Length; index++)
        {
            current[index] = index < target.Length ? target[index] : float.NaN;
            velocity[index] = 0f;
        }
    }

    public static float Tolerance(float span) => Motion.RestDistance * MathF.Max(MathF.Abs(span), Motion.RestDistance);
}
