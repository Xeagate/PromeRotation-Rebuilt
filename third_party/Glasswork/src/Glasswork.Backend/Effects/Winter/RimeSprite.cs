using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Glass;
using TerraFX.Interop.DirectX;

namespace Glasswork.Backend.Effects;

// The sprite fallback for rime: where glass cannot draw, a rimed material's ice is tiled over its fill at the material's
// texel scale. The texture's size is read once per texture it switches to.
internal static unsafe class RimeSprite
{
    private static nint sizedTexture;
    private static Vector2 sizedSize;

    public static float TileSize(nint texture, float texelScale)
    {
        if (texture != sizedTexture)
        {
            sizedTexture = texture;
            sizedSize = texture == 0 ? Vector2.Zero : GlassRenderer.TextureSize((ID3D11ShaderResourceView*)texture);
        }

        return sizedSize.X * (texelScale > 0f ? texelScale : 1f);
    }

    public static void OverFallback(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, nint layerRime)
    {
        if (!(material.Rime > 0f))
        {
            return;
        }

        var texture = material.RimeTexture != 0 ? material.RimeTexture : layerRime;
        if (texture == 0)
        {
            return;
        }

        for (var shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
        {
            var shape = shapes[shapeIndex];
            if (shape.IsRing)
            {
                continue;
            }

            var rect = new Rect(shape.Min, shape.Max);
            Paint.Rime(drawList, rect, Corners.All(GlassFallback.CornerRadius(in shape)), CornerStyle.Circular, material.Rime, null, texture, material.RimeScale);
        }
    }
}
