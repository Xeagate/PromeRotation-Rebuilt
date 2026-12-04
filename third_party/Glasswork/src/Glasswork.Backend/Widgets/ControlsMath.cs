using System;
using System.Numerics;

namespace Glasswork.Backend;

internal static class ControlsMath
{
    public const float ArcStart = -MathF.PI * 0.5f;
    public const float FullTurn = MathF.PI * 2f;

    // ImGui's own slider also moves a hundredth of the range per arrow press when it has no step.
    public const float KeyboardStepsAcrossRange = 100f;

    public static float SliderFraction(float value, float min, float max)
    {
        var span = max - min;
        if (span == 0f)
        {
            return 0f;
        }

        return Math.Clamp((value - min) / span, 0f, 1f);
    }

    public static float SliderValue(float fraction, float min, float max) =>
        min + (max - min) * Math.Clamp(fraction, 0f, 1f);

    public static float SliderSnap(float value, float min, float max, float step)
    {
        var low = MathF.Min(min, max);
        var high = MathF.Max(min, max);
        var clamped = Math.Clamp(value, low, high);
        if (step <= 0f)
        {
            return clamped;
        }

        var steps = MathF.Round((clamped - min) / step);
        return Math.Clamp(min + steps * step, low, high);
    }

    public static int SliderIntValue(float fraction, int min, int max) =>
        min + (int)MathF.Round((max - min) * Math.Clamp(fraction, 0f, 1f));

    public static float SliderNudge(float value, float min, float max, float step, int direction)
    {
        var span = max - min;
        var amount = step > 0f ? MathF.CopySign(step, span) : span / KeyboardStepsAcrossRange;
        return SliderSnap(value + direction * amount, min, max, step);
    }

    public static int WholeStep(int step) => Math.Max(step, 1);

    public static float ThumbCenter(float trackLeft, float trackRight, float thumbSize, float fraction)
    {
        var left = trackLeft + thumbSize * 0.5f;
        var right = trackRight - thumbSize * 0.5f;
        if (right <= left)
        {
            return (trackLeft + trackRight) * 0.5f;
        }

        return left + (right - left) * Math.Clamp(fraction, 0f, 1f);
    }

    public static float FractionAt(float trackLeft, float trackRight, float thumbSize, float x)
    {
        var left = trackLeft + thumbSize * 0.5f;
        var right = trackRight - thumbSize * 0.5f;
        if (right <= left)
        {
            return 0f;
        }

        return Math.Clamp((x - left) / (right - left), 0f, 1f);
    }

    public static int StepperApply(int value, int delta, int min, int max)
    {
        var low = Math.Min(min, max);
        var high = Math.Max(min, max);
        return (int)Math.Clamp((long)value + delta, low, high);
    }

    public static bool CanDecrease(int value, int min, int max) => value > Math.Min(min, max);

    public static bool CanIncrease(int value, int min, int max) => value < Math.Max(min, max);

    public static int StepperHalf(float x, float centerX) => x < centerX ? -1 : 1;

    public static int RepeatCount(float previousSeconds, float currentSeconds, float delay, float rate)
    {
        if (currentSeconds < 0f)
        {
            return 0;
        }

        if (previousSeconds < 0f)
        {
            return 1;
        }

        if (currentSeconds <= previousSeconds)
        {
            return 0;
        }

        if (rate <= 0f)
        {
            return previousSeconds < delay && currentSeconds >= delay ? 1 : 0;
        }

        return Pulses(currentSeconds, delay, rate) - Pulses(previousSeconds, delay, rate);
    }

    public static int SegmentIndexAt(float x, float left, float cellWidth, int count)
    {
        if (count <= 0 || cellWidth <= 0f)
        {
            return 0;
        }

        return Math.Clamp((int)MathF.Floor((x - left) / cellWidth), 0, count - 1);
    }

    public static int NextSegment(int current, int count)
    {
        if (count <= 0)
        {
            return 0;
        }

        return (Math.Clamp(current, 0, count - 1) + 1) % count;
    }

    public static int SegmentActivated(int current, int count, bool keyboard, float pointerX, float left, float cellWidth) =>
        keyboard ? NextSegment(current, count) : SegmentIndexAt(pointerX, left, cellWidth, count);

    public static float SegmentCoverage(float pillLeft, float pillWidth, float cellLeft, float cellWidth)
    {
        if (cellWidth <= 0f)
        {
            return 0f;
        }

        var overlap = MathF.Min(pillLeft + pillWidth, cellLeft + cellWidth) - MathF.Max(pillLeft, cellLeft);
        return Math.Clamp(overlap / cellWidth, 0f, 1f);
    }

    public static float ArcSweep(float fraction) => FullTurn * Math.Clamp(fraction, 0f, 1f);

    public static Vector2 PointOnCircle(Vector2 center, float radius, float angle) =>
        center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;

    private static int Pulses(float heldSeconds, float delay, float rate) =>
        heldSeconds < delay ? 0 : (int)((heldSeconds - delay) / rate) + 1;
}
