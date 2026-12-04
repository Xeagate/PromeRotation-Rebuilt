using System.Numerics;

namespace Glasswork.Backend;

/// <summary>
/// Motion state per widget, keyed by ImGui id in an open-addressing table with linear probing. <see cref="Get(uint)"/>
/// hands out a reference into the table and creates an entry at rest on first sight; <see cref="Sweep"/> evicts the
/// entries no widget has fetched for a while. The table only allocates when it grows, so a warm frame allocates nothing.
/// </summary>
public sealed class WidgetStore
{
    /// <summary>Frames an entry survives without being fetched before <see cref="Sweep"/> drops it.</summary>
    public const int DefaultKeepFrames = 120;

    private const int InitialCapacity = 64;
    private const int BitsInKey = 32;
    private const uint GoldenRatio = 0x9E3779B1u;

    private uint[] keys = new uint[InitialCapacity];
    private bool[] occupied = new bool[InitialCapacity];
    private WidgetMotion[] entries = new WidgetMotion[InitialCapacity];
    private int shift = BitsInKey - BitOperations.Log2(InitialCapacity);
    private int count;

    /// <summary>Live entries.</summary>
    public int Count => count;

    /// <summary>Slots in the table, always a power of two and at least twice <see cref="Count"/>.</summary>
    public int Capacity => keys.Length;

    /// <summary>The frame index stamped on every entry <see cref="Get(uint)"/> touches. <see cref="Sweep"/> sets it; a host that never sweeps may set it directly.</summary>
    public int CurrentFrame { get; set; }

    /// <summary>The entry for an ImGui id, created at rest when the id is new. The reference stays valid until the next <see cref="Get(uint)"/> or <see cref="Sweep"/>.</summary>
    public ref WidgetMotion Get(uint id) => ref Get(id, out _);

    /// <summary>The entry for an ImGui id, with <paramref name="created"/> true when this call made it, so a widget can snap its springs to the current value instead of animating from zero.</summary>
    public ref WidgetMotion Get(uint id, out bool created)
    {
        var slot = Find(id);
        if (occupied[slot])
        {
            created = false;
            entries[slot].LastFrame = CurrentFrame;
            return ref entries[slot];
        }

        if ((count + 1) * 2 > keys.Length)
        {
            Grow();
            slot = Find(id);
        }

        occupied[slot] = true;
        keys[slot] = id;
        entries[slot] = default;
        entries[slot].LastFrame = CurrentFrame;
        count++;
        created = true;
        return ref entries[slot];
    }

    /// <summary>True when the store holds an entry for the id, without touching it.</summary>
    public bool Contains(uint id) => occupied[Find(id)];

    /// <summary>Drops every entry not fetched within the last <paramref name="keepFrames"/> frames and makes <paramref name="frame"/> the current one. Call once per frame.</summary>
    public void Sweep(int frame, int keepFrames = DefaultKeepFrames)
    {
        CurrentFrame = frame;
        if (count == 0)
        {
            return;
        }

        var slot = 0;
        while (slot < keys.Length)
        {
            if (!occupied[slot] || frame - entries[slot].LastFrame <= keepFrames)
            {
                slot++;
                continue;
            }

            Remove(slot);
        }
    }

    private int Home(uint id) => (int)((id * GoldenRatio) >> shift);

    private int Find(uint id)
    {
        var mask = keys.Length - 1;
        var slot = Home(id);
        while (occupied[slot] && keys[slot] != id)
        {
            slot = (slot + 1) & mask;
        }

        return slot;
    }

    private void Grow()
    {
        var oldKeys = keys;
        var oldOccupied = occupied;
        var oldEntries = entries;
        var capacity = oldKeys.Length * 2;
        keys = new uint[capacity];
        occupied = new bool[capacity];
        entries = new WidgetMotion[capacity];
        shift = BitsInKey - BitOperations.Log2((uint)capacity);
        for (var slot = 0; slot < oldKeys.Length; slot++)
        {
            if (!oldOccupied[slot])
            {
                continue;
            }

            var target = Find(oldKeys[slot]);
            occupied[target] = true;
            keys[target] = oldKeys[slot];
            entries[target] = oldEntries[slot];
        }
    }

    private void Remove(int hole)
    {
        var mask = keys.Length - 1;
        occupied[hole] = false;
        count--;
        var next = (hole + 1) & mask;
        while (occupied[next])
        {
            var holeToHome = (Home(keys[next]) - hole) & mask;
            var holeToNext = (next - hole) & mask;
            if (holeToHome == 0 || holeToHome > holeToNext)
            {
                keys[hole] = keys[next];
                entries[hole] = entries[next];
                occupied[hole] = true;
                occupied[next] = false;
                hole = next;
            }

            next = (next + 1) & mask;
        }
    }
}
