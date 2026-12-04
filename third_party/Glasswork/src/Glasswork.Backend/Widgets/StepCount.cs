using System;
using System.Globalization;

namespace Glasswork.Backend;

// GwStrings.StepOfCount cut once, when it is set, into the text before, between and after its two placeholders, so
// the coach mark writes "2 of 3" into a stack buffer every frame without formatting a string.
internal sealed class StepCount
{
    private const string StepPlaceholder = "{0}";
    private const string CountPlaceholder = "{1}";

    private readonly string before;
    private readonly string between;
    private readonly string after;
    private readonly bool stepFirst;

    private StepCount(string pattern, string before, string between, string after, bool stepFirst)
    {
        Pattern = pattern;
        this.before = before;
        this.between = between;
        this.after = after;
        this.stepFirst = stepFirst;
    }

    public string Pattern { get; }

    public static StepCount Parse(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var step = pattern.IndexOf(StepPlaceholder, StringComparison.Ordinal);
        var count = pattern.IndexOf(CountPlaceholder, StringComparison.Ordinal);
        if (step < 0 || count < 0 ||
            pattern.IndexOf(StepPlaceholder, step + StepPlaceholder.Length, StringComparison.Ordinal) >= 0 ||
            pattern.IndexOf(CountPlaceholder, count + CountPlaceholder.Length, StringComparison.Ordinal) >= 0 ||
            BraceCount(pattern) != 4)
        {
            throw new ArgumentException($"'{pattern}' needs {StepPlaceholder} for the step and {CountPlaceholder} for the number of steps, each once, and no other brace.", nameof(pattern));
        }

        var stepFirst = step < count;
        var first = stepFirst ? step : count;
        var second = stepFirst ? count : step;
        return new StepCount(
            pattern,
            pattern[..first],
            pattern[(first + StepPlaceholder.Length)..second],
            pattern[(second + CountPlaceholder.Length)..],
            stepFirst);
    }

    public int Format(int step, int count, Span<char> destination)
    {
        var written = 0;
        if (!Append(before, destination, ref written) || !Append(stepFirst ? step : count, destination, ref written) ||
            !Append(between, destination, ref written) || !Append(stepFirst ? count : step, destination, ref written))
        {
            return written;
        }

        Append(after, destination, ref written);
        return written;
    }

    private static bool Append(ReadOnlySpan<char> text, Span<char> destination, ref int written)
    {
        var length = Math.Min(text.Length, destination.Length - written);
        text[..length].CopyTo(destination[written..]);
        written += length;
        return length == text.Length;
    }

    private static bool Append(int number, Span<char> destination, ref int written)
    {
        if (!number.TryFormat(destination[written..], out var length, default, CultureInfo.InvariantCulture))
        {
            return false;
        }

        written += length;
        return true;
    }

    private static int BraceCount(ReadOnlySpan<char> pattern)
    {
        var braces = 0;
        for (var index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] is '{' or '}')
            {
                braces++;
            }
        }

        return braces;
    }
}
