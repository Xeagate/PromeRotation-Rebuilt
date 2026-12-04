using System;
using System.Buffers;
using System.Globalization;
using System.Text.Unicode;

namespace Glasswork.Backend;

internal static class ControlsText
{
    public const int StackChars = 256;
    public const int ReadoutChars = 32;

    private const string WholeFormat = "0";
    private const string FractionFormat = "0.00";

    public static int VisibleLength(ReadOnlySpan<byte> utf8)
    {
        var marker = utf8.IndexOf("##"u8);
        return marker < 0 ? utf8.Length : marker;
    }

    public static ReadOnlySpan<char> Visible(ReadOnlySpan<byte> utf8, Span<char> stack, out char[]? rented) =>
        Decode(utf8[..VisibleLength(utf8)], stack, out rented);

    public static ReadOnlySpan<char> Decode(ReadOnlySpan<byte> utf8, Span<char> stack, out char[]? rented)
    {
        rented = null;
        if (utf8.IsEmpty)
        {
            return default;
        }

        var destination = stack;
        if (utf8.Length > stack.Length)
        {
            rented = ArrayPool<char>.Shared.Rent(utf8.Length);
            destination = rented;
        }

        Utf8.ToUtf16(utf8, destination, out _, out var written);
        return destination[..written];
    }

    public static void Release(char[]? rented)
    {
        if (rented != null)
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }

    public static int FormatReadout(float value, float step, ReadOnlySpan<char> format, Span<char> destination)
    {
        var effective = format.IsEmpty ? DefaultFormat(step) : format;
        return value.TryFormat(destination, out var written, effective, CultureInfo.InvariantCulture) ? written : 0;
    }

    public static ReadOnlySpan<char> DefaultFormat(float step) =>
        step > 0f && MathF.Round(step) == step ? WholeFormat.AsSpan() : FractionFormat.AsSpan();

    public static int LineCount(ReadOnlySpan<char> text) => text.Count('\n') + 1;
}
