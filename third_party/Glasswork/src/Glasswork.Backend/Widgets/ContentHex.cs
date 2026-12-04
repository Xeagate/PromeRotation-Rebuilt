using System;
using System.Numerics;

namespace Glasswork.Backend;

internal static class ContentHex
{
    public const int MaxLength = 9;
    public const int OpaqueLength = 7;
    private const string Digits = "0123456789ABCDEF";
    private const float ByteMax = 255f;
    private const int RedIndex = 1;
    private const int GreenIndex = 3;
    private const int BlueIndex = 5;
    private const int AlphaIndex = 7;

    public static int Format(Vector4 color, bool alpha, Span<char> destination)
    {
        var length = alpha ? MaxLength : OpaqueLength;
        if (destination.Length < length)
        {
            throw new ArgumentException($"The destination needs {length} characters; it holds {destination.Length}.", nameof(destination));
        }

        destination[0] = '#';
        WriteChannel(destination, RedIndex, color.X);
        WriteChannel(destination, GreenIndex, color.Y);
        WriteChannel(destination, BlueIndex, color.Z);
        if (alpha)
        {
            WriteChannel(destination, AlphaIndex, color.W);
        }

        return length;
    }

    private static void WriteChannel(Span<char> destination, int index, float channel)
    {
        var value = Math.Clamp((int)MathF.Round(channel * ByteMax), 0, 255);
        destination[index] = Digits[value >> 4];
        destination[index + 1] = Digits[value & 0xF];
    }
}
