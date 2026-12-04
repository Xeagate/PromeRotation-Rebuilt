using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Surfaces;

internal static class SurfaceNavigation
{
    public static NavKeys PressedKeys(ImGuiIOPtr inputOutput)
    {
        var keys = NavKeys.None;
        if (ImGui.IsKeyPressed(ImGuiKey.Tab, true))
        {
            keys |= inputOutput.KeyShift ? NavKeys.Previous : NavKeys.Next;
        }

        if (Repeating(ImGuiKey.UpArrow, ImGuiKey.GamepadDpadUp))
        {
            keys |= Moving(inputOutput) ? NavKeys.MoveUp : NavKeys.Up;
        }

        if (Repeating(ImGuiKey.DownArrow, ImGuiKey.GamepadDpadDown))
        {
            keys |= Moving(inputOutput) ? NavKeys.MoveDown : NavKeys.Down;
        }

        if (Repeating(ImGuiKey.LeftArrow, ImGuiKey.GamepadDpadLeft))
        {
            keys |= NavKeys.Left;
        }

        if (Repeating(ImGuiKey.RightArrow, ImGuiKey.GamepadDpadRight))
        {
            keys |= NavKeys.Right;
        }

        if (Tapped(ImGuiKey.Enter) || Tapped(ImGuiKey.KeypadEnter) || Tapped(ImGuiKey.Space) || Tapped(ImGuiKey.GamepadFaceDown))
        {
            keys |= NavKeys.Activate;
        }

        if (Tapped(ImGuiKey.Escape) || Tapped(ImGuiKey.GamepadFaceRight))
        {
            keys |= NavKeys.Back;
        }

        return keys;
    }

    /// <summary>
    /// Calls off what ImGui makes of Alt and an arrow this frame, for a control that moves the focused item on them:
    /// the arrow's navigation move, which would take the focus to the neighbour, and the switch to the window's menu
    /// layer that Alt's release would make.
    /// </summary>
    public static void CancelNavigationMove()
    {
        ImGuiP.NavMoveRequestCancel();
        ImGui.GetCurrentContext().NavWindowingToggleLayer = false;
    }

    private static bool Moving(ImGuiIOPtr inputOutput)
    {
        if (!inputOutput.KeyAlt)
        {
            return false;
        }

        CancelNavigationMove();
        return true;
    }

    // Moving keys repeat while held, as ImGui's own navigation does; activation and back fire once per press.
    private static bool Repeating(ImGuiKey key, ImGuiKey gamepadKey) => ImGui.IsKeyPressed(key, true) || ImGui.IsKeyPressed(gamepadKey, true);

    private static bool Tapped(ImGuiKey key) => ImGui.IsKeyPressed(key, false);
}
