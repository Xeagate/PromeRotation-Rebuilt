using System;

namespace Glasswork.Effects;

/// <summary>
/// The shape of aurora curtains for a painter: where each curtain's lower edge hangs across the rect, folding slowly
/// on three sines of its own, and how bright it is there, with fine vertical rays that shimmer along it. Pure functions
/// of the spec, the place and the time, so the same moment always draws the same sky.
/// </summary>
public static class AuroraField
{
    /// <summary>The most curtains a spec hangs.</summary>
    public const int MaxCurtains = 3;

    private const float DefaultBaseline = 0.45f;
    private const float DefaultHeight = 0.4f;
    private const int DefaultCurtains = 2;
    private const float FoldDepth = 0.09f;
    private const float RayFloor = 0.55f;
    private const float CurtainSpacing = 0.11f;
    private const float FarCurtainDim = 0.6f;
    private const float FullTurn = MathF.PI * 2f;

    /// <summary>The curtains <paramref name="spec"/> hangs, 1 to <see cref="MaxCurtains"/>.</summary>
    public static int Curtains(in AuroraSpec spec) => spec.Curtains > 0 ? Math.Min(spec.Curtains, MaxCurtains) : DefaultCurtains;

    /// <summary>How tall the curtains rise, as a share of the rect's height.</summary>
    public static float Height(in AuroraSpec spec) => spec.Height > 0f ? spec.Height : DefaultHeight;

    /// <summary>
    /// Where curtain <paramref name="curtain"/>'s lower edge hangs at <paramref name="across"/> (0 at the rect's left, 1
    /// at its right) at <paramref name="time"/> seconds, as a share of the rect's height from its top: the baseline,
    /// each curtain behind the first a little higher, folded by three slow sines whose rates and phases come from the
    /// seed.
    /// </summary>
    public static float Edge(in AuroraSpec spec, int curtain, float across, double time)
    {
        var baseline = (spec.Baseline > 0f ? spec.Baseline : DefaultBaseline) - curtain * CurtainSpacing;
        var clock = Clock(in spec, time);
        var seed = Phase(spec.Seed, curtain);
        var fold = 0.6f * ParticleWave.Sine(across * 4.4f + clock * 0.12f + seed) +
                   0.3f * ParticleWave.Sine(across * 10.7f - clock * 0.09f + seed * 1.7f) +
                   0.1f * ParticleWave.Sine(across * 23f + clock * 0.21f + seed * 2.3f);
        return baseline + FoldDepth * fold;
    }

    /// <summary>
    /// Curtain <paramref name="curtain"/>'s brightness at <paramref name="across"/> and <paramref name="time"/>, 0 to 1:
    /// broad swells that drift along it times fine rays that shimmer, the curtains behind the first dimmer. Multiply by
    /// the spec's intensity for the alpha.
    /// </summary>
    public static float Brightness(in AuroraSpec spec, int curtain, float across, double time)
    {
        var clock = Clock(in spec, time);
        var seed = Phase(spec.Seed, curtain) * 1.3f;
        var swell = 0.5f + 0.3f * ParticleWave.Sine(across * 6.3f + clock * 0.5f + seed) + 0.2f * ParticleWave.Sine(across * 2.1f - clock * 0.23f + seed);
        var rays = RayFloor + (1f - RayFloor) * (0.5f + 0.5f * ParticleWave.Sine(across * 61f - clock * 0.8f + seed * 3.1f));
        var dim = curtain == 0 ? 1f : FarCurtainDim;
        return Math.Clamp(swell, 0f, 1f) * rays * dim;
    }

    private static float Clock(in AuroraSpec spec, double time) =>
        (float)(time * (spec.Speed > 0f && float.IsFinite(spec.Speed) ? spec.Speed : 1f) % 7200.0);

    private static float Phase(uint seed, int curtain)
    {
        var random = new ParticleRandom(seed + (uint)curtain * 7919u);
        return random.NextFloat() * FullTurn;
    }
}
