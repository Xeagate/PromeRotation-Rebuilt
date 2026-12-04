using System;
using System.Numerics;

namespace Glasswork.Backend.Charts;

internal sealed class ArrayShelf<T>
{
    public const int DefaultSlots = 32;

    private const int SmallestArray = 8;

    private readonly T[]?[] shelf;
    private int count;

    public ArrayShelf(int slots = DefaultSlots)
    {
        shelf = new T[]?[Math.Max(slots, 1)];
    }

    public int Count => count;

    public static int SizeFor(int length) => (int)Math.Max(BitOperations.RoundUpToPowerOf2((uint)Math.Max(length, 1)), SmallestArray);

    public T[] Rent(int length)
    {
        for (var slot = 0; slot < count; slot++)
        {
            var candidate = shelf[slot]!;
            if (candidate.Length < length)
            {
                continue;
            }

            count--;
            shelf[slot] = shelf[count];
            shelf[count] = null;
            return candidate;
        }

        return new T[SizeFor(length)];
    }

    public void Return(T[]? array)
    {
        if (array is null || count == shelf.Length)
        {
            return;
        }

        shelf[count++] = array;
    }
}
