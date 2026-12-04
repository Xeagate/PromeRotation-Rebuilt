using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

/// <summary>
/// The fallback font source: ImGui's current font for every role and weight, drawn at any size by scaling its atlas
/// glyphs, so text works before a host registers crisp faces. <see cref="Generation"/> bumps when the default atlas,
/// its first font or its first texture changes, which is what a rebuild moves.
/// </summary>
public sealed class ImGuiFontSource : IFontSource
{
    private ulong signature;
    private int generation;
    private int sampledFrame = -1;

    /// <inheritdoc />
    public int Generation
    {
        get
        {
            Sample();
            return generation;
        }
    }

    /// <inheritdoc />
    public bool HasWeights => false;

    /// <inheritdoc />
    public ImFontPtr Font(TextRole role, FontWeight weight, float sizePixels)
    {
        Sample();
        return ImGui.GetFont();
    }

    private static unsafe ulong AtlasSignature()
    {
        var atlas = ImGui.GetIO().Fonts;
        if (atlas.IsNull)
        {
            return 0UL;
        }

        var fonts = atlas.Fonts;
        var textures = atlas.Textures;
        var firstFont = fonts.Size > 0 ? (ulong)(nint)fonts[0].Handle : 0UL;
        var firstTexture = textures.Size > 0 ? textures[0].TexID.Handle : 0UL;
        return TextHash.Mix((ulong)(nint)atlas.Handle ^ TextHash.Mix(firstFont ^ (ulong)fonts.Size) ^ TextHash.Mix(firstTexture));
    }

    private void Sample()
    {
        var frame = ImGui.GetFrameCount();
        if (frame == sampledFrame)
        {
            return;
        }

        sampledFrame = frame;
        var current = AtlasSignature();
        if (current == signature)
        {
            return;
        }

        signature = current;
        generation++;
    }
}
