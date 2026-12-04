using System;

namespace Glasswork.Backend.Effects;

// The grain texture's pixels: white noise from a fixed seed with its 3 by 3 neighbourhood mean taken away (wrapping at
// the tile's edges, so the tile repeats without a seam), which leaves mostly the high frequencies, the blue-ish noise
// that reads as film grain rather than blotches. A positive value is white and a negative one black, each with an
// alpha of its size, so the grain lightens and darkens about equally.
internal static class GrainTile
{
    public const int Size = 64;
    public const int BytesPerPixel = 4;
    public const int ByteCount = Size * Size * BytesPerPixel;
    public const int RowBytes = Size * BytesPerPixel;

    // The first 32 bits of the fractional part of the square root of 2.
    private const uint Seed = 0x6A09E667u;
    private const float UnitScale = 1f / 16777216f;
    private const int NeighbourhoodSize = 9;
    private const byte White = 255;

    public static void Signed(Span<float> values)
    {
        if (values.Length < Size * Size)
        {
            throw new ArgumentException($"The tile needs {Size * Size} values; the span holds {values.Length}.", nameof(values));
        }

        Span<float> noise = stackalloc float[Size * Size];
        for (var index = 0; index < noise.Length; index++)
        {
            noise[index] = Unit(Seed, (uint)index) * 2f - 1f;
        }

        var largest = 0f;
        for (var row = 0; row < Size; row++)
        {
            for (var column = 0; column < Size; column++)
            {
                var value = noise[row * Size + column] - NeighbourhoodMean(noise, row, column);
                values[row * Size + column] = value;
                largest = MathF.Max(largest, MathF.Abs(value));
            }
        }

        var inverse = largest > 0f ? 1f / largest : 0f;
        for (var index = 0; index < Size * Size; index++)
        {
            values[index] *= inverse;
        }
    }

    public static void Pixels(Span<byte> rgba)
    {
        if (rgba.Length < ByteCount)
        {
            throw new ArgumentException($"The tile needs {ByteCount} bytes; the span holds {rgba.Length}.", nameof(rgba));
        }

        Span<float> values = stackalloc float[Size * Size];
        Signed(values);
        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            var channel = value >= 0f ? White : (byte)0;
            var offset = index * BytesPerPixel;
            rgba[offset] = channel;
            rgba[offset + 1] = channel;
            rgba[offset + 2] = channel;
            rgba[offset + 3] = (byte)MathF.Round(MathF.Min(MathF.Abs(value), 1f) * White);
        }
    }

    private static float NeighbourhoodMean(ReadOnlySpan<float> noise, int row, int column)
    {
        var sum = 0f;
        for (var rowOffset = -1; rowOffset <= 1; rowOffset++)
        {
            for (var columnOffset = -1; columnOffset <= 1; columnOffset++)
            {
                sum += noise[Wrap(row + rowOffset) * Size + Wrap(column + columnOffset)];
            }
        }

        return sum / NeighbourhoodSize;
    }

    private static int Wrap(int value) => (value + Size) % Size;

    // MurmurHash3's fmix32 finaliser over the seed and the index (public domain).
    private static float Unit(uint seed, uint index)
    {
        var value = unchecked(seed ^ (index * 0x9E3779B1u));
        value ^= value >> 16;
        value = unchecked(value * 0x85EBCA6Bu);
        value ^= value >> 13;
        value = unchecked(value * 0xC2B2AE35u);
        value ^= value >> 16;
        return (value >> 8) * UnitScale;
    }
}
