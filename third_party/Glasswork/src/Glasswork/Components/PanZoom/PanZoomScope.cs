using System;
using Glasswork.Surfaces;

namespace Glasswork.Components;

/// <summary>An open <see cref="PanZoom"/> viewport: the caller declares the content inside a <c>using</c> block, and disposing closes the content box and then the viewport around it.</summary>
public readonly struct PanZoomScope : IDisposable
{
    private readonly NodeScope viewport;
    private readonly NodeScope content;

    internal PanZoomScope(NodeScope viewport, NodeScope content)
    {
        this.viewport = viewport;
        this.content = content;
    }

    /// <summary>The clipped viewport pressable, for <see cref="Surface.KeyOf"/> and <see cref="Surface.LastRect"/>.</summary>
    public NodeScope Viewport => viewport;

    /// <summary>The content box the caller declares into: the content size times the zoom, translated by minus the offset times the zoom.</summary>
    public NodeScope Content => content;

    /// <summary>Closes the content box, then the viewport.</summary>
    public void Dispose()
    {
        content.Dispose();
        viewport.Dispose();
    }
}
