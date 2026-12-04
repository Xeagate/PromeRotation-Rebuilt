using System;
using System.Numerics;

namespace Glasswork.Surfaces;

internal sealed class SlotTable
{
    private const int MinimumCapacity = 16;
    private const int BitsInKey = 64;
    private const ulong Golden = 0x9E3779B97F4A7C15UL;

    private ulong[] keys;
    private int[] indexes;
    private bool[] used;
    private int shift;
    private SlotState[] states;
    private bool[] live;
    private int[] freeSlots;
    private int freeCount;
    private int highWater;
    private int count;

    public SlotTable(int capacity)
    {
        var slotCapacity = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(MinimumCapacity, capacity));
        var tableCapacity = slotCapacity * 2;
        keys = new ulong[tableCapacity];
        indexes = new int[tableCapacity];
        used = new bool[tableCapacity];
        shift = BitsInKey - BitOperations.Log2((uint)tableCapacity);
        states = new SlotState[slotCapacity];
        live = new bool[slotCapacity];
        freeSlots = new int[slotCapacity];
    }

    public int Count => count;

    public int Capacity => states.Length;

    public int HighWater => highWater;

    public ref SlotState this[int slot] => ref states[slot];

    public bool IsLive(int slot) => live[slot];

    public int Find(ulong key)
    {
        var position = Probe(key);
        return used[position] ? indexes[position] : -1;
    }

    public int Acquire(ulong key, out bool created)
    {
        var position = Probe(key);
        if (used[position])
        {
            created = false;
            return indexes[position];
        }

        if ((count + 1) * 2 > keys.Length)
        {
            GrowTable();
            position = Probe(key);
        }

        var slot = TakeSlot();
        used[position] = true;
        keys[position] = key;
        indexes[position] = slot;
        states[slot] = default;
        states[slot].Key = key;
        live[slot] = true;
        count++;
        created = true;
        return slot;
    }

    public void Release(int slot)
    {
        if (!live[slot])
        {
            return;
        }

        RemoveKey(Probe(states[slot].Key));
        live[slot] = false;
        states[slot] = default;
        freeSlots[freeCount++] = slot;
        count--;
    }

    private int Home(ulong key) => (int)((key * Golden) >> shift);

    private int Probe(ulong key)
    {
        var mask = keys.Length - 1;
        var position = Home(key);
        while (used[position] && keys[position] != key)
        {
            position = (position + 1) & mask;
        }

        return position;
    }

    private int TakeSlot()
    {
        if (freeCount > 0)
        {
            return freeSlots[--freeCount];
        }

        if (highWater == states.Length)
        {
            GrowSlots();
        }

        return highWater++;
    }

    private void GrowSlots()
    {
        var capacity = states.Length * 2;
        Array.Resize(ref states, capacity);
        Array.Resize(ref live, capacity);
        Array.Resize(ref freeSlots, capacity);
    }

    private void GrowTable()
    {
        var oldKeys = keys;
        var oldIndexes = indexes;
        var oldUsed = used;
        var capacity = oldKeys.Length * 2;
        keys = new ulong[capacity];
        indexes = new int[capacity];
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
            indexes[target] = oldIndexes[position];
        }
    }

    private void RemoveKey(int hole)
    {
        var mask = keys.Length - 1;
        used[hole] = false;
        var next = (hole + 1) & mask;
        while (used[next])
        {
            var holeToHome = (Home(keys[next]) - hole) & mask;
            var holeToNext = (next - hole) & mask;
            if (holeToHome == 0 || holeToHome > holeToNext)
            {
                keys[hole] = keys[next];
                indexes[hole] = indexes[next];
                used[hole] = true;
                used[next] = false;
                hole = next;
            }

            next = (next + 1) & mask;
        }
    }
}
