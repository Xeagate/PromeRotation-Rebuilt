using System;
using System.Numerics;

namespace Glasswork.Backend.Charts;

internal sealed class ChartOrdinals
{
    private const int InitialCapacity = 32;
    private const int BitsInKey = 32;
    private const uint GoldenRatio = 0x9E3779B1u;

    private uint[] keys = new uint[InitialCapacity];
    private int[] counts = new int[InitialCapacity];
    private int[] frames = Unused(InitialCapacity);
    private int shift = BitsInKey - BitOperations.Log2(InitialCapacity);
    private int frame = int.MinValue;
    private int used;

    public int Capacity => keys.Length;

    public int Next(int frameIndex, uint scope)
    {
        if (frameIndex != frame)
        {
            frame = frameIndex;
            used = 0;
        }

        var slot = Find(scope);
        if (frames[slot] == frame)
        {
            return ++counts[slot];
        }

        if ((used + 1) * 2 > keys.Length)
        {
            Grow();
            slot = Find(scope);
        }

        keys[slot] = scope;
        frames[slot] = frame;
        counts[slot] = 1;
        used++;
        return 1;
    }

    private static int[] Unused(int capacity)
    {
        var stamps = new int[capacity];
        Array.Fill(stamps, int.MinValue);
        return stamps;
    }

    private int Find(uint scope)
    {
        var mask = keys.Length - 1;
        var slot = (int)((scope * GoldenRatio) >> shift);
        while (frames[slot] == frame && keys[slot] != scope)
        {
            slot = (slot + 1) & mask;
        }

        return slot;
    }

    private void Grow()
    {
        var oldKeys = keys;
        var oldCounts = counts;
        var oldFrames = frames;
        var capacity = oldKeys.Length * 2;
        keys = new uint[capacity];
        counts = new int[capacity];
        frames = Unused(capacity);
        shift = BitsInKey - BitOperations.Log2((uint)capacity);
        for (var slot = 0; slot < oldKeys.Length; slot++)
        {
            if (oldFrames[slot] != frame)
            {
                continue;
            }

            var target = Find(oldKeys[slot]);
            keys[target] = oldKeys[slot];
            counts[target] = oldCounts[slot];
            frames[target] = frame;
        }
    }
}
