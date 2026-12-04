namespace Glasswork.Components;

/// <summary>How a <see cref="NotificationCenter"/> draws its banners. A <c>default</c> style is a usable one: three banners at a time on the Look's panel material.</summary>
public struct NotificationStyle
{
    /// <summary>How many banners draw at once unless <see cref="MaxVisible"/> says otherwise.</summary>
    public const int DefaultMaxVisible = 3;

    private int maxVisible;
    private bool maxVisibleSet;

    /// <summary>The material behind every banner, or null for the Look's <see cref="Look.PanelMaterial"/>.</summary>
    public MaterialSpec? Material;

    /// <summary>The most banners drawn at once, newest first; older banners stay held and keep counting down until room opens. Reads as <see cref="DefaultMaxVisible"/> until set.</summary>
    public int MaxVisible
    {
        readonly get => maxVisibleSet ? maxVisible : DefaultMaxVisible;
        set
        {
            maxVisible = value;
            maxVisibleSet = true;
        }
    }
}
