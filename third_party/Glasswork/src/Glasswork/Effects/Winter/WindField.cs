using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// One wind that snow, light strings, garlands and ornaments all read, so a gust moves them together: a steady breeze,
/// gusts that rise and die away at seeded random moments, and a slow wobble. <see cref="Velocity"/> is what drifting
/// things move by and <see cref="Sway"/> is how far hanging things lean. The same seed and the same steps replay the
/// same gusts on every run. <see cref="Weather.Wind"/> is the one the <c>Gw</c> effects share; make your own for a
/// scene that should blow on its own. Draw thread only.
/// </summary>
public sealed class WindField
{
    private const float GustEase = 1.6f;
    private const float FirstCalmSeconds = 4f;
    private const float GustSecondsMinimum = 2.5f;
    private const float GustSecondsMaximum = 4.5f;
    private const float CalmSecondsMinimum = 6f;
    private const float CalmSecondsMaximum = 15f;
    private const float GustFloor = 0.5f;
    private const float GustOver = 0.1f;
    private const float WobbleRate = 0.37f;
    private const float WobbleSpeed = 4f;
    private const float SwayRate = 0.9f;
    private const float SwayFlutter = 3.1f;
    private const float SwayCalm = 0.35f;
    private const float SwayGust = 0.65f;
    private const float FlutterDepth = 0.15f;

    private readonly uint seed;
    private ParticleRandom random;
    private Vector2 heading = Vector2.UnitX;
    private float intensity = 1f;
    private float target;
    private float untilNext;

    /// <summary>Creates a calm wind whose gusts come from <paramref name="seed"/>.</summary>
    public WindField(uint seed = 1)
    {
        this.seed = seed;
        random = new ParticleRandom(seed);
        untilNext = FirstCalmSeconds;
    }

    /// <summary>The steady wind in logical units per second; 9 by default.</summary>
    public float Breeze { get; set; } = 9f;

    /// <summary>What a full gust adds, in logical units per second; 46 by default.</summary>
    public float GustStrength { get; set; } = 46f;

    /// <summary>Which way the wind blows, a direction on the screen (normalised when set; a zero vector keeps the last one). Right by default.</summary>
    public Vector2 Heading
    {
        get => heading;
        set
        {
            if (value.LengthSquared() > 1e-8f)
            {
                heading = Vector2.Normalize(value);
            }
        }
    }

    /// <summary>
    /// 0 to 1, how stormy it is: gusts reach this share of their strength and come more often as it rises, and the
    /// breeze runs at 60 percent of itself at 0. <see cref="Weather.Advance"/> sets it from <see cref="Weather.Intensity"/>.
    /// </summary>
    public float Intensity
    {
        get => intensity;
        set => intensity = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 1f;
    }

    /// <summary>The gust now, 0 (calm) to 1 (a full gust), easing toward each new gust and away again.</summary>
    public float Gust { get; private set; }

    /// <summary>Seconds the wind has run.</summary>
    public double Time { get; private set; }

    /// <summary>The wind now in logical units per second: the breeze, the gust and the wobble along <see cref="Heading"/>.</summary>
    public Vector2 Velocity => heading * Speed;

    /// <summary>The wind's speed now in logical units per second.</summary>
    public float Speed => Breeze * (0.6f + 0.4f * intensity) + GustStrength * Gust + WobbleSpeed * ParticleWave.Sine((float)Time * WobbleRate);

    /// <summary>
    /// How far something hanging leans now, about -1 to 1: a slow swing at its own <paramref name="phase"/> in calm air,
    /// pushed downwind and fluttering as a gust builds. A light string multiplies it by its sway; an ornament by its
    /// largest angle.
    /// </summary>
    public float Sway(float phase)
    {
        var time = (float)Time;
        var swing = SwayCalm * ParticleWave.Sine(time * SwayRate + phase);
        var flutter = 1f - FlutterDepth + FlutterDepth * ParticleWave.Sine(time * SwayFlutter + phase);
        return swing + SwayGust * Gust * flutter * MathF.Sign(heading.X == 0f ? 1f : heading.X);
    }

    /// <summary>Moves the wind on by <paramref name="deltaSeconds"/>: the gust timer, the gust's ease and the clock. A step of 0 or less changes nothing.</summary>
    public void Update(float deltaSeconds)
    {
        if (!(deltaSeconds > 0f))
        {
            return;
        }

        Time += deltaSeconds;
        untilNext -= deltaSeconds;
        if (untilNext <= 0f)
        {
            NextGust();
        }

        Gust += (target * intensity - Gust) * (1f - MathF.Exp(-GustEase * deltaSeconds));
    }

    /// <summary>Puts the wind back to calm at time 0 with its seed's first gust ahead, so it replays from the start.</summary>
    public void Reset()
    {
        random = new ParticleRandom(seed);
        Time = 0;
        Gust = 0f;
        target = 0f;
        untilNext = FirstCalmSeconds;
    }

    private void NextGust()
    {
        if (target > GustOver)
        {
            target = 0f;
            untilNext = random.Range(CalmSecondsMinimum, CalmSecondsMaximum) / (0.5f + intensity);
            return;
        }

        target = random.Range(GustFloor, 1f);
        untilNext = random.Range(GustSecondsMinimum, GustSecondsMaximum);
    }
}
