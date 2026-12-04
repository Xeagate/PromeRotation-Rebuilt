using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Glasswork.Backend;

/// <summary>
/// A small cache of game icons keyed by icon id and quality, holding whatever stands for a loaded icon (Dalamud's
/// shared texture in the game, anything in a test) with the time it was last asked for. A sweep, at most once per
/// <see cref="SweepInterval"/>, drops what nobody asked for in <see cref="KeepSeconds"/>. A miss is remembered too
/// (a null value), so an icon the game lacks is looked up once, not every frame. Lookups allocate nothing.
/// </summary>
/// <typeparam name="T">What a cached icon holds.</typeparam>
internal sealed class IconCache<T>
    where T : class
{
    /// <summary>The seconds between two sweeps.</summary>
    public const double SweepInterval = 2d;

    private readonly Dictionary<ulong, Entry> entries = new();
    private double nextSweep;

    /// <summary>Creates a cache that keeps an icon <paramref name="keepSeconds"/> after it was last asked for.</summary>
    public IconCache(double keepSeconds)
    {
        KeepSeconds = keepSeconds;
    }

    /// <summary>How long an icon nobody asks for stays.</summary>
    public double KeepSeconds { get; }

    /// <summary>How many icons are cached, misses included.</summary>
    public int Count => entries.Count;

    /// <summary>The key of an icon in a quality.</summary>
    public static ulong Key(uint iconId, bool highQuality) => iconId | (highQuality ? 1UL << 32 : 0UL);

    /// <summary>True with what <paramref name="key"/> holds (null for a remembered miss), marking it used at <paramref name="now"/> seconds; false when it is not cached.</summary>
    public bool TryGet(ulong key, double now, out T? value)
    {
        ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(entries, key);
        if (Unsafe.IsNullRef(ref entry))
        {
            value = null;
            return false;
        }

        entry.LastUsed = now;
        value = entry.Value;
        return true;
    }

    /// <summary>Caches <paramref name="value"/> (null for a miss) under <paramref name="key"/>, used at <paramref name="now"/>.</summary>
    public void Add(ulong key, T? value, double now) => entries[key] = new Entry(value, now);

    /// <summary>When a sweep is due at <paramref name="now"/>, drops every icon unused for longer than <see cref="KeepSeconds"/> and returns how many went.</summary>
    public int Sweep(double now)
    {
        if (now < nextSweep)
        {
            return 0;
        }

        nextSweep = now + SweepInterval;
        var removed = 0;
        foreach (var pair in entries)
        {
            if (now - pair.Value.LastUsed <= KeepSeconds)
            {
                continue;
            }

            entries.Remove(pair.Key);
            removed++;
        }

        return removed;
    }

    /// <summary>Drops every icon.</summary>
    public void Clear() => entries.Clear();

    private struct Entry
    {
        public T? Value;
        public double LastUsed;

        public Entry(T? value, double lastUsed)
        {
            Value = value;
            LastUsed = lastUsed;
        }
    }
}
