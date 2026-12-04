using System;

namespace Glasswork.Backend;

internal sealed class LogLayout
{
    public const int InitialCapacity = 256;

    private int[] starts = new int[InitialCapacity + 1];
    private float[] naturalWidths = new float[InitialCapacity];
    private int laidOut;
    private float width = float.NaN;
    private int signature;

    public LogLayout()
    {
        naturalWidths.AsSpan().Fill(float.NaN);
    }

    public int LaidOut => laidOut;

    public int TotalLines => starts[laidOut];

    public int Capacity => starts.Length - 1;

    public int StartLine(int ordinal) => starts[ordinal];

    public int Lines(int ordinal) => starts[ordinal + 1] - starts[ordinal];

    public void Invalidate() => laidOut = 0;

    public void Forget()
    {
        naturalWidths.AsSpan().Fill(float.NaN);
        laidOut = 0;
    }

    public void Prepare(float wrapWidth, int fontSignature)
    {
        if (fontSignature != signature)
        {
            signature = fontSignature;
            naturalWidths.AsSpan().Fill(float.NaN);
            width = wrapWidth;
            laidOut = 0;
            return;
        }

        if (wrapWidth.Equals(width))
        {
            return;
        }

        width = wrapWidth;
        laidOut = 0;
    }

    public void Extend(ReadOnlySpan<int> matches, ILogSource source, ITextMeasurer measurer, int maxLines)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(measurer);
        if (matches.Length < laidOut)
        {
            laidOut = 0;
        }

        EnsureStarts(matches.Length);
        for (var ordinal = laidOut; ordinal < matches.Length; ordinal++)
        {
            starts[ordinal + 1] = starts[ordinal] + CountLines(matches[ordinal], source, measurer, maxLines);
        }

        laidOut = matches.Length;
    }

    public int FindMatch(int visualLine)
    {
        if (laidOut == 0)
        {
            return 0;
        }

        var low = 0;
        var high = laidOut - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (starts[middle] <= visualLine)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    private int CountLines(int sourceIndex, ILogSource source, ITextMeasurer measurer, int maxLines)
    {
        var text = source.Text(sourceIndex);
        if (text.IsEmpty)
        {
            return 1;
        }

        EnsureNaturalWidths(sourceIndex + 1);
        var natural = naturalWidths[sourceIndex];
        if (float.IsNaN(natural))
        {
            natural = text.Contains('\n') ? float.PositiveInfinity : measurer.Width(text);
            naturalWidths[sourceIndex] = natural;
        }

        if (natural <= width)
        {
            return 1;
        }

        return Math.Clamp(TextLayout.BreakLines(text, width, measurer, Span<Range>.Empty), 1, Math.Max(1, maxLines));
    }

    private void EnsureStarts(int count)
    {
        if (count + 1 <= starts.Length)
        {
            return;
        }

        var capacity = starts.Length - 1;
        while (capacity < count)
        {
            capacity *= 2;
        }

        Array.Resize(ref starts, capacity + 1);
    }

    private void EnsureNaturalWidths(int count)
    {
        if (count <= naturalWidths.Length)
        {
            return;
        }

        var previous = naturalWidths.Length;
        var capacity = previous;
        while (capacity < count)
        {
            capacity *= 2;
        }

        Array.Resize(ref naturalWidths, capacity);
        naturalWidths.AsSpan(previous).Fill(float.NaN);
    }
}
