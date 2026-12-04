namespace Glasswork.Components;

/// <summary>How a <see cref="Popover"/> sizes its card and points at its anchor.</summary>
public struct PopoverStyle
{
    /// <summary>The card's width in logical units; 0 fits the content.</summary>
    public float Width;

    /// <summary>Show a small rounded tab on the card's edge, half under the card, pointing at the anchor.</summary>
    public bool Arrow;

    /// <summary>The card's material, or null for the Look's <see cref="Look.PanelMaterial"/>.</summary>
    public MaterialSpec? Material;
}
