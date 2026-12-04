using System;
using System.Numerics;
using Glasswork.Glass;

namespace Glasswork.Backend;

internal static class PointerLean
{
    public const float Reach = 180f;
    public const float MaxLean = 0.6f;
    public const float SmoothSeconds = 0.12f;
    public const float SettlePixels = 0.01f;
    public const float SettlePresence = Motion.RestDistance;
    private const float Epsilon = 1e-6f;

    public static float Weight(float distance)
    {
        var closeness = 1f - Math.Clamp(distance / Reach, 0f, 1f);
        return closeness * closeness * (3f - 2f * closeness);
    }

    public static Vector2 Lean(Vector2 lightDirection, Vector2 shapeCenter, Vector2 pointer, float weight)
    {
        weight = Math.Clamp(weight, 0f, 1f);
        if (weight <= 0f)
        {
            return lightDirection;
        }

        var toward = pointer - shapeCenter;
        if (toward.LengthSquared() < Epsilon)
        {
            return lightDirection;
        }

        toward = Vector2.Normalize(toward);
        var mixed = Vector2.Lerp(lightDirection, toward, weight * MaxLean);
        return mixed.LengthSquared() < Epsilon ? lightDirection : Vector2.Normalize(mixed);
    }

    public static float DistanceToShape(in GlassShape shape, Vector2 point)
    {
        var radius = MathF.Max(0f, MathF.Min(shape.Radius, MathF.Min(shape.HalfSize.X, shape.HalfSize.Y)));
        var local = Vector2.Abs(point - shape.Center) - (shape.HalfSize - new Vector2(radius));
        var outside = Vector2.Max(local, Vector2.Zero).Length() - radius;
        return MathF.Max(outside, 0f);
    }

    public static float Distance(ReadOnlySpan<GlassShape> shapes, Vector2 point, out Vector2 nearestCenter)
    {
        var best = float.MaxValue;
        nearestCenter = point;
        for (var shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
        {
            var distance = DistanceToShape(in shapes[shapeIndex], point);
            if (distance >= best)
            {
                continue;
            }

            best = distance;
            nearestCenter = shapes[shapeIndex].Center;
        }

        return best;
    }

    public static float Smooth(float current, float target, float deltaSeconds) =>
        current + (target - current) * Fraction(deltaSeconds);

    public static Vector2 Smooth(Vector2 current, Vector2 target, float deltaSeconds) =>
        current + (target - current) * Fraction(deltaSeconds);

    public static float Settle(float current, float target, float deltaSeconds, float threshold)
    {
        var next = Smooth(current, target, deltaSeconds);
        return MathF.Abs(target - next) < threshold ? target : next;
    }

    public static Vector2 Settle(Vector2 current, Vector2 target, float deltaSeconds, float threshold)
    {
        var next = Smooth(current, target, deltaSeconds);
        return Vector2.DistanceSquared(target, next) < threshold * threshold ? target : next;
    }

    private static float Fraction(float deltaSeconds) => 1f - MathF.Exp(-MathF.Max(deltaSeconds, 0f) / SmoothSeconds);
}

internal struct PointerLeanState
{
    private const float PresenceFloor = 0.001f;

    public Vector2 Position;
    public float Presence;

    public readonly bool IsActive => Presence > PresenceFloor;

    public void Advance(bool pointerValid, Vector2 pointer, float deltaSeconds)
    {
        if (pointerValid)
        {
            Position = Presence <= PresenceFloor ? pointer : PointerLean.Settle(Position, pointer, deltaSeconds, PointerLean.SettlePixels);
        }

        Presence = PointerLean.Settle(Presence, pointerValid ? 1f : 0f, deltaSeconds, PointerLean.SettlePresence);
    }
}
