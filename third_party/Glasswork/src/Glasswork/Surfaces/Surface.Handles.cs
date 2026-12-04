using System.Runtime.CompilerServices;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    /// <summary>The navigation keys the host latched this frame, for components that act on a key themselves (a reorderable row on <see cref="NavKeys.MoveUp"/>).</summary>
    internal NavKeys PressedKeys => input.Pressed;

    /// <summary>
    /// A pressable keyed by <paramref name="value"/> under the call site instead of by its ordinal there, so it keeps
    /// its slot (its state, its focus and its springs) when its place among its siblings changes, as a reordered row's
    /// does.
    /// </summary>
    internal NodeScope KeyedPressable(ulong value, in BoxStyle style, out NodeState state, string file, int line)
    {
        EnsureOpen(file, line);
        var adjusted = style;
        if (!style.FocusableSet)
        {
            adjusted.Focusable = true;
        }

        var parentScope = scopes[scopeDepth - 1];
        var key = NodeKeys.Scoped(parentScope.Key, NodeKeys.CallSite(file, line), value);
        var node = DeclareWithKey(NodeKind.Pressable, in adjusted, key, parentScope);
        state = StateOf(node);
        return Open(node, file, line);
    }

    /// <summary>A spring the call site keeps between frames, keyed as <see cref="Value"/> keys its floats; it starts at rest on <paramref name="initial"/>. The reference is valid until the next declaration.</summary>
    internal ref SpringValue KeptSpring(int slot, float initial, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    {
        ref var state = ref KeptSlot(slot, file, line, out var created);
        if (created)
        {
            state.Press.Snap(initial);
        }

        return ref state.Press;
    }

    /// <summary>Sets behaviour flags on a node declared this frame; they last until it is declared again.</summary>
    internal void Mark(int node, SlotFlags flags) => slots[nodeSlots[node]].Flags |= flags;

    /// <summary>What <see cref="End"/> resolved last frame for the node with this key; <paramref name="found"/> is false, and the state empty, when no node with it was declared last frame or this one.</summary>
    internal NodeState StateOfKey(ulong key, out bool found)
    {
        var slot = key == 0 ? -1 : slots.Find(key);
        found = slot >= 0 && slots[slot].Kind != NodeKind.Value;
        if (!found)
        {
            return default;
        }

        ref var state = ref slots[slot];
        var focused = focusedKey == key;
        return new NodeState(state.Has(SlotFlags.Hovered), state.Has(SlotFlags.Pressed), state.Has(SlotFlags.Clicked), state.Has(SlotFlags.SecondaryClicked),
            focused, focused && input.NavVisible, state.Press.Current, state.Hover.Current, state.DragDelta, state.Wheel);
    }

    private ref SlotState KeptSlot(int slot, string file, int line, out bool created)
    {
        EnsureOpen(file, line);
        var parentScope = scopes[scopeDepth - 1];
        var callSite = NodeKeys.CallSite(file, line);
        var ordinal = ordinals.Next(NodeKeys.ValueSite(parentScope.Key, callSite));
        var key = NodeKeys.Value(parentScope.Key, callSite, slot, ordinal);
        var index = slots.Acquire(key, out created);
        ref var state = ref slots[index];
        state.Kind = NodeKind.Value;
        state.Parent = nodeSlots[parentScope.Node];
        state.Node = -1;
        state.DeclaredFrame = stamp;
        return ref state;
    }

    private bool HoldsDrag(int node) => node >= 0 && slots[nodeSlots[node]].Has(SlotFlags.HoldsDrag);

    private bool IsRaised(int node) => slots[nodeSlots[node]].Has(SlotFlags.Raised);

    // A raised child paints after its siblings, so a row lifted out of a list passes over the rows it is dragged across.
    private void EmitRaised(int node)
    {
        var childIndex = 0;
        for (var child = firstChildren[node]; child >= 0; child = nextSiblings[child])
        {
            if (IsRaised(child))
            {
                EmitChild(child, childIndex);
            }

            childIndex++;
        }
    }
}
