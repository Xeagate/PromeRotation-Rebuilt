using System;
using System.Numerics;

namespace Glasswork.Effects;

internal struct ParticleRandom
{
    // Marsaglia's xorshift32 triple (13, 17, 5), seeded through MurmurHash3's 32 bit finalizer so neighbouring seeds
    // start far apart; both are public domain.
    private const int ShiftLeftFirst = 13;
    private const int ShiftRight = 17;
    private const int ShiftLeftSecond = 5;
    private const uint SeedMix = 0x9E3779B9u;
    private const uint FinalizerFirst = 0x85EBCA6Bu;
    private const uint FinalizerSecond = 0xC2B2AE35u;
    private const uint NonZeroState = 0x6D2B79F5u;
    private const int MantissaShift = 8;
    private const float MantissaScale = 1f / 16777216f;

    private uint state;

    public ParticleRandom(uint seed)
    {
        var mixed = (seed + 1u) * SeedMix;
        mixed ^= mixed >> 16;
        mixed *= FinalizerFirst;
        mixed ^= mixed >> 13;
        mixed *= FinalizerSecond;
        mixed ^= mixed >> 16;
        state = mixed == 0u ? NonZeroState : mixed;
    }

    public uint NextUInt()
    {
        var value = state;
        value ^= value << ShiftLeftFirst;
        value ^= value >> ShiftRight;
        value ^= value << ShiftLeftSecond;
        state = value;
        return value;
    }

    public float NextFloat() => (NextUInt() >> MantissaShift) * MantissaScale;

    public float Range(float minimum, float maximum) => minimum + (maximum - minimum) * NextFloat();

    public float Range(Vector2 range) => Range(range.X, range.Y);

    public int Below(int count) => count <= 1 ? 0 : Math.Min((int)(NextFloat() * count), count - 1);
}
