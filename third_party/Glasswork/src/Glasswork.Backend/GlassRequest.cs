using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Glasswork.Glass;

namespace Glasswork.Backend;

[InlineArray(GlassMaterial.MaxShapes)]
internal struct GlassShapeBuffer
{
    private GlassShape element;
}

internal unsafe struct GlassRequest
{
    public GlassLayerState* State;
    public GlassGroup* Group;
    public GlassShapeBuffer Shapes;
    public GlassMaterial Material;
    public Vector2 ViewportOrigin;
    public Vector2 ClipMin;
    public Vector2 ClipMax;
    public int ShapeCount;
    public int Frame;
    public bool Alone;

    public void Pack(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, Vector2 viewportOrigin, int frame)
    {
        var count = Math.Min(shapes.Length, GlassMaterial.MaxShapes);
        for (var shapeIndex = 0; shapeIndex < count; shapeIndex++)
        {
            Shapes[shapeIndex] = shapes[shapeIndex];
        }

        ShapeCount = count;
        Material = material;
        ViewportOrigin = viewportOrigin;
        Frame = frame;
    }

    public readonly int CopyShapesTo(Span<GlassShape> target, Vector2 offset)
    {
        var count = Math.Min(ShapeCount, target.Length);
        for (var shapeIndex = 0; shapeIndex < count; shapeIndex++)
        {
            target[shapeIndex] = Shapes[shapeIndex].Offset(offset);
        }

        return count;
    }
}

internal unsafe struct GlassGroup
{
    public Vector2 RegionMin;
    public Vector2 RegionMax;
    public Vector2 PaintedMin;
    public Vector2 PaintedMax;
    public nint LastDrawList;
    public GlassRequest* LastRequest;
    public ulong FrozenKey;
    public float BlurSpread;
    public int BlurLevels;
    public int Index;
    public int Count;
    public int Remaining;
    public int LastVertexCount;
    public int LastCommand;
    public bool CaptureTried;
    public bool WindowRun;
    public bool Frozen;

    public readonly bool IsEmpty => Count == 0;

    public readonly bool IsFirstToRun => Remaining == Count;

    public static bool ContentPaintedSince(nint markedDrawList, int markedVertexCount, nint drawList, int vertexCount) =>
        drawList != markedDrawList || vertexCount > markedVertexCount;

    public void Open(int index)
    {
        Index = index;
        RegionMin = new Vector2(float.MaxValue);
        RegionMax = new Vector2(float.MinValue);
        PaintedMin = new Vector2(float.MaxValue);
        PaintedMax = new Vector2(float.MinValue);
        LastDrawList = 0;
        LastRequest = null;
        BlurSpread = 0f;
        BlurLevels = 0;
        Count = 0;
        Remaining = 0;
        LastVertexCount = 0;
        LastCommand = -1;
        CaptureTried = false;
        WindowRun = false;
        Frozen = false;
        FrozenKey = 0;
    }

    public void Mark(nint drawList, int vertexCount)
    {
        LastDrawList = drawList;
        LastVertexCount = vertexCount;
    }

    public void MarkCommand(GlassRequest* request, int command)
    {
        LastRequest = request;
        LastCommand = command;
    }

    public void AddPainted(Vector2 min, Vector2 max)
    {
        if (max.X <= min.X || max.Y <= min.Y)
        {
            return;
        }

        PaintedMin = Vector2.Min(PaintedMin, min);
        PaintedMax = Vector2.Max(PaintedMax, max);
    }

    public void Include(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, float samplingPad)
    {
        var pad = new Vector2(MathF.Max(0f, samplingPad));
        for (var shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
        {
            RegionMin = Vector2.Min(RegionMin, shapes[shapeIndex].Min - pad);
            RegionMax = Vector2.Max(RegionMax, shapes[shapeIndex].Max + pad);
        }

        BlurLevels = Math.Max(BlurLevels, material.BlurLevels);
        BlurSpread = MathF.Max(BlurSpread, material.BlurSpread);
        Count++;
        Remaining++;
    }
}

internal struct GlassLayerState
{
    public nint LayerHandle;
    public int Disposed;
    public int RanThisFrame;
}
