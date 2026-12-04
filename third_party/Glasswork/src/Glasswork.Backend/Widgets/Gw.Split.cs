using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Layout;

namespace Glasswork.Backend;

public static partial class Gw
{
    private const int InitialSplits = 4;
    private const float SplitHairlinePixels = 1f;
    private const float ResetRequested = 0.5f;

    private static SplitFrame[] splits = new SplitFrame[InitialSplits];
    private static int splitDepth;

    /// <summary>
    /// Opens two panes over the available region, each an ImGui child window that scrolls on its own and keeps the
    /// style's window padding (push <c>ImGuiStyleVar.WindowPadding</c> around the split to change it), with a divider
    /// the Look's <c>SpaceSmall</c> thick between them: a hairline in the separator colour that a capsule in the accent
    /// covers while the pointer is over it or drags it, under a resize cursor. Dragging the divider moves
    /// <paramref name="fraction"/>, the first pane's share of the length the panes share, keeping both at least
    /// <paramref name="minimum"/> logical units long (a region too short for both meets at a half); a double click puts
    /// back the share the split had when it was first drawn (kept while it keeps being drawn). Draw the first pane's
    /// content, call <see cref="SplitNext"/>, draw the second's, and close with <see cref="EndSplit"/>; splits nest. The
    /// first pane is open when this returns. Returns true on the frames the divider changed
    /// <paramref name="fraction"/>, so the caller can save it.
    /// </summary>
    public static bool BeginSplit(ImU8String id, ref float fraction, SplitAxis axis = SplitAxis.Horizontal, float minimum = 120f)
    {
        var look = Frame.Look;
        PushFieldId(id);
        var dividerId = ImGui.GetID("##gw-split-divider"u8);
        var horizontal = axis == SplitAxis.Horizontal;
        var origin = ImGui.GetCursorScreenPos();
        var available = Vector2.Max(ImGui.GetContentRegionAvail(), Vector2.One);
        var thickness = Px(look.SpaceSmall);
        var length = MathF.Max(0f, (horizontal ? available.X : available.Y) - thickness);
        var minimumPixels = Px(MathF.Max(0f, minimum));
        ref var memory = ref MotionFor(dividerId, out var created);
        if (created)
        {
            memory.Value.Snap(fraction);
        }

        var changed = false;
        var disabled = IsDisabled();
        if (!disabled && ImGuiP.GetActiveID() == dividerId)
        {
            var delta = ImGui.GetIO().MouseDelta;
            var moved = horizontal ? delta.X : delta.Y;
            if (moved is > 0f or < 0f)
            {
                fraction = SplitMath.Drag(fraction, moved, length, minimumPixels);
                changed = true;
            }
        }

        if (memory.Press.Current > ResetRequested)
        {
            memory.Press.Snap(0f);
            fraction = memory.Value.Current;
            changed = true;
        }

        var first = MathF.Round(length * SplitMath.Clamp(fraction, length, minimumPixels));
        if (splitDepth == splits.Length)
        {
            Array.Resize(ref splits, splits.Length * 2);
        }

        splits[splitDepth++] = new SplitFrame(dividerId, horizontal, origin, available, first, length, thickness, disabled);
        BeginPane("##gw-split-first"u8, horizontal ? new Vector2(first, available.Y) : new Vector2(available.X, first));
        return changed;
    }

    /// <summary>Closes the first pane of the innermost open split, draws its divider and opens the second pane; throws when there is no open split or it is already on its second pane.</summary>
    public static void SplitNext()
    {
        if (splitDepth == 0)
        {
            throw new InvalidOperationException("SplitNext was called without an open BeginSplit.");
        }

        ref var split = ref splits[splitDepth - 1];
        if (split.Second)
        {
            throw new InvalidOperationException("The split has already moved to its second pane.");
        }

        ImGui.EndChild();
        split.Second = true;
        DrawDivider(in split);
        var second = MathF.Max(1f, split.Length - split.First);
        var start = split.First + split.Thickness;
        ImGui.SetCursorScreenPos(split.Horizontal ? split.Origin + new Vector2(start, 0f) : split.Origin + new Vector2(0f, start));
        BeginPane("##gw-split-second"u8, split.Horizontal ? new Vector2(second, split.Available.Y) : new Vector2(split.Available.X, second));
    }

    /// <summary>Closes the innermost open split (moving to an empty second pane first when <see cref="SplitNext"/> was not called) and leaves the cursor below the region it took.</summary>
    public static void EndSplit()
    {
        if (splitDepth == 0)
        {
            throw new InvalidOperationException("EndSplit was called without an open BeginSplit.");
        }

        if (!splits[splitDepth - 1].Second)
        {
            SplitNext();
        }

        ImGui.EndChild();
        var split = splits[--splitDepth];
        ImGui.SetCursorScreenPos(split.Origin);
        ImGui.Dummy(split.Available);
        ImGui.PopID();
    }

    private static void BeginPane(ReadOnlySpan<byte> id, Vector2 size)
    {
        ImGui.BeginChild(id, Vector2.Max(size, Vector2.One), false, ImGuiWindowFlags.AlwaysUseWindowPadding);
    }

    private static void DrawDivider(in SplitFrame split)
    {
        var look = Frame.Look;
        var size = split.Horizontal ? new Vector2(split.Thickness, split.Available.Y) : new Vector2(split.Available.X, split.Thickness);
        var position = split.Horizontal ? split.Origin + new Vector2(split.First, 0f) : split.Origin + new Vector2(0f, split.First);
        ImGui.SetCursorScreenPos(position);
        ImGui.InvisibleButton("##gw-split-divider"u8, size);
        Inspected(nameof(BeginSplit), split.DividerId);
        var hovered = ImGui.IsItemHovered() && !split.Disabled;
        var active = ImGui.IsItemActive() && !split.Disabled;
        ref var memory = ref MotionFor(split.DividerId);
        if (hovered || active)
        {
            ImGui.SetMouseCursor(split.Horizontal ? ImGuiMouseCursor.ResizeEw : ImGuiMouseCursor.ResizeNs);
        }

        if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
        {
            memory.Press.Snap(1f);
        }

        Drive(ref memory.Hover, hovered || active ? 1f : 0f, look.Spring);
        var drawList = ImGui.GetWindowDrawList();
        var rect = Rect.FromSize(position, size);
        var center = rect.Center;
        if (split.Horizontal)
        {
            Paint.Hairline(drawList, new Vector2(center.X, rect.Y), new Vector2(center.X, rect.Max.Y), Accessible.Separator(look), SplitHairlinePixels);
        }
        else
        {
            Paint.Hairline(drawList, new Vector2(rect.X, center.Y), new Vector2(rect.Max.X, center.Y), Accessible.Separator(look), SplitHairlinePixels);
        }

        var highlight = memory.Hover.Current;
        if (highlight <= 0f)
        {
            return;
        }

        var bar = Px(look.SpaceExtraSmall);
        var capsule = split.Horizontal ? Rect.FromCenter(center, new Vector2(bar, rect.Height)) : Rect.FromCenter(center, new Vector2(rect.Width, bar));
        Paint.Fill(drawList, capsule, Corners.All(bar * 0.5f), CornerStyle.Circular, look.Accent.MultiplyAlpha(highlight));
    }

    private struct SplitFrame
    {
        public readonly uint DividerId;
        public readonly bool Horizontal;
        public readonly Vector2 Origin;
        public readonly Vector2 Available;
        public readonly float First;
        public readonly float Length;
        public readonly float Thickness;
        public readonly bool Disabled;
        public bool Second;

        public SplitFrame(uint dividerId, bool horizontal, Vector2 origin, Vector2 available, float first, float length, float thickness, bool disabled)
        {
            DividerId = dividerId;
            Horizontal = horizontal;
            Origin = origin;
            Available = available;
            First = first;
            Length = length;
            Thickness = thickness;
            Disabled = disabled;
            Second = false;
        }
    }
}
