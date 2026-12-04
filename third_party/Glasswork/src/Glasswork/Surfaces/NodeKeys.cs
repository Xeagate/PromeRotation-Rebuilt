using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Glasswork.Surfaces;

internal static class NodeKeys
{
    // The fractional bits of the square root of two: a seed with nothing up its sleeve.
    public const ulong Root = 0x6A09E667F3BCC908UL;

    private const ulong Golden = 0x9E3779B97F4A7C15UL;
    // The fractional bits of the square roots of three and five, so key and value scopes never collide with node chains.
    private const ulong ScopeSalt = 0xBB67AE8584CAA73BUL;
    private const ulong ValueSalt = 0x3C6EF372FE94F82BUL;
    // The finalizer constants of splitmix64 (Steele, Lea and Flood, 2014).
    private const ulong MixMultiplier = 0xBF58476D1CE4E5B9UL;
    private const ulong FinalMultiplier = 0x94D049BB133111EBUL;
    private const int WordBytes = 8;
    private const int BitsPerByte = 8;
    private const int LineBits = 32;

    public static ulong Mix(ulong parentKey, ulong callSiteHash, ulong ordinal)
    {
        var hash = Scramble(parentKey + Golden);
        hash = Scramble(hash ^ callSiteHash);
        return Scramble(hash ^ (ordinal * Golden));
    }

    public static ulong CallSite(string file, int line) =>
        Scramble(((ulong)(uint)RuntimeHelpers.GetHashCode(file) << LineBits) | (uint)line);

    public static ulong Site(ulong parentKey, ulong callSiteHash) => Scramble(parentKey ^ (callSiteHash * Golden));

    public static ulong Scoped(ulong parentKey, ulong callSiteHash, ulong key) => Mix(parentKey ^ ScopeSalt, callSiteHash, key);

    public static ulong ValueSite(ulong parentKey, ulong callSiteHash) => Site(parentKey ^ ValueSalt, callSiteHash);

    public static ulong Value(ulong parentKey, ulong callSiteHash, int slot, int ordinal) =>
        Mix(parentKey ^ ValueSalt, callSiteHash, ((ulong)(uint)slot << LineBits) | (uint)ordinal);

    public static ulong Hash(ReadOnlySpan<char> key)
    {
        var bytes = MemoryMarshal.AsBytes(key);
        var hash = Golden ^ Scramble((ulong)bytes.Length);
        while (bytes.Length >= WordBytes)
        {
            hash = Scramble(hash ^ BinaryPrimitives.ReadUInt64LittleEndian(bytes));
            bytes = bytes[WordBytes..];
        }

        if (bytes.Length > 0)
        {
            var tail = 0UL;
            for (var byteIndex = 0; byteIndex < bytes.Length; byteIndex++)
            {
                tail |= (ulong)bytes[byteIndex] << (BitsPerByte * byteIndex);
            }

            hash = Scramble(hash ^ tail);
        }

        return Scramble(hash);
    }

    public static ulong Scramble(ulong value)
    {
        value ^= value >> 30;
        value *= MixMultiplier;
        value ^= value >> 27;
        value *= FinalMultiplier;
        value ^= value >> 31;
        return value;
    }
}
