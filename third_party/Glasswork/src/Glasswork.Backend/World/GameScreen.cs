using System;
using System.Numerics;

namespace Glasswork.Backend;

/// <summary>
/// The game's screen as world overlays see it, fed once per frame by the host with plain values: the viewport, the
/// game's UI state and the rect of each loaded game window. It decides what counts as a window that hides an overlay
/// and answers the projector's questions, so the game-facing class only fetches and forwards. Allocates nothing once
/// built.
/// </summary>
internal sealed class GameScreen
{
    /// <summary>The most window rects one frame keeps; the game shows a few dozen at most.</summary>
    public const int Capacity = 96;

    /// <summary>
    /// A unit whose rect spans at least this fraction of the screen in both directions is a full-screen layer (the
    /// nameplates, a fade, a screen filter), not a window that covers part of the world.
    /// </summary>
    public const float FullScreenFraction = 0.9f;

    private readonly Rect[] windows = new Rect[Capacity];
    private Rect viewport;
    private GameUiState state;

    /// <summary>How many window rects this frame holds.</summary>
    public int Count { get; private set; }

    /// <summary>This frame's window rects, in ImGui pixels.</summary>
    public ReadOnlySpan<Rect> Windows => windows.AsSpan(0, Count);

    /// <summary>Starts a frame: the game's viewport in ImGui pixels and its UI state; forgets the last frame's windows.</summary>
    public void BeginFrame(Rect viewport, in GameUiState state)
    {
        this.viewport = viewport;
        this.state = state;
        Count = 0;
    }

    /// <summary>Whether overlays draw this frame (<see cref="GameUiState.Draws"/>) and the viewport has area.</summary>
    public bool Draws(bool showInHiddenUi) => !viewport.IsEmpty && state.Draws(showInHiddenUi);

    /// <summary>The viewport while overlays draw, else an empty rect.</summary>
    public Rect Viewport(bool showInHiddenUi) => Draws(showInHiddenUi) ? viewport : Rect.Empty;

    /// <summary>
    /// Adds a visible game window: its unit's <paramref name="name"/> (ASCII, null-terminated or not), its position in
    /// game pixels from the viewport's corner, and its root node's size times the unit's scale. Leaves out units with
    /// no area, units off the screen, full-screen layers (<see cref="FullScreenFraction"/>) and the overlay units that
    /// <see cref="IsOverlayLayer"/> names. Returns whether it kept the rect.
    /// </summary>
    public bool AddWindow(ReadOnlySpan<byte> name, float x, float y, float width, float height, float scale)
    {
        var size = new Vector2(width * scale, height * scale);
        if (!(size.X > 0f) || !(size.Y > 0f) || Count == Capacity || IsOverlayLayer(name))
        {
            return false;
        }

        var rect = Rect.FromSize(viewport.Min + new Vector2(x, y), size);
        if (!rect.Overlaps(viewport) || IsFullScreen(rect))
        {
            return false;
        }

        windows[Count++] = rect;
        return true;
    }

    /// <summary>True when a window this frame overlaps <paramref name="screenRect"/>.</summary>
    public bool IsHidden(Rect screenRect)
    {
        for (var index = 0; index < Count; index++)
        {
            if (windows[index].Overlaps(screenRect))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the windows that overlap <paramref name="screenRect"/>, as many as fit, and returns how many.</summary>
    public int CoveringRects(Rect screenRect, Span<Rect> destination)
    {
        var written = 0;
        for (var index = 0; index < Count && written < destination.Length; index++)
        {
            if (windows[index].Overlaps(screenRect))
            {
                destination[written++] = windows[index];
            }
        }

        return written;
    }

    /// <summary>
    /// True for the units the game draws over the whole screen whatever their root says, by the names
    /// FFXIVClientStructs gives their addons: the nameplates (<c>NamePlate</c>), speech bubbles (<c>_MiniTalk</c>),
    /// flying combat text (<c>FlyText</c>), the screen frame (<c>ScreenFrame</c>) and the screen filters
    /// (<c>Filter</c>, <c>FilterSystem</c>).
    /// </summary>
    public static bool IsOverlayLayer(ReadOnlySpan<byte> name) =>
        NameIs(name, "NamePlate"u8) || NameIs(name, "_MiniTalk"u8) || NameIs(name, "FlyText"u8) ||
        NameIs(name, "ScreenFrame"u8) || NameIs(name, "Filter"u8) || NameIs(name, "FilterSystem"u8);

    private bool IsFullScreen(Rect rect) =>
        rect.Width >= viewport.Width * FullScreenFraction && rect.Height >= viewport.Height * FullScreenFraction;

    private static bool NameIs(ReadOnlySpan<byte> name, ReadOnlySpan<byte> expected)
    {
        if (!name.StartsWith(expected))
        {
            return false;
        }

        return name.Length == expected.Length || name[expected.Length] == 0;
    }
}
