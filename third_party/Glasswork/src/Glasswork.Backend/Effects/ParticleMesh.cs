using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend;

internal unsafe ref struct ParticleMesh
{
    private readonly Vector2 whitePixel;
    private readonly ImDrawVert* firstVertex;
    private readonly ushort* firstIndex;
    private ImDrawVert* vertex;
    private ushort* index;
    private uint next;
    private uint shapeStart;

    public ParticleMesh(ImDrawListPtr drawList, Vector2 whitePixel)
    {
        this.whitePixel = whitePixel;
        firstVertex = drawList.VtxWritePtr.Handle;
        firstIndex = drawList.IdxWritePtr;
        vertex = firstVertex;
        index = firstIndex;
        next = drawList.VtxCurrentIdx;
        shapeStart = next;
    }

    public readonly int VerticesWritten => (int)(vertex - firstVertex);

    public readonly int IndicesWritten => (int)(index - firstIndex);

    public void BeginShape() => shapeStart = next;

    public void Vertex(Vector2 position, uint color)
    {
        vertex->Pos = position;
        vertex->Uv = whitePixel;
        vertex->Col = color;
        vertex++;
        next++;
    }

    public void Triangle(int corner, int second, int third)
    {
        index[0] = (ushort)(shapeStart + (uint)corner);
        index[1] = (ushort)(shapeStart + (uint)second);
        index[2] = (ushort)(shapeStart + (uint)third);
        index += 3;
    }

    public void Quad(int corner, int second, int third, int fourth)
    {
        Triangle(corner, second, third);
        Triangle(corner, third, fourth);
    }

    public readonly void Commit(ImDrawListPtr drawList)
    {
        drawList.VtxWritePtr = new ImDrawVertPtr(vertex);
        drawList.IdxWritePtr = index;
        drawList.VtxCurrentIdx = next;
    }
}
