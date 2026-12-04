using System;

namespace Glasswork.Text;

/// <summary>
/// Scores how well a typed query matches a candidate the way a command palette ranks its commands: the query's
/// characters must appear in the candidate in order, not necessarily together, compared without regard to case.
/// Among the ways they can line up, the best one wins: each character scores, a character right after the previous
/// match scores more (a consecutive run), so does one that starts a word (the candidate's first character, one after
/// white space or punctuation, or an upper case letter after a lower case one), the first query character on the
/// candidate's first character scores a prefix bonus, a character in the same case as typed scores a little more, and
/// every candidate character skipped between two matches costs a little. White space in the query is ignored, so
/// "open set" matches "Open Settings". Pure and allocation free: the alignment runs on stack buffers, which caps the
/// work at the first <see cref="MaxQueryLength"/> query characters other than white space and the first
/// <see cref="MaxCandidateLength"/> candidate characters.
/// </summary>
public static class FuzzyMatch
{
    /// <summary>The most query characters, white space aside, that take part in a match; any after them are ignored.</summary>
    public const int MaxQueryLength = 32;

    /// <summary>The most candidate characters a query is matched against; a match past them is not found.</summary>
    public const int MaxCandidateLength = 255;

    /// <summary>What every matched character scores.</summary>
    public const int MatchScore = 16;

    /// <summary>What a matched character scores on top when it follows the previous match directly.</summary>
    public const int ConsecutiveBonus = 8;

    /// <summary>What a matched character scores on top when it starts a word: after white space or punctuation, or at the candidate's start.</summary>
    public const int WordStartBonus = 10;

    /// <summary>What a matched character scores on top when it is an upper case letter right after a lower case one.</summary>
    public const int CamelBonus = 8;

    /// <summary>What the first query character scores on top when it matches the candidate's first character.</summary>
    public const int PrefixBonus = 6;

    /// <summary>What a matched character scores on top when its case is the one typed.</summary>
    public const int CaseBonus = 2;

    /// <summary>What a gap between two matched characters costs, however long.</summary>
    public const int GapStartPenalty = 3;

    /// <summary>What each candidate character skipped in a gap costs after the first.</summary>
    public const int GapExtensionPenalty = 1;

    private const int Unreachable = int.MinValue / 2;
    private const byte NoPrevious = byte.MaxValue;

    /// <summary>
    /// Scores <paramref name="candidate"/> against <paramref name="query"/>: 0 when the query's characters do not all
    /// appear in it in order, otherwise at least 1, higher for a better match. An empty query, or one of white space
    /// only, matches everything with a score of 1. <paramref name="matchedIndices"/> receives the candidate index of
    /// each matched query character in order (white space in the query has none), as many as it has room for, and
    /// <paramref name="matchedCount"/> says how many were written; both are left empty when nothing matches.
    /// </summary>
    public static int Score(ReadOnlySpan<char> query, ReadOnlySpan<char> candidate, Span<int> matchedIndices, out int matchedCount)
    {
        matchedCount = 0;
        Span<char> pattern = stackalloc char[MaxQueryLength];
        var patternLength = Compact(query, pattern);
        if (patternLength == 0)
        {
            return 1;
        }

        var length = Math.Min(candidate.Length, MaxCandidateLength);
        if (length < patternLength)
        {
            return 0;
        }

        var text = candidate[..length];
        Span<int> previousRow = stackalloc int[length];
        Span<int> currentRow = stackalloc int[length];
        Span<byte> back = stackalloc byte[patternLength * length];
        FillFirstRow(pattern[0], text, previousRow, back);
        for (var patternIndex = 1; patternIndex < patternLength; patternIndex++)
        {
            FillRow(pattern[patternIndex], patternIndex, text, previousRow, currentRow, back.Slice(patternIndex * length, length));
            var swap = previousRow;
            previousRow = currentRow;
            currentRow = swap;
        }

        var end = BestEnd(previousRow, patternLength - 1);
        if (end < 0)
        {
            return 0;
        }

        matchedCount = Trace(back, length, patternLength, end, matchedIndices);
        return Math.Max(1, previousRow[end]);
    }

    private static int Compact(ReadOnlySpan<char> query, Span<char> pattern)
    {
        var count = 0;
        for (var index = 0; index < query.Length && count < pattern.Length; index++)
        {
            if (!char.IsWhiteSpace(query[index]))
            {
                pattern[count++] = query[index];
            }
        }

        return count;
    }

    private static void FillFirstRow(char typed, ReadOnlySpan<char> text, Span<int> row, Span<byte> back)
    {
        for (var index = 0; index < text.Length; index++)
        {
            back[index] = NoPrevious;
            if (!Same(typed, text[index]))
            {
                row[index] = Unreachable;
                continue;
            }

            row[index] = CharacterScore(typed, text, index) + (index == 0 ? PrefixBonus : 0);
        }
    }

    // The best score with this query character on each candidate index: the character's own score plus the better of
    // following the previous match directly or after a gap, where the gap's best start is carried along the row so the
    // whole row costs one pass.
    private static void FillRow(char typed, int patternIndex, ReadOnlySpan<char> text, ReadOnlySpan<int> previousRow, Span<int> row, Span<byte> back)
    {
        var gapBest = Unreachable;
        var gapFrom = -1;
        for (var index = 0; index < text.Length; index++)
        {
            if (gapBest > Unreachable)
            {
                gapBest -= GapExtensionPenalty;
            }

            if (index >= 2 && previousRow[index - 2] > Unreachable && previousRow[index - 2] - GapStartPenalty > gapBest)
            {
                gapBest = previousRow[index - 2] - GapStartPenalty;
                gapFrom = index - 2;
            }

            row[index] = Unreachable;
            back[index] = NoPrevious;
            if (index < patternIndex || !Same(typed, text[index]))
            {
                continue;
            }

            var consecutive = index >= 1 && previousRow[index - 1] > Unreachable ? previousRow[index - 1] + ConsecutiveBonus : Unreachable;
            if (consecutive == Unreachable && gapBest == Unreachable)
            {
                continue;
            }

            var own = CharacterScore(typed, text, index);
            if (consecutive >= gapBest)
            {
                row[index] = consecutive + own;
                back[index] = (byte)(index - 1);
                continue;
            }

            row[index] = gapBest + own;
            back[index] = (byte)gapFrom;
        }
    }

    private static int BestEnd(ReadOnlySpan<int> row, int patternIndex)
    {
        var best = -1;
        for (var index = patternIndex; index < row.Length; index++)
        {
            if (row[index] > Unreachable && (best < 0 || row[index] > row[best]))
            {
                best = index;
            }
        }

        return best;
    }

    private static int Trace(ReadOnlySpan<byte> back, int length, int patternLength, int end, Span<int> matchedIndices)
    {
        var written = Math.Min(patternLength, matchedIndices.Length);
        var index = end;
        for (var patternIndex = patternLength - 1; patternIndex >= 0; patternIndex--)
        {
            if (patternIndex < written)
            {
                matchedIndices[patternIndex] = index;
            }

            index = back[patternIndex * length + index];
        }

        return written;
    }

    private static int CharacterScore(char typed, ReadOnlySpan<char> text, int index)
    {
        var score = MatchScore + (typed == text[index] ? CaseBonus : 0);
        if (index == 0 || IsSeparator(text[index - 1]))
        {
            return score + WordStartBonus;
        }

        return char.IsLower(text[index - 1]) && char.IsUpper(text[index]) ? score + CamelBonus : score;
    }

    private static bool IsSeparator(char character) => char.IsWhiteSpace(character) || char.IsPunctuation(character) || char.IsSymbol(character);

    private static bool Same(char typed, char candidate) => typed == candidate || char.ToLowerInvariant(typed) == char.ToLowerInvariant(candidate);
}
