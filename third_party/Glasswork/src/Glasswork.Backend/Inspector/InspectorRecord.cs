namespace Glasswork.Backend;

/// <summary>What a record describes.</summary>
internal enum InspectorSource : byte
{
    /// <summary>A <see cref="Gw"/> item: an ImGui item reserved by a widget.</summary>
    Item,

    /// <summary>A node of a surface hosted by a <see cref="Surfaces.SurfaceHost"/>.</summary>
    Node,
}

/// <summary>One element the inspector can point at this frame: a <see cref="Gw"/> item or a surface node.</summary>
internal struct InspectorRecord
{
    /// <summary>The widget's name or the node's kind, a static string.</summary>
    public string Kind;

    /// <summary>The ImGui id of an item (zero for one without), or the key of a node.</summary>
    public ulong Id;

    /// <summary>The element's bounds in screen pixels.</summary>
    public Rect Rect;

    /// <summary>The clip it was drawn under, in screen pixels; only the part of <see cref="Rect"/> inside it can be hit.</summary>
    public Rect Clip;

    /// <summary>The ImGui id of the window it was drawn in.</summary>
    public uint Window;

    /// <summary>The ImGui id of that window's root window.</summary>
    public uint RootWindow;

    /// <summary>The index of a node's layout in the buffer, or -1 for an item.</summary>
    public int Layout;

    /// <summary>The index of a node's surface in the buffer, or -1 for an item.</summary>
    public int Surface;

    /// <summary>The record of a node's nearest recorded ancestor, or -1 for an item and a surface's root.</summary>
    public int Parent;

    /// <summary>What it describes.</summary>
    public InspectorSource Source;

    /// <summary>The rect's area in square pixels, the hit test's tie-breaker.</summary>
    public readonly float Area => Rect.Width * Rect.Height;
}
