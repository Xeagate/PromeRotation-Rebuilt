using System;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>
/// An open reorderable list from <see cref="ListRows.Reorderable"/>: the <see cref="ListRows"/> rows declared before it
/// is disposed, directly or inside a <see cref="VirtualList"/>'s items, are the order's entries in turn and can be
/// dragged to new places. Declare it in a <c>using</c> block like a <see cref="NodeScope"/>.
/// </summary>
public readonly ref struct ListReorderScope : IDisposable
{
    private readonly Surface surface;
    private readonly NodeScope scope;

    internal ListReorderScope(Surface surface, NodeScope scope, bool changed)
    {
        this.surface = surface;
        this.scope = scope;
        Changed = changed;
    }

    /// <summary>True on the frame the scope moved an entry of the order: a row dropped in a new place, or moved by Alt and an arrow on the frame before. Save the order here.</summary>
    public bool Changed { get; }

    /// <summary>Ends the list.</summary>
    public void Dispose()
    {
        ListReorder.Close(surface);
        scope.Dispose();
    }
}
