using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Effects;

// One indexed mesh written straight into the draw list's reserved buffers: a native call per vertex and per index
// costs more than the field that colours them. Write exactly the counts reserved, then Close.
internal unsafe ref struct AmbientMesh
{
    private readonly ImDrawListPtr drawList;
    private readonly ImDrawVert* vertices;
    private readonly ushort* indices;
    private readonly uint baseVertex;
    private readonly Vector2 whitePixel;
    private int vertexCount;
    private int indexCount;

    public AmbientMesh(ImDrawListPtr drawList, ImTextureID texture, int indexCount, int vertexCount)
    {
        this.drawList = drawList;
        whitePixel = ImGui.GetFontTexUvWhitePixel();
        drawList.PushTextureID(texture);
        drawList.PrimReserve(indexCount, vertexCount);
        baseVertex = drawList.VtxCurrentIdx;
        vertices = drawList.VtxWritePtr.Handle;
        indices = drawList.IdxWritePtr;
    }

    // A mesh that is not an image samples the atlas's white pixel. Dalamud's atlas spans several textures and the draw
    // list's current one is not always the page holding that pixel, so the mesh pushes the page that does.
    public static ImTextureID WhitePixelTexture(ImDrawListPtr drawList)
    {
        var atlas = ImGui.GetIO().Fonts;
        ref var textures = ref atlas.Textures;
        var index = atlas.TextureIndexCommon;
        if ((uint)index < (uint)textures.Size)
        {
            return textures[index].TexID;
        }

        return drawList.CmdBuffer.Size > 0 ? drawList.CmdBuffer[drawList.CmdBuffer.Size - 1].TextureId : default;
    }

    public void Vertex(Vector2 position, uint color) => Vertex(position, whitePixel, color);

    public void Vertex(Vector2 position, Vector2 uv, uint color)
    {
        ref var vertex = ref vertices[vertexCount++];
        vertex.Pos = position;
        vertex.Uv = uv;
        vertex.Col = color;
    }

    public void Triangle(int firstCorner, int secondCorner, int thirdCorner)
    {
        indices[indexCount] = (ushort)(baseVertex + firstCorner);
        indices[indexCount + 1] = (ushort)(baseVertex + secondCorner);
        indices[indexCount + 2] = (ushort)(baseVertex + thirdCorner);
        indexCount += 3;
    }

    public void Quad(int firstCorner, int secondCorner, int thirdCorner, int fourthCorner)
    {
        Triangle(firstCorner, secondCorner, thirdCorner);
        Triangle(firstCorner, thirdCorner, fourthCorner);
    }

    public readonly void Close()
    {
        var list = drawList;
        list.VtxWritePtr = vertices + vertexCount;
        list.IdxWritePtr = indices + indexCount;
        list.VtxCurrentIdx += (uint)vertexCount;
        list.PopTextureID();
    }
}
