using System;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal static class FontFallback
{
    public static ushort[]? Missing(ReadOnlySpan<ushort> covered)
    {
        var missing = GlyphRanges.Complement(covered);
        return GlyphRanges.IsEmpty(missing) ? null : missing;
    }

    public static unsafe ushort[]? MissingFrom(ImFontConfigPtr config)
    {
        if (config.IsNull || config.FontData == null || config.FontDataSize <= 0)
        {
            return null;
        }

        try
        {
            return Missing(GlyphRanges.Coverage(new ReadOnlySpan<byte>(config.FontData, config.FontDataSize), config.FontNo));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    // Read in place in the atlas's own vector, never through an indexer copy whose stack frame is gone once a lookup
    // returns; the pointer holds only until the atlas adds another font, so callers take the coverage before that.
    public static unsafe ushort[]? MissingFrom(ImFontAtlasPtr atlas, ImFontPtr font)
    {
        if (atlas.IsNull || font.IsNull)
        {
            return null;
        }

        ref var configs = ref atlas.ConfigData;
        for (var configIndex = 0; configIndex < configs.Size; configIndex++)
        {
            var config = (ImFontConfig*)configs.Address(configIndex);
            if (config->DstFont == font.Handle && config->MergeMode == 0)
            {
                return MissingFrom(new ImFontConfigPtr(config));
            }
        }

        return null;
    }
}
