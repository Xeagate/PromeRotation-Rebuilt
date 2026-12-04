using System;
using System.Numerics;

namespace Glasswork.Backend.Preview;

/// <summary>
/// A screen a plugin's own CI renders and compares with a golden. The Preview tool (<c>glasswork-preview --assembly</c>)
/// loads a plugin's preview assembly, creates every public, non-abstract implementation that has a public parameterless
/// constructor, and draws each one, alone in its own process, in a borderless, transparent window of
/// <see cref="WindowSize"/> padded by the Look's <c>SpaceLarge</c> over the Preview's backdrop (so a plugin window that
/// pushes the same padding lays out alike in the game): the frame is open on <see cref="Look"/> (with ImGui's font, a
/// glass layer on the tool's device, a scale of 1 and a fixed sixtieth of a second per frame), <see cref="Draw"/> runs
/// between the window's <c>ImGui.Begin</c> and <c>ImGui.End</c>, and the toasts and effects draw after it, as a host
/// draws them. The constructor runs before the Preview creates its ImGui context, so it builds data and leaves drawing
/// to <see cref="Draw"/>. A screen that draws only fixed sample data and reads time from <see cref="Frame.Time"/>
/// renders the same pixels on every run, which is what lets a golden hold.
/// </summary>
public interface IPreviewScreen
{
    /// <summary>The golden's file name without the <c>.png</c> extension, unique within the assembly; <c>--scene</c> picks a screen by it.</summary>
    string Name { get; }

    /// <summary>The window's size in logical units, which are pixels in the Preview (its scale is 1); the image is this size plus a margin of backdrop on every side.</summary>
    Vector2 WindowSize { get; }

    /// <summary>The Look the frame opens on, read every frame, so a screen may switch it.</summary>
    Look Look { get; }

    /// <summary>The input the Preview plays into the window, ordered by frame: pointer moves, presses, releases and wheel turns at positions relative to the window's top left corner, and keys. Empty for a screen shown at rest.</summary>
    ReadOnlySpan<PreviewInput> Script { get; }

    /// <summary>Draws the window's content, background included: the window itself draws nothing. Called once per frame inside the window with <see cref="Frame"/> open.</summary>
    void Draw();
}
