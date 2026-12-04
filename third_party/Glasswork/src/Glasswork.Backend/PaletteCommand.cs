namespace Glasswork.Backend;

/// <summary>One command a <see cref="CommandPalette"/> lists.</summary>
/// <param name="Id">What <see cref="CommandPalette.Draw"/> hands back when the command is chosen; also how the palette remembers it among the recent ones.</param>
/// <param name="Title">The text the user searches and reads.</param>
/// <param name="Group">The heading the command is listed under while the search is empty, and the label beside it in the results; null for none.</param>
/// <param name="Shortcut">A key chord drawn as keycaps at the row's end, its keys joined by <c>+</c> ("Ctrl+Shift+I"); null for none.</param>
/// <param name="Icon">A glyph of the Look's icon font drawn before the title; null for none.</param>
public readonly record struct PaletteCommand(string Id, string Title, string? Group = null, string? Shortcut = null, string? Icon = null);
