using System;
using System.Numerics;
using Glasswork.Charts;

namespace Glasswork.Backend.Charts;

internal sealed class ChartTracks
{
    private const int InitialCapacity = 16;
    private const int BitsInKey = 32;
    private const uint GoldenRatio = 0x9E3779B1u;

    private readonly ArrayShelf<float> floats = new();
    private readonly ArrayShelf<int> integers = new();
    private uint[] keys = new uint[InitialCapacity];
    private bool[] occupied = new bool[InitialCapacity];
    private ChartTrack[] entries = new ChartTrack[InitialCapacity];
    private int shift = BitsInKey - BitOperations.Log2(InitialCapacity);
    private int count;

    public int Count => count;

    public int Capacity => keys.Length;

    public int CurrentFrame { get; set; }

    public int ShelvedFloats => floats.Count;

    public ref ChartTrack Get(uint id, out bool created)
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

    public bool Contains(uint id) => occupied[Find(id)];

    public void Sweep(int frame, int keepFrames = WidgetStore.DefaultKeepFrames)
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

            Release(ref entries[slot]);
            Remove(slot);
        }
    }

    private bool Shape(ref ChartTrack track, int seriesCount, int stride)
    {
        seriesCount = Math.Max(seriesCount, 0);
        stride = Math.Max(stride, 0);
        var needed = seriesCount * stride;
        if (track.Current is null || track.Current.Length < needed)
        {
            floats.Return(track.Current);
            floats.Return(track.Velocity);
            track.Current = floats.Rent(needed);
            track.Velocity = floats.Rent(needed);
        }

        if (track.Lengths is null || track.Lengths.Length < seriesCount)
        {
            integers.Return(track.Lengths);
            track.Lengths = integers.Rent(seriesCount);
        }

        var changed = track.SeriesCount != seriesCount || track.Stride != stride;
        track.SeriesCount = seriesCount;
        track.Stride = stride;
        return changed;
    }

    public bool Fit(ref ChartTrack track, ReadOnlySpan<ChartSeries> series)
    {
        var changed = Shape(ref track, series.Length, ChartData.CategoryCount(series));
        for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
        {
            changed |= SetLength(ref track, seriesIndex, series[seriesIndex].Values.Length);
        }

        return changed;
    }

    public bool Fit(ref ChartTrack track, int seriesCount, int length)
    {
        var changed = Shape(ref track, seriesCount, length);
        for (var seriesIndex = 0; seriesIndex < seriesCount; seriesIndex++)
        {
            changed |= SetLength(ref track, seriesIndex, length);
        }

        return changed;
    }

    private static bool SetLength(ref ChartTrack track, int seriesIndex, int length)
    {
        if (track.Lengths![seriesIndex] == length)
        {
            return false;
        }

        track.Lengths[seriesIndex] = length;
        return true;
    }

    private void Release(ref ChartTrack track)
    {
        floats.Return(track.Current);
        floats.Return(track.Velocity);
        integers.Return(track.Lengths);
        track = default;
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
        entries = new ChartTrack[capacity];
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
                entries[next] = default;
                hole = next;
            }

            next = (next + 1) & mask;
        }
    }
}
