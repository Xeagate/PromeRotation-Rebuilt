using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    /// <summary>A container stacking its children along the style's axis.</summary>
    public NodeScope Box(in BoxStyle style, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") =>
        OpenContainer(NodeKind.Box, in style, file, line);

    /// <summary>A container stacking its children from top to bottom.</summary>
    public NodeScope Column(in BoxStyle style = default, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var adjusted = style;
        adjusted.Axis = Axis.Vertical;
        return OpenContainer(NodeKind.Box, in adjusted, file, line);
    }

    /// <summary>A container stacking its children from left to right.</summary>
    public NodeScope Row(in BoxStyle style = default, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var adjusted = style;
        adjusted.Axis = Axis.Horizontal;
        return OpenContainer(NodeKind.Box, in adjusted, file, line);
    }

    /// <summary>A container whose children are absolutely positioned at its centre unless they declare themselves absolute with their own anchor.</summary>
    public NodeScope Overlay(in BoxStyle style = default, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") =>
        OpenContainer(NodeKind.Overlay, in style, file, line);

    /// <summary>A scroll container on one axis, with momentum, rubber bands, the wheel and an indicator; it always clips.</summary>
    public NodeScope Scroll(Axis axis, in BoxStyle style = default, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var adjusted = style;
        var layout = adjusted.Layout;
        layout.ScrollAxis = axis;
        adjusted.Layout = layout;
        adjusted.Clip = true;
        var node = DeclareNode(NodeKind.Scroll, in adjusted, file, line);
        ref var state = ref slots[nodeSlots[node]];
        state.ScrollAxis = axis;
        state.ScrollSnap = MathF.Max(0f, style.ScrollSnap) * Scale;
        return Open(node, file, line);
    }

    /// <summary>A container that reports interaction: <paramref name="state"/> is what <see cref="End"/> resolved last frame. Pressables take keyboard focus unless the style sets <see cref="BoxStyle.Focusable"/> to false.</summary>
    public NodeScope Pressable(in BoxStyle style, out NodeState state, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var adjusted = style;
        if (!style.FocusableSet)
        {
            adjusted.Focusable = true;
        }

        var node = DeclareNode(NodeKind.Pressable, in adjusted, file, line);
        state = StateOf(node);
        return Open(node, file, line);
    }

    /// <summary>An identity scope for a loop: nodes declared inside are keyed by this value under the call site, so they keep their state when the list reorders.</summary>
    public NodeScope Key(int key, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") => OpenKey((ulong)key, file, line);

    /// <summary>An identity scope keyed by text, hashed without allocating.</summary>
    public NodeScope Key(ReadOnlySpan<char> key, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") => OpenKey(NodeKeys.Hash(key), file, line);

    /// <summary>An identity scope keyed by a 64 bit value.</summary>
    public NodeScope Key(ulong key, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "") => OpenKey(key, file, line);

    /// <summary>Fills what is left along the parent's axis, taking at least <paramref name="minimum"/> logical pixels.</summary>
    public void Spacer(float minimum = 0f, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        EnsureOpen(file, line);
        var layout = LayoutStyle.Default;
        if (layoutStyles[scopes[scopeDepth - 1].Node].Axis == Axis.Horizontal)
        {
            layout.Width = Dimension.Fill();
            layout.MinWidth = minimum;
        }
        else
        {
            layout.Height = Dimension.Fill();
            layout.MinHeight = minimum;
        }

        var style = default(BoxStyle);
        style.Layout = layout;
        DeclareNode(NodeKind.Spacer, in style, file, line);
    }

    /// <summary>Text that wraps to the width it is proposed; <paramref name="maxLines"/> 0 is unlimited, and the last line truncates as asked.</summary>
    public void Text(ReadOnlySpan<char> text, TextStyle style, Color color, TextAlign align = TextAlign.Start, int maxLines = 0, TextTruncation truncation = TextTruncation.End,
        [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var node = DeclareNode(NodeKind.Text, default, file, line);
        var start = AppendChars(text);
        ref var leaf = ref leaves[node];
        leaf.Info = new LeafInfo(LeafKind.Text, start, text.Length, style, align, maxLines, truncation, 0f);
        leaf.Color = color;
    }

    /// <summary>A glyph drawn at <paramref name="size"/> logical pixels.</summary>
    public void Icon(ReadOnlySpan<char> glyph, float size, Color color, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var node = DeclareNode(NodeKind.Icon, default, file, line);
        var start = AppendChars(glyph);
        ref var leaf = ref leaves[node];
        leaf.Info = new LeafInfo(LeafKind.Icon, start, glyph.Length, new TextStyle(TextRole.Icon), TextAlign.Center, 1, TextTruncation.None, size);
        leaf.Color = color;
    }

    /// <summary>A texture of <paramref name="size"/> logical pixels; <paramref name="uv1"/> at its default means (1, 1).</summary>
    public void Image(nint texture, Vector2 size, Color tint, Corners radius = default, Vector2 uv0 = default, Vector2 uv1 = default,
        [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Pixels(size.X);
        style.Height = Dimension.Pixels(size.Y);
        style.Radius = radius;
        var node = DeclareNode(NodeKind.Image, in style, file, line);
        ref var leaf = ref leaves[node];
        var end = uv1 == default ? Vector2.One : uv1;
        leaf.Color = tint;
        leaf.Texture = texture;
        leaf.Uv = new Vector4(uv0.X, uv0.Y, end.X, end.Y);
    }

    /// <summary>An arc stroked at <paramref name="thickness"/> inside a <paramref name="diameter"/> by <paramref name="diameter"/> box, angles in radians from the top clockwise.</summary>
    public void Arc(float diameter, float thickness, float startAngle, float endAngle, Color color, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Pixels(diameter);
        style.Height = Dimension.Pixels(diameter);
        var node = DeclareNode(NodeKind.Arc, in style, file, line);
        ref var leaf = ref leaves[node];
        leaf.Color = color;
        leaf.Thickness = thickness;
        leaf.StartAngle = startAngle;
        leaf.EndAngle = endAngle;
    }

    /// <summary>A box with no children: separators, dots, tracks.</summary>
    public void Decoration(in BoxStyle style, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        DeclareNode(NodeKind.Decoration, in style, file, line);
    }

    /// <summary>
    /// A fixed-size leaf for an item the host draws itself; returns last frame's rect in pixels, empty on the first frame.
    /// The leaf takes the next of this frame's <see cref="EmbedCount"/> and its marker in the display list, and
    /// <see cref="LastEmbedClip"/> reports the clip it sat under last frame.
    /// </summary>
    public Rect Embed(Vector2 size, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var style = default(BoxStyle);
        style.Width = Dimension.Pixels(size.X);
        style.Height = Dimension.Pixels(size.Y);
        var node = DeclareNode(NodeKind.Embed, in style, file, line);
        ref var state = ref slots[nodeSlots[node]];
        EmbedCount++;
        LastEmbedClip = state.LastClip;
        LastEmbedCovered = state.Has(SlotFlags.PointerCovered);
        return state.LastRect;
    }

    /// <summary>
    /// A placeholder block for content still loading, <paramref name="size"/> logical units: a width of zero or less
    /// fills the parent's width (or what is left of a row), a height of zero or less takes the Look's row height, and
    /// the default radius takes the Look's small radius. It paints as a <see cref="DrawOpKind.Shimmer"/> op: the Look's
    /// <c>SecondaryFill</c> with a soft highlight sweeping across it on <see cref="Time"/>, one sweep shared by every
    /// skeleton in the surface, and a still fill under reduced motion.
    /// </summary>
    public void Skeleton(Vector2 size, Corners radius = default, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        var style = default(BoxStyle);
        style.Width = size.X > 0f ? Dimension.Pixels(size.X) : Dimension.Fill();
        style.Height = Dimension.Pixels(size.Y > 0f ? size.Y : Look.RowHeight);
        style.Radius = radius.IsZero ? Corners.All(Look.RadiusSmall) : radius;
        DeclareNode(NodeKind.Skeleton, in style, file, line);
    }

    /// <summary>A float the call site keeps between frames while it keeps declaring it; <paramref name="slot"/> distinguishes several at one site, and a site repeated in a loop takes ordinals like a node. The reference is valid until the next declaration.</summary>
    public ref float Value(int slot, float initial, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        ref var state = ref KeptSlot(slot, file, line, out var created);
        if (created)
        {
            state.Value = initial;
        }

        return ref state.Value;
    }

    /// <summary>The stable key of a declared node or key scope, for <see cref="ScrollTo"/>, <see cref="ScrollOffset"/>, <see cref="Focus"/> and <see cref="LastRect"/>.</summary>
    public ulong KeyOf(in NodeScope scope) => scope.Key;

    /// <summary>Last frame's rect of the node with this key (see <see cref="KeyOf"/>), in pixels and after its transitions; empty before the node was first drawn, so a component that sizes itself from it lags a frame, as <see cref="Embed"/> does.</summary>
    public Rect LastRect(ulong key)
    {
        if (key == 0)
        {
            return Rect.Empty;
        }

        var slot = slots.Find(key);
        return slot < 0 ? Rect.Empty : slots[slot].LastRect;
    }

    /// <summary>What a measurer needs about a node declared this frame: its kind, text range, style and limits.</summary>
    public LeafInfo Leaf(int node)
    {
        if ((uint)node >= (uint)nodeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(node), node, "The node was not declared this frame.");
        }

        return leaves[node].Info;
    }

    private void DeclareRoot()
    {
        var style = default(BoxStyle);
        style.Axis = Axis.Vertical;
        var slot = AcquireSlot(NodeKeys.Root, NodeKind.Root, -1, in style);
        var node = AppendNode(-1, NodeKeys.Root, NodeKind.Root, slot, in style);
        slots[slot].Node = node;
        PushScope(NodeKeys.Root, node, string.Empty, 0);
    }

    private NodeScope OpenContainer(NodeKind kind, in BoxStyle style, string file, int line)
    {
        var node = DeclareNode(kind, in style, file, line);
        return Open(node, file, line);
    }

    private NodeScope Open(int node, string file, int line)
    {
        var key = nodeKeys[node];
        var depth = PushScope(key, node, file, line);
        return new NodeScope(this, depth, node, key);
    }

    private NodeScope OpenKey(ulong keyValue, string file, int line)
    {
        EnsureOpen(file, line);
        var parentScope = scopes[scopeDepth - 1];
        var key = NodeKeys.Scoped(parentScope.Key, NodeKeys.CallSite(file, line), keyValue);
        var depth = PushScope(key, parentScope.Node, file, line);
        return new NodeScope(this, depth, -1, key);
    }

    private int DeclareNode(NodeKind kind, in BoxStyle style, string file, int line)
    {
        EnsureOpen(file, line);
        var parentScope = scopes[scopeDepth - 1];
        var callSite = NodeKeys.CallSite(file, line);
        var ordinal = ordinals.Next(NodeKeys.Site(parentScope.Key, callSite));
        var key = NodeKeys.Mix(parentScope.Key, callSite, (ulong)ordinal);
        return DeclareWithKey(kind, in style, key, parentScope);
    }

    private int DeclareWithKey(NodeKind kind, in BoxStyle style, ulong key, ScopeEntry parentScope)
    {
        var slot = AcquireSlot(key, kind, nodeSlots[parentScope.Node], in style);
        var node = AppendNode(parentScope.Node, key, kind, slot, in style);
        slots[slot].Node = node;
        if (kinds[parentScope.Node] == NodeKind.Overlay && !layoutStyles[node].Absolute)
        {
            layoutStyles[node].Absolute = true;
            layoutStyles[node].Anchor = Anchor.Center;
            styles[node].Layout = layoutStyles[node];
        }

        if (styles[node].Focusable)
        {
            focusables[focusableCount++] = node;
        }

        if (styles[node].FocusScope)
        {
            focusScopeNode = node;
        }

        return node;
    }

    private int AcquireSlot(ulong key, NodeKind kind, int parentSlot, in BoxStyle style)
    {
        var slot = slots.Acquire(key, out var created);
        ref var state = ref slots[slot];
        state.Flags = created ? SlotFlags.Created : state.Flags & ~(SlotFlags.Created | SlotState.DeclarationFlags);
        if (state.Has(SlotFlags.Exiting))
        {
            ReleaseFrozen(slot);
            state.Flags = (state.Flags & ~SlotFlags.Exiting) | SlotFlags.Entering;
            state.TransitionTime = 1f - state.TransitionTime;
        }
        else if (created && style.Transition != TransitionKind.None)
        {
            state.Flags |= SlotFlags.Entering;
            state.TransitionTime = 0f;
        }

        state.Kind = kind;
        state.Parent = parentSlot;
        state.DeclaredFrame = stamp;
        state.Transition = style.Transition;
        state.TransitionSeconds = style.TransitionSeconds > 0f ? style.TransitionSeconds : Look.Spring.Duration;
        return slot;
    }

    private int AppendNode(int parentNode, ulong key, NodeKind kind, int slot, in BoxStyle style)
    {
        EnsureNodeCapacity();
        var node = nodeCount++;
        parents[node] = parentNode;
        firstChildren[node] = -1;
        lastChildren[node] = -1;
        nextSiblings[node] = -1;
        nodeSlots[node] = slot;
        nodeKeys[node] = key;
        kinds[node] = kind;
        styles[node] = style;
        styles[node].PassesPointer |= parentNode >= 0 && styles[parentNode].PassesPointer;
        layoutStyles[node] = style.Layout;
        leafFlags[node] = kind is NodeKind.Text or NodeKind.Icon;
        leaves[node] = default;
        scrollOffsets[node] = Vector2.Zero;
        contentSizes[node] = Vector2.Zero;
        if (parentNode < 0)
        {
            return node;
        }

        if (lastChildren[parentNode] < 0)
        {
            firstChildren[parentNode] = node;
        }
        else
        {
            nextSiblings[lastChildren[parentNode]] = node;
        }

        lastChildren[parentNode] = node;
        return node;
    }

    private NodeState StateOf(int node)
    {
        ref var state = ref slots[nodeSlots[node]];
        var focused = focusedKey == nodeKeys[node];
        return new NodeState(state.Has(SlotFlags.Hovered), state.Has(SlotFlags.Pressed), state.Has(SlotFlags.Clicked), state.Has(SlotFlags.SecondaryClicked),
            focused, focused && input.NavVisible, state.Press.Current, state.Hover.Current, state.DragDelta, state.Wheel);
    }
}
