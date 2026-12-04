using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Glass;

namespace Glasswork.Backend;

public sealed unsafe partial class GlassLayer
{
    private nint windowBackgroundList;
    private int windowBackgroundFrame = -1;
    private int windowBackgroundEnd;

    private static nint RenderCallbackAddress => (nint)(delegate* unmanaged<ImDrawListPtr, ImDrawCmdPtr, void>)&RenderCallback;

    /// <summary>
    /// Glass behind the current window, for windows drawn with <c>ImGuiWindowFlags.NoBackground</c>; the radius is in
    /// pixels. Call it right after <c>ImGui.Begin</c>. The shape covers the whole window, title bar included, and the
    /// glass lands at the front of the window's draw list, so it renders before everything the window drew until now:
    /// the title bar, its title and buttons, the border and the scrollbars <c>ImGui.Begin</c> drew render over it,
    /// crisp, and so does what the window draws afterwards. A second call in the same window and frame lands right after
    /// the first. The fallback fill, where glass cannot run, lands in the same place.
    /// </summary>
    /// <remarks>
    /// The window's glass never shares a capture with glass recorded before it in the same draw list, since it now
    /// renders first. Inside a group with <see cref="AutoRegroup"/> on, the next glass in the window takes a fresh
    /// capture when the window had drawn anything before the call, because that content now renders after the window's
    /// capture. In a draw list split into channels, or one whose commands no longer follow their index order, the glass
    /// stays where it was recorded, after what the window drew before it.
    /// </remarks>
    public void DrawWindowBackground(in GlassMaterial material, float radius)
    {
        if (disposed)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        if (drawList.IsNull || size.X <= 0f || size.Y <= 0f)
        {
            return;
        }

        var reach = new Vector2(ShapeClipping.Reach(in material));
        var shape = GlassShape.FromRect(min, size, radius);
        drawList.PushClipRect(min - reach, min + size + reach, false);
        var first = DrawCommandOrder.OpenBlock(drawList);
        SeparateWindowCapture(drawList, in material);
        Draw(drawList, in shape, in material);
        drawList.PopClipRect();
        DrawCommandOrder.CloseBlock(drawList, first);
        MoveBehindWindow(drawList, first);
    }

    // The window's glass is about to render before the glass recorded earlier in its draw list, so it cannot use the
    // capture that glass takes when its own callback runs later.
    private void SeparateWindowCapture(ImDrawListPtr drawList, in GlassMaterial material)
    {
        sharedRun = null;
        if (currentGroup != null && !material.Layered && !currentGroup->IsEmpty && currentGroup->LastDrawList == (nint)drawList.Handle)
        {
            OpenGroup();
        }
    }

    private void MoveBehindWindow(ImDrawListPtr drawList, int first)
    {
        var frameCount = ImGui.GetFrameCount();
        var list = (nint)drawList.Handle;
        var afterEarlier = list == windowBackgroundList && frameCount == windowBackgroundFrame && windowBackgroundEnd <= first;
        var destination = afterEarlier ? windowBackgroundEnd : 0;
        if (!DrawCommandOrder.TryMoveBefore(drawList, destination, first, out var passedElements))
        {
            return;
        }

        windowBackgroundList = list;
        windowBackgroundFrame = frameCount;
        windowBackgroundEnd = destination + (drawList.CmdBuffer.Size - 1 - first);
        FollowWindowCapture(drawList, destination, passedElements > 0);
    }

    // A shared run reads the commands after its last member's callback and a group with AutoRegroup the vertices
    // recorded after it; both follow the callback to its new place, where what the window drew before it renders after.
    private void FollowWindowCapture(ImDrawListPtr drawList, int command, bool contentAfter)
    {
        var glass = drawList.Handle->CmdBuffer.Data + command;
        if ((nint)glass->UserCallback != RenderCallbackAddress)
        {
            return;
        }

        var request = (GlassRequest*)glass->UserCallbackData;
        var group = request->Group;
        if (group == null || group->LastRequest != request)
        {
            return;
        }

        group->MarkCommand(request, command);
        if (contentAfter)
        {
            group->Mark((nint)drawList.Handle, 0);
        }
    }
}
