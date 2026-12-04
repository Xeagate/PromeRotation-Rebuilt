using System;
using System.Numerics;

namespace Glasswork.Backend.Effects;

// The generated rime: a tile of ice that repeats without a seam. Crystal ferns (a stem with side ticks and two
// branches at each of a few depths) grow from seeded points in random directions and wrap at the tile's edges, over a
// faint haze of three wrapping waves, so the ice reads as feathered frost rather than noise. White texels whose alpha
// is the ice.
internal static class RimeTile
{
    public const int Size = 128;
    public const int BytesPerPixel = 4;
    public const int ByteCount = Size * Size * BytesPerPixel;
    public const int RowBytes = Size * BytesPerPixel;

    // The first 32 bits of the fractional part of the square root of 5.
    private const uint Seed = 0x3C6EF372u;
    private const int Ferns = 14;
    private const int Depth = 3;
    private const float StrokeStep = 0.5f;
    private const float StrokeRadius = 0.9f;
    private const float TickSpacing = 3f;
    private const float TickTurn = 1.05f;
    private const float HazeFloor = 0.12f;
    private const float HazeRange = 0.12f;
    private const byte White = 255;

    public static void Pixels(Span<byte> rgba)
    {
        if (rgba.Length < ByteCount)
        {
            throw new ArgumentException($"The tile needs {ByteCount} bytes; the span holds {rgba.Length}.", nameof(rgba));
        }

        var ice = new float[Size * Size];
        Coverage(ice);
        for (var index = 0; index < ice.Length; index++)
        {
            var offset = index * BytesPerPixel;
            rgba[offset] = White;
            rgba[offset + 1] = White;
            rgba[offset + 2] = White;
            rgba[offset + 3] = (byte)MathF.Round(Math.Clamp(ice[index], 0f, 1f) * White);
        }
    }

    public static void Coverage(Span<float> ice)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                ice[y * Size + x] = Haze(x, y);
            }
        }

        var state = Seed;
        for (var fern = 0; fern < Ferns; fern++)
        {
            var origin = new Vector2(Next(ref state) * Size, Next(ref state) * Size);
            var angle = Next(ref state) * MathF.Tau;
            var length = 18f + Next(ref state) * 30f;
            Branch(ice, ref state, origin, angle, length, Depth, 0.85f);
        }
    }

    private static float Haze(int x, int y)
    {
        var across = x * MathF.Tau / Size;
        var down = y * MathF.Tau / Size;
        var wave = MathF.Sin(across * 2f + down) + MathF.Sin(down * 3f - across) + MathF.Sin((across + down) * 1f + 1.3f);
        return HazeFloor + HazeRange * (wave / 6f + 0.5f);
    }

    private static void Branch(Span<float> ice, ref uint state, Vector2 from, float angle, float length, int depth, float alpha)
    {
        var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var to = from + direction * length;
        Stroke(ice, from, to, alpha);
        var ticks = (int)(length / TickSpacing);
        for (var tick = 1; tick < ticks; tick++)
        {
            var along = tick / (float)ticks;
            var at = Vector2.Lerp(from, to, along);
            var tickLength = length * 0.16f * (1f - along * 0.6f);
            for (var side = -1; side <= 1; side += 2)
            {
                var tickAngle = angle + side * TickTurn;
                Stroke(ice, at, at + new Vector2(MathF.Cos(tickAngle), MathF.Sin(tickAngle)) * tickLength, alpha * 0.7f);
            }
        }

        if (depth <= 0)
        {
            return;
        }

        for (var child = 0; child < 2; child++)
        {
            var along = 0.45f + Next(ref state) * 0.5f;
            var turn = (Next(ref state) < 0.5f ? -1f : 1f) * (0.45f + Next(ref state) * 0.6f);
            Branch(ice, ref state, Vector2.Lerp(from, to, along), angle + turn, length * (0.5f + Next(ref state) * 0.25f), depth - 1, alpha * 0.9f);
        }
    }

    // A soft line a little under two pixels wide, splatted along its length and wrapped at the tile's edges.
    private static void Stroke(Span<float> ice, Vector2 from, Vector2 to, float alpha)
    {
        var length = Vector2.Distance(from, to);
        var steps = Math.Max((int)(length / StrokeStep), 1);
        for (var step = 0; step <= steps; step++)
        {
            var at = Vector2.Lerp(from, to, step / (float)steps);
            var left = (int)MathF.Floor(at.X - StrokeRadius - 0.5f);
            var top = (int)MathF.Floor(at.Y - StrokeRadius - 0.5f);
            for (var y = top; y <= top + 3; y++)
            {
                for (var x = left; x <= left + 3; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), at);
                    var weight = Math.Clamp(1f - distance / (StrokeRadius + 0.5f), 0f, 1f) * alpha;
                    ref var texel = ref ice[Wrap(y) * Size + Wrap(x)];
                    texel = MathF.Max(texel, weight);
                }
            }
        }
    }

    private static int Wrap(int value) => ((value % Size) + Size) % Size;

    // MurmurHash3's fmix32 finaliser stepping a counter (public domain): a small, seedable stream of uniform floats.
    private static float Next(ref uint state)
    {
        state += 0x9E3779B9u;
        var value = state;
        value ^= value >> 16;
        value *= 0x85EBCA6Bu;
        value ^= value >> 13;
        value *= 0xC2B2AE35u;
        value ^= value >> 16;
        return (value >> 8) * (1f / 16777216f);
    }
}
