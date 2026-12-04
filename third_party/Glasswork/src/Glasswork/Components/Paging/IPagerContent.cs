using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>What a <see cref="Pager"/> shows: the plugin's screen class implements it, so a frame declares pages without a closure.</summary>
public interface IPagerContent
{
    /// <summary>Declares the content of <paramref name="page"/> into the box the pager opened for it, which is the pager's width and the height of the page area.</summary>
    void DrawPage(Surface surface, int page);
}
