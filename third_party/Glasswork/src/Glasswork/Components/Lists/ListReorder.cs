using System;
using System.Numerics;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// The reorder mode behind <see cref="ListRows.Reorderable"/>: the open list's order as rows read it, the one drag in
/// progress (there is one pointer), a keyboard move waiting for the next frame, and the short spell after a move in
/// which the rows spring to their new places. Every move lands in the caller's order when the next frame opens the
/// list, so the scope that opens it can say the order changed. Kept in static fields keyed by the surface, its frame
/// and the list's key, as the open section is.
/// </summary>
internal static class ListReorder
{
    private const int InitialCapacity = 16;

    // How long rows go on springing after a move, in spring durations: long enough for the Look's spring to settle.
    private const float SettleSpans = 2f;

    private static int[] items = new int[InitialCapacity];
    private static Surface? openSurface;
    private static int openFrame;
    private static ulong openList;
    private static int itemCount;
    private static int nextRow;
    private static int itemPosition = -1;
    private static float itemPitch;

    private static Surface? dragSurface;
    private static ulong dragList;
    private static ulong dragHandle;
    private static int dragItem;
    private static int dragFrom;
    private static float dragOffset;
    private static float dragPitch;
    private static float dragScroll = float.NaN;

    private static Surface? pendingSurface;
    private static ulong pendingList;
    private static int pendingItem;
    private static int pendingTarget;

    private static Surface? settleSurface;
    private static ulong settleList;
    private static double settleUntil;

    // Each row's pitch (its height last frame) as the open list declares it, and a copy kept for the dragged list when
    // it closes: rows with and without a subtitle differ, and a drop measured in the lifted row's own height alone
    // lands a place short or long of the row it is drawn over.
    private static float[] rowPitches = new float[InitialCapacity];
    private static int rowPitchCount;
    private static bool virtualRows;
    private static float[] dragPitches = new float[InitialCapacity];
    private static int dragPitchCount;
    private static int pitchVersion;

    private static int targetFrom = -1;
    private static float targetOffset = float.NaN;
    private static int targetCount;
    private static int targetVersion = -1;
    private static int cachedTarget;

    /// <summary>The entries of the open list's order.</summary>
    public static int Count => itemCount;

    /// <summary>True while a row is being declared inside a <see cref="VirtualList"/> item, which moves the item instead of the row.</summary>
    public static bool InVirtualItem => itemPosition >= 0;

    /// <summary>True while a reorderable list is open on <paramref name="surface"/> this frame.</summary>
    public static bool IsOpen(Surface surface) => ReferenceEquals(openSurface, surface) && openFrame == surface.Frame;

    /// <summary>
    /// Opens the list keyed <paramref name="list"/>: resolves the drag from what the surface reported last frame
    /// (a release drops the row where it hovers), applies a waiting keyboard move, copies the order for the rows, and
    /// returns true when <paramref name="order"/> changed.
    /// </summary>
    public static bool Open(Surface surface, ulong list, Span<int> order)
    {
        var changed = false;
        if (IsDragging(surface, list))
        {
            changed = ResolveDrag(surface, order);
        }

        if (ReferenceEquals(pendingSurface, surface) && pendingList == list)
        {
            changed |= ApplyPending(order);
        }

        if (changed)
        {
            settleSurface = surface;
            settleList = list;
            settleUntil = surface.Time + surface.Look.Spring.Duration * SettleSpans;
        }

        if (items.Length < order.Length)
        {
            Array.Resize(ref items, Math.Max(order.Length, items.Length * 2));
        }

        if (rowPitches.Length < order.Length)
        {
            Array.Resize(ref rowPitches, Math.Max(order.Length, rowPitches.Length * 2));
        }

        order.CopyTo(items);
        itemCount = order.Length;
        rowPitchCount = 0;
        virtualRows = false;
        openSurface = surface;
        openFrame = surface.Frame;
        openList = list;
        nextRow = 0;
        itemPosition = -1;
        itemPitch = 0f;
        return changed;
    }

    /// <summary>Closes the list opened on <paramref name="surface"/>.</summary>
    public static void Close(Surface surface)
    {
        if (!ReferenceEquals(openSurface, surface))
        {
            return;
        }

        if (IsDragging(surface, openList))
        {
            KeepRowPitches();
        }

        openSurface = null;
    }

    /// <summary>The place of the row being declared: the virtual item's, or the next in declaration order.</summary>
    public static int TakePosition()
    {
        var position = itemPosition >= 0 ? itemPosition : nextRow++;
        if (position >= itemCount)
        {
            throw new InvalidOperationException("The reorderable list declared more rows than its order has entries.");
        }

        return position;
    }

    /// <summary>The order's entry at <paramref name="position"/>.</summary>
    public static int ItemAt(int position) => items[position];

    /// <summary>Marks the rows declared until <see cref="LeaveItem"/> as the virtual item at <paramref name="position"/>, its items <paramref name="pitchPixels"/> apart.</summary>
    public static void EnterItem(int position, float pitchPixels)
    {
        itemPosition = position;
        itemPitch = pitchPixels;
    }

    /// <summary>Ends what <see cref="EnterItem"/> began.</summary>
    public static void LeaveItem() => itemPosition = -1;

    /// <summary>True when the open list's drag lifts <paramref name="item"/>.</summary>
    public static bool IsLifted(Surface surface, int item) => IsDragging(surface, openList) && dragItem == item;

    /// <summary>The place the open list's lifted row was lifted from, or -1 while nothing is lifted.</summary>
    public static int LiftedPosition(Surface surface) => IsDragging(surface, openList) ? dragFrom : -1;

    /// <summary>
    /// How far the row at <paramref name="position"/> sits from its place, in pixels: the lifted row follows the
    /// pointer, kept between the first and the last place, and the rows it passes step aside by one pitch.
    /// </summary>
    public static float Displacement(Surface surface, int position)
    {
        if (!IsDragging(surface, openList))
        {
            return 0f;
        }

        if (position == dragFrom)
        {
            LiftReach(out var up, out var down);
            return Math.Clamp(dragOffset, -up, down);
        }

        return ReorderMath.Shift(position, dragFrom, DropTarget(itemCount)) * dragPitch;
    }

    /// <summary>True while rows should spring between places: during a drag and for a moment after a move.</summary>
    public static bool Animating(Surface surface) =>
        IsDragging(surface, openList) || (ReferenceEquals(settleSurface, surface) && settleList == openList && surface.Time < settleUntil);

    /// <summary>
    /// Reads one row's handle: a press lifts the row, at once when <paramref name="immediate"/> (the grip) or once it
    /// has travelled past the drag slop (the row itself); <see cref="NavKeys.MoveUp"/> and <see cref="NavKeys.MoveDown"/>
    /// on the focused row queue a move by one place for the next frame.
    /// </summary>
    public static void Track(Surface surface, int position, int item, ulong handle, in NodeState state, bool immediate, float rowPitch)
    {
        RecordPitch(position, rowPitch);
        if (!IsDragging(surface, openList) && state.Pressed && (immediate || state.DragDelta != Vector2.Zero))
        {
            dragSurface = surface;
            dragList = openList;
            dragHandle = handle;
            dragItem = item;
            dragFrom = position;
            dragOffset = state.DragDelta.Y;
            dragPitch = itemPitch > 0f ? itemPitch : rowPitch;
            dragScroll = float.NaN;
            dragPitchCount = 0;
            pitchVersion++;
        }

        if (!state.Focused)
        {
            return;
        }

        var keys = surface.PressedKeys;
        var target = (keys & NavKeys.MoveUp) != 0 ? position - 1 : (keys & NavKeys.MoveDown) != 0 ? position + 1 : -1;
        if (target < 0 || target >= itemCount)
        {
            return;
        }

        pendingSurface = surface;
        pendingList = openList;
        pendingItem = item;
        pendingTarget = target;
    }

    /// <summary>Adds the scroll's movement since last frame to the drag, so a lifted row stays under the pointer while its list scrolls.</summary>
    public static void FollowScroll(Surface surface, float scroll)
    {
        if (!IsDragging(surface, openList))
        {
            return;
        }

        if (!float.IsNaN(dragScroll))
        {
            dragOffset += scroll - dragScroll;
        }

        dragScroll = scroll;
    }

    private static bool IsDragging(Surface surface, ulong list) => ReferenceEquals(dragSurface, surface) && dragList == list;

    private static bool ResolveDrag(Surface surface, Span<int> order)
    {
        var state = surface.StateOfKey(dragHandle, out var found);
        var from = found ? order.IndexOf(dragItem) : -1;
        if (from < 0)
        {
            dragSurface = null;
            return false;
        }

        dragFrom = from;
        dragOffset += state.DragDelta.Y;
        if (state.Pressed)
        {
            return false;
        }

        dragSurface = null;
        return ReorderMath.Move(order, from, DropTarget(order.Length));
    }

    private static void RecordPitch(int position, float rowPitch)
    {
        if (InVirtualItem)
        {
            virtualRows = true;
            return;
        }

        if ((uint)position >= (uint)rowPitches.Length)
        {
            return;
        }

        rowPitches[position] = rowPitch;
        rowPitchCount = Math.Max(rowPitchCount, position + 1);
    }

    // A virtual list declares only its visible items, all one pitch apart, so its drag keeps the uniform pitch.
    private static void KeepRowPitches()
    {
        pitchVersion++;
        if (virtualRows || rowPitchCount != itemCount)
        {
            dragPitchCount = 0;
            return;
        }

        if (dragPitches.Length < rowPitchCount)
        {
            Array.Resize(ref dragPitches, Math.Max(rowPitchCount, dragPitches.Length * 2));
        }

        rowPitches.AsSpan(0, rowPitchCount).CopyTo(dragPitches);
        dragPitchCount = rowPitchCount;
    }

    private static int DropTarget(int count)
    {
        if (targetFrom == dragFrom && targetOffset.Equals(dragOffset) && targetCount == count && targetVersion == pitchVersion)
        {
            return cachedTarget;
        }

        cachedTarget = dragPitchCount == count
            ? ReorderMath.DropIndex(dragFrom, dragOffset, dragPitches.AsSpan(0, count))
            : ReorderMath.DropIndex(dragFrom, dragOffset, dragPitch, count);
        targetFrom = dragFrom;
        targetOffset = dragOffset;
        targetCount = count;
        targetVersion = pitchVersion;
        return cachedTarget;
    }

    private static void LiftReach(out float up, out float down)
    {
        if (dragPitchCount != itemCount)
        {
            up = dragFrom * dragPitch;
            down = (itemCount - 1 - dragFrom) * dragPitch;
            return;
        }

        up = 0f;
        down = 0f;
        for (var position = 0; position < dragPitchCount; position++)
        {
            if (position < dragFrom)
            {
                up += dragPitches[position];
            }
            else if (position > dragFrom)
            {
                down += dragPitches[position];
            }
        }
    }

    private static bool ApplyPending(Span<int> order)
    {
        pendingSurface = null;
        var from = order.IndexOf(pendingItem);
        if (from < 0 || pendingTarget >= order.Length)
        {
            return false;
        }

        return ReorderMath.Move(order, from, pendingTarget);
    }
}
