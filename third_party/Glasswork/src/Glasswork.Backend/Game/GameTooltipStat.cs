namespace Glasswork.Backend;

/// <summary>One row of a game tooltip's stats grid: a label on the leading side and its value on the trailing side.</summary>
/// <param name="Label">What the value is: "Physical Damage", "Cast".</param>
/// <param name="Value">The value as it reads: "60", "2.50s".</param>
/// <param name="Highlight">True to draw the value in the Look's accent, for a value raised by quality or a bonus.</param>
public readonly record struct GameTooltipStat(string Label, string Value, bool Highlight = false);
