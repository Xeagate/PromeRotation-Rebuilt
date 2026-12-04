using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>Draws the screen behind a route for a <see cref="NavigationStack"/>; a plugin's screen classes implement it so a frame allocates nothing.</summary>
public interface INavigationScreens
{
    /// <summary>Declares the screen for <paramref name="route"/> into the box the stack opened for it, which fills the stack.</summary>
    void DrawScreen(Surface surface, int route);
}
