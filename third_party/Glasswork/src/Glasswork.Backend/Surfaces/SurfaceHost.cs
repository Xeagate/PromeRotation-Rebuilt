using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;

namespace Glasswork.Backend.Surfaces;

/// <summary>
/// The bridge between one <see cref="Glasswork.Surfaces.Surface"/> and the ImGui window it lives in. <see cref="Begin"/> reserves
/// one invisible button of the surface's size at the cursor, with overlap allowed so the widgets a caller embeds through
/// <see cref="Embed"/> can still be hovered, reads the frame's pointer, buttons, wheel and navigation keys into a
/// <see cref="SurfaceInput"/> and opens the surface with the frame's Look, scale and timing; <see cref="End"/> resolves
/// the surface and paints its display list into the window's draw list at the item's origin.
/// <para>
/// Pointer. The surface sees the pointer when ImGui reports the item hovered and no embedded item took the hover the
/// frame before; the primary button is the item's own active state, so a press another item owns never reaches the
/// surface, and while the surface captures a press or a drag the item is kept active, so no other item takes the drag
/// over and the window does not move. An embedded widget gets the pointer only where it is the surface's top node:
/// where a node declared after it (a sheet's scrim, a popover's card, the next screen sliding in) covered the pointer
/// last frame (<see cref="Glasswork.Surfaces.Surface.LastEmbedCovered"/>), the widget is drawn with ImGui's hovered
/// window withheld, so it neither shows a hover nor takes the click, and the node above it does. A widget already
/// active, a slider being dragged or a field being typed in, keeps working under the cover.
/// </para>
/// <para>
/// Keys. Tab and Shift+Tab, the arrows, Enter, Space and Escape, and their gamepad counterparts, are read while the
/// window is focused, no text field is being edited, and the item holds ImGui's keyboard focus or nothing does. Focus
/// rings show while ImGui's own navigation is visible or a key has moved the surface's focus since the last click.
/// </para>
/// <para>
/// Wheel. An ImGui window scrolls itself on the wheel during <c>NewFrame</c>, before any surface runs. Dalamud's
/// bindings carry no key owners, so the host uses the one claim they expose, <c>SetItemUsingMouseWheel</c>, on every
/// frame after one where the surface wanted the wheel (<see cref="Surface.WantsWheel"/>: a scroll container with room
/// to move, or a node taking <see cref="NodeState.Wheel"/>, under the pointer): ImGui then leaves the wheel to the
/// hovered item, one frame late like its own hover test, and the surface scrolls instead of the window. Over anything
/// else, a plain button included, the window keeps its wheel. A window whose whole body is a surface should pass
/// <c>ImGuiWindowFlags.NoScrollWithMouse</c> as well.
/// </para>
/// <para>
/// Embedded widgets paint in their place in the surface's order. The draw list is split into one channel per embed
/// and one between each pair of them, sized from last frame's embed count with some headroom: each embed draws into
/// its own channel, and <see cref="End"/> paints the display list up to each embed's marker into the channel before
/// it, so an op declared after an embed (a sheet, a popover, the next screen of a navigation stack) covers it. Each
/// embed is clipped to the clip its leaf sat under last frame, so a scroll or a clipped container cuts it like any
/// other node. An embed past the channels this frame has draws into the last one, under the ops after the final
/// marker, until the next frame splits for it. The split is the host's own splitter, so a window or a container that
/// split the draw list already is left alone. Dispose the host with the plugin to free that splitter.
/// </para>
/// </summary>
public sealed partial class SurfaceHost : IDisposable
{
    private readonly SurfaceTextMeasurer measurer;
    private ImDrawListSplitterPtr splitter;
    private ImDrawListPtr splitDrawList;
    private ImGuiWindowPtr withheldHover;
    private int splitFrame;
    private EmbedChannels channels;
    private int lastEmbedCount;
    private SurfaceCursor cursor;
    private Vector2 size;
    private uint itemId;
    private bool open;
    private bool embedded;
    private bool embedding;
    private bool wantsWheel;
    private bool coveredByEmbed;
    private bool keyboardNavigating;
    private bool disposed;

    /// <summary>Hosts <paramref name="surface"/>, or a new surface when none is given.</summary>
    public SurfaceHost(Surface? surface = null)
    {
        Surface = surface ?? new Surface();
        measurer = new SurfaceTextMeasurer(Surface);
    }

    /// <summary>The surface the host declares into between <see cref="Begin"/> and <see cref="End"/>.</summary>
    public Surface Surface { get; }

    /// <summary>The screen position of the surface's top-left corner this frame.</summary>
    public Vector2 Origin { get; private set; }

    /// <summary>The surface's size in pixels this frame: what <see cref="Begin"/> was given, at least one pixel each way.</summary>
    public Vector2 Size => size;

    /// <summary>
    /// Between <c>ImGui.Begin</c> and <c>ImGui.End</c>, once the host's <see cref="Frame"/> is open: reserves the item,
    /// reads the input and opens the surface. Declare the tree afterwards and close the frame with <see cref="End"/>.
    /// A frame that never reached <see cref="End"/>, because its declaration threw, is abandoned first and the window's
    /// draw list gets its channels back, so one failing frame never wedges the host.
    /// </summary>
    public void Begin(ImU8String id, Vector2 sizePixels)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (open)
        {
            AbandonFrame();
        }

        size = Clamp(sizePixels);
        Origin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        itemId = ImGuiP.GetItemID();
        ImGui.SetItemAllowOverlap();
        if (wantsWheel)
        {
            ImGuiP.SetItemUsingMouseWheel();
        }

        cursor = SurfaceCursor.Take(ImGuiP.GetCurrentWindow());
        var input = ReadInput();
        Surface.Begin(size, Frame.Scale, in input, Frame.Look, measurer, ImGui.GetIO().DeltaTime, Frame.FrameIndex);
        open = true;
        embedded = false;
        var drawList = ImGui.GetWindowDrawList();
        if (splitter.IsNull)
        {
            splitter = ImGui.ImDrawListSplitter();
        }

        channels = new EmbedChannels(lastEmbedCount);
        splitter.Split(drawList, channels.Count);
        splitter.SetCurrentChannel(drawList, channels.Top);
        splitDrawList = drawList;
        splitFrame = ImGui.GetFrameCount();
    }

    /// <summary>
    /// Declares a fixed-size leaf for one widget the caller draws right after this call at the ImGui cursor. Returns
    /// the leaf's rect of the previous frame in screen pixels, where the cursor now sits and the available width ends,
    /// or an empty rect when nothing should be drawn: on the leaf's first frame, and while the clip it sat under last
    /// frame leaves nothing of it visible. The widget draws in the leaf's place in the paint order, clipped to that
    /// clip, and the next embed or <see cref="End"/> puts the window's content extent back and <see cref="End"/> the
    /// cursor and the available width, so the layout after the surface, and the window's content size and scrollbars,
    /// are what they would be without the widget, even when it reaches past the surface's edge.
    /// </summary>
    public Rect Embed(Vector2 logicalSize, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        EnsureOpen();
        var rect = Surface.Embed(logicalSize, line, file);
        var window = ImGuiP.GetCurrentWindow();
        EndEmbedding(window);
        var clip = Surface.LastEmbedClip.Intersect(Rect.FromSize(Vector2.Zero, size));
        if (rect.IsEmpty || clip.Intersect(rect).IsEmpty)
        {
            return Rect.Empty;
        }

        splitter.SetCurrentChannel(ImGui.GetWindowDrawList(), channels.ForEmbed(Surface.EmbedCount - 1));
        var screen = rect.Translate(Origin);
        var screenClip = clip.Translate(Origin);
        ImGui.SetCursorScreenPos(screen.Min);
        SurfaceCursor.Confine(window, screen.Max.X);
        ImGui.PushClipRect(screenClip.Min, screenClip.Max, true);
        if (Surface.LastEmbedCovered)
        {
            WithholdHover();
        }

        embedded = true;
        embedding = true;
        return screen;
    }

    /// <summary>Resolves the surface, paints it under the embedded widgets, restores the cursor they moved and settles the item's state.</summary>
    public void End()
    {
        if (!open)
        {
            throw new InvalidOperationException("End was called without a matching Begin.");
        }

        open = false;
        var window = ImGuiP.GetCurrentWindow();
        var drawList = ImGui.GetWindowDrawList();
        EndEmbedding(window);
        try
        {
            Surface.End();
            lastEmbedCount = Surface.EmbedCount;
            splitter.SetCurrentChannel(drawList, channels.AfterMarkers(0));
            var recording = Inspector.PauseRecording();
            PaintDisplayList(drawList);
            Inspector.ResumeRecording(recording);
            if (recording)
            {
                InspectorRecorder.Nodes(Surface, Origin);
            }
        }
        finally
        {
            splitter.Merge(drawList);
            if (embedded)
            {
                cursor.Restore(window);
            }
        }

        KeepActiveWhileCapturing(window);
        ShowResizeCursor();
        wantsWheel = Surface.WantsWheel;
        coveredByEmbed = EmbeddedItemHovered();
    }

    /// <summary>Frees the draw list splitter; call it outside a frame, when the plugin disposes.</summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (splitter.IsNull)
        {
            return;
        }

        splitter.Destroy();
        splitter = default;
    }

    private void PaintDisplayList(ImDrawListPtr drawList)
    {
        var glass = Frame.Glass;
        if (glass is null)
        {
            PaintAroundEmbeds(drawList, null);
            return;
        }

        using (glass.Group())
        {
            PaintAroundEmbeds(drawList, glass);
        }
    }

    private void PaintAroundEmbeds(ImDrawListPtr drawList, GlassLayer? glass)
    {
        var ops = Surface.DisplayList;
        var start = 0;
        var markers = 0;
        for (var index = 0; index < ops.Length; index++)
        {
            if (ops[index].Kind != DrawOpKind.EmbedSlot)
            {
                continue;
            }

            SurfacePainter.Paint(drawList, Origin, ops[start..index], Surface.Chars, Frame.Look, glass, Frame.Scale);
            markers++;
            splitter.SetCurrentChannel(drawList, channels.AfterMarkers(markers));
            start = index + 1;
        }

        SurfacePainter.Paint(drawList, Origin, ops[start..], Surface.Chars, Frame.Look, glass, Frame.Scale);
    }

    // Within the ImGui frame and window that split it, the draw list is live: it takes its channels back and the
    // embed's clip and cursor are undone, as End would. Once ImGui has begun another frame it has rebuilt every draw
    // list, clip stacks included, so the stale channels are freed instead of being merged into a list they no longer
    // belong to.
    private void AbandonFrame()
    {
        open = false;
        var window = ImGuiP.GetCurrentWindow();
        if (splitFrame == ImGui.GetFrameCount() && splitDrawList == ImGui.GetWindowDrawList())
        {
            EndEmbedding(window);
            splitter.Merge(splitDrawList);
            if (embedded)
            {
                cursor.Restore(window);
            }
        }
        else
        {
            splitter.ClearFreeMemory();
        }

        embedding = false;
        embedded = false;
        withheldHover = default;
    }

    private void EndEmbedding(ImGuiWindowPtr window)
    {
        if (!embedding)
        {
            return;
        }

        ImGui.PopClipRect();
        cursor.RestoreRegion(window);
        ReturnHover();
        embedding = false;
    }

    // ImGui 1.88 hovers an item only while its window is the hovered window, in ItemHoverable (clicks and ImGui's own
    // hover colours) and in IsItemHovered (the hover the Gw widgets draw) alike, while the keyboard and an active item
    // need no hovered window; so a covered embed is drawn with none and gets it back after.
    private void WithholdHover()
    {
        var context = ImGui.GetCurrentContext();
        withheldHover = context.HoveredWindow;
        context.HoveredWindow = default;
    }

    private void ReturnHover()
    {
        if (withheldHover.IsNull)
        {
            return;
        }

        ImGui.GetCurrentContext().HoveredWindow = withheldHover;
        withheldHover = default;
    }

    private void KeepActiveWhileCapturing(ImGuiWindowPtr window)
    {
        if (!Surface.IsCapturing)
        {
            return;
        }

        var context = ImGui.GetCurrentContext();
        if (context.ActiveId != 0)
        {
            return;
        }

        ImGuiP.SetActiveID(itemId, window);
        context.ActiveIdSource = ImGuiInputSource.Mouse;
        context.ActiveIdMouseButton = (int)ImGuiMouseButton.Left;
    }

    private void ShowResizeCursor()
    {
        if (Surface.ResizeCursor is not { } axis)
        {
            return;
        }

        ImGui.SetMouseCursor(axis == Glasswork.Layout.Axis.Horizontal ? ImGuiMouseCursor.ResizeEw : ImGuiMouseCursor.ResizeNs);
    }

    private bool EmbeddedItemHovered()
    {
        var hovered = ImGuiP.GetHoveredID();
        return hovered != 0 && hovered != itemId && Rect.FromSize(Origin, size).Contains(ImGui.GetMousePos());
    }

    private void EnsureOpen()
    {
        if (open)
        {
            return;
        }

        throw new InvalidOperationException("Embed must be called between Begin and End.");
    }

    private static Vector2 Clamp(Vector2 sizePixels) => new(Finite(sizePixels.X), Finite(sizePixels.Y));

    private static float Finite(float length) => float.IsFinite(length) ? MathF.Max(1f, length) : 1f;
}
