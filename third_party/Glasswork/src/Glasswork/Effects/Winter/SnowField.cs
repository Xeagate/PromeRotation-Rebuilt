using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// Snow falling through an area at three depths (<see cref="SnowDepth"/>): a fixed population kept as a struct of
/// arrays and simulated in pixels, each flake falling at its own speed, swaying on its own phase and carried by the
/// wind in proportion to its depth, coming back in at the top when it leaves the bottom and wrapping at the sides, so
/// the area stays evenly filled. The spec's amount picks how many flakes of each depth fall; the rest fade out, and
/// fade back in when the amount rises. Everything is sized in the constructor and randomness comes from the seed, so
/// nothing allocates afterwards and the same calls replay the same snow. Draw thread only.
/// </summary>
public sealed class SnowField
{
    /// <summary>The fewest flakes <see cref="CapacityFor"/> asks for.</summary>
    public const int MinimumCapacity = 24;

    /// <summary>The most flakes <see cref="CapacityFor"/> asks for.</summary>
    public const int MaximumCapacity = 8192;

    /// <summary>The share of the flakes that fall far.</summary>
    public const float FarShare = 0.62f;

    /// <summary>The share of the flakes that fall at mid depth; the rest, about one in twenty, pass near.</summary>
    public const float MidShare = 0.33f;

    private const float DefaultDensity = 140f;
    private const float DensityArea = 100000f;
    private const float PresenceSeconds = 1f;
    private const float RespawnJitter = 40f;
    private const float FullTurn = MathF.PI * 2f;

    private static readonly DepthLook[] DepthLooks =
    [
        new(new Vector2(1.6f, 3f), new Vector2(12f, 22f), new Vector2(0.45f, 0.65f), 0.6f, 6f, 0f),
        new(new Vector2(4.5f, 9f), new Vector2(24f, 40f), new Vector2(0.75f, 0.95f), 1f, 9f, 0.8f),
        new(new Vector2(18f, 34f), new Vector2(46f, 70f), new Vector2(0.35f, 0.55f), 1.5f, 12f, 0f),
    ];

    private readonly Vector2[] positions;
    private readonly float[] baseSizes;
    private readonly float[] sizes;
    private readonly float[] falls;
    private readonly float[] swayPhases;
    private readonly float[] swayRates;
    private readonly float[] rotations;
    private readonly float[] spins;
    private readonly float[] presences;
    private readonly float[] baseAlphas;
    private readonly float[] alphas;
    private readonly byte[] crystals;
    private readonly SnowDepth[] depths;
    private readonly int midStart;
    private readonly int nearStart;
    private ParticleRandom random;
    private Vector2 area;
    private bool scattered;

    /// <summary>Creates a field of <paramref name="capacity"/> flakes split across the depths, its randomness seeded by <paramref name="seed"/>.</summary>
    public SnowField(int capacity, uint seed = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 3);
        Capacity = capacity;
        positions = new Vector2[capacity];
        baseSizes = new float[capacity];
        sizes = new float[capacity];
        falls = new float[capacity];
        swayPhases = new float[capacity];
        swayRates = new float[capacity];
        rotations = new float[capacity];
        spins = new float[capacity];
        presences = new float[capacity];
        baseAlphas = new float[capacity];
        alphas = new float[capacity];
        crystals = new byte[capacity];
        depths = new SnowDepth[capacity];
        midStart = Math.Clamp((int)MathF.Round(capacity * FarShare), 1, capacity - 2);
        nearStart = Math.Clamp((int)MathF.Round(capacity * (FarShare + MidShare)), midStart + 1, capacity - 1);
        random = new ParticleRandom(seed);
        for (var flake = 0; flake < capacity; flake++)
        {
            Shape(flake, flake < midStart ? SnowDepth.Far : flake < nearStart ? SnowDepth.Mid : SnowDepth.Near);
        }
    }

    /// <summary>The flakes the field holds, falling or faded out.</summary>
    public int Capacity { get; }

    /// <summary>The area's size in pixels at the last <see cref="Update"/>.</summary>
    public Vector2 Area => area;

    /// <summary>Seconds the field has fallen.</summary>
    public double Time { get; private set; }

    /// <summary>Each flake's centre in pixels, from the area's top left corner.</summary>
    public ReadOnlySpan<Vector2> Positions => positions;

    /// <summary>Each flake's size in pixels: a crystal's or a bokeh disc's diameter.</summary>
    public ReadOnlySpan<float> Sizes => sizes;

    /// <summary>Each flake's turn in radians.</summary>
    public ReadOnlySpan<float> Rotations => rotations;

    /// <summary>Each flake's opacity now, 0 to 1: its depth's brightness times how far it has faded in. A flake at 0 is not falling.</summary>
    public ReadOnlySpan<float> Alphas => alphas;

    /// <summary>Each flake's depth; the far ones come first, then the mid ones, then the near ones.</summary>
    public ReadOnlySpan<SnowDepth> Depths => depths;

    /// <summary>Each flake's crystal in <see cref="SnowAtlas"/>, 0 to <see cref="SnowAtlas.CrystalCount"/> - 1.</summary>
    public ReadOnlySpan<byte> Crystals => crystals;

    /// <summary>How many flakes a field over <paramref name="area"/> pixels needs at amount 1 for <paramref name="spec"/>'s density, at <paramref name="scale"/> pixels per logical unit.</summary>
    public static int CapacityFor(Vector2 area, in SnowSpec spec, float scale)
    {
        var unit = scale > 0f ? scale : 1f;
        var logicalArea = MathF.Max(area.X, 0f) * MathF.Max(area.Y, 0f) / (unit * unit);
        var wanted = Or(spec.Density, DefaultDensity) * logicalArea / DensityArea;
        if (!float.IsFinite(wanted))
        {
            return MaximumCapacity;
        }

        return (int)Math.Clamp(MathF.Ceiling(wanted), MinimumCapacity, MaximumCapacity);
    }

    /// <summary>The first flake of <paramref name="depth"/>; its flakes run to the next depth's first.</summary>
    public int FirstOf(SnowDepth depth) => depth switch
    {
        SnowDepth.Far => 0,
        SnowDepth.Mid => midStart,
        _ => nearStart,
    };

    /// <summary>How many flakes fall at <paramref name="depth"/> when the amount is 1.</summary>
    public int CountOf(SnowDepth depth) => depth switch
    {
        SnowDepth.Far => midStart,
        SnowDepth.Mid => nearStart - midStart,
        _ => Capacity - nearStart,
    };

    /// <summary>Places every flake anywhere in an area of <paramref name="size"/> pixels, as if it had been snowing for a while, each at the amount <paramref name="amount"/> asks for without fading.</summary>
    public void Scatter(Vector2 size, float amount, float scale = 1f)
    {
        area = Vector2.Max(size, Vector2.Zero);
        scattered = true;
        for (var flake = 0; flake < Capacity; flake++)
        {
            var margin = Margin(flake, scale);
            positions[flake] = new Vector2(random.Range(-margin, area.X + margin), random.Range(-margin, area.Y + margin));
            presences[flake] = IsFalling(flake, amount) ? 1f : 0f;
        }

        Refresh(1f, scale);
    }

    /// <summary>
    /// Moves every flake on by <paramref name="deltaSeconds"/> through an area of <paramref name="size"/> pixels:
    /// falling at its speed times the spec's, carried by <paramref name="wind"/> (logical units per second, see
    /// <see cref="WindField.Velocity"/>) in proportion to its depth and the spec's response, swaying, turning, and fading
    /// toward the spec's amount. The first call scatters the field over the area. A step of 0 still refreshes the sizes
    /// and opacities.
    /// </summary>
    public void Update(in SnowSpec spec, Vector2 size, Vector2 wind, float deltaSeconds, float scale = 1f)
    {
        var amount = Math.Clamp(float.IsFinite(spec.Amount) ? spec.Amount : 0f, 0f, 1f);
        if (!scattered)
        {
            Scatter(size, amount, scale);
        }

        area = Vector2.Max(size, Vector2.Zero);
        var step = MathF.Max(deltaSeconds, 0f);
        Time += step;
        var unit = scale > 0f ? scale : 1f;
        var fallSpeed = Or(spec.FallSpeed, 1f);
        var response = Or(spec.WindResponse, 1f);
        var fade = step / PresenceSeconds;
        var time = (float)Time;
        for (var flake = 0; flake < Capacity; flake++)
        {
            var target = IsFalling(flake, amount) ? 1f : 0f;
            presences[flake] = presences[flake] < target ? MathF.Min(presences[flake] + fade, 1f) : MathF.Max(presences[flake] - fade, 0f);
            if (step <= 0f)
            {
                continue;
            }

            ref readonly var look = ref DepthLooks[(int)depths[flake]];
            var carry = look.WindResponse * response;
            var sway = ParticleWave.Sine(time * swayRates[flake] + swayPhases[flake]) * look.Sway;
            var velocity = new Vector2(wind.X * carry + sway, falls[flake] * fallSpeed + wind.Y * carry) * unit;
            positions[flake] += velocity * step;
            rotations[flake] += spins[flake] * step;
            Recycle(flake, unit);
        }

        Refresh(Or(spec.FlakeSize, 1f), unit);
    }

    private static float Or(float value, float fallback) => value > 0f && float.IsFinite(value) ? value : fallback;

    private bool IsFalling(int flake, float amount)
    {
        var depth = depths[flake];
        var first = FirstOf(depth);
        return flake - first < (int)MathF.Round(CountOf(depth) * amount);
    }

    private float Margin(int flake, float scale) => (DepthLooks[(int)depths[flake]].Size.Y * 0.5f + 4f) * (scale > 0f ? scale : 1f);

    private void Shape(int flake, SnowDepth depth)
    {
        ref readonly var look = ref DepthLooks[(int)depth];
        depths[flake] = depth;
        baseSizes[flake] = random.Range(look.Size);
        falls[flake] = random.Range(look.Fall);
        baseAlphas[flake] = random.Range(look.Alpha);
        swayPhases[flake] = random.NextFloat() * FullTurn;
        swayRates[flake] = random.Range(0.6f, 1.8f);
        rotations[flake] = random.NextFloat() * FullTurn;
        spins[flake] = random.Range(-look.Spin, look.Spin);
        crystals[flake] = (byte)random.Below(SnowAtlas.CrystalCount);
    }

    private void Recycle(int flake, float unit)
    {
        var margin = Margin(flake, unit);
        ref var position = ref positions[flake];
        if (position.Y > area.Y + margin)
        {
            position = new Vector2(random.Range(-margin, area.X + margin), -margin - random.NextFloat() * RespawnJitter * unit);
            return;
        }

        var span = area.X + margin * 2f;
        if (position.X > area.X + margin)
        {
            position.X -= span;
        }
        else if (position.X < -margin)
        {
            position.X += span;
        }
    }

    private void Refresh(float flakeSize, float unit)
    {
        for (var flake = 0; flake < Capacity; flake++)
        {
            sizes[flake] = baseSizes[flake] * flakeSize * unit;
            alphas[flake] = baseAlphas[flake] * presences[flake];
        }
    }

    private readonly record struct DepthLook(Vector2 Size, Vector2 Fall, Vector2 Alpha, float WindResponse, float Sway, float Spin);
}
