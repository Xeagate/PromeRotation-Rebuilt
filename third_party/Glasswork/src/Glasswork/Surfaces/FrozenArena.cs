using System;

namespace Glasswork.Surfaces;

internal sealed class FrozenArena
{
    private const int InitialOps = 64;
    private const int InitialChars = 1024;

    private DrawOp[] ops = new DrawOp[InitialOps];
    private char[] chars = new char[InitialChars];
    private int opCount;
    private int charCount;

    public int OpCount => opCount;

    public int CharCount => charCount;

    public ReadOnlySpan<DrawOp> Ops(int start, int length) => new(ops, start, length);

    public ReadOnlySpan<char> Chars(int start, int length) => new(chars, start, length);

    public void Freeze(ReadOnlySpan<DrawOp> source, ReadOnlySpan<char> sourceChars, out int opStart, out int charStart)
    {
        opStart = opCount;
        charStart = charCount;
        Grow(ref ops, opCount + source.Length);
        for (var index = 0; index < source.Length; index++)
        {
            var op = source[index];
            if (op.Kind is DrawOpKind.Text or DrawOpKind.Icon)
            {
                Grow(ref chars, charCount + op.TextLength);
                sourceChars.Slice(op.TextStart, op.TextLength).CopyTo(chars.AsSpan(charCount));
                op.TextStart = charCount;
                charCount += op.TextLength;
            }

            ops[opCount++] = op;
        }
    }

    public void Hide(int start, int length)
    {
        var end = Math.Min(start + length, opCount);
        for (var index = Math.Max(0, start); index < end; index++)
        {
            ops[index].Color = ops[index].Color.WithAlpha(0f);
        }
    }

    public void Release(int opStart, int opLength, int charStart, int charLength)
    {
        Array.Copy(ops, opStart + opLength, ops, opStart, opCount - opStart - opLength);
        opCount -= opLength;
        Array.Copy(chars, charStart + charLength, chars, charStart, charCount - charStart - charLength);
        charCount -= charLength;
        for (var index = opStart; index < opCount; index++)
        {
            ref var op = ref ops[index];
            if (op.Kind is DrawOpKind.Text or DrawOpKind.Icon && op.TextStart >= charStart)
            {
                op.TextStart -= charLength;
            }
        }
    }

    private static void Grow<T>(ref T[] array, int required)
    {
        if (required <= array.Length)
        {
            return;
        }

        var length = array.Length;
        while (length < required)
        {
            length *= 2;
        }

        Array.Resize(ref array, length);
    }
}
