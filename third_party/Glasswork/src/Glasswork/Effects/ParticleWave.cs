using System;

namespace Glasswork.Effects;

internal static class ParticleWave
{
    private const float InverseTwoPi = 1f / (2f * MathF.PI);
    private const float ParabolaGain = 8f;

    // The parabola through a half turn refined once toward the sine; the weight is the one that minimises the largest
    // error (about a thousandth), the classic trick for a cheap sine that is the same on every runtime.
    private const float Refinement = 0.225f;

    public static float Sine(float radians)
    {
        var turns = radians * InverseTwoPi;
        turns -= MathF.Floor(turns + 0.5f);
        var parabola = ParabolaGain * turns * (1f - 2f * MathF.Abs(turns));
        return parabola + Refinement * (parabola * MathF.Abs(parabola) - parabola);
    }
}
