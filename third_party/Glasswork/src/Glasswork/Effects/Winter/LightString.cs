using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// The shape and the shine of a light string, for a painter: where the wire hangs (a parabola between its ends, sagging
/// by its sag plus the wind's lean) and how bright each bulb is at a moment in each <see cref="LightMode"/>. Pure
/// functions of their arguments, so the same time always gives the same lights.
/// </summary>
public static class LightString
{
    /// <summary>The bulbs a spec of 0 hangs.</summary>
    public const int DefaultBulbs = 12;

    /// <summary>The most bulbs one strand draws.</summary>
    public const int MaxBulbs = 128;

    private const float TwinkleRate = 5.3f;
    private const float TwinkleSlow = 1.7f;
    private const float TwinkleFloor = 0.55f;
    private const float ChaseRate = 2.2f;
    private const float ChaseSpacing = 0.55f;
    private const float ChaseFloor = 0.3f;
    private const float BreatheRate = 1.3f;
    private const float BreatheFloor = 0.45f;
    private const float BreatheRipple = 0.35f;
    private const float GoldenTurn = 2.3999631f;

    /// <summary>
    /// The point at <paramref name="along"/> (0 at <paramref name="start"/>, 1 at <paramref name="end"/>) of a wire
    /// that sags <paramref name="sag"/> pixels at its middle: down the screen, and sideways too when it is pushed by
    /// <paramref name="lean"/> pixels, a parabola that is zero at both ends.
    /// </summary>
    public static Vector2 Point(Vector2 start, Vector2 end, float sag, float lean, float along)
    {
        var bow = 4f * along * (1f - along);
        return Vector2.Lerp(start, end, along) + new Vector2(lean * bow, sag * bow);
    }

    /// <summary>Where bulb <paramref name="bulb"/> of <paramref name="bulbs"/> hangs along the wire, 0 to 1: evenly spaced, half a space in from each end.</summary>
    public static float BulbAlong(int bulb, int bulbs) => (bulb + 0.5f) / Math.Max(bulbs, 1);

    /// <summary>
    /// Bulb <paramref name="bulb"/>'s brightness at <paramref name="time"/> seconds, 0 to 1, in
    /// <paramref name="mode"/> at <paramref name="speed"/> times its pace: Twinkle flickers each bulb on two
    /// incommensurate rhythms of its own between about half and full; Chase sends a wave from the first bulb to the
    /// last; Breathe swells the whole string together with a slight ripple; Steady is always 1.
    /// </summary>
    public static float Brightness(LightMode mode, int bulb, double time, float speed = 1f)
    {
        var pace = (float)(time * (speed > 0f && float.IsFinite(speed) ? speed : 1f) % 3600.0);
        switch (mode)
        {
            case LightMode.Twinkle:
                var phase = bulb * GoldenTurn;
                var quick = 0.5f + 0.5f * ParticleWave.Sine(pace * TwinkleRate + phase);
                var slow = 0.5f + 0.5f * ParticleWave.Sine(pace * TwinkleSlow + phase * 2.1f);
                return TwinkleFloor + (1f - TwinkleFloor) * MathF.Max(quick, slow);
            case LightMode.Chase:
                var wave = 0.5f + 0.5f * ParticleWave.Sine(pace * ChaseRate - bulb * ChaseSpacing);
                return ChaseFloor + (1f - ChaseFloor) * wave * wave;
            case LightMode.Breathe:
                var swell = 0.5f + 0.5f * ParticleWave.Sine(pace * BreatheRate - bulb * BreatheRipple * 0.25f);
                return BreatheFloor + (1f - BreatheFloor) * swell;
            default:
                return 1f;
        }
    }
}
