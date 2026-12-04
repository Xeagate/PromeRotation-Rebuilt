namespace Glasswork.Backend;

/// <summary>One colour painted this frame while the inspector records: where, in what window, as what, and which record owns it.</summary>
internal struct InspectorPaint
{
    /// <summary>The painted shape's bounds in screen pixels.</summary>
    public Rect Rect;

    /// <summary>The colour in ImGui's packed layout, as the draw list received it.</summary>
    public uint Color;

    /// <summary>The ImGui id of the window it was painted in.</summary>
    public uint Window;

    /// <summary>The index of the record it belongs to, or <see cref="InspectorBuffer.Unowned"/>.</summary>
    public int Owner;

    /// <summary>What it was painted as.</summary>
    public InspectorRole Role;

    /// <summary>True for a fill or a glass stand-in: something other colours may sit on.</summary>
    public readonly bool IsBackdrop => Role is InspectorRole.Fill or InspectorRole.Glass;
}
