using System.Numerics;
using Glasswork.Layout;

namespace Glasswork.Surfaces;

internal struct LeafRecord
{
    public LeafInfo Info;
    public Color Color;
    public nint Texture;
    public Vector4 Uv;
    public float Thickness;
    public float StartAngle;
    public float EndAngle;
}

internal readonly struct ScopeEntry
{
    public ScopeEntry(ulong key, int node, string file, int line)
    {
        Key = key;
        Node = node;
        File = file;
        Line = line;
    }

    public ulong Key { get; }

    public int Node { get; }

    public string File { get; }

    public int Line { get; }
}

internal enum PointerPhase
{
    Idle = 0,
    Pressing = 1,
    Dragging = 2,
}

internal sealed class EmptyMeasurer : ILeafMeasurer
{
    public static readonly EmptyMeasurer Instance = new();

    public Vector2 Measure(int node, in SizeProposal proposal) => Vector2.Zero;
}
