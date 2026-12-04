using System;
using System.Numerics;
using Glasswork.Charts;

namespace Glasswork.Effects;

/// <summary>
/// Five ready specs with their colours taken from a Look. Each call builds a new colour array, so build a preset once
/// (and again when the Look changes) and keep it, rather than calling these every frame. Tune one with <c>with</c>:
/// <c>ParticlePresets.Confetti(look) with { BurstCount = 120 }</c> shares the colours.
/// </summary>
public static class ParticlePresets
{
    private const int ConfettiColors = 7;
    private const float AccentLift = 0.5f;
    private const float AccentDeepen = 0.2f;
    private const float EmberHeat = 0.35f;
    private const float DustNear = 0.45f;
    private const float DustFar = 0.25f;
    private const float SnowDarkNear = 0.95f;
    private const float SnowDarkFar = 0.7f;
    private const float SnowLightNear = 0.3f;
    private const float SnowLightFar = 0.18f;

    /// <summary>
    /// Short-lived four-point stars that burst every way, slow quickly, twinkle and shrink as they fade: the accent,
    /// a lighter accent and white on a dark Look, the accent, a deeper accent and <c>Info</c> on a light one.
    /// </summary>
    public static ParticleSpec Sparkle(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = look.IsLight
            ? [look.Accent, look.Accent.Darken(AccentDeepen), look.Info]
            : [look.Accent, look.Accent.Lighten(AccentLift), Color.White];
        return new ParticleSpec
        {
            Shape = ParticleShape.Star,
            Rate = 18f,
            BurstCount = 22,
            Lifetime = new Vector2(0.5f, 1f),
            Speed = new Vector2(60f, 190f),
            Spread = MathF.PI,
            Gravity = new Vector2(0f, 40f),
            Drag = 0.92f,
            Turbulence = 6f,
            Size = new Vector2(9f, 16f),
            SizeEnd = 0.25f,
            Spin = new Vector2(-1.5f, 1.5f),
            FadeIn = 0.08f,
            FadeOut = 0.55f,
            Twinkle = 0.55f,
            Colors = colors,
        };
    }

    /// <summary>
    /// Squares launched upward that spin, flutter (showing a darker back as they turn) and drift down under heavy air:
    /// the first seven colours of the Look's chart palette (<see cref="ChartPalette.Series"/>).
    /// </summary>
    public static ParticleSpec Confetti(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var colors = new Color[ConfettiColors];
        for (var index = 0; index < colors.Length; index++)
        {
            colors[index] = ChartPalette.Series(look, index);
        }

        return new ParticleSpec
        {
            Shape = ParticleShape.Square,
            Rate = 30f,
            BurstCount = 70,
            Lifetime = new Vector2(2f, 3.2f),
            Speed = new Vector2(220f, 460f),
            Spread = 0.6f,
            Gravity = new Vector2(0f, 560f),
            Drag = 0.95f,
            Turbulence = 50f,
            Size = new Vector2(6f, 10f),
            SizeEnd = 1f,
            Spin = new Vector2(-10f, 10f),
            FadeOut = 0.18f,
            Colors = colors,
        };
    }

    /// <summary>
    /// Streaks rising on their own heat, wandering and flickering as they cool from a hot <c>Warning</c> through
    /// <c>Warning</c> to <c>Destructive</c>, thinning and fading out (<see cref="ParticleSpec.ColorOverLife"/>); a
    /// light Look starts at <c>Warning</c> itself.
    /// </summary>
    public static ParticleSpec Embers(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = look.IsLight
            ? [look.Warning, look.Destructive]
            : [look.Warning.Lighten(EmberHeat), look.Warning, look.Destructive];
        return new ParticleSpec
        {
            Shape = ParticleShape.Streak,
            Rate = 36f,
            BurstCount = 26,
            Lifetime = new Vector2(1.2f, 2.4f),
            Speed = new Vector2(50f, 140f),
            Spread = 0.4f,
            Gravity = new Vector2(0f, -40f),
            Drag = 0.35f,
            Turbulence = 26f,
            Size = new Vector2(7f, 12f),
            SizeEnd = 0.35f,
            FadeIn = 0.06f,
            FadeOut = 0.55f,
            Twinkle = 0.3f,
            Colors = colors,
            ColorOverLife = true,
        };
    }

    /// <summary>Tiny, slow dots that float every way with a gentle wander and a faint shimmer, in the Look's <c>Label</c> at a low alpha.</summary>
    public static ParticleSpec Dust(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = [look.Label.MultiplyAlpha(DustNear), look.Label.MultiplyAlpha(DustFar)];
        return new ParticleSpec
        {
            Shape = ParticleShape.Dot,
            Rate = 10f,
            BurstCount = 30,
            Lifetime = new Vector2(5f, 9f),
            Speed = new Vector2(2f, 9f),
            Spread = MathF.PI,
            Gravity = new Vector2(0f, -1f),
            Drag = 0.15f,
            Turbulence = 9f,
            Size = new Vector2(1.5f, 3.2f),
            SizeEnd = 1f,
            FadeIn = 0.3f,
            FadeOut = 0.4f,
            Twinkle = 0.3f,
            Colors = colors,
        };
    }

    /// <summary>Soft dots falling with a sway: white on a dark Look, a light tint of <c>Label</c> on a light one.</summary>
    public static ParticleSpec Snow(Look look)
    {
        ArgumentNullException.ThrowIfNull(look);
        Color[] colors = look.IsLight
            ? [look.Label.MultiplyAlpha(SnowLightNear), look.Label.MultiplyAlpha(SnowLightFar)]
            : [Color.White.MultiplyAlpha(SnowDarkNear), Color.White.MultiplyAlpha(SnowDarkFar)];
        return new ParticleSpec
        {
            Shape = ParticleShape.Dot,
            Rate = 26f,
            BurstCount = 30,
            Lifetime = new Vector2(5f, 8f),
            Speed = new Vector2(16f, 34f),
            Direction = MathF.PI,
            Spread = 0.18f,
            Turbulence = 16f,
            Size = new Vector2(2.5f, 6.5f),
            SizeEnd = 0.85f,
            FadeIn = 0.12f,
            FadeOut = 0.2f,
            Colors = colors,
        };
    }
}
