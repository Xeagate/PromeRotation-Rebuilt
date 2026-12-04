using System;
using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Backend;

/// <summary>
/// The frame's records while the inspector is on: the elements it can point at, every colour painted with the record
/// that owns it, the node layouts, and the windows and surfaces they came from. Each table is an array that doubles
/// when it fills, so a warm frame writes into memory it already has; nothing is allocated until the first record.
/// <para>
/// Ownership. A colour belongs to the latest item of its window when it lies inside that item's rect, which is how a
/// widget that records itself first claims what it paints next. A colour painted before its item, by a widget that
/// records itself last, waits unowned until an item of the same window is recorded whose rect, grown by the claim
/// margin, holds it; whatever no item claims (a section's card, a toolbar hairline) stays unowned and still counts as a
/// backdrop for the colours above it.
/// </para>
/// </summary>
internal sealed class InspectorBuffer
{
    /// <summary>The owner of a colour no record claimed.</summary>
    public const int Unowned = -1;

    /// <summary>The records the tables start with on the first write.</summary>
    public const int InitialCapacity = 64;

    private InspectorRecord[] records = [];
    private InspectorPaint[] paints = [];
    private LayoutStyle[] layouts = [];
    private InspectorWindow[] windows = [];
    private InspectorSurface[] surfaces = [];
    private int layoutCount;
    private int claimFrom;
    private int lastWindow = -1;

    /// <summary>The records written this frame.</summary>
    public int RecordCount { get; private set; }

    /// <summary>The colours written this frame.</summary>
    public int PaintCount { get; private set; }

    /// <summary>The windows written into this frame.</summary>
    public int WindowCount { get; private set; }

    /// <summary>The surfaces written this frame.</summary>
    public int SurfaceCount { get; private set; }

    /// <summary>How many records the record table holds before it grows again.</summary>
    public int RecordCapacity => records.Length;

    /// <summary>How many colours the colour table holds before it grows again.</summary>
    public int PaintCapacity => paints.Length;

    /// <summary>The records written this frame, in the order they were drawn.</summary>
    public ReadOnlySpan<InspectorRecord> Records => new(records, 0, RecordCount);

    /// <summary>The colours written this frame, in paint order.</summary>
    public ReadOnlySpan<InspectorPaint> Paints => new(paints, 0, PaintCount);

    /// <summary>The windows written into this frame, in the order each was first seen.</summary>
    public ReadOnlySpan<InspectorWindow> Windows => new(windows, 0, WindowCount);

    /// <summary>The surfaces written this frame.</summary>
    public ReadOnlySpan<InspectorSurface> Surfaces => new(surfaces, 0, SurfaceCount);

    /// <summary>The layout a node record points at.</summary>
    public ref readonly LayoutStyle Layout(int index) => ref layouts[index];

    /// <summary>Forgets the frame's records and keeps the memory for the next one.</summary>
    public void Clear()
    {
        RecordCount = 0;
        PaintCount = 0;
        WindowCount = 0;
        SurfaceCount = 0;
        layoutCount = 0;
        claimFrom = 0;
        lastWindow = -1;
    }

    /// <summary>Forgets the records and gives the memory back, for when the inspector turns off.</summary>
    public void Release()
    {
        Clear();
        records = [];
        paints = [];
        layouts = [];
        windows = [];
        surfaces = [];
    }

    /// <summary>
    /// Notes a window the frame draws into, the first time with its root, position and background; returns its index.
    /// The windows table stays small, so the lookup checks the last window used and then walks the table.
    /// </summary>
    public int NoteWindow(uint id, uint rootWindow, Vector2 position, uint background)
    {
        if (lastWindow >= 0 && windows[lastWindow].Id == id)
        {
            return lastWindow;
        }

        for (var index = 0; index < WindowCount; index++)
        {
            if (windows[index].Id == id)
            {
                lastWindow = index;
                return index;
            }
        }

        Grow(ref windows, WindowCount + 1);
        windows[WindowCount] = new InspectorWindow { Id = id, RootWindow = rootWindow, Position = position, Background = background };
        lastWindow = WindowCount;
        WindowCount++;
        return lastWindow;
    }

    /// <summary>The index of the window with this id, or -1 when the frame drew nothing into it.</summary>
    public int FindWindow(uint id)
    {
        for (var index = 0; index < WindowCount; index++)
        {
            if (windows[index].Id == id)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Records a <see cref="Gw"/> item and claims the unowned colours of its window painted since the previous record
    /// that lie inside <paramref name="rect"/> grown by <paramref name="margin"/>; returns the record's index.
    /// </summary>
    public int AddItem(string kind, ulong id, Rect rect, Rect clip, int window, float margin)
    {
        var index = Append(kind, id, rect, clip, window, InspectorSource.Item, -1, -1, -1);
        var reach = rect.Inflate(margin);
        var windowId = windows[window].Id;
        for (var paintIndex = claimFrom; paintIndex < PaintCount; paintIndex++)
        {
            ref var paint = ref paints[paintIndex];
            if (paint.Owner == Unowned && paint.Window == windowId && Holds(reach, paint.Rect))
            {
                paint.Owner = index;
            }
        }

        claimFrom = PaintCount;
        return index;
    }

    /// <summary>Opens a surface's run of node records in <paramref name="window"/>; returns its index for <see cref="AddNode"/> and <see cref="EndSurface"/>.</summary>
    public int BeginSurface(int window, Rect rect)
    {
        Grow(ref surfaces, SurfaceCount + 1);
        surfaces[SurfaceCount] = new InspectorSurface { Window = windows[window].Id, Rect = rect, FirstRecord = RecordCount };
        SurfaceCount++;
        return SurfaceCount - 1;
    }

    /// <summary>Records one node of the surface <paramref name="surface"/> with the layout it declared under the record <paramref name="parent"/> (-1 for none); returns the record's index.</summary>
    public int AddNode(int surface, string kind, ulong key, Rect rect, Rect clip, int window, in LayoutStyle layout, int parent)
    {
        Grow(ref layouts, layoutCount + 1);
        layouts[layoutCount] = layout;
        var index = Append(kind, key, rect, clip, window, InspectorSource.Node, layoutCount, surface, parent);
        layoutCount++;
        surfaces[surface].Records++;
        return index;
    }

    /// <summary>Closes the surface's run, so colours painted after it start a fresh claim.</summary>
    public void EndSurface() => claimFrom = PaintCount;

    /// <summary>
    /// Records a colour painted in <paramref name="window"/> (an ImGui window id). It belongs to the latest record when
    /// that is an item of the same window whose rect holds it, and waits unowned otherwise.
    /// </summary>
    public void AddPaint(InspectorRole role, uint color, Rect rect, uint window)
    {
        var owner = Unowned;
        if (RecordCount > 0)
        {
            ref readonly var latest = ref records[RecordCount - 1];
            if (latest.Source == InspectorSource.Item && latest.Window == window && Holds(latest.Rect, rect))
            {
                owner = RecordCount - 1;
            }
        }

        AppendPaint(role, color, rect, window, owner);
    }

    /// <summary>Records a colour a record declared for itself (a node's fill, border or ink), owned by <paramref name="owner"/> from the start.</summary>
    public void AddOwnedPaint(int owner, InspectorRole role, uint color, Rect rect)
    {
        AppendPaint(role, color, rect, records[owner].Window, owner);
        claimFrom = PaintCount;
    }

    /// <summary>True when <paramref name="inner"/> lies inside <paramref name="outer"/>, edges included; a line with no height or width counts by its extent.</summary>
    public static bool Holds(Rect outer, Rect inner) =>
        inner.Min.X >= outer.Min.X && inner.Min.Y >= outer.Min.Y && inner.Max.X <= outer.Max.X && inner.Max.Y <= outer.Max.Y;

    /// <summary>Grows <paramref name="array"/> by doubling, from <see cref="InitialCapacity"/>, until it holds <paramref name="count"/> entries.</summary>
    public static void Grow<T>(ref T[] array, int count)
    {
        if (count <= array.Length)
        {
            return;
        }

        var capacity = Math.Max(array.Length, InitialCapacity);
        while (capacity < count)
        {
            capacity *= 2;
        }

        Array.Resize(ref array, capacity);
    }

    private int Append(string kind, ulong id, Rect rect, Rect clip, int window, InspectorSource source, int layout, int surface, int parent)
    {
        Grow(ref records, RecordCount + 1);
        ref var entry = ref windows[window];
        entry.Records++;
        records[RecordCount] = new InspectorRecord
        {
            Kind = kind,
            Id = id,
            Rect = rect,
            Clip = clip,
            Window = entry.Id,
            RootWindow = entry.RootWindow,
            Layout = layout,
            Surface = surface,
            Parent = parent,
            Source = source,
        };
        RecordCount++;
        return RecordCount - 1;
    }

    private void AppendPaint(InspectorRole role, uint color, Rect rect, uint window, int owner)
    {
        Grow(ref paints, PaintCount + 1);
        paints[PaintCount] = new InspectorPaint { Rect = rect, Color = color, Window = window, Owner = owner, Role = role };
        PaintCount++;
    }
}
