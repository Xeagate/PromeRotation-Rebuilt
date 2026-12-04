using System;

namespace Glasswork.Backend;

// The layers of the open tilt: where each one's vertices and glass draws start, and its depth. The arrays grow by
// doubling and are kept, so a warm frame allocates nothing.
internal sealed class TiltLayers
{
    private const int InitialCapacity = 4;

    private int[] vertexStarts = new int[InitialCapacity];
    private int[] glassStarts = new int[InitialCapacity];
    private float[] depths = new float[InitialCapacity];

    public int Count { get; private set; }

    public void Clear() => Count = 0;

    public void Add(int vertexStart, int glassStart, float depth)
    {
        if (Count == depths.Length)
        {
            var capacity = depths.Length * 2;
            Array.Resize(ref vertexStarts, capacity);
            Array.Resize(ref glassStarts, capacity);
            Array.Resize(ref depths, capacity);
        }

        vertexStarts[Count] = vertexStart;
        glassStarts[Count] = glassStart;
        depths[Count] = depth;
        Count++;
    }

    public int VertexStart(int layer) => vertexStarts[layer];

    public int VertexEnd(int layer, int vertexCount) => layer + 1 < Count ? vertexStarts[layer + 1] : vertexCount;

    public int GlassStart(int layer) => glassStarts[layer];

    public int GlassEnd(int layer, int glassCount) => layer + 1 < Count ? glassStarts[layer + 1] : glassCount;

    public float Depth(int layer) => depths[layer];
}
