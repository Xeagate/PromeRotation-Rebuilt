using System;

namespace Glasswork.Forms;

/// <summary>
/// The search behind an icon picker's grid, pure so it is tested without ImGui and allocation free: a name matches when
/// it holds every word of the query, in any order, ignoring case, with a hyphen, an underscore and a space read alike,
/// so "arrow up" finds "circle-arrow-up" and "up arrow" finds it too.
/// </summary>
public static class IconFilter
{
    /// <summary>True when <paramref name="name"/> holds every word of <paramref name="query"/>; an empty or blank query matches every name.</summary>
    public static bool Matches(ReadOnlySpan<char> name, ReadOnlySpan<char> query)
    {
        var rest = query;
        while (true)
        {
            rest = rest.TrimStart();
            if (rest.IsEmpty)
            {
                return true;
            }

            var end = rest.IndexOfAny(' ', '\t');
            var word = end < 0 ? rest : rest[..end];
            if (!Contains(name, word))
            {
                return false;
            }

            rest = end < 0 ? ReadOnlySpan<char>.Empty : rest[end..];
        }
    }

    private static bool Contains(ReadOnlySpan<char> name, ReadOnlySpan<char> word)
    {
        for (var start = 0; start + word.Length <= name.Length; start++)
        {
            if (MatchesAt(name, start, word))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesAt(ReadOnlySpan<char> name, int start, ReadOnlySpan<char> word)
    {
        for (var offset = 0; offset < word.Length; offset++)
        {
            if (Fold(name[start + offset]) != Fold(word[offset]))
            {
                return false;
            }
        }

        return true;
    }

    private static char Fold(char character) => character is '-' or '_' ? ' ' : char.ToLowerInvariant(character);
}
