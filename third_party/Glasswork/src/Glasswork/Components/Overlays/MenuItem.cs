namespace Glasswork.Components;

/// <summary>One row of a <see cref="Menu"/>.</summary>
/// <param name="Label">The row's text.</param>
/// <param name="Icon">A glyph shown before the label, or empty for none; when any row has one, rows without one keep their labels aligned.</param>
/// <param name="Destructive">Draw the row in the Look's destructive ink.</param>
/// <param name="Disabled">Dim the row and let it take neither clicks nor focus.</param>
/// <param name="Checked">Show a checkmark at the trailing end.</param>
/// <param name="Separator">A hairline between groups instead of a row; the other fields are ignored.</param>
public readonly record struct MenuItem(string Label, string Icon = "", bool Destructive = false, bool Disabled = false, bool Checked = false, bool Separator = false)
{
    /// <summary>A hairline separator between groups.</summary>
    public static readonly MenuItem Divider = new(string.Empty, Separator: true);
}
