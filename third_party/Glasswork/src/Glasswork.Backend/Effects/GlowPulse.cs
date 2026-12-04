using System;

namespace Glasswork.Backend.Effects;

internal static class GlowPulse
{
    public const float Floor = 0.6f;
    private const float Middle = (1f + Floor) * 0.5f;
    private const float Swing = (1f - Floor) * 0.5f;
    private const float FullTurn = MathF.PI * 2f;

    public static float Factor(float hertz, double time)
    {
        if (!(hertz > 0f) || !float.IsFinite(hertz) || !double.IsFinite(time))
        {
            return 1f;
        }

        var cycles = time * hertz;
        var phase = (float)(cycles - Math.Floor(cycles));
        return Middle + Swing * MathF.Cos(phase * FullTurn);
    }
}
