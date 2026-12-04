namespace Glasswork.Backend;

/// <summary>The side of the item it explains a <see cref="Gw.CoachMark"/> callout prefers; it flips to the opposite side when the screen has no room there.</summary>
public enum CoachMarkPlacement
{
    /// <summary>Under the item.</summary>
    Below = 0,

    /// <summary>Over the item.</summary>
    Above,

    /// <summary>On the item's leading side.</summary>
    Leading,

    /// <summary>On the item's trailing side.</summary>
    Trailing,
}
