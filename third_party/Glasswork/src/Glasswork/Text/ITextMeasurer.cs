using System;

namespace Glasswork;

/// <summary>
/// Measures text in one font at one size, so <see cref="TextLayout"/> can fit, truncate and break text without knowing
/// where glyphs come from. Widths need only grow with the text: a longer prefix is never narrower than a shorter one.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>The height of one line of this text, in the same units as <see cref="Width"/>.</summary>
    float Height { get; }

    /// <summary>The width the text takes on one line.</summary>
    float Width(ReadOnlySpan<char> text);
}
