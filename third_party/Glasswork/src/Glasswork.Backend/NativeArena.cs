using System;
using System.Runtime.InteropServices;

namespace Glasswork.Backend;

internal sealed unsafe class NativeArena<T> : IDisposable where T : unmanaged
{
    private const int InitialChunkSlots = 4;

    private readonly int chunkCapacity;
    private nint[] chunks = new nint[InitialChunkSlots];
    private int chunkCount;
    private int count;

    public NativeArena(int chunkCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCapacity);
        this.chunkCapacity = chunkCapacity;
    }

    public int Count => count;

    public int Capacity => chunkCount * chunkCapacity;

    public T* Rent()
    {
        var chunkIndex = count / chunkCapacity;
        if (chunkIndex >= chunkCount)
        {
            AddChunk();
        }

        var pointer = (T*)chunks[chunkIndex] + (count - chunkIndex * chunkCapacity);
        count++;
        *pointer = default;
        return pointer;
    }

    public T* At(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
        return (T*)chunks[index / chunkCapacity] + index % chunkCapacity;
    }

    public void Reset() => count = 0;

    public void Dispose()
    {
        for (var chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
        {
            NativeMemory.Free((void*)chunks[chunkIndex]);
            chunks[chunkIndex] = 0;
        }

        chunkCount = 0;
        count = 0;
    }

    private void AddChunk()
    {
        if (chunkCount == chunks.Length)
        {
            Array.Resize(ref chunks, chunks.Length * 2);
        }

        chunks[chunkCount] = (nint)NativeMemory.AllocZeroed((nuint)chunkCapacity, (nuint)sizeof(T));
        chunkCount++;
    }
}
