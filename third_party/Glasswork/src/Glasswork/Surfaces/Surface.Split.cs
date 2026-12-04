using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private const float SplitterHairlinePixels = 1f;

    // ImGui's default io.MouseDoubleClickTime: two clicks on a divider this close together are a double click.
    private const float DoubleClickSeconds = 0.3f;

    private static readonly ulong DividerSite = NodeKeys.Hash("splitter divider");

    /// <summary>
    /// After <see cref="End"/>: the axis a resize cursor should show along, because the pointer rests on a
    /// <see cref="Splitter"/>'s divider or drags one; null otherwise. A host sets its pointer's cursor from it.
    /// </summary>
    public Axis? ResizeCursor { get; private set; }

    /// <summary>
    /// Two panes along <paramref name="axis"/> (side by side for <see cref="Axis.Horizontal"/>, stacked for
    /// <see cref="Axis.Vertical"/>) filling the parent, with a divider between them the Look's <c>SpaceSmall</c> thick:
    /// a hairline in the separator colour that a capsule in the accent covers while the pointer is over it or drags it.
    /// Dragging the divider moves <paramref name="fraction"/>, the first pane's share of the length the panes share,
    /// keeping both at least <paramref name="minimum"/> logical units long (a shorter split meets at a half), and a
    /// double click puts back the share the splitter had when it was first declared. Declare the first pane's content,
    /// call <see cref="SplitterScope.Next"/>, declare the second pane's, and dispose the scope; each pane is a clipping
    /// column, and splitters nest. The share changes the frame after the divider moves, like every interaction here.
    /// </summary>
    public SplitterScope Splitter(ref float fraction, Axis axis, float minimum = 120f, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var containerStyle = default(BoxStyle);
        containerStyle.Axis = axis;
        containerStyle.Width = Dimension.Fill();
        containerStyle.Height = Dimension.Fill();
        var container = OpenContainer(NodeKind.Box, in containerStyle, file, line);
        var containerDepth = scopeDepth;
        var dividerKey = NodeKeys.Mix(container.Key, DividerSite, 0UL);
        var divider = StateOfKey(dividerKey, out _);
        var length = SharedLength(container.Key, axis);
        var minimumPixels = MathF.Max(0f, minimum) * Scale;
        if (divider.DragDelta != Vector2.Zero && length > 0f)
        {
            fraction = SplitMath.Drag(fraction, Component(divider.DragDelta, axis), length, minimumPixels);
        }

        var initial = Value(0, fraction, line, file);
        ref var lastClick = ref Value(1, float.NegativeInfinity, line, file);
        if (divider.Clicked)
        {
            if (Time - lastClick <= DoubleClickSeconds)
            {
                fraction = initial;
                lastClick = float.NegativeInfinity;
            }
            else
            {
                lastClick = (float)Time;
            }
        }

        var shown = SplitMath.Clamp(fraction, length, minimumPixels);
        var highlight = divider.Pressed ? 1f : divider.HoverAmount;
        OpenPane(axis, shown, file, line);
        return new SplitterScope(this, containerDepth, scopeDepth, dividerKey, axis, 1f - shown, highlight, file, line);
    }

    internal void SplitNext(in SplitterScope scope)
    {
        if (NodeOf(scope.DividerKey) >= 0)
        {
            throw new InvalidOperationException("The splitter has already moved to its second pane.");
        }

        CloseScope(scope.PaneDepth);
        DeclareDivider(in scope);
        OpenPane(scope.Axis, scope.SecondShare, scope.File, scope.Line);
    }

    internal void EndSplitter(in SplitterScope scope)
    {
        if (NodeOf(scope.DividerKey) < 0)
        {
            SplitNext(in scope);
        }

        CloseScope(scope.PaneDepth);
        CloseScope(scope.ContainerDepth);
    }

    private void ResolveResizeCursor(int hovered)
    {
        var node = phase == PointerPhase.Pressing ? NodeOf(pressedKey) : hovered;
        ResizeCursor = null;
        if (node < 0)
        {
            return;
        }

        ref var state = ref slots[nodeSlots[node]];
        if (state.Has(SlotFlags.ResizesHorizontally))
        {
            ResizeCursor = Axis.Horizontal;
        }
        else if (state.Has(SlotFlags.ResizesVertically))
        {
            ResizeCursor = Axis.Vertical;
        }
    }

    private float SharedLength(ulong containerKey, Axis axis)
    {
        var last = LastRect(containerKey);
        if (last.IsEmpty)
        {
            return 0f;
        }

        return MathF.Max(0f, Component(last.Size, axis) - Look.SpaceSmall * Scale);
    }

    private void OpenPane(Axis axis, float share, string file, int line)
    {
        var style = default(BoxStyle);
        style.Clip = true;
        if (axis == Axis.Horizontal)
        {
            style.Width = Dimension.Fill(share);
            style.Height = Dimension.Fill();
        }
        else
        {
            style.Width = Dimension.Fill();
            style.Height = Dimension.Fill(share);
        }

        OpenContainer(NodeKind.Box, in style, file, line);
    }

    private void DeclareDivider(in SplitterScope scope)
    {
        var style = default(BoxStyle);
        style.Focusable = false;
        if (scope.Axis == Axis.Horizontal)
        {
            style.Width = Dimension.Pixels(Look.SpaceSmall);
            style.Height = Dimension.Fill();
        }
        else
        {
            style.Width = Dimension.Fill();
            style.Height = Dimension.Pixels(Look.SpaceSmall);
        }

        var node = DeclareWithKey(NodeKind.Pressable, in style, scope.DividerKey, scopes[scopeDepth - 1]);
        Mark(node, SlotFlags.HoldsDrag | (scope.Axis == Axis.Horizontal ? SlotFlags.ResizesHorizontally : SlotFlags.ResizesVertically));
        using (Open(node, scope.File, scope.Line))
        {
            var layer = default(BoxStyle);
            layer.Width = Dimension.Fill();
            layer.Height = Dimension.Fill();
            using (OpenContainer(NodeKind.Overlay, in layer, scope.File, scope.Line))
            {
                var hairline = Look.IncreaseContrast ? Look.Separator.WithAlpha(1f) : Look.Separator;
                Decoration(DividerMark(scope.Axis, SplitterHairlinePixels / Scale, hairline), scope.Line, scope.File);
                Decoration(DividerMark(scope.Axis, Look.SpaceExtraSmall, Look.Accent.MultiplyAlpha(Math.Clamp(scope.Highlight, 0f, 1f))), scope.Line, scope.File);
            }
        }
    }

    private static BoxStyle DividerMark(Axis axis, float thickness, Color color)
    {
        var style = default(BoxStyle);
        style.Fill = color;
        style.Radius = Corners.All(thickness * 0.5f);
        if (axis == Axis.Horizontal)
        {
            style.Width = Dimension.Pixels(thickness);
            style.Height = Dimension.Fill();
        }
        else
        {
            style.Width = Dimension.Fill();
            style.Height = Dimension.Pixels(thickness);
        }

        return style;
    }
}
