using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Glasswork.Layout;

namespace Glasswork.Backend;

/// <summary>
/// What an enabled inspector draws at the end of the frame, on the foreground draw list, and the input it takes. A
/// transparent window over the main viewport, brought to the front every frame, takes the pointer while the inspector
/// is on, so a click pins the element under it instead of pressing it. The element under the pointer is the smallest
/// record of the frontmost window that recorded anything: it gets an outline with a wash (a surface node its padding
/// and the gaps its spacing leaves instead) and a tag with its kind and size. A click pins it and Escape unpins it; the
/// pinned element keeps its outline and gets the <see cref="InspectorCard"/>, and the <see cref="InspectorPanel"/> in
/// the corner lists the frame's windows and surfaces.
/// </summary>
internal sealed class InspectorOverlay
{
    private const ImGuiWindowFlags CaptureFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove |
                                                  ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoFocusOnAppearing |
                                                  ImGuiWindowFlags.NoDocking;
    private const ImGuiWindowFlags NotInspectable = ImGuiWindowFlags.ChildWindow | ImGuiWindowFlags.NoMouseInputs;
    private const float WashAlpha = 0.12f;
    private const float BandAlpha = 0.3f;

    private readonly byte[] captureName;
    private InspectorRecord pinned;
    private bool hasPinned;
    private Rect cardRect;
    private Rect closeRect;

    /// <summary>An overlay whose capture window is named after <paramref name="seed"/>, so two plugins' inspectors never share one.</summary>
    public InspectorOverlay(int seed)
    {
        captureName = Encoding.UTF8.GetBytes("##glasswork.inspector." + seed.ToString("X8", CultureInfo.InvariantCulture));
    }

    /// <summary>True while an element is pinned.</summary>
    public bool HasPinned => hasPinned;

    /// <summary>The pinned element as it was last drawn.</summary>
    public ref readonly InspectorRecord Pinned => ref pinned;

    /// <summary>Where the panel's close button was last drawn.</summary>
    public Rect CloseRect => closeRect;

    /// <summary>Drops the pinned element.</summary>
    public void Unpin()
    {
        hasPinned = false;
        cardRect = Rect.Empty;
    }

    /// <summary>
    /// Takes the frame's input and draws the overlay over <paramref name="buffer"/>'s records, naming
    /// <paramref name="hotkey"/> in the panel; false when the panel's close button was clicked, so the caller turns the
    /// inspector off.
    /// </summary>
    public bool Draw(InspectorBuffer buffer, ImGuiKey hotkey)
    {
        var look = Frame.Look;
        var scale = Frame.Scale;
        var viewport = ImGui.GetMainViewport();
        var screen = Rect.FromSize(viewport.Pos, viewport.Size);
        var pointer = ImGui.GetMousePos();
        var capture = Capture(screen, out var captureHovered);
        var overChrome = cardRect.Contains(pointer) || closeRect.Contains(pointer);
        var hovered = captureHovered && !overChrome ? HoveredRecord(buffer, pointer, capture) : InspectorHitTest.None;
        if (captureHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            if (closeRect.Contains(pointer))
            {
                return false;
            }

            if (!overChrome)
            {
                Pin(buffer, hovered);
            }
        }

        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            Unpin();
        }

        var live = hasPinned ? Refind(buffer) : InspectorHitTest.None;
        var drawList = ImGui.GetForegroundDrawList();
        if (hovered >= 0 && hovered != live)
        {
            Highlight(drawList, buffer, hovered, look, scale, false);
            Tag(drawList, in buffer.Records[hovered], look, scale, screen);
        }

        if (live >= 0)
        {
            Highlight(drawList, buffer, live, look, scale, true);
        }

        cardRect = hasPinned ? InspectorCard.Draw(drawList, buffer, in pinned, live, look, scale, screen) : Rect.Empty;
        InspectorPanel.Draw(drawList, buffer, look, scale, screen, hotkey, out closeRect);
        return true;
    }

    private uint Capture(Rect screen, out bool hovered)
    {
        ImGui.SetNextWindowPos(screen.Min, ImGuiCond.Always);
        ImGui.SetNextWindowSize(screen.Size, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.Begin(captureName, CaptureFlags);
        ImGui.PopStyleVar(2);
        var window = ImGuiP.GetCurrentWindow();
        ImGuiP.BringWindowToDisplayFront(window);
        hovered = ImGui.IsWindowHovered();
        var id = window.ID;
        ImGui.End();
        return id;
    }

    private static int HoveredRecord(InspectorBuffer buffer, Vector2 pointer, uint capture)
    {
        var root = FrontmostRecordedWindow(buffer, pointer, capture);
        return root == 0 ? InspectorHitTest.None : InspectorHitTest.Find(buffer.Records, pointer, root);
    }

    // ImGui keeps its windows back to front. A window nothing recorded into (another plugin's, or a host's invisible
    // overlay) is passed over, so it never hides the elements under it.
    private static uint FrontmostRecordedWindow(InspectorBuffer buffer, Vector2 pointer, uint capture)
    {
        var windows = ImGui.GetCurrentContext().Windows;
        for (var index = windows.Size - 1; index >= 0; index--)
        {
            var window = windows[index];
            if (window.ID == capture || !window.Active || window.Hidden || (window.Flags & NotInspectable) != 0)
            {
                continue;
            }

            if (Rect.FromSize(window.Pos, window.Size).Contains(pointer) && Recorded(buffer, window.ID))
            {
                return window.ID;
            }
        }

        return 0;
    }

    private static bool Recorded(InspectorBuffer buffer, uint rootWindow)
    {
        var windows = buffer.Windows;
        for (var index = 0; index < windows.Length; index++)
        {
            if (windows[index].RootWindow == rootWindow)
            {
                return true;
            }
        }

        return false;
    }

    private void Pin(InspectorBuffer buffer, int index)
    {
        if (index < 0)
        {
            Unpin();
            return;
        }

        pinned = buffer.Records[index];
        hasPinned = true;
    }

    private int Refind(InspectorBuffer buffer)
    {
        var records = buffer.Records;
        var found = InspectorHitTest.None;
        var nearest = float.PositiveInfinity;
        for (var index = 0; index < records.Length; index++)
        {
            ref readonly var record = ref records[index];
            if (record.Window != pinned.Window || record.Source != pinned.Source || record.Id != pinned.Id || !string.Equals(record.Kind, pinned.Kind, StringComparison.Ordinal))
            {
                continue;
            }

            var distance = Vector2.DistanceSquared(record.Rect.Center, pinned.Rect.Center);
            if (distance >= nearest)
            {
                continue;
            }

            found = index;
            nearest = distance;
        }

        if (found >= 0)
        {
            pinned = records[found];
        }

        return found;
    }

    private static void Highlight(ImDrawListPtr drawList, InspectorBuffer buffer, int index, Look look, float scale, bool isPinned)
    {
        ref readonly var record = ref buffer.Records[index];
        var rect = record.Rect;
        if (record.Source == InspectorSource.Node)
        {
            ref readonly var layout = ref buffer.Layout(record.Layout);
            var padding = layout.Padding.Scaled(scale);
            var inner = InspectorGeometry.Inner(rect, padding);
            Paint.Fill(drawList, inner, Corners.Zero, CornerStyle.Circular, look.Accent.WithAlpha(WashAlpha));
            Span<Rect> bands = stackalloc Rect[InspectorGeometry.MaxBands];
            var count = InspectorGeometry.PaddingBands(rect, padding, bands);
            var paddingTint = look.Success.WithAlpha(BandAlpha);
            for (var band = 0; band < count; band++)
            {
                Paint.Fill(drawList, bands[band], Corners.Zero, CornerStyle.Circular, paddingTint);
            }

            Spacing(drawList, buffer, index, inner, layout.Axis, look.Warning.WithAlpha(BandAlpha));
        }
        else
        {
            Paint.Fill(drawList, rect, Corners.Zero, CornerStyle.Circular, look.Accent.WithAlpha(WashAlpha));
        }

        var thickness = isPinned ? MathF.Max(InspectorChrome.Hairline, MathF.Round(look.FocusRingThickness * scale)) : InspectorChrome.Hairline;
        Paint.Stroke(drawList, rect, Corners.Zero, CornerStyle.Circular, look.Accent, thickness);
    }

    private static void Spacing(ImDrawListPtr drawList, InspectorBuffer buffer, int index, Rect inner, Axis axis, Color tint)
    {
        var records = buffer.Records;
        ref readonly var surface = ref buffer.Surfaces[records[index].Surface];
        var end = surface.FirstRecord + surface.Records;
        var previous = -1;
        for (var child = index + 1; child < end; child++)
        {
            ref readonly var candidate = ref records[child];
            if (candidate.Parent != index || buffer.Layout(candidate.Layout).Absolute)
            {
                continue;
            }

            if (previous >= 0)
            {
                Paint.Fill(drawList, InspectorGeometry.Gap(records[previous].Rect, candidate.Rect, inner, axis), Corners.Zero, CornerStyle.Circular, tint);
            }

            previous = child;
        }
    }

    private static void Tag(ImDrawListPtr drawList, in InspectorRecord record, Look look, float scale, Rect screen)
    {
        Span<char> chars = stackalloc char[InspectorLine.Capacity];
        var line = new InspectorLine(chars);
        line.Append(record.Kind);
        line.Append("  ");
        line.Size(record.Rect.Width / scale, record.Rect.Height / scale);
        TextStyle style = TextRole.Caption;
        var inset = look.SpaceSmall * scale;
        var height = TextPaint.LineHeight(style, look, scale) + look.SpaceExtraSmall * scale;
        var width = TextPaint.Measure(line.Text, style, look, scale).X + inset * 2f;
        var above = record.Rect.Min.Y - height - InspectorChrome.Hairline;
        var top = above >= screen.Min.Y ? above : record.Rect.Max.Y + InspectorChrome.Hairline;
        var left = Math.Clamp(record.Rect.Min.X, screen.Min.X, MathF.Max(screen.Min.X, screen.Max.X - width));
        var tag = Rect.FromSize(new Vector2(left, top), new Vector2(width, height));
        Paint.Fill(drawList, tag, Corners.All(height * 0.5f), look.CornerStyle, look.Accent);
        TextPaint.DrawInBox(drawList, tag, line.Text, style, Gw.InkOver(look.Accent, look), look, scale, TextAlign.Center, TextTruncation.None);
    }
}
