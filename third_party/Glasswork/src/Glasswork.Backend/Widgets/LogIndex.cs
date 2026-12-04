using System;

namespace Glasswork.Backend;

internal static class LogFilter
{
    public const int LevelCount = 5;
    public const int AllLevels = (1 << LevelCount) - 1;

    public static LogLevel Clamp(LogLevel level) => (LogLevel)Math.Clamp((int)level, (int)LogLevel.Trace, (int)LogLevel.Error);

    public static int Bit(LogLevel level) => 1 << (int)Clamp(level);

    public static bool Matches(ReadOnlySpan<char> text, ReadOnlySpan<char> query) =>
        query.IsEmpty || text.Contains(query, StringComparison.OrdinalIgnoreCase);
}

internal sealed class LogIndex
{
    public const int InitialCapacity = 256;

    private readonly int[] levelCounts = new int[LogFilter.LevelCount];
    private int[] matches = new int[InitialCapacity];
    private int count;
    private int scanned;

    public int Count => count;

    public int Scanned => scanned;

    public int Capacity => matches.Length;

    public ReadOnlySpan<int> Matches => matches.AsSpan(0, count);

    public int LevelMatches(LogLevel level) => levelCounts[(int)LogFilter.Clamp(level)];

    public void Reset()
    {
        count = 0;
        scanned = 0;
        Array.Clear(levelCounts);
    }

    public int Extend(ILogSource source, ReadOnlySpan<char> query, int mask, LogLevel minimum)
    {
        ArgumentNullException.ThrowIfNull(source);
        var total = source.Count;
        if (total < scanned)
        {
            Reset();
        }

        var added = 0;
        for (var index = scanned; index < total; index++)
        {
            var level = LogFilter.Clamp(source.Level(index));
            if (level < minimum || !LogFilter.Matches(source.Text(index), query))
            {
                continue;
            }

            levelCounts[(int)level]++;
            if ((mask & LogFilter.Bit(level)) == 0)
            {
                continue;
            }

            Append(index);
            added++;
        }

        scanned = Math.Max(scanned, total);
        return added;
    }

    public int OrdinalAtOrAfter(int sourceIndex)
    {
        var low = 0;
        var high = count;
        while (low < high)
        {
            var middle = (low + high) >> 1;
            if (matches[middle] < sourceIndex)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private void Append(int sourceIndex)
    {
        if (count == matches.Length)
        {
            Array.Resize(ref matches, matches.Length * 2);
        }

        matches[count] = sourceIndex;
        count++;
    }
}
