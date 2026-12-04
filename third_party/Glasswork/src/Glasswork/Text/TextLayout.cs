using System;

namespace Glasswork;

/// <summary>
/// Fits, truncates and breaks text against the widths an <see cref="ITextMeasurer"/> reports. Nothing here allocates;
/// measuring is the caller's cost, and a backend caches it. Lengths and indexes count UTF-16 code units, and a
/// surrogate pair is never split.
/// </summary>
public static class TextLayout
{
    /// <summary>The character truncation writes where text was cut.</summary>
    public const char Ellipsis = '…';

    private const string EllipsisText = "…";
    private const int FirstProbe = 8;
    private const int MaxProbeStep = 1 << 24;

    // A box built from a measured width lands an ulp short of the text; half a pixel keeps a label that fits from truncating.
    private const float FitTolerance = 0.5f;

    /// <summary>
    /// How many leading characters fit within a width: the whole text when it fits, zero when not even the first
    /// character does. A negative width fits nothing.
    /// </summary>
    public static int Fit(ReadOnlySpan<char> text, float maxWidth, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        if (text.IsEmpty || maxWidth < 0f)
        {
            return 0;
        }

        maxWidth += FitTolerance;
        if (measurer.Width(text) <= maxWidth)
        {
            return text.Length;
        }

        return LongestPrefix(text, maxWidth, measurer);
    }

    /// <summary>
    /// Writes the text shortened to a width into the destination and returns the length written. Text that fits is
    /// copied unchanged, as is every text under <see cref="TextTruncation.None"/>, where the box clips instead.
    /// <see cref="TextTruncation.End"/> keeps the head and ends it with an ellipsis; <see cref="TextTruncation.Middle"/>
    /// keeps the tail and as much of the head as fits around one. Blanks next to the ellipsis are dropped, and when
    /// not even the ellipsis fits nothing is written. The destination must hold at least the whole text.
    /// </summary>
    public static int Truncate(ReadOnlySpan<char> text, float maxWidth, TextTruncation mode, ITextMeasurer measurer, Span<char> destination)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        if (destination.Length < text.Length)
        {
            throw new ArgumentException("The destination must hold at least the whole text.", nameof(destination));
        }

        if (mode == TextTruncation.None || text.IsEmpty || measurer.Width(text) <= maxWidth + FitTolerance)
        {
            text.CopyTo(destination);
            return text.Length;
        }

        var available = maxWidth - measurer.Width(EllipsisText.AsSpan());
        if (available < 0f)
        {
            return 0;
        }

        return mode == TextTruncation.Middle
            ? TruncateMiddle(text, available, measurer, destination)
            : TruncateEnd(text, available, measurer, destination);
    }

    /// <summary>
    /// Breaks text into lines no wider than a width: at blanks, between CJK characters, and anywhere inside a token
    /// wider than the line. A newline always ends a line and an empty text is one empty line. Writes up to
    /// <c>lines.Length</c> ranges and returns the number of lines the text needs, so a result above
    /// <c>lines.Length</c> says the span was too small. A width of zero or less breaks at newlines only.
    /// </summary>
    public static int BreakLines(ReadOnlySpan<char> text, float maxWidth, ITextMeasurer measurer, Span<Range> lines)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        var count = 0;
        var position = 0;
        while (true)
        {
            var newline = text[position..].IndexOf('\n');
            var contentEnd = newline < 0 ? text.Length : position + newline;
            if (newline >= 0 && contentEnd > position && text[contentEnd - 1] == '\r')
            {
                contentEnd--;
            }

            count = WrapParagraph(text, position, contentEnd, maxWidth, measurer, lines, count);
            if (newline < 0)
            {
                return count;
            }

            position += newline + 1;
        }
    }

    /// <summary>True in the blocks that break between any two characters: U+2E80 to U+9FFF, U+F900 to U+FAFF and U+FF00 to U+FFEF.</summary>
    public static bool IsCjk(char character) =>
        (character >= '⺀' && character <= '鿿') ||
        (character >= '豈' && character <= '﫿') ||
        (character >= '＀' && character <= '￯');

    private static int WrapParagraph(ReadOnlySpan<char> text, int start, int end, float maxWidth, ITextMeasurer measurer, Span<Range> lines, int count)
    {
        var lineStart = start;
        while (true)
        {
            var remaining = text[lineStart..end];
            var fitted = maxWidth <= 0f ? remaining.Length : Fit(remaining, maxWidth, measurer);
            if (fitted == remaining.Length)
            {
                return Emit(lines, count, lineStart, end);
            }

            var breakAt = FindBreak(remaining, fitted);
            var lineEnd = lineStart + CutLength(remaining, fitted, breakAt);
            count = Emit(lines, count, lineStart, lineEnd);
            lineStart = breakAt > 0 ? lineStart + SkipBlanks(remaining, breakAt) : lineEnd;
            if (lineStart >= end)
            {
                return count;
            }
        }
    }

    private static int CutLength(ReadOnlySpan<char> remaining, int fitted, int breakAt)
    {
        if (breakAt > 0)
        {
            return breakAt;
        }

        return fitted > 0 ? fitted : CodePointLength(remaining);
    }

    private static int Emit(Span<Range> lines, int count, int start, int end)
    {
        if (count < lines.Length)
        {
            lines[count] = new Range(start, end);
        }

        return count + 1;
    }

    private static int FindBreak(ReadOnlySpan<char> text, int fitted)
    {
        var index = fitted;
        while (index >= 1)
        {
            if (IsBlank(text[index]))
            {
                var runStart = index;
                while (runStart > 0 && IsBlank(text[runStart - 1]))
                {
                    runStart--;
                }

                return runStart > 0 ? runStart : -1;
            }

            if (IsCjk(text[index]) || IsCjk(text[index - 1]))
            {
                return index;
            }

            index--;
        }

        return -1;
    }

    private static int TruncateEnd(ReadOnlySpan<char> text, float available, ITextMeasurer measurer, Span<char> destination)
    {
        var head = TrimEnd(text, LongestPrefix(text, available, measurer));
        return Write(text[..head], ReadOnlySpan<char>.Empty, destination);
    }

    private static int TruncateMiddle(ReadOnlySpan<char> text, float available, ITextMeasurer measurer, Span<char> destination)
    {
        var tail = FitEnd(text, available * 0.5f, measurer);
        var head = Fit(text[..^tail], available - measurer.Width(text[^tail..]), measurer);
        tail = FitEnd(text[head..], available - measurer.Width(text[..head]), measurer);
        if (head + tail >= text.Length)
        {
            text.CopyTo(destination);
            return text.Length;
        }

        head = TrimEnd(text, head);
        var tailStart = TrimStart(text, text.Length - tail);
        return Write(text[..head], text[tailStart..], destination);
    }

    private static int Write(ReadOnlySpan<char> head, ReadOnlySpan<char> tail, Span<char> destination)
    {
        head.CopyTo(destination);
        destination[head.Length] = Ellipsis;
        tail.CopyTo(destination[(head.Length + 1)..]);
        return head.Length + 1 + tail.Length;
    }

    private static int FitEnd(ReadOnlySpan<char> text, float maxWidth, ITextMeasurer measurer)
    {
        if (text.IsEmpty || maxWidth < 0f)
        {
            return 0;
        }

        maxWidth += FitTolerance;
        if (measurer.Width(text) <= maxWidth)
        {
            return text.Length;
        }

        return LongestSuffix(text, maxWidth, measurer);
    }

    private static int LongestPrefix(ReadOnlySpan<char> text, float maxWidth, ITextMeasurer measurer)
    {
        var fits = 0;
        var overflows = text.Length;
        var step = FirstProbe;
        while (true)
        {
            var candidate = PrefixBoundary(text, fits + step);
            if (candidate >= overflows)
            {
                break;
            }

            if (measurer.Width(text[..candidate]) > maxWidth)
            {
                overflows = candidate;
                break;
            }

            fits = candidate;
            step = Math.Min(step * 2, MaxProbeStep);
        }

        while (overflows - fits > 1)
        {
            var candidate = fits + (overflows - fits) / 2;
            if (SplitsPair(text, candidate))
            {
                candidate = candidate - 1 > fits ? candidate - 1 : candidate + 1;
                if (candidate >= overflows)
                {
                    break;
                }
            }

            if (measurer.Width(text[..candidate]) <= maxWidth)
            {
                fits = candidate;
            }
            else
            {
                overflows = candidate;
            }
        }

        return fits;
    }

    private static int LongestSuffix(ReadOnlySpan<char> text, float maxWidth, ITextMeasurer measurer)
    {
        var fits = 0;
        var overflows = text.Length;
        var step = FirstProbe;
        while (true)
        {
            var candidate = SuffixBoundary(text, fits + step);
            if (candidate >= overflows)
            {
                break;
            }

            if (measurer.Width(text[^candidate..]) > maxWidth)
            {
                overflows = candidate;
                break;
            }

            fits = candidate;
            step = Math.Min(step * 2, MaxProbeStep);
        }

        while (overflows - fits > 1)
        {
            var candidate = fits + (overflows - fits) / 2;
            if (SplitsPair(text, text.Length - candidate))
            {
                candidate = candidate - 1 > fits ? candidate - 1 : candidate + 1;
                if (candidate >= overflows)
                {
                    break;
                }
            }

            if (measurer.Width(text[^candidate..]) <= maxWidth)
            {
                fits = candidate;
            }
            else
            {
                overflows = candidate;
            }
        }

        return fits;
    }

    private static int PrefixBoundary(ReadOnlySpan<char> text, int length)
    {
        if (length >= text.Length)
        {
            return text.Length;
        }

        return SplitsPair(text, length) ? length + 1 : length;
    }

    private static int SuffixBoundary(ReadOnlySpan<char> text, int length)
    {
        if (length >= text.Length)
        {
            return text.Length;
        }

        return SplitsPair(text, text.Length - length) ? length + 1 : length;
    }

    private static bool SplitsPair(ReadOnlySpan<char> text, int index) =>
        index > 0 && index < text.Length && char.IsLowSurrogate(text[index]) && char.IsHighSurrogate(text[index - 1]);

    private static int CodePointLength(ReadOnlySpan<char> text) =>
        text.Length >= 2 && char.IsHighSurrogate(text[0]) && char.IsLowSurrogate(text[1]) ? 2 : 1;

    private static int SkipBlanks(ReadOnlySpan<char> text, int index)
    {
        while (index < text.Length && IsBlank(text[index]))
        {
            index++;
        }

        return index;
    }

    private static int TrimEnd(ReadOnlySpan<char> text, int length)
    {
        while (length > 0 && IsBlank(text[length - 1]))
        {
            length--;
        }

        return length;
    }

    private static int TrimStart(ReadOnlySpan<char> text, int start)
    {
        while (start < text.Length && IsBlank(text[start]))
        {
            start++;
        }

        return start;
    }

    private static bool IsBlank(char character) => character == ' ' || character == '\t';
}
