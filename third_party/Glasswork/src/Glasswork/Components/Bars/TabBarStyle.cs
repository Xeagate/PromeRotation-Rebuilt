namespace Glasswork.Components;

/// <summary>How a <see cref="TabBar"/> sits and what it shows. A <c>default</c> style is a full-width bar with labels.</summary>
public struct TabBarStyle
{
    private bool hideLabels;

    /// <summary>A capsule inset from the edges by the Look's large spacing, with a shadow, instead of a bar flush with them.</summary>
    public bool Floating;

    /// <summary>Draw each item's label under its icon; true by default.</summary>
    public bool ShowLabels
    {
        readonly get => !hideLabels;
        set => hideLabels = !value;
    }
}
