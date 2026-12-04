using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>Maps text roles, weights and pixel sizes onto ImGui fonts. A host provides crisp faces per size; the fallback draws every size with ImGui's current font.</summary>
public interface IFontSource
{
    /// <summary>Bumps whenever fonts are rebuilt, so caches keyed on it are discarded.</summary>
    int Generation { get; }

    /// <summary>True when the source has separate faces per weight; false when one face draws every weight.</summary>
    bool HasWeights { get; }

    /// <summary>
    /// The closest font the source has for a role, weight and pixel size. Never null: a source stands in with what it
    /// has. Glasswork asks with the face the Look gives the text's role (<see cref="TypeScale.Face"/>), which is the
    /// role itself unless the Look sent it to another, as Retro sends its labels to <see cref="TextRole.Mono"/>.
    /// </summary>
    ImFontPtr Font(TextRole role, FontWeight weight, float sizePixels);
}
