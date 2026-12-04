using System;
using System.Buffers.Binary;

namespace Glasswork.Backend;

/// <summary>
/// Glyph range lists in ImGui's shape, pairs of first and last codepoint ending in a zero, for the faces a host
/// registers: validation and normalisation, set arithmetic, and the coverage of a TrueType or OpenType file read from
/// its cmap table, so a fallback face can be merged for exactly the codepoints a file lacks.
/// </summary>
public static class GlyphRanges
{
    /// <summary>The first codepoint a range may start at: zero terminates a list and the controls below draw nothing.</summary>
    public const ushort MinCodepoint = 0x20;

    /// <summary>The last codepoint a 16-bit atlas addresses; 0xFFFF is ImGui's invalid codepoint.</summary>
    public const ushort MaxCodepoint = 0xFFFE;

    private const int BitmapLength = MaxCodepoint + 1;
    private const int SfntHeaderLength = 12;
    private const int TableRecordLength = 16;
    private const int CollectionHeaderLength = 12;
    private const int CmapRecordLength = 8;
    private const int Format4HeaderLength = 14;
    private const int Format12HeaderLength = 16;
    private const int Format12GroupLength = 12;
    private const int FormatSegmentMapping = 4;
    private const int FormatSegmentedCoverage = 12;
    private const int UnicodePlatform = 0;
    private const int WindowsPlatform = 3;
    private const int WindowsUnicodeBmpEncoding = 1;
    private const int WindowsUnicodeFullEncoding = 10;

    // The big-endian table tags 'ttcf' and 'cmap'.
    private const uint CollectionTag = 0x74746366;
    private const uint CmapTag = 0x636D6170;

    /// <summary>True for a list without a pair: nothing, or the terminator alone.</summary>
    public static bool IsEmpty(ReadOnlySpan<ushort> ranges) => ranges.Length < 2;

    /// <summary>
    /// Pairs of first and last codepoint, with or without the zero terminator, sorted, merged where they touch or
    /// overlap, clamped to <see cref="MaxCodepoint"/> and zero-terminated. Throws when a pair is incomplete, reversed
    /// or includes zero.
    /// </summary>
    public static ushort[] Normalize(ReadOnlySpan<ushort> ranges)
    {
        var pairs = ranges;
        if (pairs.Length % 2 == 1)
        {
            if (pairs[^1] != 0)
            {
                throw new ArgumentException("Glyph ranges are pairs of first and last codepoint, optionally followed by a zero.", nameof(ranges));
            }

            pairs = pairs[..^1];
        }

        var covered = new bool[BitmapLength];
        for (var pair = 0; pair < pairs.Length; pair += 2)
        {
            var first = pairs[pair];
            var last = pairs[pair + 1];
            if (first == 0 || last == 0)
            {
                throw new ArgumentException("A glyph range cannot include codepoint zero, which terminates the list.", nameof(ranges));
            }

            if (first > last)
            {
                throw new ArgumentException("A glyph range's first codepoint is past its last.", nameof(ranges));
            }

            Mark(covered, first, last);
        }

        return FromBitmap(covered);
    }

    /// <summary>The codepoints from <paramref name="min"/> to <paramref name="max"/> that a normalised list leaves out, zero-terminated; the terminator alone when it leaves none out.</summary>
    public static ushort[] Complement(ReadOnlySpan<ushort> normalized, ushort min = MinCodepoint, ushort max = MaxCodepoint)
    {
        var covered = ToBitmap(normalized);
        var missing = new bool[BitmapLength];
        var last = Math.Min((int)max, MaxCodepoint);
        for (var codepoint = min; codepoint <= last; codepoint++)
        {
            missing[codepoint] = !covered[codepoint];
        }

        return FromBitmap(missing);
    }

    /// <summary>The codepoints two normalised lists share, zero-terminated.</summary>
    public static ushort[] Intersect(ReadOnlySpan<ushort> first, ReadOnlySpan<ushort> second)
    {
        var shared = ToBitmap(first);
        var other = ToBitmap(second);
        for (var codepoint = 0; codepoint < BitmapLength; codepoint++)
        {
            shared[codepoint] &= other[codepoint];
        }

        return FromBitmap(shared);
    }

    /// <summary>
    /// The codepoints a TrueType or OpenType file maps, or the font at <paramref name="fontIndex"/> of a collection,
    /// read from its Unicode cmap subtables of format 4 and 12 and returned as a normalised zero-terminated list.
    /// Throws <see cref="FormatException"/> when the file has no such subtable.
    /// </summary>
    public static ushort[] Coverage(ReadOnlySpan<byte> fontFile, int fontIndex = 0)
    {
        var fontOffset = FontOffset(fontFile, fontIndex);
        var cmap = TableSpan(fontFile, fontOffset, CmapTag);
        if (cmap.Length < 4)
        {
            throw new FormatException("The font file has no cmap table.");
        }

        var covered = new bool[BitmapLength];
        var found = false;
        int records = ReadUInt16(cmap, 2);
        for (var record = 0; record < records; record++)
        {
            var at = 4 + record * CmapRecordLength;
            if (at + CmapRecordLength > cmap.Length)
            {
                break;
            }

            int platform = ReadUInt16(cmap, at);
            int encoding = ReadUInt16(cmap, at + 2);
            var offset = ReadUInt32(cmap, at + 4);
            if (!IsUnicode(platform, encoding) || offset + 4 > (uint)cmap.Length)
            {
                continue;
            }

            var subtable = cmap[(int)offset..];
            found |= ReadUInt16(subtable, 0) switch
            {
                FormatSegmentMapping => CoverSegmentMapping(subtable, covered),
                FormatSegmentedCoverage => CoverSegmentedCoverage(subtable, covered),
                _ => false,
            };
        }

        if (!found)
        {
            throw new FormatException("The font file has no Unicode cmap subtable of format 4 or 12.");
        }

        return FromBitmap(covered);
    }

    private static bool IsUnicode(int platform, int encoding) =>
        platform == UnicodePlatform ||
        (platform == WindowsPlatform && (encoding == WindowsUnicodeBmpEncoding || encoding == WindowsUnicodeFullEncoding));

    private static int FontOffset(ReadOnlySpan<byte> file, int fontIndex)
    {
        if (file.Length < SfntHeaderLength)
        {
            throw new FormatException("The font file is shorter than a font header.");
        }

        if (ReadUInt32(file, 0) != CollectionTag)
        {
            if (fontIndex != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fontIndex), "The file is a single font, not a collection.");
            }

            return 0;
        }

        var count = ReadUInt32(file, 8);
        var at = CollectionHeaderLength + fontIndex * 4;
        if (fontIndex < 0 || (uint)fontIndex >= count || at + 4 > file.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(fontIndex), "The collection has no font at that index.");
        }

        var offset = ReadUInt32(file, at);
        if (offset + SfntHeaderLength > (uint)file.Length)
        {
            throw new FormatException("The collection's font lies outside the file.");
        }

        return (int)offset;
    }

    private static ReadOnlySpan<byte> TableSpan(ReadOnlySpan<byte> file, int fontOffset, uint tag)
    {
        int tables = ReadUInt16(file, fontOffset + 4);
        for (var table = 0; table < tables; table++)
        {
            var at = fontOffset + SfntHeaderLength + table * TableRecordLength;
            if (at + TableRecordLength > file.Length)
            {
                break;
            }

            if (ReadUInt32(file, at) != tag)
            {
                continue;
            }

            var offset = ReadUInt32(file, at + 8);
            var length = ReadUInt32(file, at + 12);
            if (offset + length > (ulong)file.Length)
            {
                throw new FormatException("The font's table lies outside the file.");
            }

            return file.Slice((int)offset, (int)length);
        }

        return ReadOnlySpan<byte>.Empty;
    }

    private static bool CoverSegmentMapping(ReadOnlySpan<byte> subtable, bool[] covered)
    {
        if (subtable.Length < Format4HeaderLength)
        {
            return false;
        }

        var segments = ReadUInt16(subtable, 6) / 2;
        var endCodes = Format4HeaderLength;
        var startCodes = endCodes + segments * 2 + 2;
        var rangeOffsets = startCodes + segments * 4;
        if (rangeOffsets + segments * 2 > subtable.Length)
        {
            return false;
        }

        for (var segment = 0; segment < segments; segment++)
        {
            int end = ReadUInt16(subtable, endCodes + segment * 2);
            int start = ReadUInt16(subtable, startCodes + segment * 2);
            int rangeOffset = ReadUInt16(subtable, rangeOffsets + segment * 2);
            var last = Math.Min(end, (int)MaxCodepoint);
            for (var codepoint = start; codepoint <= last; codepoint++)
            {
                if (rangeOffset == 0)
                {
                    covered[codepoint] = true;
                    continue;
                }

                var glyphAt = rangeOffsets + segment * 2 + rangeOffset + (codepoint - start) * 2;
                if (glyphAt + 2 > subtable.Length)
                {
                    break;
                }

                covered[codepoint] |= ReadUInt16(subtable, glyphAt) != 0;
            }
        }

        return true;
    }

    private static bool CoverSegmentedCoverage(ReadOnlySpan<byte> subtable, bool[] covered)
    {
        if (subtable.Length < Format12HeaderLength)
        {
            return false;
        }

        var groups = Math.Min(ReadUInt32(subtable, 12), (uint)((subtable.Length - Format12HeaderLength) / Format12GroupLength));
        for (var group = 0; group < groups; group++)
        {
            var at = Format12HeaderLength + group * Format12GroupLength;
            var start = ReadUInt32(subtable, at);
            var end = ReadUInt32(subtable, at + 4);
            if (start > end || start > MaxCodepoint)
            {
                continue;
            }

            Mark(covered, (ushort)start, (ushort)Math.Min(end, MaxCodepoint));
        }

        return true;
    }

    private static void Mark(bool[] covered, ushort first, ushort last)
    {
        var end = Math.Min((int)last, MaxCodepoint);
        for (var codepoint = (int)first; codepoint <= end; codepoint++)
        {
            covered[codepoint] = true;
        }
    }

    private static bool[] ToBitmap(ReadOnlySpan<ushort> normalized)
    {
        var covered = new bool[BitmapLength];
        for (var pair = 0; pair + 1 < normalized.Length && normalized[pair] != 0; pair += 2)
        {
            Mark(covered, normalized[pair], normalized[pair + 1]);
        }

        return covered;
    }

    private static ushort[] FromBitmap(ReadOnlySpan<bool> covered)
    {
        var pairs = 0;
        for (var codepoint = 1; codepoint < covered.Length; codepoint++)
        {
            if (StartsRun(covered, codepoint))
            {
                pairs++;
            }
        }

        var result = new ushort[pairs * 2 + 1];
        var written = 0;
        for (var codepoint = 1; codepoint < covered.Length; codepoint++)
        {
            if (!covered[codepoint])
            {
                continue;
            }

            if (StartsRun(covered, codepoint))
            {
                result[written++] = (ushort)codepoint;
            }

            if (codepoint + 1 == covered.Length || !covered[codepoint + 1])
            {
                result[written++] = (ushort)codepoint;
            }
        }

        return result;
    }

    // Codepoint zero terminates a list and can never be covered, so a run that includes it starts at one.
    private static bool StartsRun(ReadOnlySpan<bool> covered, int codepoint) => covered[codepoint] && (codepoint == 1 || !covered[codepoint - 1]);

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int at) => BinaryPrimitives.ReadUInt16BigEndian(data.Slice(at, 2));

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int at) => BinaryPrimitives.ReadUInt32BigEndian(data.Slice(at, 4));
}
