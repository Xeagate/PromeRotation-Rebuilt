using System;
using System.Globalization;

namespace Glasswork.Charts;

/// <summary>
/// Chart numbers as text without allocating: a value formatted into a caller's buffer with a .NET numeric format and
/// the invariant culture, so a chart reads the same under every game client language.
/// </summary>
public static class ChartFormat
{
    /// <summary>The format a chart uses when its style names none: up to two decimals, no trailing zeros.</summary>
    public const string DefaultFormat = "0.##";

    /// <summary>A buffer this long holds any value a chart formats; a stack buffer of this size is enough.</summary>
    public const int MaxLength = 48;

    /// <summary>
    /// Writes <paramref name="value"/> into <paramref name="destination"/> in <paramref name="format"/> (empty takes
    /// <see cref="DefaultFormat"/>, and a format .NET rejects falls back to it) and returns the characters written. A
    /// value that rounds to zero never shows a minus sign. Writes nothing for a value that is not finite or a buffer that
    /// is too short.
    /// </summary>
    public static int Value(float value, ReadOnlySpan<char> format, Span<char> destination)
    {
        if (!float.IsFinite(value))
        {
            return 0;
        }

        var effective = format.IsEmpty ? DefaultFormat.AsSpan() : format;
        if (!TryWrite(value, effective, destination, out var written))
        {
            return 0;
        }

        return DropNegativeZero(destination[..written]);
    }

    private static bool TryWrite(float value, ReadOnlySpan<char> format, Span<char> destination, out int written)
    {
        try
        {
            return value.TryFormat(destination, out written, format, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return value.TryFormat(destination, out written, DefaultFormat, CultureInfo.InvariantCulture);
        }
    }

    private static int DropNegativeZero(Span<char> text)
    {
        if (text.IsEmpty || text[0] != '-')
        {
            return text.Length;
        }

        for (var index = 1; index < text.Length; index++)
        {
            if (text[index] is >= '1' and <= '9')
            {
                return text.Length;
            }
        }

        text[1..].CopyTo(text);
        return text.Length - 1;
    }
}
