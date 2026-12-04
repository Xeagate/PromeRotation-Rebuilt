using System;
using System.Numerics;

namespace Glasswork.Backend;

internal readonly struct TextMeasureKey
{
    public readonly ulong Hash;
    public readonly nint Font;
    public readonly int Length;
    public readonly int SizeBits;
    public readonly int WidthBucket;
    public readonly int Generation;

    public TextMeasureKey(ulong hash, int length, nint font, float sizePixels, int widthBucket, int generation)
    {
        Hash = hash;
        Length = length;
        Font = font;
        SizeBits = BitConverter.SingleToInt32Bits(sizePixels);
        WidthBucket = widthBucket;
        Generation = generation;
    }

    public bool Matches(in TextMeasureKey other) =>
        Hash == other.Hash && Length == other.Length && Font == other.Font && SizeBits == other.SizeBits &&
        WidthBucket == other.WidthBucket && Generation == other.Generation;

    public ulong Fold()
    {
        var sizeAndWidth = ((ulong)(uint)SizeBits << 32) | (uint)WidthBucket;
        var generationAndLength = ((ulong)(uint)Generation << 32) | (uint)Length;
        return TextHash.Mix(Hash ^ TextHash.Mix(sizeAndWidth ^ (ulong)(long)Font) ^ TextHash.Mix(generationAndLength));
    }
}

internal sealed class TextMeasureCache
{
    public const int DefaultCapacity = 2048;
    public const int Ways = 4;

    private readonly Entry[] entries;
    private readonly int mask;
    private int stamp;

    public TextMeasureCache(int capacity = DefaultCapacity)
    {
        if (capacity < Ways || !BitOperations.IsPow2(capacity))
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "The capacity must be a power of two of at least four.");
        }

        entries = new Entry[capacity];
        mask = capacity - 1;
    }

    public int Capacity => entries.Length;

    public int Count { get; private set; }

    public long Hits { get; private set; }

    public long Misses { get; private set; }

    public bool TryGet(in TextMeasureKey key, out Vector2 size)
    {
        var first = (int)(key.Fold() & (ulong)mask);
        for (var way = 0; way < Ways; way++)
        {
            ref var entry = ref entries[(first + way) & mask];
            if (entry.Stamp == 0 || !entry.Key.Matches(in key))
            {
                continue;
            }

            entry.Stamp = NextStamp();
            size = entry.Size;
            Hits++;
            return true;
        }

        Misses++;
        size = default;
        return false;
    }

    public void Set(in TextMeasureKey key, Vector2 size)
    {
        var first = (int)(key.Fold() & (ulong)mask);
        var victim = first;
        var oldest = int.MaxValue;
        for (var way = 0; way < Ways; way++)
        {
            var index = (first + way) & mask;
            ref var entry = ref entries[index];
            if (entry.Stamp != 0 && entry.Key.Matches(in key))
            {
                entry.Size = size;
                entry.Stamp = NextStamp();
                return;
            }

            if (entry.Stamp < oldest)
            {
                oldest = entry.Stamp;
                victim = index;
            }
        }

        ref var slot = ref entries[victim];
        if (slot.Stamp == 0)
        {
            Count++;
        }

        slot.Key = key;
        slot.Size = size;
        slot.Stamp = NextStamp();
    }

    public void Clear()
    {
        Array.Clear(entries);
        Count = 0;
    }

    private int NextStamp()
    {
        stamp = stamp == int.MaxValue ? 1 : stamp + 1;
        return stamp;
    }

    private struct Entry
    {
        public TextMeasureKey Key;
        public Vector2 Size;
        public int Stamp;
    }
}
