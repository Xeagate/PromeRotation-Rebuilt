namespace Glasswork.Components;

/// <summary>How a <see cref="NavigationBar"/> presents its title and what it is made of.</summary>
public struct NavigationBarStyle
{
    /// <summary>Show the title large and leading under the bar, collapsing into the bar's centre as <see cref="ScrollOffset"/> grows to the large title's height.</summary>
    public bool LargeTitle;

    /// <summary>The content's scroll offset in pixels, which drives the collapse of a large title.</summary>
    public float ScrollOffset;

    /// <summary>The bar's material, or null for the Look's <see cref="Look.BarMaterial"/>.</summary>
    public MaterialSpec? Material;
}
