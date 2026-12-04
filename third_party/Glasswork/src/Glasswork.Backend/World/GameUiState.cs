namespace Glasswork.Backend;

/// <summary>What the game's state says about drawing in its world this frame, read by the host once per frame.</summary>
/// <param name="LoggedIn">A character is logged in, so there is a world and a camera.</param>
/// <param name="UiHidden">The player hid the game's UI.</param>
/// <param name="GroupPose">The game is in group pose.</param>
/// <param name="Cutscene">A cutscene or a cutscene-like event is playing.</param>
/// <param name="BetweenAreas">A loading screen is up between two areas.</param>
internal readonly record struct GameUiState(bool LoggedIn, bool UiHidden, bool GroupPose, bool Cutscene, bool BetweenAreas)
{
    /// <summary>
    /// Whether world overlays draw: never without a world (logged out, between areas), and while the game hides its UI
    /// (the player's toggle, group pose, cutscenes) only when <paramref name="showInHiddenUi"/> asks for it.
    /// </summary>
    public bool Draws(bool showInHiddenUi)
    {
        if (!LoggedIn || BetweenAreas)
        {
            return false;
        }

        return showInHiddenUi || !(UiHidden || GroupPose || Cutscene);
    }
}
