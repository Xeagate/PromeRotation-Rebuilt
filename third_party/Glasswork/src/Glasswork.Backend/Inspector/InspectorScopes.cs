using System.Numerics;

namespace Glasswork.Backend;

/// <summary>A window the frame recorded into: its id, its root, where it sits, the colour behind everything in it, and how many records it holds.</summary>
internal struct InspectorWindow
{
    /// <summary>The window's ImGui id.</summary>
    public uint Id;

    /// <summary>The ImGui id of its root window.</summary>
    public uint RootWindow;

    /// <summary>The window's top-left corner in screen pixels, the origin of a record's logical position.</summary>
    public Vector2 Position;

    /// <summary>The opaque colour behind everything drawn in it, packed: the Look's background when the window was first seen.</summary>
    public uint Background;

    /// <summary>How many records it holds.</summary>
    public int Records;
}

/// <summary>A surface the frame recorded: the window it sits in, its screen rect and its run of node records.</summary>
internal struct InspectorSurface
{
    /// <summary>The ImGui id of the window it sits in.</summary>
    public uint Window;

    /// <summary>The surface's rect in screen pixels.</summary>
    public Rect Rect;

    /// <summary>The index of its first node record.</summary>
    public int FirstRecord;

    /// <summary>How many node records it holds.</summary>
    public int Records;
}
