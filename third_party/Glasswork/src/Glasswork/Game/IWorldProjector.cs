using System;
using System.Numerics;

namespace Glasswork.Game;

/// <summary>
/// What a world overlay asks of the game: where its screen is, where a world position lands on that screen, where the
/// camera stands, and where the game's own windows cover the screen. Positions are in the game's world units with Y
/// up; screen positions and rects are in ImGui pixels. The game's implementation is <c>GlassworkHost.World</c>; a test
/// or a preview implements it with a camera of its own.
/// </summary>
public interface IWorldProjector
{
    /// <summary>The game's screen in ImGui pixels; empty while nothing should draw (the game hides its UI, say).</summary>
    Rect Viewport { get; }

    /// <summary>
    /// Where <paramref name="world"/> lands on screen, in ImGui pixels; false when it is behind the camera, where the
    /// screen position means nothing. A point in front of the camera but off the viewport projects and returns true.
    /// </summary>
    bool TryProject(Vector3 world, out Vector2 screen);

    /// <summary>True when the game's own UI covers any part of <paramref name="screenRect"/>.</summary>
    bool IsHidden(Rect screenRect);

    /// <summary>The camera's position in world units, which overlays measure their distance fade from.</summary>
    Vector3 CameraPosition { get; }

    /// <summary>
    /// Writes the rects of the game's own UI that overlap <paramref name="screenRect"/> into
    /// <paramref name="destination"/>, as many as fit, and returns how many it wrote. Rings and lines cut themselves
    /// against them, so they stop at a window's edge instead of vanishing.
    /// </summary>
    int CoveringRects(Rect screenRect, Span<Rect> destination);
}
