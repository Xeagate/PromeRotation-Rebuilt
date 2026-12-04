using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

// The sheen is a grid of white vertices over the rect whose alpha falls off from the focus and fades to nothing at the
// rect's edges, so it is bounded by its shading rather than by a clip rect, which would slice it diagonally once the
// tilt moves the vertices; each vertex is written where the tilt's warp takes it.
internal static class TiltSheen
{
    // The alpha at the sheen's centre at full strength: a wash that lightens the card under the pointer without hiding
    // what is drawn on it.
    public const float PeakAlpha = 0.18f;

    private const int Cells = 10;
    private const int VerticesPerSide = Cells + 1;
    private const int IndicesPerCell = 6;

    // The highlight reaches this share of the element's larger side from the focus.
    private const float Reach = 0.6f;

    // The fade at the edges is at most this share of the shorter side, so a small element keeps a visible centre.
    private const float MaxEdgeShare = 0.3f;

    public static int VertexCount => VerticesPerSide * VerticesPerSide;

    public static void Draw(ImDrawListPtr drawList, Rect rect, Vector2 focus, float strength, float edgeFade, in TiltWarp warp)
    {
        if (drawList.IsNull || rect.IsEmpty || !(strength > 0f))
        {
            return;
        }

        if (ImGui.GetIO().Fonts.Textures.Size == 0)
        {
            return;
        }

        var whitePixel = ImGui.GetFontTexUvWhitePixel();
        var reach = Reach * MathF.Max(rect.Width, rect.Height);
        var band = MathF.Min(MathF.Max(edgeFade, 1f), MaxEdgeShare * MathF.Min(rect.Width, rect.Height));
        var peak = Math.Clamp(strength, 0f, 1f) * PeakAlpha;
        drawList.PushTextureID(ImGui.GetFontTexIdWhitePixel());
        drawList.PrimReserve(Cells * Cells * IndicesPerCell, VertexCount);
        var first = drawList.VtxCurrentIdx;
        for (var row = 0; row < VerticesPerSide; row++)
        {
            for (var column = 0; column < VerticesPerSide; column++)
            {
                var position = rect.Min + rect.Size * new Vector2(column / (float)Cells, row / (float)Cells);
                var alpha = peak * Falloff(Vector2.Distance(position, focus) / reach) * EdgeFade(position, rect, band);
                drawList.PrimWriteVtx(warp.Apply(position), whitePixel, Color.White.WithAlpha(alpha).ToAbgr());
            }
        }

        for (var row = 0; row < Cells; row++)
        {
            for (var column = 0; column < Cells; column++)
            {
                var topLeft = first + (uint)(row * VerticesPerSide + column);
                var bottomLeft = topLeft + VerticesPerSide;
                drawList.PrimWriteIdx((ushort)topLeft);
                drawList.PrimWriteIdx((ushort)(topLeft + 1));
                drawList.PrimWriteIdx((ushort)(bottomLeft + 1));
                drawList.PrimWriteIdx((ushort)topLeft);
                drawList.PrimWriteIdx((ushort)(bottomLeft + 1));
                drawList.PrimWriteIdx((ushort)bottomLeft);
            }
        }

        drawList.PopTextureID();
    }

    private static float Falloff(float distance)
    {
        var remaining = 1f - Math.Clamp(distance, 0f, 1f);
        return remaining * remaining;
    }

    private static float EdgeFade(Vector2 position, Rect rect, float band)
    {
        var across = MathF.Min(position.X - rect.Min.X, rect.Max.X - position.X);
        var down = MathF.Min(position.Y - rect.Min.Y, rect.Max.Y - position.Y);
        return Easing.SmoothStep(across / band) * Easing.SmoothStep(down / band);
    }
}
