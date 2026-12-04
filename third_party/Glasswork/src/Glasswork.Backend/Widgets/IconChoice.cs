namespace Glasswork.Backend;

/// <summary>One glyph an <see cref="Gw.IconPicker"/> offers: the glyph as the icon font draws it, and the name its search matches.</summary>
/// <param name="Glyph">The glyph's text in the icon font, usually one private use code point.</param>
/// <param name="Name">The name the picker's search field matches and its tooltip shows, such as "calendar-days".</param>
public readonly record struct IconChoice(string Glyph, string Name);
