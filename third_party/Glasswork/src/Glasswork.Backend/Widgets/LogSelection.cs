using System;

namespace Glasswork.Backend;

internal struct LogSelection
{
    public LogSelection(int anchor, int active)
    {
        Anchor = anchor;
        Active = active;
    }

    public static LogSelection None => new(-1, -1);

    public int Anchor { get; private set; }

    public int Active { get; private set; }

    public readonly bool IsEmpty => Anchor < 0 || Active < 0;

    public readonly int First => Math.Min(Anchor, Active);

    public readonly int Last => Math.Max(Anchor, Active);

    public readonly bool Contains(int sourceIndex) => !IsEmpty && sourceIndex >= First && sourceIndex <= Last;

    public void Click(int sourceIndex, bool extend)
    {
        if (extend && !IsEmpty)
        {
            Active = sourceIndex;
            return;
        }

        Anchor = sourceIndex;
        Active = sourceIndex;
    }

    public void Clear()
    {
        Anchor = -1;
        Active = -1;
    }
}

internal static class LogClipboard
{
    private const char Separator = ' ';
    private const char Newline = '\n';

    public static int Length(ILogSource source, ReadOnlySpan<int> matches, LogSelection selection, int firstOrdinal) =>
        Write(source, matches, selection, firstOrdinal, Span<char>.Empty, false);

    public static int Write(ILogSource source, ReadOnlySpan<int> matches, LogSelection selection, int firstOrdinal, Span<char> destination) =>
        Write(source, matches, selection, firstOrdinal, destination, true);

    private static int Write(ILogSource source, ReadOnlySpan<int> matches, LogSelection selection, int firstOrdinal, Span<char> destination, bool copy)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (selection.IsEmpty)
        {
            return 0;
        }

        var written = 0;
        for (var ordinal = Math.Max(0, firstOrdinal); ordinal < matches.Length && matches[ordinal] <= selection.Last; ordinal++)
        {
            var sourceIndex = matches[ordinal];
            if (sourceIndex < selection.First)
            {
                continue;
            }

            if (written > 0)
            {
                written = Put(destination, written, Newline, copy);
            }

            var stamp = source.Timestamp(sourceIndex);
            if (!stamp.IsEmpty)
            {
                written = Put(destination, written, stamp, copy);
                written = Put(destination, written, Separator, copy);
            }

            written = Put(destination, written, source.Text(sourceIndex), copy);
        }

        return written;
    }

    private static int Put(Span<char> destination, int at, ReadOnlySpan<char> text, bool copy)
    {
        if (copy)
        {
            text.CopyTo(destination[at..]);
        }

        return at + text.Length;
    }

    private static int Put(Span<char> destination, int at, char character, bool copy)
    {
        if (copy)
        {
            destination[at] = character;
        }

        return at + 1;
    }
}
