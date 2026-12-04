namespace Glasswork.Backend;

/// <summary>How <see cref="Gw.BeginSplit"/> lays its two panes out.</summary>
public enum SplitAxis
{
    /// <summary>Side by side, the divider standing between them; the fraction is the left pane's share of the width.</summary>
    Horizontal,

    /// <summary>One above the other, the divider lying between them; the fraction is the top pane's share of the height.</summary>
    Vertical,
}
