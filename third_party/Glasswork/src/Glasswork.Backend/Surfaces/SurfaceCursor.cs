using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Surfaces;

internal readonly struct SurfaceCursor
{
    private readonly Vector2 cursorPosition;
    private readonly Vector2 previousLinePosition;
    private readonly Vector2 currentLineSize;
    private readonly Vector2 previousLineSize;
    private readonly float currentLineTextBaseOffset;
    private readonly float previousLineTextBaseOffset;
    private readonly byte isSameLine;
    private readonly Vector2 cursorMaximum;
    private readonly Vector2 idealMaximum;
    private readonly float workRight;
    private readonly float contentRight;

    private SurfaceCursor(in ImGuiWindowTempData data, float workRight, float contentRight)
    {
        cursorPosition = data.CursorPos;
        previousLinePosition = data.CursorPosPrevLine;
        currentLineSize = data.CurrLineSize;
        previousLineSize = data.PrevLineSize;
        currentLineTextBaseOffset = data.CurrLineTextBaseOffset;
        previousLineTextBaseOffset = data.PrevLineTextBaseOffset;
        isSameLine = data.IsSameLine;
        cursorMaximum = data.CursorMaxPos;
        idealMaximum = data.IdealMaxPos;
        this.workRight = workRight;
        this.contentRight = contentRight;
    }

    public static SurfaceCursor Take(ImGuiWindowPtr window) => new(in window.DC, window.WorkRect.Max.X, window.ContentRegionRect.Max.X);

    public static void Confine(ImGuiWindowPtr window, float right)
    {
        window.WorkRect.Max.X = right;
        window.ContentRegionRect.Max.X = right;
    }

    public void RestoreRegion(ImGuiWindowPtr window)
    {
        window.WorkRect.Max.X = workRight;
        window.ContentRegionRect.Max.X = contentRight;
        ref var data = ref window.DC;
        data.CursorMaxPos = cursorMaximum;
        data.IdealMaxPos = idealMaximum;
    }

    public void Restore(ImGuiWindowPtr window)
    {
        ref var data = ref window.DC;
        data.CursorPos = cursorPosition;
        data.CursorPosPrevLine = previousLinePosition;
        data.CurrLineSize = currentLineSize;
        data.PrevLineSize = previousLineSize;
        data.CurrLineTextBaseOffset = currentLineTextBaseOffset;
        data.PrevLineTextBaseOffset = previousLineTextBaseOffset;
        data.IsSameLine = isSameLine;
        RestoreRegion(window);
    }
}
