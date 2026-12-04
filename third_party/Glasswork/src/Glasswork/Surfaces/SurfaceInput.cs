using System.Numerics;

namespace Glasswork.Surfaces;

/// <summary>What the host read from its UI library this frame, in pixels relative to the surface origin.</summary>
public struct SurfaceInput
{
    /// <summary>The pointer position; valid while <see cref="PointerInside"/> or while the surface captures.</summary>
    public Vector2 Pointer;

    /// <summary>The pointer is over the surface and nothing covers it.</summary>
    public bool PointerInside;

    /// <summary>The primary button is held.</summary>
    public bool PrimaryDown;

    /// <summary>The secondary button was released this frame.</summary>
    public bool SecondaryReleased;

    /// <summary>The horizontal and vertical wheel movement this frame, in notches.</summary>
    public Vector2 Wheel;

    /// <summary>The navigation keys that went down this frame.</summary>
    public NavKeys Pressed;

    /// <summary>Keyboard navigation is in use, so focus rings draw.</summary>
    public bool NavVisible;
}
