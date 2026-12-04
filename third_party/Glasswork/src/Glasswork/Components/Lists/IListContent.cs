using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>What a <see cref="VirtualList"/> shows: the plugin's list class implements it, so a frame declares items without a closure.</summary>
public interface IListContent
{
    /// <summary>Declares the item at <paramref name="index"/> into the box the list opened for it, which is the list's width and its fixed item height.</summary>
    void DrawItem(Surface surface, int index);
}
