using System;
using System.Numerics;

namespace Glasswork.Effects;

/// <summary>
/// A fixed number of particles kept as a struct of arrays and simulated in pixels: bursts and emitters spawn them from a
/// <see cref="ParticleSpec"/>, <see cref="Update"/> moves, ages and retires them, and the read-only spans hand the live
/// ones to a painter, packed at the front. Everything is sized in the constructor, so nothing allocates afterwards,
/// and randomness comes from a small generator seeded by the constructor: the same seed and the same calls replay the
/// same particles on every run. A spawn that finds the system full makes room by retiring the particles closest to
/// the end of their lives (the ones already fading), so a new burst always shows. Emitters spawn
/// <see cref="ParticleBudget.EmissionScale"/> of what they ask for. Draw thread only.
/// </summary>
public sealed class ParticleSystem
{
    /// <summary>The fewest particles <see cref="CapacityFor"/> asks for.</summary>
    public const int MinimumCapacity = 16;

    /// <summary>The most particles <see cref="CapacityFor"/> asks for.</summary>
    public const int MaximumCapacity = 16384;

    internal const int MaxSlots = 8;
    internal const int MaxStops = 4;

    private const float FullTurn = MathF.PI * 2f;
    private const float MinimumLifetime = 0.001f;
    private const float CapacityHeadroom = 1.25f;
    private const int BurstsInFlight = 2;
    private const int AgeBuckets = 32;
    private const int AlphaShift = 24;
    private const int ChannelBits = 8;
    private const uint ChannelMask = 0xFFu;
    private const int BlendSteps = 256;
    private const uint RgbMask = 0x00FFFFFFu;

    // The drift is two incommensurate sines per axis, a slow one and a quicker, weaker one, so no two particles wander
    // alike and no particle repeats its path within its life.
    private const float DriftSlowX = 2.7f;
    private const float DriftQuickX = 6.1f;
    private const float DriftSlowY = 2.1f;
    private const float DriftQuickY = 5.3f;
    private const float DriftSlowWeight = 0.65f;
    private const float DriftQuickWeight = 0.35f;
    private const float DriftPhaseRatio = 1.7f;

    // A twinkle flickers between about four and six and a half times a second, the rate set by the particle's phase.
    private const float TwinkleRate = FullTurn * 4f;
    private const float TwinkleRateSpread = 0.1f;

    private readonly Vector2[] positions;
    private readonly Vector2[] velocities;
    private readonly float[] ages;
    private readonly float[] inverseLifetimes;
    private readonly float[] baseSizes;
    private readonly float[] sizes;
    private readonly float[] rotations;
    private readonly float[] spins;
    private readonly float[] phases;
    private readonly uint[] baseColors;
    private readonly uint[] colors;
    private readonly ParticleShape[] shapes;
    private readonly byte[] slotOf;
    private readonly ParticleSlot[] slots = new ParticleSlot[MaxSlots];
    private readonly Color[] stops = new Color[MaxSlots * MaxStops];
    private readonly uint[] packedStops = new uint[MaxSlots * MaxStops];
    private readonly Color[] defaultStop = new Color[1];
    private ParticleRandom random;
    private int count;
    private float carry;

    /// <summary>Creates a system that holds at most <paramref name="capacity"/> particles, its randomness seeded by <paramref name="seed"/>.</summary>
    public ParticleSystem(int capacity = 512, uint seed = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
        positions = new Vector2[capacity];
        velocities = new Vector2[capacity];
        ages = new float[capacity];
        inverseLifetimes = new float[capacity];
        baseSizes = new float[capacity];
        sizes = new float[capacity];
        rotations = new float[capacity];
        spins = new float[capacity];
        phases = new float[capacity];
        baseColors = new uint[capacity];
        colors = new uint[capacity];
        shapes = new ParticleShape[capacity];
        slotOf = new byte[capacity];
        random = new ParticleRandom(seed);
    }

    /// <summary>The most particles the system holds at once.</summary>
    public int Capacity { get; }

    /// <summary>Live particles, packed at the front of every span.</summary>
    public int Count => count;

    /// <summary>The colour a particle takes when its spec has none; <c>Gw</c> sets it to the Look's <c>Accent</c>. White by default.</summary>
    public Color DefaultColor { get; set; } = Color.White;

    /// <summary>Where each live particle is, in pixels.</summary>
    public ReadOnlySpan<Vector2> Positions => positions.AsSpan(0, count);

    /// <summary>How fast each live particle moves, in pixels per second; a streak draws along it.</summary>
    public ReadOnlySpan<Vector2> Velocities => velocities.AsSpan(0, count);

    /// <summary>Each live particle's size in pixels now, its size over life applied.</summary>
    public ReadOnlySpan<float> Sizes => sizes.AsSpan(0, count);

    /// <summary>Each live particle's turn in radians.</summary>
    public ReadOnlySpan<float> Rotations => rotations.AsSpan(0, count);

    /// <summary>Each live particle's colour now, packed as <see cref="Color.ToAbgr"/> packs it, its fades and twinkle in the alpha.</summary>
    public ReadOnlySpan<uint> Colors => colors.AsSpan(0, count);

    /// <summary>Each live particle's shape.</summary>
    public ReadOnlySpan<ParticleShape> Shapes => shapes.AsSpan(0, count);

    /// <summary>
    /// How many particles a system fed by one emitter of <paramref name="spec"/> needs: two bursts in flight for
    /// <see cref="EmitterKind.Burst"/>, else the rate times the longest life with a quarter again of headroom, between
    /// <see cref="MinimumCapacity"/> and <see cref="MaximumCapacity"/>.
    /// </summary>
    public static int CapacityFor(in ParticleSpec spec, EmitterKind kind)
    {
        var wanted = kind == EmitterKind.Burst
            ? (float)Math.Max(spec.BurstCount, 0) * BurstsInFlight
            : MathF.Ceiling(MathF.Max(spec.Rate, 0f) * MathF.Max(spec.Lifetime.X, spec.Lifetime.Y) * CapacityHeadroom);
        if (!float.IsFinite(wanted))
        {
            return MaximumCapacity;
        }

        return (int)Math.Clamp(wanted, MinimumCapacity, MaximumCapacity);
    }

    /// <summary>
    /// Spawns <paramref name="count"/> particles (the spec's <see cref="ParticleSpec.BurstCount"/> when 0, scaled by the
    /// budget's emission scale) at <paramref name="origin"/> in pixels, launched within <see cref="ParticleSpec.Spread"/>
    /// of <see cref="ParticleSpec.Direction"/>; <paramref name="scale"/> turns the spec's logical units into pixels.
    /// </summary>
    public void Burst(in ParticleSpec spec, Vector2 origin, int count = 0, float scale = 1f)
    {
        var requested = count > 0 ? count : spec.BurstCount;
        var spawned = Math.Min((int)MathF.Round(requested * ParticleBudget.EmissionScale), Capacity);
        if (spawned <= 0)
        {
            return;
        }

        MakeRoom(spawned);
        var slot = SlotFor(in spec, scale);
        for (var particle = 0; particle < spawned; particle++)
        {
            Spawn(in spec, slot, origin, scale, 0f);
        }
    }

    /// <summary>
    /// Emits <paramref name="deltaSeconds"/> worth of the spec's rate (scaled by the budget's emission scale) into
    /// <paramref name="area"/> in pixels: from its centre for <see cref="EmitterKind.Stream"/>, from anywhere in it for
    /// <see cref="EmitterKind.Area"/>, each particle given a head start within the step so a fast stream stays smooth.
    /// The fraction of a particle left over carries to the next call; a system keeps one such fraction, so feed it one
    /// continuous emitter. <see cref="EmitterKind.Burst"/> fires a whole burst from the centre on every call.
    /// </summary>
    public void Emit(in ParticleSpec spec, EmitterKind kind, Rect area, float deltaSeconds, float scale = 1f)
    {
        if (kind == EmitterKind.Burst)
        {
            Burst(in spec, area.Center, 0, scale);
            return;
        }

        if (deltaSeconds <= 0f || !(spec.Rate > 0f))
        {
            return;
        }

        carry += spec.Rate * deltaSeconds * ParticleBudget.EmissionScale;
        var whole = (int)MathF.Min(carry, Capacity);
        carry -= MathF.Floor(carry);
        if (whole <= 0)
        {
            return;
        }

        MakeRoom(whole);
        var slot = SlotFor(in spec, scale);
        for (var particle = 0; particle < whole; particle++)
        {
            var origin = kind == EmitterKind.Area
                ? new Vector2(random.Range(area.Min.X, area.Max.X), random.Range(area.Min.Y, area.Max.Y))
                : area.Center;
            Spawn(in spec, slot, origin, scale, random.NextFloat() * deltaSeconds);
        }
    }

    /// <summary>Spawns <paramref name="spawnCount"/> particles (scaled by the budget's emission scale) anywhere in <paramref name="area"/>, launched as a burst would be, with no head start.</summary>
    internal void Scatter(in ParticleSpec spec, Rect area, int spawnCount, float scale)
    {
        var spawned = Math.Min((int)MathF.Round(spawnCount * ParticleBudget.EmissionScale), Capacity);
        if (spawned <= 0)
        {
            return;
        }

        MakeRoom(spawned);
        var slot = SlotFor(in spec, scale);
        for (var particle = 0; particle < spawned; particle++)
        {
            var origin = new Vector2(random.Range(area.Min.X, area.Max.X), random.Range(area.Min.Y, area.Max.Y));
            Spawn(in spec, slot, origin, scale, 0f);
        }
    }

    /// <summary>
    /// Spawns <paramref name="spawnCount"/> particles (scaled by the budget's emission scale) at <paramref name="origin"/>
    /// launched at evenly spaced angles all the way round, each at the spec's speed range, starting from a random turn:
    /// a ring rather than a burst's random spray.
    /// </summary>
    internal void Ring(in ParticleSpec spec, Vector2 origin, int spawnCount, float scale)
    {
        var spawned = Math.Min((int)MathF.Round(spawnCount * ParticleBudget.EmissionScale), Capacity);
        if (spawned <= 0)
        {
            return;
        }

        MakeRoom(spawned);
        var slot = SlotFor(in spec, scale);
        var start = random.NextFloat() * FullTurn;
        for (var particle = 0; particle < spawned; particle++)
        {
            var index = count;
            Spawn(in spec, slot, origin, scale, 0f);
            var angle = start + particle * FullTurn / spawned;
            var velocity = new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * (random.Range(spec.Speed) * scale);
            velocities[index] = velocity;
        }
    }

    /// <summary>Moves every live particle on by <paramref name="deltaSeconds"/> (gravity, drag, drift, spin), ages it, refreshes its size and colour, and retires the ones past their lifetime.</summary>
    public void Update(float deltaSeconds)
    {
        if (deltaSeconds <= 0f || count == 0)
        {
            return;
        }

        Span<float> dragFactors = stackalloc float[MaxSlots];
        for (var slot = 0; slot < MaxSlots; slot++)
        {
            dragFactors[slot] = DragFactor(slots[slot].Drag, deltaSeconds);
        }

        var index = 0;
        while (index < count)
        {
            var age = ages[index] + deltaSeconds;
            var fraction = age * inverseLifetimes[index];
            if (fraction >= 1f)
            {
                Retire(index);
                continue;
            }

            ages[index] = age;
            var slotIndex = slotOf[index];
            ref readonly var slot = ref slots[slotIndex];
            var velocity = (velocities[index] + slot.Gravity * deltaSeconds) * dragFactors[slotIndex];
            velocities[index] = velocity;
            if (slot.Turbulence > 0f)
            {
                velocity += Drift(age, phases[index]) * slot.Turbulence;
            }

            positions[index] += velocity * deltaSeconds;
            rotations[index] += spins[index] * deltaSeconds;
            Refresh(index, slotIndex, fraction);
            index++;
        }
    }

    /// <summary>Retires every particle and forgets the carried fraction; the generator keeps its place.</summary>
    public void Clear()
    {
        count = 0;
        carry = 0f;
        for (var slot = 0; slot < MaxSlots; slot++)
        {
            slots[slot].Live = 0;
        }
    }

    internal static Vector2 Drift(float age, float phase) => new(
        DriftSlowWeight * ParticleWave.Sine(age * DriftSlowX + phase) + DriftQuickWeight * ParticleWave.Sine(age * DriftQuickX + phase * DriftPhaseRatio),
        DriftSlowWeight * ParticleWave.Sine(age * DriftSlowY + phase * DriftPhaseRatio) + DriftQuickWeight * ParticleWave.Sine(age * DriftQuickY + phase));

    internal static float Envelope(float fraction, float fadeIn, float fadeOut)
    {
        var envelope = 1f;
        if (fadeIn > 0f)
        {
            envelope = SmoothStep(fraction / fadeIn);
        }

        if (fadeOut > 0f)
        {
            envelope = MathF.Min(envelope, SmoothStep((1f - fraction) / fadeOut));
        }

        return envelope;
    }

    internal static float DragFactor(float drag, float deltaSeconds)
    {
        if (!(drag > 0f))
        {
            return 1f;
        }

        return drag >= 1f ? 0f : MathF.Pow(1f - drag, deltaSeconds);
    }

    internal static uint WithAlpha(uint packed, float factor)
    {
        var alpha = (int)((packed >> AlphaShift) * Math.Clamp(factor, 0f, 1f) + 0.5f);
        return (packed & RgbMask) | ((uint)alpha << AlphaShift);
    }

    internal static uint Blend(uint from, uint to, int weight)
    {
        var blended = 0u;
        for (var shift = 0; shift <= AlphaShift; shift += ChannelBits)
        {
            var start = (int)((from >> shift) & ChannelMask);
            var end = (int)((to >> shift) & ChannelMask);
            blended |= (uint)(start + (((end - start) * weight + BlendSteps / 2) >> ChannelBits)) << shift;
        }

        return blended;
    }

    private static float SmoothStep(float value)
    {
        var clamped = Math.Clamp(value, 0f, 1f);
        return clamped * clamped * (3f - 2f * clamped);
    }

    private void Spawn(in ParticleSpec spec, int slot, Vector2 origin, float scale, float headStart)
    {
        var index = count++;
        var angle = spec.Direction + (random.NextFloat() * 2f - 1f) * spec.Spread;
        var velocity = new Vector2(MathF.Sin(angle), -MathF.Cos(angle)) * (random.Range(spec.Speed) * scale);
        positions[index] = origin + velocity * headStart;
        velocities[index] = velocity;
        ages[index] = headStart;
        inverseLifetimes[index] = 1f / MathF.Max(random.Range(spec.Lifetime), MinimumLifetime);
        baseSizes[index] = MathF.Max(random.Range(spec.Size), 0f) * scale;
        rotations[index] = random.NextFloat() * FullTurn;
        spins[index] = random.Range(spec.Spin);
        phases[index] = random.NextFloat() * FullTurn;
        baseColors[index] = PickColor(spec.Colors.Span);
        shapes[index] = spec.Shape;
        slotOf[index] = (byte)slot;
        slots[slot].Live++;
        Refresh(index, slot, headStart * inverseLifetimes[index]);
    }

    private uint PickColor(ReadOnlySpan<Color> choices) =>
        choices.IsEmpty ? DefaultColor.ToAbgr() : choices[random.Below(choices.Length)].ToAbgr();

    private void Refresh(int index, int slotIndex, float lifeFraction)
    {
        ref readonly var slot = ref slots[slotIndex];
        var fraction = Math.Clamp(lifeFraction, 0f, 1f);
        sizes[index] = baseSizes[index] * (1f + (slot.SizeEnd - 1f) * fraction);
        var opacity = Envelope(fraction, slot.FadeIn, slot.FadeOut);
        if (slot.Twinkle > 0f)
        {
            var phase = phases[index];
            var wave = ParticleWave.Sine(ages[index] * TwinkleRate * (1f + TwinkleRateSpread * phase) + phase);
            opacity *= 1f - Math.Clamp(slot.Twinkle, 0f, 1f) * (0.5f + 0.5f * wave);
        }

        colors[index] = slot.ColorOverLife ? Gradient(slotIndex, slot.StopCount, fraction, opacity) : WithAlpha(baseColors[index], opacity);
    }

    private uint Gradient(int slotIndex, int stopCount, float fraction, float opacity)
    {
        var first = slotIndex * MaxStops;
        if (stopCount <= 1)
        {
            return WithAlpha(packedStops[first], opacity);
        }

        var position = fraction * (stopCount - 1);
        var segment = Math.Min((int)position, stopCount - 2);
        var weight = (int)((position - segment) * BlendSteps + 0.5f);
        return WithAlpha(Blend(packedStops[first + segment], packedStops[first + segment + 1], weight), opacity);
    }

    private int SlotFor(in ParticleSpec spec, float scale)
    {
        var gravity = spec.Gravity * scale;
        var turbulence = spec.Turbulence * scale;
        var wantedStops = WantedStops(in spec);
        var empty = -1;
        var fewest = 0;
        for (var slot = 0; slot < MaxSlots; slot++)
        {
            if (slots[slot].Matches(in spec, gravity, turbulence, wantedStops, stops.AsSpan(slot * MaxStops, MaxStops)))
            {
                return slot;
            }

            if (empty < 0 && slots[slot].Live == 0)
            {
                empty = slot;
            }

            if (slots[slot].Live < slots[fewest].Live)
            {
                fewest = slot;
            }
        }

        var chosen = empty >= 0 ? empty : fewest;
        ref var assigned = ref slots[chosen];
        assigned = new ParticleSlot
        {
            Gravity = gravity,
            Drag = spec.Drag,
            Turbulence = turbulence,
            SizeEnd = spec.SizeEnd,
            FadeIn = spec.FadeIn,
            FadeOut = spec.FadeOut,
            Twinkle = spec.Twinkle,
            StopCount = wantedStops.Length,
            Live = assigned.Live,
            Assigned = true,
        };

        var first = chosen * MaxStops;
        for (var stop = 0; stop < wantedStops.Length; stop++)
        {
            stops[first + stop] = wantedStops[stop];
            packedStops[first + stop] = wantedStops[stop].ToAbgr();
        }

        return chosen;
    }

    private ReadOnlySpan<Color> WantedStops(in ParticleSpec spec)
    {
        if (!spec.ColorOverLife)
        {
            return ReadOnlySpan<Color>.Empty;
        }

        var choices = spec.Colors.Span;
        if (!choices.IsEmpty)
        {
            return choices[..Math.Min(choices.Length, MaxStops)];
        }

        defaultStop[0] = DefaultColor;
        return defaultStop;
    }

    private void MakeRoom(int needed)
    {
        var victims = Math.Min(needed - (Capacity - count), count);
        if (victims <= 0)
        {
            return;
        }

        Span<int> histogram = stackalloc int[AgeBuckets];
        for (var index = 0; index < count; index++)
        {
            histogram[AgeBucket(index)]++;
        }

        var above = 0;
        var threshold = AgeBuckets - 1;
        while (threshold > 0 && above + histogram[threshold] < victims)
        {
            above += histogram[threshold];
            threshold--;
        }

        var fromThreshold = victims - above;
        for (var index = count - 1; index >= 0; index--)
        {
            var bucket = AgeBucket(index);
            if (bucket > threshold)
            {
                Retire(index);
                continue;
            }

            if (bucket == threshold && fromThreshold > 0)
            {
                fromThreshold--;
                Retire(index);
            }
        }
    }

    private int AgeBucket(int index) => Math.Clamp((int)(ages[index] * inverseLifetimes[index] * AgeBuckets), 0, AgeBuckets - 1);

    private void Retire(int index)
    {
        var last = --count;
        slots[slotOf[index]].Live--;
        if (index == last)
        {
            return;
        }

        positions[index] = positions[last];
        velocities[index] = velocities[last];
        ages[index] = ages[last];
        inverseLifetimes[index] = inverseLifetimes[last];
        baseSizes[index] = baseSizes[last];
        sizes[index] = sizes[last];
        rotations[index] = rotations[last];
        spins[index] = spins[last];
        phases[index] = phases[last];
        baseColors[index] = baseColors[last];
        colors[index] = colors[last];
        shapes[index] = shapes[last];
        slotOf[index] = slotOf[last];
    }
}
