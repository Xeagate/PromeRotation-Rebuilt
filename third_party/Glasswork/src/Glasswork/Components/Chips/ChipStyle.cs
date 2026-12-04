namespace Glasswork.Components;

/// <summary>How a <see cref="ChipRail"/> selects. A <c>default</c> style always keeps one chip selected.</summary>
public struct ChipStyle
{
    /// <summary>Clicking the selected chip clears the selection to -1.</summary>
    public bool AllowNone;
}
