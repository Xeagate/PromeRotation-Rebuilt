namespace Glasswork.Layout;

/// <summary>Where an absolute child sits over its parent's padding box: one of nine points, named top to bottom and leading to trailing. The order is a three by three grid, so the column is the value modulo three and the row is the value divided by three.</summary>
public enum Anchor
{
    /// <summary>The top-left corner.</summary>
    TopLeading = 0,

    /// <summary>Centred on the top edge.</summary>
    Top,

    /// <summary>The top-right corner.</summary>
    TopTrailing,

    /// <summary>Centred on the left edge.</summary>
    Leading,

    /// <summary>The middle of the box.</summary>
    Center,

    /// <summary>Centred on the right edge.</summary>
    Trailing,

    /// <summary>The bottom-left corner.</summary>
    BottomLeading,

    /// <summary>Centred on the bottom edge.</summary>
    Bottom,

    /// <summary>The bottom-right corner.</summary>
    BottomTrailing,
}
