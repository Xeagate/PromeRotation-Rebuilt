using System;
using System.Numerics;

namespace Glasswork.Surfaces;

internal sealed class OrdinalCounter
{
    private const int MinimumCapacity = 16;
    private const int BitsInKey = 64;
    private const ulong Golden = 0x9E3779B97F4A7C15UL;

    private ulong[] keys;
    private int[] counts;
    private bool[] used;
    private int shift;
    private int count;

    public OrdinalCounter(int capacity)
    {
        var tableCapacity = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(MinimumCapacity, capacity) * 2);
        keys = new ulong[tableCapacity];
        counts = new int[tableCapacity];
        used = new bool[tableCapacity];
        shift = BitsInKey - BitOperations.Log2((uint)tableCapacity);
    }

    public int Count => count;

    public int Capacity => keys.Length;

    public void Reset()
    {
        if (count == 0)
        {
            return;
        }

        Array.Clear(used);
        count = 0;
    }

    public int Next(ulong siteKey)
    {
        var position = Probe(siteKey);
        if (used[position])
        {
            return counts[position]++;
        }

        if ((count + 1) * 2 > keys.Length)
        {
            Grow();
            position = Probe(siteKey);
        }

        used[position] = true;
        keys[position] = siteKey;
        counts[position] = 1;
        count++;
        return 0;
    }

    private int Probe(ulong key)
    {
        var mask = keys.Length - 1;
        var position = (int)((key * Golden) >> shift);
        while (used[position] && keys[position] != key)
        {
            position = (position + 1) & mask;
        }

        return position;
    }

    private void Grow()
    {
        var oldKeys = keys;
        var oldCounts = counts;
        var oldUsed = used;
        var capacity = oldKeys.Length * 2;
        keys = new ulong[capacity];
        counts = new int[capacity];
        used = new bool[capacity];
        shift = BitsInKey - BitOperations.Log2((uint)capacity);
        for (var position = 0; position < oldKeys.Length; position++)
        {
            if (!oldUsed[position])
            {
                continue;
            }

            var target = Probe(oldKeys[position]);
            used[target] = true;
            keys[target] = oldKeys[position];
            counts[target] = oldCounts[position];
        }
    }
}
