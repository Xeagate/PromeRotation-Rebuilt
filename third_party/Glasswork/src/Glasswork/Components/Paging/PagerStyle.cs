namespace Glasswork.Components;

/// <summary>What a <see cref="Pager"/> shows besides its pages. A <c>default</c> style shows the dot indicator.</summary>
public struct PagerStyle
{
    private bool hideIndicator;

    /// <summary>A row of dots under the pages, one per page, the active one stretched into a capsule; true by default. Nothing shows for a single page.</summary>
    public bool Indicator
    {
        readonly get => !hideIndicator;
        set => hideIndicator = !value;
    }
}
