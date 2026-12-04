using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Surfaces;

public sealed partial class SurfaceHost
{
    private SurfaceInput ReadInput()
    {
        var inputOutput = ImGui.GetIO();
        var inside = ImGui.IsItemHovered() && !coveredByEmbed;
        if (inside && (ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right)))
        {
            keyboardNavigating = false;
        }

        var pressed = AcceptsKeys(inputOutput) ? SurfaceNavigation.PressedKeys(inputOutput) : NavKeys.None;
        if (pressed != NavKeys.None)
        {
            keyboardNavigating = true;
        }

        var input = default(SurfaceInput);
        input.Pointer = ImGui.GetMousePos() - Origin;
        input.PointerInside = inside;
        input.PrimaryDown = ImGui.IsItemActive();
        input.SecondaryReleased = inside && ImGui.IsMouseReleased(ImGuiMouseButton.Right);
        input.Wheel = inside ? new Vector2(inputOutput.MouseWheelH, inputOutput.MouseWheel) : Vector2.Zero;
        input.Pressed = pressed;
        input.NavVisible = inputOutput.NavVisible || keyboardNavigating;
        return input;
    }

    private static bool AcceptsKeys(ImGuiIOPtr inputOutput) =>
        ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !inputOutput.WantTextInput && (ImGui.IsItemFocused() || ImGuiP.GetFocusID() == 0);
}
