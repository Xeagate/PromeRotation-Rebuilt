using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Surfaces;

namespace Glasswork.Backend;

/// <summary>
/// The hooks the widgets, the paint helpers and the surface host call while <see cref="Inspector.Recording"/> is on:
/// they read the ImGui state a record needs (the current window, its clip, the last item's rect) and write into the
/// recording inspector's buffer. Callers check <see cref="Inspector.Recording"/> first, so an inspector that is off
/// costs one flag read per call site.
/// </summary>
internal static class InspectorRecorder
{
    private const string EmbedKind = "Embed";

    private static int[] nodeRecords = [];

    /// <summary>Records the last ImGui item as a <paramref name="kind"/> with <paramref name="id"/>, claiming the colours its widget painted inside it.</summary>
    public static void Item(string kind, uint id)
    {
        if (Inspector.Target is null || !Frame.IsOpen)
        {
            return;
        }

        Item(kind, id, new Rect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
    }

    /// <summary>Records an element at <paramref name="rect"/> in the current window as a <paramref name="kind"/> with <paramref name="id"/>.</summary>
    public static void Item(string kind, uint id, Rect rect)
    {
        var buffer = Inspector.Target;
        if (buffer is null || !Frame.IsOpen || rect.IsEmpty)
        {
            return;
        }

        var window = NoteCurrentWindow(buffer);
        buffer.AddItem(kind, id, rect, CurrentClip(), window, Frame.Look.SpaceSmall * Frame.Scale);
    }

    /// <summary>Records a colour painted in the current window over <paramref name="rect"/>.</summary>
    public static void Paint(InspectorRole role, Color color, Rect rect)
    {
        var buffer = Inspector.Target;
        if (buffer is null || !color.IsVisible)
        {
            return;
        }

        buffer.AddPaint(role, color.ToAbgr(), rect, ImGuiP.GetCurrentWindowRead().ID);
    }

    /// <summary>Records a line from <paramref name="from"/> to <paramref name="to"/> by its extent.</summary>
    public static void Line(Color color, Vector2 from, Vector2 to) => Paint(InspectorRole.Line, color, new Rect(Vector2.Min(from, to), Vector2.Max(from, to)));

    /// <summary>Records a disc or a ring by its bounds.</summary>
    public static void Circle(InspectorRole role, Color color, Vector2 center, float radius) =>
        Paint(role, color, Rect.FromCenter(center, new Vector2(radius * 2f, radius * 2f)));

    /// <summary>Records a glass material drawn through the layer, as the solid colour that stands in for it without one.</summary>
    public static void Glass(Rect rect, in MaterialSpec material, Look look, float opacity) =>
        Paint(InspectorRole.Glass, MaterialMapping.Solid(in material, look, opacity), rect);

    /// <summary>
    /// Records every node <paramref name="surface"/> resolved, placed at <paramref name="origin"/> in the current
    /// window and clipped by its clip, each with the colours it declared: its fill, its background's solid stand-in,
    /// its border and its leaf's ink, at the opacity it was painted with. A node without area is left out, and so is an
    /// embed leaf, whose widget records itself; their children hang off their nearest recorded ancestor.
    /// </summary>
    public static void Nodes(Surface surface, Vector2 origin)
    {
        var buffer = Inspector.Target;
        if (buffer is null || !Frame.IsOpen)
        {
            return;
        }

        var look = Frame.Look;
        var window = NoteCurrentWindow(buffer);
        var windowClip = CurrentClip();
        var surfaceIndex = buffer.BeginSurface(window, Rect.FromSize(origin, surface.Size));
        var count = surface.DebugNodeCount;
        InspectorBuffer.Grow(ref nodeRecords, count);
        for (var index = 0; index < count; index++)
        {
            var node = surface.DebugNode(index);
            var parent = node.Parent >= 0 ? nodeRecords[node.Parent] : -1;
            var rect = node.Rect.Translate(origin);
            if (rect.IsEmpty || string.Equals(node.Kind, EmbedKind, StringComparison.Ordinal))
            {
                nodeRecords[index] = parent;
                continue;
            }

            var clip = node.Clip.Translate(origin).Intersect(windowClip);
            var record = buffer.AddNode(surfaceIndex, node.Kind, node.Key, rect, clip, window, node.Layout, parent);
            nodeRecords[index] = record;
            NodePaints(buffer, record, in node, rect, look);
        }

        buffer.EndSurface();
    }

    private static void NodePaints(InspectorBuffer buffer, int record, in SurfaceDebugNode node, Rect rect, Look look)
    {
        var opacity = node.Opacity;
        OwnedPaint(buffer, record, InspectorRole.Fill, node.Fill.MultiplyAlpha(opacity), rect);
        if (node.Background.Kind != MaterialKind.None)
        {
            var background = node.Background;
            var role = MaterialMapping.UsesGlass(in background, look) ? InspectorRole.Glass : InspectorRole.Fill;
            OwnedPaint(buffer, record, role, MaterialMapping.Solid(in background, look, opacity), rect);
        }

        OwnedPaint(buffer, record, InspectorRole.Border, node.Border.MultiplyAlpha(opacity), rect);
        OwnedPaint(buffer, record, InspectorRole.Ink, node.Ink.MultiplyAlpha(opacity), rect);
    }

    private static void OwnedPaint(InspectorBuffer buffer, int record, InspectorRole role, Color color, Rect rect)
    {
        if (!color.IsVisible)
        {
            return;
        }

        buffer.AddOwnedPaint(record, role, color.ToAbgr(), rect);
    }

    // ImGui keeps no window's background colour, and a host pushes its own only around ImGui.Begin, so the Look's
    // background stands for it: what a Glasswork window paints, and what its glass and panels sit on.
    private static int NoteCurrentWindow(InspectorBuffer buffer)
    {
        var window = ImGuiP.GetCurrentWindowRead();
        return buffer.NoteWindow(window.ID, window.RootWindow.ID, window.Pos, (Frame.Look.Background with { A = 1f }).ToAbgr());
    }

    private static Rect CurrentClip()
    {
        var drawList = ImGui.GetWindowDrawList();
        return new Rect(ImGui.GetClipRectMin(drawList), ImGui.GetClipRectMax(drawList));
    }
}
