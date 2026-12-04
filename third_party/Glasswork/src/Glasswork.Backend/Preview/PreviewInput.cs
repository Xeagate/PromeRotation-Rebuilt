using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Preview;

/// <summary>
/// One input of a <see cref="IPreviewScreen.Script"/>, played into ImGui at the start of its frame. Every pointer kind
/// (<see cref="PreviewInputKind.Move"/>, <see cref="PreviewInputKind.Press"/>, <see cref="PreviewInputKind.Release"/>
/// and <see cref="PreviewInputKind.Wheel"/>) moves the pointer to <see cref="Position"/> first; a
/// <see cref="PreviewInputKind.Key"/> presses <see cref="Key"/> on its frame and releases it on the next.
/// </summary>
/// <param name="Frame">The frame the input happens on, counted from 1; the run lasts at least until the last input's frame.</param>
/// <param name="Kind">What happens.</param>
/// <param name="Position">Where the pointer is, in logical units from the window's top left corner.</param>
/// <param name="Key">The key a <see cref="PreviewInputKind.Key"/> input presses.</param>
/// <param name="Wheel">The vertical wheel turn of a <see cref="PreviewInputKind.Wheel"/> input, in notches, positive away from the user (scrolling up).</param>
public readonly record struct PreviewInput(int Frame, PreviewInputKind Kind, Vector2 Position = default, ImGuiKey Key = ImGuiKey.None, float Wheel = 0f);
