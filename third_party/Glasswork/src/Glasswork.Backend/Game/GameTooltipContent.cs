using System;

namespace Glasswork.Backend;

/// <summary>
/// What a tooltip laid out like the game's shows, top to bottom: the icon at the leading top, the title in its colour
/// with a badge at the trailing edge, the subtitle under it, a hairline, the stats grid, the description and a dim
/// footer. Every part is optional. Build it once per item or action and keep it: <see cref="Gw.GameTooltip"/> reads it
/// every frame without allocating.
/// </summary>
public struct GameTooltipContent
{
    /// <summary>A texture handle for the icon, as ImGui draw commands carry it; 0 draws no icon.</summary>
    public nint Icon;

    /// <summary>The item or action name, in the Headline role.</summary>
    public string? Title;

    /// <summary>The title's colour, such as a rarity colour; null takes the Look's label.</summary>
    public Color? TitleColor;

    /// <summary>The category line under the title, in the Footnote role and the secondary label: "Arms", "Spell", "Ability".</summary>
    public string? Subtitle;

    /// <summary>A short tag at the trailing edge of the title: "HQ", "Lv. 100", "i710".</summary>
    public string? Badge;

    /// <summary>The two-column grid of labels and values under the hairline.</summary>
    public ReadOnlyMemory<GameTooltipStat> Stats;

    /// <summary>The body text, wrapped at the Look's tooltip width.</summary>
    public string? Description;

    /// <summary>A dim closing line in the Caption role: "Sells for 120 gil".</summary>
    public string? Footer;
}
