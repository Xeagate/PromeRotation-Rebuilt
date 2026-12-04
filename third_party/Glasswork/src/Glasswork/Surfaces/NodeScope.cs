using System;

namespace Glasswork.Surfaces;

/// <summary>An open container or key scope; disposing it closes the scope, so declare children inside a <c>using</c> block.</summary>
public readonly struct NodeScope : IDisposable
{
    private readonly Surface? surface;
    private readonly int depth;

    internal NodeScope(Surface surface, int depth, int node, ulong key)
    {
        this.surface = surface;
        this.depth = depth;
        Node = node;
        Key = key;
    }

    /// <summary>The node index this frame, or -1 for a key scope.</summary>
    public int Node { get; }

    internal ulong Key { get; }

    /// <summary>Closes the scope; throws when an inner scope is still open or the scope was already closed.</summary>
    public void Dispose()
    {
        surface?.CloseScope(depth);
    }
}
