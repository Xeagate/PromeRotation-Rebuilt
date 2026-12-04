using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>Draws the content of a <see cref="Popover"/>; a plugin's classes implement it so a frame allocates nothing.</summary>
public interface IPopoverContent
{
    /// <summary>Declares the card's content; <paramref name="popover"/> is there to close it after a choice.</summary>
    void DrawPopover(Surface surface, Popover popover);
}
