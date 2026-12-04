using System;
using System.Buffers;
using System.Text.Unicode;

namespace Glasswork.Backend;

internal readonly ref struct ContentChars
{
    public const int StackLength = 512;

    private readonly char[]? rented;

    public ContentChars(ReadOnlySpan<byte> utf8, Span<char> stack)
    {
        rented = utf8.Length > stack.Length ? ArrayPool<char>.Shared.Rent(utf8.Length) : null;
        var buffer = rented != null ? rented.AsSpan() : stack;
        Utf8.ToUtf16(utf8, buffer, out _, out var written, replaceInvalidSequences: true, isFinalBlock: true);
        Span = buffer[..written];
    }

    public ReadOnlySpan<char> Span { get; }

    public bool IsEmpty => Span.IsEmpty;

    public void Dispose()
    {
        if (rented != null)
        {
            ArrayPool<char>.Shared.Return(rented);
        }
    }
}
