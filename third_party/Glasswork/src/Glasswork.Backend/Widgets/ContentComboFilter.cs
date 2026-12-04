using System;

namespace Glasswork.Backend;

internal static class ContentComboFilter
{
    public static bool Matches(string? item, ReadOnlySpan<char> query)
    {
        if (query.IsEmpty)
        {
            return true;
        }

        return item != null && item.AsSpan().Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    public static int Count(ReadOnlySpan<string> items, ReadOnlySpan<char> query)
    {
        var count = 0;
        for (var index = 0; index < items.Length; index++)
        {
            if (Matches(items[index], query))
            {
                count++;
            }
        }

        return count;
    }

    public static int OrdinalOf(ReadOnlySpan<string> items, ReadOnlySpan<char> query, int index)
    {
        if ((uint)index >= (uint)items.Length || !Matches(items[index], query))
        {
            return -1;
        }

        var ordinal = 0;
        for (var before = 0; before < index; before++)
        {
            if (Matches(items[before], query))
            {
                ordinal++;
            }
        }

        return ordinal;
    }

    public static int IndexOfOrdinal(ReadOnlySpan<string> items, ReadOnlySpan<char> query, int ordinal)
    {
        if (ordinal < 0)
        {
            return -1;
        }

        var seen = 0;
        for (var index = 0; index < items.Length; index++)
        {
            if (!Matches(items[index], query))
            {
                continue;
            }

            if (seen == ordinal)
            {
                return index;
            }

            seen++;
        }

        return -1;
    }
}
