namespace Glasswork.Components;

/// <summary>One tab of a <see cref="TabBar"/>.</summary>
/// <param name="Icon">The glyph drawn above the label, from the icon font.</param>
/// <param name="Label">The caption under the icon.</param>
/// <param name="Badge">A count shown in a pill at the icon's top trailing corner; nothing shows at zero or less, and anything past 99 reads as "99+".</param>
public readonly record struct TabItem(string Icon, string Label, int Badge = 0);
